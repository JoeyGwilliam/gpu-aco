using System;
using System.Numerics;
using gpuaco.aco.core;

namespace gpuaco.aco.application.cost;

// More chatgpt shite... actually its decent ngl
public static class CrossingCounter
{
    private static int Orientation(Vector2 p, Vector2 q, Vector2 r)
    {
        float value = (q.Y - p.Y) * (r.X - q.X) - (q.X - p.X) * (r.Y - q.Y);
        if (Math.Abs(value) < float.Epsilon)
            return 0; // collinear
        return value > 0 ? 1 : 2; // 1 = clockwise, 2 = counterclockwise
    }

    private static bool DoSegmentsIntersect(Vector2 p1, Vector2 q1, Vector2 p2, Vector2 q2)
    {
        // Exclude if they share any endpoint
        if (p1 == p2 || p1 == q2 || q1 == p2 || q1 == q2)
            return false;

        int o1 = Orientation(p1, q1, p2);
        int o2 = Orientation(p1, q1, q2);
        int o3 = Orientation(p2, q2, p1);
        int o4 = Orientation(p2, q2, q1);

        return o1 != o2 && o3 != o4;
    }

    public static int CountLineCrossings(Connection[] connections, Vector2[] nodes)
    {
        int crossingCount = 0;
        for (int i = 0; i < connections.Length; i++)
        {
            for (int j = i + 1; j < connections.Length; j++)
            {
                Connection c1 = connections[i];
                Connection c2 = connections[j];

                Vector2 p1 = nodes[c1.Node1];
                Vector2 q1 = nodes[c1.Node2];
                Vector2 p2 = nodes[c2.Node1];
                Vector2 q2 = nodes[c2.Node2];

                if (DoSegmentsIntersect(p1, q1, p2, q2))
                    crossingCount++;
            }
        }
        return crossingCount;
    }
}