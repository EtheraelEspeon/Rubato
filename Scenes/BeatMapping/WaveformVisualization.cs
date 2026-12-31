using Godot;
using System;

public partial class WaveformVisualization : Control {
	
	[ExportGroup("Properties")]
	[Export] float pixelsPerSecond = 100;
	[Export] Color color = Colors.Red;

	private float[] amplitude; // Downsampled into amplitude per pixel
	private float sampleRate;

	public void DisplayWaveform(AudioStream audio) {
		sampleRate = AudioServer.GetMixRate(); // Probably wouldn't change between display and usage
		double duration = audio.GetLength();

		var playback = audio.InstantiatePlayback();
		playback.Start();

		var stereo = playback.MixAudio(1, Mathf.CeilToInt(duration * sampleRate));
		var samples = new float[stereo.Length];
		for(int i = 0; i < stereo.Length; i++) samples[i] = MergeChannels(stereo[i]);

		int pixelWidth = Mathf.CeilToInt(pixelsPerSecond * (float)duration);
		int windowSize = Mathf.CeilToInt(sampleRate / pixelsPerSecond / 2); // We want to downsample +/- Half of the # of samples per pixel so nothing is missed
		float maxAmplitude = float.MinValue;
		amplitude = new float[pixelWidth];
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

			amplitude[x] = mean;
			maxAmplitude = Mathf.Max(maxAmplitude, mean);
		}
		for(int x = 0; x < amplitude.Length; x++) amplitude[x] /= maxAmplitude; // Normalize

		CustomMinimumSize = Vector2.Right * pixelWidth;
		QueueRedraw();
	}

	public override void _Draw() {
		Vector2 origin = new Vector2(0, Size.Y);
		
		for(int x = 0; x < CustomMinimumSize.X; x++) {
			Vector2 bottom = origin + Vector2.Right * x;
			Vector2 top = bottom + Vector2.Up * amplitude[x] * Size.Y;
			DrawLine(bottom, top, color);
		}	
	}

	private static float MergeChannels(Vector2 sample) {
		return (sample.X + sample.Y) / 2f;
	}
	private static string DurationToTimeCode(double duration) {
		return $"{Mathf.FloorToInt(duration / 60)}:{duration % 60:0.00}";
	} 
}
