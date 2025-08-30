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

	public void AddPoint(System.Numerics.Vector2 point, float radius, Color color)
	{
		Vector2 godotPoint = new Vector2(point.X, point.Y);
		_points.Add(godotPoint);
		_pointRadii.Add(radius);
		_pointColours.Add(color);
		QueueRedraw();
	}
	public void AddLine((System.Numerics.Vector2, System.Numerics.Vector2) line, float lineWidth, Color color)
	{
		(Vector2, Vector2) godotLine = (new Vector2(line.Item1.X, line.Item1.Y), new Vector2(line.Item2.X, line.Item2.Y));
		_lines.Add(godotLine);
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
