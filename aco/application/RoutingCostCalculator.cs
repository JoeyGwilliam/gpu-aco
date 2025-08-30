using gpuaco.aco.core;

namespace gpuaco.aco.application;

public class RoutingCostCalculator
{
    public float CalculateCost(Farm farm, Connection[] connections)
    {
        float totalLength = 0;

        foreach (Connection connection in connections)
        {
            totalLength += (farm.AllNodes[connection.Node1] - farm.AllNodes[connection.Node2]).Length();
        }

        return totalLength;
    }
}
