using System.Linq;
using System.Numerics;

namespace gpuaco.aco.core;

public enum NodeType
{
    Wtg,
    Osp,
}

public struct Farm(Vector2[] wtgNodes, Vector2[] ospNodes)
{
    public readonly Vector2[] WtgNodes = wtgNodes;
    public readonly Vector2[] OspNodes = ospNodes;
    public readonly Vector2[] AllNodes = wtgNodes.Concat(ospNodes).ToArray();
    public readonly int WtgCount = wtgNodes.Length;
    public readonly int OspCount = ospNodes.Length;
    public readonly int NodeCount = wtgNodes.Length + ospNodes.Length;
    
    public readonly int GetOspNodeIndex(int ospIndex)
    {
        return ospIndex + WtgNodes.Length;
    }
    
    public readonly int[] GetOspNodeIndices()
    {
        int[] ospIndices = new int[OspCount];

        for (int i = 0; i < OspCount; i++)
        {
            ospIndices[i] = WtgNodes.Length + i;
        }
        return ospIndices;
    }
    
    public readonly int[] GetWtgNodeIndices()
    {
        int[] wtgIndices = new int[WtgCount];

        for (int i = 0; i < WtgCount; i++)
        {
            wtgIndices[i] = i;
        }
        return wtgIndices;
    }

    public readonly NodeType GetNodeType(int nodeIndex)
    {
        if (nodeIndex < WtgCount)
        {
            return NodeType.Wtg;
        }
        return NodeType.Osp;
    }
}
