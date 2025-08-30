using System;
using System.Linq;
using Godot;

namespace gpuaco.aco;

public struct Connection
{
    public readonly int Node1;
    public readonly int Node2;

    public Connection(int node1, int node2)
    {
        Node1 = node1;
        Node2 = node2;
    }
}

public struct Connections
{
    public readonly Connection[] WtgConnections;
    public readonly Connection[] OspConnections;

    public Connections(Connection[] wtgConnections, Connection[] ospConnections)
    {
        WtgConnections = wtgConnections;
        OspConnections = ospConnections;
    }
}

public class ConnectionBuilder(Vector2[] wtgNodes, Vector2[] ospNodes)
{
    private static readonly int WtgsToConsider = 4;  // Only consider the closest N WTGs for each WTG
    private static readonly int MaxOspConnectionLength = 2000;  // Only consider OSP connections below this length

    private readonly int _wtgCount = wtgNodes.Length;
    private readonly int _ospCount = ospNodes.Length;

    private readonly int _wtgConnectionCount = (wtgNodes.Length + ospNodes.Length) * WtgsToConsider;
    private readonly int _maxOspConnectionCount = wtgNodes.Length * ospNodes.Length;
    
    /// <summary>
    /// Gets the possible connections between nodes.
    /// </summary>
    public Connections CalculatePossibleConnections()
    {
        Connection[] wtgConnections = GetWtgConnections();
        Connection[] ospConnections = GetOspConnections();
        
        return new Connections(wtgConnections, ospConnections);
    }

    private Connection[] GetWtgConnections()
    {
        Connection[] wtgConnections = new Connection[_wtgConnectionCount];

        int connectionIndex = 0;
        for (int wtgIndex = 0; wtgIndex < _wtgCount; wtgIndex++)
        {
            Vector2 wtgNode = wtgNodes[wtgIndex];
            int[] closestWtgIndices = GetClosestWtgIndices(wtgNode);
            
            foreach (int closeWtgIndex in closestWtgIndices)
            {
                wtgConnections[connectionIndex++] = new Connection(wtgIndex, closeWtgIndex);
            }
        }

        return wtgConnections;
    }

    private Connection[] GetOspConnections()
    {
        Connection[] ospConnections = new Connection[_maxOspConnectionCount];
        
        int connectionIndex = 0;
        for (int wtgIndex = 0; wtgIndex < _wtgCount; wtgIndex++)
        {
            Vector2 wtgNode = wtgNodes[wtgIndex];
            int[] validOspIndices = GetValidOspIndices(wtgNode);

            foreach (int ospIndex in validOspIndices)
            {
                ospConnections[connectionIndex++] = new Connection(wtgIndex, ospIndex);
            }
        }
        
        Connection[] validConnections = new Connection[connectionIndex];
        Array.Copy(ospConnections, 0, 
            validConnections, 0, 
            connectionIndex);

        return validConnections;
    }

    /// <summary>
    /// Gets the closest WtgsToConsider WTGs to the given node.
    /// </summary>
    private int[] GetClosestWtgIndices(Vector2 node)
    {
        // The most unreadable chatgpt shite you have ever seen in your life :)
        return wtgNodes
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
        int[] tempIndices = new int[_ospCount];
        int validConnectionCount = 0;

        for (int i = 0; i < _ospCount; i++)
        {
            Vector2 ospNode = ospNodes[i];
            float distance = node.DistanceTo(ospNode);
            if (distance < MaxOspConnectionLength)
            {
                tempIndices[validConnectionCount++] = i;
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
