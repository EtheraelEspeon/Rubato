using Godot;
using System;

public partial class TimeAxis : Control {
	[ExportGroup("References")]
	[Export] public BeatMappingGlobals globals;
	[ExportGroup("Properties")]
	[Export] public bool displayTime {
		get;
		set {
			field = value;
			if(duration != null) DisplayDuration(duration.Value);
		}
	}
	[Export] public float referenceWidth = 1920;
	[Export] public float targetTickDensity = 10; // Target number of ticks per reference width
	[Export] public Font font;
	[Export] public float textSpacing = 5;

	public float? duration = null;

	public override void _Ready() {
		// Update when the pixel scale changes
		globals.Changed += () => {
			if(duration != null) DisplayDuration(duration.Value); 
		};
	}

	public void DisplayDuration(float duration) {
		this.duration = duration;
		QueueRedraw();
	}
	public override void _Draw() {
		const int MinClass = -10;
		const int MaxClass = 10;

		float pixelsPerSecond = globals.PixelsPerSecond();

		// Determine a natural spacing for the tickmarks
		float targetTicks = Size.X / referenceWidth * targetTickDensity;
		float targetWidth = Size.X / targetTicks / pixelsPerSecond; // In seconds
		int widthClass = 0;
		float bestError = float.MaxValue;

		for(int w = MinClass; w <= MaxClass; w++) {
			float error = Mathf.Abs(SpacingFromWidthClass(w) - targetWidth);
			if(error < bestError) {
				bestError = error;
				widthClass = w;
			}
		}
		float tickSpacing = SpacingFromWidthClass(widthClass) * pixelsPerSecond;

		if(!displayTime) {
			GD.PushWarning("TODO: Time signatures not implemented yet");
			return;
		} else {
			Vector2 origin = new Vector2(0, Size.Y);
			for(float x = 0; x <= Size.X; x += tickSpacing) {
				Vector2 start = origin + Vector2.Right * x;
				Vector2 end = start with {Y = 0};
				DrawLine(start, end, Colors.White, 3);

				float t = x / pixelsPerSecond;
				DrawString(font, start + Vector2.Right * textSpacing, TimeToTimecode(t));
			}

			for(float x = tickSpacing / 2; x <= Size.X; x += tickSpacing) {
				Vector2 start = origin + Vector2.Right * x + Vector2.Up * Size.Y / 2;
				Vector2 end = start with {Y = 0};
				DrawLine(start, end, Colors.White, 2);
			}
		}
	}
	private static float SpacingFromWidthClass(int widthClass) {
		if(widthClass < 3) return 60 * Mathf.Pow(2, -widthClass);
		if(widthClass < 5) return 10 * Mathf.Pow(2, 3 - widthClass);
		return Mathf.Pow(2, 5 - widthClass);
	}
	private static string TimeToTimecode(float time) {
		double seconds = (double)(time % 60);
		if(seconds % 1 < 0.001) return $"{Mathf.FloorToInt(time / 60)}:{seconds:00.}";
		return $"{Mathf.FloorToInt(time / 60)}:{seconds:00.00}";
	}


}
