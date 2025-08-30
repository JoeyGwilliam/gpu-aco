using System.Collections.Generic;
using Godot;

#pragma warning disable CA1050 // Declare types in namespaces
namespace gpuaco.display;

[Tool]
public partial class PointVisualizer : Node2D
{
	private List<Vector2> _points = [];
	private List<float> _pointRadii = [];
	private List<Color> _pointColours = [];
	
	private List<(Vector2, Vector2)> _lines = [];
	private List<float> _lineWidths = [];
	private List<Color> _lineColours = [];

	public void AddPoint(Vector2 point, float radius, Color color)
	{
		_points.Add(point);
		_pointRadii.Add(radius);
		_pointColours.Add(color);
		QueueRedraw();
	}
	public void AddLine((Vector2, Vector2) line, float lineWidth, Color color)
	{
		_lines.Add(line);
		_lineWidths.Add(lineWidth);
		_lineColours.Add(color);
		QueueRedraw();
	}

	public void ClearPoints()
	{
		_points.Clear();
		_pointRadii.Clear();
		_pointColours.Clear();
		QueueRedraw();
	}
	
	public void ClearLines()
	{
		_lines.Clear();
		_lineWidths.Clear();
		_lineColours.Clear();
		QueueRedraw();
	}

	public override void _Draw()
	{
		// Draw points
		int circleCount = _pointRadii.Count;

		for (int i = 0; i < circleCount; i++)
		{
			DrawCircle(_points[i], _pointRadii[i], _pointColours[i]);
		}
		
		// Draw lines
		int lineCount = _lines.Count;
		
		for (int i = 0; i < lineCount; i++)
		{
			DrawLine(_lines[i].Item1, _lines[i].Item2, _lineColours[i], _lineWidths[i]);
		}
		
	}
}
