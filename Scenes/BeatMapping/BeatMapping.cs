using Godot;

public partial class BeatMapping : Control {

	[ExportGroup("References")]
	[Export] public BeatMappingGlobals globals;
	[Export] public WaveformVisualization waveformVisualization;
	[Export] public ScrollContainer scrollBox;
	[ExportGroup("Properties")]
	[Export] public AudioStream audio;

	private bool shiftHeld = false;

	public override void _Ready() {
		waveformVisualization.DisplayWaveform(audio);
	}

	public override void _Process(double delta) {
		if(Input.IsKeyPressed(Key.Shift)) {
			scrollBox.ProcessMode = ProcessModeEnum.Disabled;
			shiftHeld = true;
		} else {
			scrollBox.ProcessMode = ProcessModeEnum.Inherit;
			shiftHeld = false;
		}
	}

	public override void _Input(InputEvent @event) {
		if(@event is InputEventMouseButton mouse) {
			if(shiftHeld && mouse.IsPressed()) {
				int zoomDelta = 0;
				if (mouse.ButtonIndex == MouseButton.WheelUp) zoomDelta++;
				if (mouse.ButtonIndex == MouseButton.WheelDown) zoomDelta--;
				if(zoomDelta != 0) {
					float mousePos = (scrollBox.GetChild(0) as Container).GetLocalMousePosition().X;
					mousePos = Mathf.Clamp(mousePos, 0, (scrollBox.GetChild(0) as Container).Size.X);
					float edgeToMouse = mousePos - scrollBox.ScrollHorizontal; // In pixels
					mousePos /= globals.PixelsPerSecond(); // Convert from pixels to seconds

					int newZoom = globals.zoomLevel + zoomDelta;
					newZoom = Mathf.RoundToInt(Mathf.Clamp(newZoom, -globals.zoomRange, globals.zoomRange));
					globals.zoomLevel = newZoom;
				
					scrollBox.ScrollHorizontal = Mathf.RoundToInt(mousePos * globals.PixelsPerSecond() - edgeToMouse);
				}
			}
		}
	}
}