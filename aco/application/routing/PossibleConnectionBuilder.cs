using System;
using System.Linq;
using System.Numerics;
using gpuaco.aco.core;

namespace gpuaco.aco.application.routing;


public class PossibleConnectionBuilder(Farm farm)
{
    private static readonly int WtgsToConsider = 8;  // Only consider the closest N WTGs for each WTG
    private static readonly int MaxOspConnectionLength = 1000000;  // Only consider OSP connections below this length
    
    /// <summary>
    /// Gets the possible connections between nodes.
    /// </summary>
    public PossibleConnections CalculatePossibleConnections()
    {
        Connection[][] wtgConnectionsPerWtg = GetWtgConnectionsPerWtg();
        Connection[][] ospConnectionsPerWtg = GetOspConnectionsPerWtg();
        
        return new PossibleConnections(wtgConnectionsPerWtg, ospConnectionsPerWtg);
    }

    private Connection[][] GetWtgConnectionsPerWtg()
    {
        Connection[][] wtgConnectionsPerWtg = new Connection[farm.WtgCount][];
        
        for (int wtgIndex = 0; wtgIndex < farm.WtgCount; wtgIndex++)
        {
            wtgConnectionsPerWtg[wtgIndex] = GetWtgConnections(wtgIndex);
        }

        return wtgConnectionsPerWtg;
    }

    private Connection[] GetWtgConnections(int wtgIndex)
    {
        Connection[] wtgConnections = new Connection[WtgsToConsider];

        Vector2 wtgNode = farm.AllNodes[wtgIndex];
        int[] closestWtgIndices = GetClosestWtgIndices(wtgNode);
        
        for (int i = 0; i < WtgsToConsider; i++)
        {
            wtgConnections[i] = new Connection(wtgIndex, closestWtgIndices[i]);
        }

        return wtgConnections;
    }

    private Connection[][] GetOspConnectionsPerWtg()
    {
        Connection[][] ospConnections = new Connection[farm.WtgCount][];
        
        for (int wtgIndex = 0; wtgIndex < farm.WtgCount; wtgIndex++)
        {
            ospConnections[wtgIndex] = GetOspConnections(wtgIndex);
        }
        
        return ospConnections;
    }

    private Connection[] GetOspConnections(int wtgIndex)
    {
        Vector2 wtgNode = farm.AllNodes[wtgIndex];
        
        int[] validOspIndices = GetValidOspIndices(wtgNode);
        int validConnectionCount = validOspIndices.Length;
        
        Connection[] ospConnections = new Connection[validConnectionCount];
        
        for (int i = 0; i < validConnectionCount; i++)
        {
            ospConnections[i] = new Connection(wtgIndex, validOspIndices[i]);
        }
        
        return ospConnections;
    }

    /// <summary>
    /// Gets the closest WtgsToConsider WTGs to the given node.
    /// </summary>
    private int[] GetClosestWtgIndices(Vector2 node)
    {
        // The most unreadable chatgpt shite you have ever seen in your life :)
        return farm.WtgNodes
            .Select((pos, index) => (index, distance: (pos - node).LengthSquared()))
            .OrderBy(pair => pair.distance)
            .Skip(1) // skip the closest node
            .Take(WtgsToConsider)
            .Select(pair => pair.index)
            .ToArray();
    }

    /// <summary>
    /// Gets the indices of the OSP this node can connect to.
    /// </summary>
    private int[] GetValidOspIndices(Vector2 node)
    {
        int[] tempIndices = new int[farm.OspCount];
        int validConnectionCount = 0;

        for (int i = 0; i < farm.OspCount; i++)
        {
            int ospNodeIndex = farm.GetOspNodeIndex(i);
            Vector2 ospNode = farm.AllNodes[ospNodeIndex];
            float distance = (node - ospNode).Length();
            if (distance < MaxOspConnectionLength)
            {
                tempIndices[validConnectionCount++] = farm.GetOspNodeIndex(i);
            }
        }

        // Copy only the valid indices into a new array
        int[] validIndices = new int[validConnectionCount];
        Array.Copy(tempIndices, 0, 
            validIndices, 0, 
            validConnectionCount);

        return validIndices;
    }
}
