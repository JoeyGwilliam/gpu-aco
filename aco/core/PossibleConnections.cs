namespace gpuaco.aco.core;

public struct Connection(int node1, int node2)
{
    public readonly int Node1 = node1;
    public readonly int Node2 = node2;
}

public readonly struct PossibleConnections(Connection[][] wtgConnectionsPerWtg, Connection[][] ospConnectionsPerWtg)
{
    public readonly Connection[][] WtgConnectionsPerWtg = wtgConnectionsPerWtg;
    public readonly Connection[][] OspConnectionsPerWtg = ospConnectionsPerWtg;
}
