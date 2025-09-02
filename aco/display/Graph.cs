using System.Collections.Generic;
using Godot;

namespace gpuaco.aco.display;

public partial class Graph : Node2D
{
    private Line2D line;
    private List<float> values = new List<float>();
    private int maxPoints = 100;
    private float xSpacing = 10f;
    private float yScale = 1f;

    public override void _Ready()
    {
        line = GetNode<Line2D>("Line2D");
        line.Width = 2;
        line.DefaultColor = new Color(0, 1, 0); // green
    }

    public void AddValue(float newValue)
    {
        values.Add(newValue);

        if (values.Count > maxPoints)
        {
            values.RemoveAt(0);
        }

        UpdateGraph();
    }

    private void UpdateGraph()
    {
        var points = new Vector2[values.Count];
        for (int i = 0; i < values.Count; i++)
        {
            points[i] = new Vector2(i * xSpacing, -values[i] * yScale);
        }
        line.Points = points;
    }
}
