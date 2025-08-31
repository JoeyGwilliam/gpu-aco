using System.Collections.Generic;
using System.Linq;

namespace gpuaco.aco.core;

public static class ConnectionUtils
{
    public static Connection[] FlattenConnections(Connection[][] jaggedConnections)
    {
        int totalLength = 0;
        foreach (Connection[] innerArray in jaggedConnections)
            totalLength += innerArray.Length;

        Connection[] flatArray = new Connection[totalLength];
        int index = 0;

        foreach (Connection[] innerArray in jaggedConnections)
        {
            foreach (Connection connection in innerArray)
            {
                flatArray[index++] = connection;
            }
        }

        return flatArray;
    }
    
    public static HashSet<int> FindConnectedNodes(IEnumerable<Connection> connections, int[] ospNodes)
    {
        Dictionary<int, List<int>> adjacencyList = new();

        foreach (var connection in connections)
        {
            if (!adjacencyList.ContainsKey(connection.Node1))
                adjacencyList[connection.Node1] = [];
            if (!adjacencyList.ContainsKey(connection.Node2))
                adjacencyList[connection.Node2] = [];

            adjacencyList[connection.Node1].Add(connection.Node2);
            adjacencyList[connection.Node2].Add(connection.Node1);
        }

        HashSet<int> visitedNodes = [];
        Queue<int> queue = new(ospNodes);

        while (queue.Count > 0)
        {
            var currentNode = queue.Dequeue();
            if (!visitedNodes.Add(currentNode))
                continue;

            if (!adjacencyList.ContainsKey(currentNode))
                continue;

            foreach (int neighbor in adjacencyList[currentNode].Where(neighbor => !visitedNodes.Contains(neighbor)))
            {
                queue.Enqueue(neighbor);
            }
        }

        return visitedNodes;
    }
}