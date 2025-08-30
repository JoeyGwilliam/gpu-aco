namespace gpuaco.aco.core;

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
    public readonly Connection[][] WtgConnectionsPerWtg;
    public readonly Connection[][] OspConnectionsPerWtg;

    public Connections(Connection[][] wtgConnectionsPerWtg, Connection[][] ospConnectionsPerWtg)
    {
        WtgConnectionsPerWtg = wtgConnectionsPerWtg;
        OspConnectionsPerWtg = ospConnectionsPerWtg;
    }
    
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