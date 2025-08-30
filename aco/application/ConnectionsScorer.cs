using gpuaco.aco.core;

namespace gpuaco.aco.application;

public class ConnectionsScorer
{
    public float ScoreConnections(Farm farm, Connection[] connections)
    {
        float totalLength = 0;

        foreach (Connection connection in connections)
        {
            totalLength += (farm.AllNodes[connection.Node1] - farm.AllNodes[connection.Node2]).Length();
        }

        return 1 / totalLength;
    }
}
