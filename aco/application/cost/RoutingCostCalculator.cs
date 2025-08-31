using System;
using System.Collections.Generic;
using System.Linq;
using gpuaco.aco.core;

namespace gpuaco.aco.application.cost;

public class RoutingCostCalculator
{
    public float CalculateCost(Farm farm, Connection[] route)
    {
        return GetTotalCableCost(farm, route);
    }
    
    private float GetTotalCableCost(Farm farm, Connection[] route)
    {
        Dictionary<int, double> generation = new();
        
        int[] wtgIndices = farm.GetWtgNodeIndices();
        foreach (int wtgIndex in wtgIndices)
        {
            generation[wtgIndex] = 8.0f;  // 8 MW wind turbines
        }
        
        int[] ospIndices = farm.GetOspNodeIndices();
        
        KirchoffCalculator.Result result;
        
        Dictionary<Connection, double> powerFlows = new();
        try
        {
            result = KirchoffCalculator.Solve(farm.AllNodes, route, generation, ospIndices);
        }
        catch (InvalidOperationException)
        {
            return float.MaxValue;  // Impossible routing - just say its super expensive            
        }

        // return route.Sum(c => GetSingleCableCost(farm, c, 0.0f));
        return (from connection in route let powerFlow = (float)result.FlowByConnectionMw[connection] select GetSingleCableCost(farm, connection, powerFlow)).Sum();
    }

    private float GetSingleCableCost(Farm farm, Connection connection, float powerFlow)
    {
        float connectionLength = (farm.AllNodes[connection.Node1] - farm.AllNodes[connection.Node2]).Length();
        CableSpecs cableSpecs = CableSelector.GetCableSpecs(powerFlow);
        //
        // TODO - calculate power losses
        return connectionLength; //connectionLength * cableSpecs.CostPerMetre;
    }
}
