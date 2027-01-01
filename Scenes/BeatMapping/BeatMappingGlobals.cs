using System;
using System.ComponentModel;
using Godot;

[GlobalClass]
public partial class BeatMappingGlobals : Resource {
	
	public event Action zoomChanged;
	public event Action zoomRangeChanged; // Invoking both of these makes things like WaveformVisualization recalculate its display twice
	
	/// <summary>The base number of pixels per second of audio</summary>
	[Export] public float baseZoom {
		get;
		set {
			field = value;
			zoomChanged?.Invoke();
			zoomRangeChanged?.Invoke();
		}
	} = 100;

	/// <summary>The level of zoom from -zoomRange to zoomRange</summary>
	[Export] public int zoomLevel {
		get;
		set {
			field = value;
			zoomChanged?.Invoke();
		}
	} = 0;

	/// <summary>The amount a zoom level multiplies the base zoom by </summary>
	[Export] public float zoomFactor {
		get;
		set {
			field = value;
			zoomChanged?.Invoke();
			zoomRangeChanged?.Invoke();
		}
	} = 1.25f;

	/// <summary>How far you can zoom in and out</summary>
	[Export] public int zoomRange {
		get;
		set {
			field = value;
			zoomChanged?.Invoke();
			zoomRangeChanged?.Invoke();
		}
	} = 4;

	public float PixelsPerSecond() {
		return PixelsPerSecond(zoomLevel);
	}
	
	(float baseZoom, float zoomFactor, float zoomLevel, float pixelsPerSecond) pixelsPerSecondCache;
	public float PixelsPerSecond(float zoomLevel) {
		if (
			zoomLevel != pixelsPerSecondCache.zoomLevel ||
			zoomFactor != pixelsPerSecondCache.zoomFactor ||
			baseZoom != pixelsPerSecondCache.baseZoom
		) pixelsPerSecondCache = (baseZoom, zoomFactor, zoomLevel, baseZoom * Mathf.Pow(zoomFactor, zoomLevel));

		return pixelsPerSecondCache.pixelsPerSecond;
	}
}