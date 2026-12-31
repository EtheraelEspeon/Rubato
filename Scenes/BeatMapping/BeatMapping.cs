using Godot;

public partial class BeatMapping : Node {

	[ExportGroup("References")]
	[Export] public WaveformVisualization waveformVisualization;
	[ExportGroup("Properties")]
	[Export] public AudioStream audio;

	public override void _Ready() {
		waveformVisualization.DisplayWaveform(audio);
	}
}