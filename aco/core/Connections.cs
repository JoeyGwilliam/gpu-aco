namespace gpuaco.aco.core;

public struct Connection(int node1, int node2)
{
    public readonly int Node1 = node1;
    public readonly int Node2 = node2;
}

public struct Connections(Connection[][] wtgConnectionsPerWtg, Connection[][] ospConnectionsPerWtg)
{
    public readonly Connection[][] WtgConnectionsPerWtg = wtgConnectionsPerWtg;
    public readonly Connection[][] OspConnectionsPerWtg = ospConnectionsPerWtg;

    public Connection[] FlattenConnections(Connection[][] jaggedConnections)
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
}
