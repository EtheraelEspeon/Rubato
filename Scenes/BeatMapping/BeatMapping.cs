using System.Text.Json;
using Godot;

public partial class BeatMapping : Control {

	[ExportGroup("References")]
	[Export] public BeatMappingGlobals globals;
	[Export] public WaveformVisualization waveformVisualization;
	[Export] public ScrollContainer scrollBox;
	[Export] public Label titleBar;
	[ExportGroup("Properties")]
	[Export] public AudioStream audio;

	private bool shiftHeld = false;
	private int scrollLock;
	private bool playing = false;

	public override void _Ready() {
		titleBar.Text = audio.ResourcePath.GetFile();
		waveformVisualization.DisplayWaveform(audio);
	}

	public override void _Process(double delta) {
		if(Input.IsKeyPressed(Key.Shift)) {
			if(!shiftHeld) scrollLock = scrollBox.ScrollHorizontal;
			shiftHeld = true;
		} else {
			shiftHeld = false;
		}

		if(shiftHeld) {
			scrollBox.ScrollHorizontal = scrollLock;
			GD.Print($"Set scroll to {scrollLock}");
		}

		if(playing) {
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
			if(key.IsPressed() && key.Keycode == Key.Space) {
				playing = !playing;	
			}
		}
	}
}