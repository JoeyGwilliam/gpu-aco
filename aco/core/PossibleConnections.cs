namespace gpuaco.aco.core;

public readonly struct PossibleConnections(Connection[][] wtgConnectionsPerWtg, Connection[][] ospConnectionsPerWtg)
{
    public readonly Connection[][] WtgConnectionsPerWtg = wtgConnectionsPerWtg;
    public readonly Connection[][] OspConnectionsPerWtg = ospConnectionsPerWtg;
}
