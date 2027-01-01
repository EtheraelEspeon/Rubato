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
	[Export] public BaseButton playhead;
	[Export] public Control playbar;
	[Export] public AudioStreamPlayer player;
	[ExportGroup("Properties")]
	[Export] public AudioStream audio;

	private bool shiftHeld = false;
	private int scrollLock;

	private bool playing = false;
	private double time = 0;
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
			time = playhead.Position.X / globals.PixelsPerSecond();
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
				if(time <= t && time + delta >= t) AddChild(metronomeClick.Instantiate());
			}

			time += delta;

			time = Mathf.Clamp(time, 0, audio.GetLength());
		}

		if(dragging) {
			playhead.Position = playhead.Position with {X = Mathf.Clamp(dragPlayheadStart + (waveformVisualization.GetLocalMousePosition().X - dragMouseStart.X) + appliedScrollLockDelta, 0, waveformVisualization.CustomMinimumSize.X)};
		} else {
			playhead.Position = playhead.Position with {X = (float)time * globals.PixelsPerSecond()};
		}
	}

	public override void _Input(InputEvent @event) {
		if(@event is InputEventMouseButton mouse) {
			if(shiftHeld && mouse.IsPressed()) {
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
			}
		} else if(@event is InputEventKey key) {
			if(key.IsPressed() && key.Keycode == Key.Space && dragging == false) {
				playing = !playing;
				if(playing && shiftHeld) {
					time = 0;
				}

				if(playing) {
					player.Play((float)time);
				} else player.Stop();
			}
		}
	}
}