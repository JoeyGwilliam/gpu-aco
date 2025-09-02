using System;
using System.Numerics;
using System.Threading.Tasks;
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
        int threadCount = Environment.ProcessorCount;
        int[] partialCounts = new int[threadCount];

        Parallel.For(0, connections.Length, i =>
        {
            int localCount = 0;
            for (int j = i + 1; j < connections.Length; j++)
            {
                Connection c1 = connections[i];
                Connection c2 = connections[j];

                Vector2 p1 = nodes[c1.Node1];
                Vector2 q1 = nodes[c1.Node2];
                Vector2 p2 = nodes[c2.Node1];
                Vector2 q2 = nodes[c2.Node2];

                if (DoSegmentsIntersect(p1, q1, p2, q2))
                    localCount++;
            }

            int threadIndex = Task.CurrentId.HasValue ? Task.CurrentId.Value % threadCount : 0;
            partialCounts[threadIndex] += localCount; // no locks, small chance of collisions
        });

        int total = 0;
        foreach (int count in partialCounts)
            total += count;

        return total;
    }
}