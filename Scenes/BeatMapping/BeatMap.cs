using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

public partial class BeatMap : Control {
	[ExportGroup("References")]
	[Export] BeatMappingGlobals globals;
	[Export] Control beatHighlight;
	[ExportGroup("Properties")]
	[Export] float maxBeatProximity = 0.01f;
	[Export] float markerWidth = 7f;

	private class BeatMarker : IComparable<BeatMarker> {
		public Control icon;
		public float time;

		public int CompareTo(BeatMarker other) {
			return time.CompareTo(other.time);
		}
	}
	private SortedList<float, BeatMarker> beats = new();
	private BeatMarker hoveredMarker = null;

	public override void _Ready() {
		globals.zoomChanged += () => {
			foreach(var b in beats.Values) {
				PositionBeatMarkerIcon(b);
			}	
		};
		globals.zoomChanged += UpdateBeatHighlight;
	}

	private void UpdateBeatHighlight() {
		if(beats.Count >= 3) {
			List<float> deltas = new(beats.Count - 1);
			float mean = 0;
			for(int i = 0; i < beats.Count - 1; i++) {
				deltas.Add(beats.Values[i+1].time - beats.Values[i].time);
				mean += deltas[i];
			}
			mean /= beats.Count - 1;

			float stddev = 0;
			foreach(var d in deltas) {
				float error = d - mean;
				error *= error;
				stddev += error;
			}
			stddev /= deltas.Count - 1;
			stddev = Mathf.Sqrt(stddev);

			float mu = beats.Last().Value.time + mean;

			beatHighlight.Size = new Vector2(stddev * globals.PixelsPerSecond(), (GetParent() as Control).Size.Y);
			beatHighlight.Position = new Vector2(mu * globals.PixelsPerSecond(), 0);
			beatHighlight.Visible = true;
		} else {
			beatHighlight.Visible = false;
		}
	}

	public override void _Input(InputEvent @event) {
		// Ignore the input if the mouse isnt within this node's parent vbox
		var vbox = GetParent() as VBoxContainer;
		if (vbox.GetLocalMousePosition().Clamp(Vector2.Zero, vbox.Size) != vbox.GetLocalMousePosition()) return;

		if(@event is InputEventMouseButton mouse && mouse.IsPressed()) {
			if(mouse.ButtonIndex == MouseButton.Left && hoveredMarker == null) {
				float mouseTime = GetLocalMousePosition().X / globals.PixelsPerSecond();
				beats.Add(mouseTime, NewBeatMarker(mouseTime));
				
				UpdateBeatHighlight();
				GetViewport().SetInputAsHandled();
			} else if(mouse.ButtonIndex == MouseButton.Right && hoveredMarker != null) {
				hoveredMarker.icon.QueueFree();
				beats.Remove(hoveredMarker.time);
				hoveredMarker = null;

				UpdateBeatHighlight();
				GetViewport().SetInputAsHandled();
			}
		}
	}

	private BeatMarker NewBeatMarker(float time) {
		var b = new BeatMarker { time = time };
		b.icon = new ColorRect();
		AddChild(b.icon);
		b.icon.Size = new Vector2(markerWidth, (GetParent() as Control).Size.Y);
		b.icon.ZIndex = 1;
		PositionBeatMarkerIcon(b);
		
		b.icon.MouseEntered += () => { hoveredMarker = b; };
		b.icon.MouseExited += () => { if(hoveredMarker == b) hoveredMarker = null; };

		return b;
	}
	private void PositionBeatMarkerIcon(BeatMarker beat) {
		beat.icon.Position = new Vector2(beat.time * globals.PixelsPerSecond() - markerWidth / 2, 0);
	}
}
