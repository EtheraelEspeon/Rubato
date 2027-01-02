using System.Text.Json;
using Godot;

public partial class BeatMapping : Control {

	[ExportGroup("References")]
	[Export] public PackedScene metronomeClick;
	[Export] public BeatMappingGlobals globals;
	[Export] public WaveformVisualization waveformVisualization;
	[Export] public BeatMap beatMap;
	[Export] public ScrollContainer scrollBox;
	[Export] public Label titleBar;
	[Export] public BaseButton playheadGutter;
	[Export] public BaseButton playhead;
	[Export] public Control playbar;
	[Export] public AudioStreamPlayer player;
	[ExportGroup("Properties")]
	[Export] public AudioStream audio;
	[Export] public Color playheadColor;
	[Export] public Color playheadFollowColor;

	private bool shiftHeld = false;
	private int scrollLock;

	private bool playing = false;
	private bool followingPlayhead = false;
	private bool scrolling = false;
	private int followOffset;
	private double playheadTime = 0;
	private Vector2 dragMouseStart;
	private float dragPlayheadStart;
	private bool dragging;
	private int appliedScrollLockDelta;

	public override void _Ready() {
		titleBar.Text = audio.ResourcePath.GetFile();
		waveformVisualization.DisplayWaveform(audio);
		player.Stream = audio;

		playhead.ButtonDown += () => {
			playing = false;
			player.Stop();
			dragging = true;
			dragMouseStart = waveformVisualization.GetLocalMousePosition();
			dragPlayheadStart = playhead.Position.X;
		};
		playhead.ButtonUp += () => {
			dragging = false;
			playheadTime = playhead.Position.X / globals.PixelsPerSecond();
		};

		playheadGutter.Pressed += () => {
			playheadTime = playheadGutter.GetLocalMousePosition().X / globals.PixelsPerSecond();
			if(playing) player.Play((float)playheadTime);
		};
	}

	public override void _Process(double delta) {
		playbar.Size = playbar.Size with {Y = playhead.GetParent<Control>().Size.Y + waveformVisualization.GetParent<Control>().Size.Y};
		
		if(Input.IsKeyPressed(Key.Shift)) {
			if(!shiftHeld) scrollLock = scrollBox.ScrollHorizontal;
			shiftHeld = true;
		} else {
			shiftHeld = false;
		}

		if(shiftHeld) {
			appliedScrollLockDelta = scrollLock - scrollBox.ScrollHorizontal;
			scrollBox.ScrollHorizontal = scrollLock;
		} else appliedScrollLockDelta = 0;

		if(playing) {
			foreach(var t in beatMap.beats.Keys) {
				if(playheadTime <= t && playheadTime + delta >= t) AddChild(metronomeClick.Instantiate());
			}

			playheadTime += delta;

			playheadTime = Mathf.Clamp(playheadTime, 0, audio.GetLength());
		}

		if(dragging) {
			playhead.Position = playhead.Position with {X = Mathf.Clamp(dragPlayheadStart + (waveformVisualization.GetLocalMousePosition().X - dragMouseStart.X) + appliedScrollLockDelta, 0, waveformVisualization.CustomMinimumSize.X)};
		} else {
			playhead.Position = playhead.Position with {X = (float)playheadTime * globals.PixelsPerSecond()};
		}

		if(followingPlayhead && playing) {
			if(!scrolling) {
				scrollBox.ScrollHorizontal = Mathf.RoundToInt(playhead.Position.X) - followOffset;
			} else {
				followOffset = Mathf.RoundToInt(playhead.Position.X) - scrollBox.ScrollHorizontal;
				scrolling = false;
			}
		}
	}

	public override void _Input(InputEvent @event) {
		if(@event is InputEventMouseButton mouse) {
			if(mouse.IsPressed()) {
				if(shiftHeld) {
					int zoomDelta = 0;
					if (mouse.ButtonIndex == MouseButton.WheelUp && globals.zoomLevel < globals.zoomRange) zoomDelta++;
					if (mouse.ButtonIndex == MouseButton.WheelDown && globals.zoomLevel > -globals.zoomRange) zoomDelta--;
					if(zoomDelta != 0) {
						float mousePos = (scrollBox.GetChild(0) as Container).GetLocalMousePosition().X;
						mousePos = Mathf.Clamp(mousePos, 0, (scrollBox.GetChild(0) as Container).Size.X);
						float edgeToMouse = mousePos - scrollBox.ScrollHorizontal; // In pixels
						mousePos /= globals.PixelsPerSecond(); // Convert from pixels to seconds

						globals.zoomLevel += zoomDelta;
					
						scrollLock = Mathf.RoundToInt(mousePos * globals.PixelsPerSecond() - edgeToMouse);
						scrollBox.ScrollHorizontal = scrollLock;
					}
				} else if(followingPlayhead && playing) {
					if (mouse.ButtonIndex == MouseButton.WheelUp) scrolling = true;
					if (mouse.ButtonIndex == MouseButton.WheelDown) scrolling = true;
				}
			}
		} else if(@event is InputEventKey key) {
			if(key.IsPressed()) {
				if(key.Keycode == Key.Space && dragging == false) {
					playing = !playing;
					if(playing && shiftHeld) {
						playheadTime = 0;
					}

					if(playing) {
						player.Play((float)playheadTime);
					} else player.Stop();
				} else if(key.Keycode == Key.F) {
					followingPlayhead = !followingPlayhead;
					followOffset = Mathf.RoundToInt(playhead.Position.X) - scrollBox.ScrollHorizontal;
					playhead.Modulate = followingPlayhead ? playheadFollowColor : playheadColor;
				} else if(key.Keycode == Key.R) {
					beatMap.AddBeatMarker((float)playheadTime);
				}
			}
		}
	}
}