using System.Numerics;

namespace gpuaco.aco.core;

public struct Farm(Vector2[] wtgNodes, Vector2[] ospNodes)
{
    public readonly Vector2[] WtgNodes = wtgNodes;
    public readonly Vector2[] OspNodes = ospNodes;
    public readonly int WtgCount = wtgNodes.Length;
    public readonly int OspCount = ospNodes.Length;
}
