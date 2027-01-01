using Godot;
using System;

public partial class WaveformVisualization : Control {
	
	[ExportGroup("References")]
	[Export] public BeatMappingGlobals globals;
	[Export] public TimeAxis timeAxis;
	[Export] public Control padding;
	[ExportGroup("Properties")]
	[Export] public Color color = Colors.Red;
	[Export] public float extraWidth = 100;

	private AudioStream audio = null;
	private float[][] amplitude; // Downsampled into amplitude per pixel at different zoom levels
	private float sampleRate;

	public override void _Ready() {
		// Update when the pixel scale changes
		globals.zoomChanged += () => {
			if(audio == null) return;
			DisplayWaveform(audio); // Resizes the box without reloading samples
		};
		globals.zoomRangeChanged += () => {
			if(audio == null) return;
			var oldAudio = audio;
			audio = null; // Force samples to be reloaded
			DisplayWaveform(oldAudio);
		};
	}

	public void DisplayWaveform(AudioStream audio) {
		// Retrieve metadata
		sampleRate = AudioServer.GetMixRate(); // Probably wouldn't change between display and usage, but I'm paranoid
		double duration = audio.GetLength();

		// Extract raw audio data
		if(this.audio != audio) {
			var playback = audio.InstantiatePlayback();
			playback.Start();
			var stereo = playback.MixAudio(1, Mathf.CeilToInt(duration * sampleRate));
			var samples = new float[stereo.Length];
			for(int i = 0; i < stereo.Length; i++) samples[i] = MergeChannels(stereo[i]);

			// Downsample and normalize that audio data into smaller buffers for displaying the data as pixels at different zoom levels  
			amplitude = new float[globals.zoomRange * 2 + 1][];
			for(int z = -globals.zoomRange; z <= globals.zoomRange; z++) {
				float pixelsPerSecond = globals.PixelsPerSecond(z);
				int pixelWidth = Mathf.CeilToInt(pixelsPerSecond * (float)duration);
				int windowSize = Mathf.CeilToInt(sampleRate / pixelsPerSecond / 2); // We want to downsample +/- Half of the # of samples per pixel so nothing is missed
				float maxAmplitude = float.MinValue;
				
				var amplitudeAtZoom = new float[pixelWidth];
				for(int x = 0; x < pixelWidth; x++) {
					// As long as pixelsPerSecond is greater than the sample rate, aliasing will hide amplitude spikes
					// This is meant to downsample the audio's amplitude by averaging it across the window of a single pixel
					int t = Mathf.RoundToInt(x / pixelsPerSecond * sampleRate); 

					int sampleCount = 0;
					float mean = 0;
					for(int dt = -windowSize; dt <= windowSize; dt++) {
						int ti = t + dt;
						if(ti < 0 || ti >= samples.Length) continue;
						mean += Mathf.Abs(samples[ti]);
						sampleCount++;
					}
					mean /= sampleCount;

					amplitudeAtZoom[x] = mean;
					maxAmplitude = Mathf.Max(maxAmplitude, mean);
				}
				for(int x = 0; x < amplitudeAtZoom.Length; x++) amplitudeAtZoom[x] /= maxAmplitude; // Normalize
				amplitude[z + globals.zoomRange] = amplitudeAtZoom;
			}
		}
		this.audio = audio;

		CustomMinimumSize = Vector2.Right * Mathf.CeilToInt(globals.PixelsPerSecond() * (float)duration);
		padding.CustomMinimumSize = CustomMinimumSize + Vector2.Right * extraWidth;
		QueueRedraw();

		timeAxis.DisplayDuration((float)duration);
	}

	public override void _Draw() {
		Vector2 origin = new Vector2(0, Size.Y);
		
		int z = globals.zoomLevel + globals.zoomRange;
		for(int x = 0; x < Mathf.Floor(CustomMinimumSize.X); x++) {
			Vector2 bottom = origin + Vector2.Right * x;
			Vector2 top = bottom + Vector2.Up * amplitude[z][x] * Size.Y;
			DrawLine(bottom, top, color);
		}	
	}

	private static float MergeChannels(Vector2 sample) {
		return (sample.X + sample.Y) / 2f;
	}
	private static string DurationToTimeCode(double duration) {
		return $"{Mathf.FloorToInt(duration / 60)}:{duration % 60:0.00f}";
	} 
}
