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
        
        return GetCableLength(farm, route);
        // Dictionary<int, double> generation = new();
        //
        // int[] wtgIndices = farm.GetWtgNodeIndices();
        // foreach (int wtgIndex in wtgIndices)
        // {
        //     generation[wtgIndex] = 8.0f;  // 8 MW wind turbines
        // }
        //
        // int[] ospIndices = farm.GetOspNodeIndices();
        //
        // float totalCost = 0;
        //
        // // Get cost of individual cables
        // try
        // {
        //     KirchoffCalculator.Result result = KirchoffCalculator.Solve(farm.AllNodes, route, generation, ospIndices);
        //     totalCost += GetCableCosts(farm, route, result);
        // }
        // catch (InvalidOperationException)
        // {
        //     return float.MaxValue;  // Impossible routing - just say its super expensive            
        // }
        //
        // // Get cost of jointing to WTGs and OSPs
        // totalCost += GetJointingCosts(farm, route);
        //
        // // Get cost of cables crossing over each other
        // totalCost += GetCrossingCosts(farm, route);
        //
        // return totalCost;

    }

    private float GetCableCosts(Farm farm, Connection[] route, KirchoffCalculator.Result result)
    {
        // rider told me to do this even though it is unreadable as fuck
        return (from connection in route let powerFlow = (float)result.FlowByConnectionMw[connection] 
            select GetSingleCableCost(farm, connection, powerFlow)).Sum();
    }

    private float GetSingleCableCost(Farm farm, Connection connection, float powerFlow)
    {
        float connectionLength = (farm.AllNodes[connection.Node1] - farm.AllNodes[connection.Node2]).Length();
        CableSpecs cableSpecs = CableSelector.GetCableSpecs(powerFlow);
        
        // TODO - calculate power losses
        return connectionLength * cableSpecs.CostPerMetre;
    }

    private float GetJointingCosts(Farm farm, Connection[] route)
    {
        int[] nodeIndices = new int[route.Length * 2];

        for (int i = 0; i < route.Length; i++)
        {
            nodeIndices[i] = route[i].Node1;
            nodeIndices[route.Length + i] = route[i].Node2;
        }

        int wtgJointingCount = nodeIndices.CountDuplicates(farm.GetWtgNodeIndices());
        int ospJointingCount = nodeIndices.CountDuplicates(farm.GetOspNodeIndices());
        
        // https://ietresearch.onlinelibrary.wiley.com/doi/10.1049/rpg2.12593
        return 13800 * wtgJointingCount + 90700 * ospJointingCount;
    }
    private float GetCrossingCosts(Farm farm, Connection[] route)
    {
        int crossingCount = CrossingCounter.CountLineCrossings(route, farm.AllNodes);
        
        // https://ietresearch.onlinelibrary.wiley.com/doi/10.1049/rpg2.12593
        return crossingCount * 1000000;
    }
    
    private float GetCableLength(Farm farm, Connection[] route)
    {
        float totalLength = 0;

        for (int i = 0; i < route.Length; i++)
        {
            totalLength += (farm.AllNodes[route[i].Node1] - farm.AllNodes[route[i].Node2]).Length();
        }
        
        return totalLength;
    }
    
}


/// <summary>
/// Chatgpt shite
/// </summary>
public static class ArrayExtensions
{
    /// <summary>
    /// Returns the number of duplicate items in the array,
    /// excluding values in excludedValues.
    /// </summary>
    public static int CountDuplicates<T>(this T[] items, IEnumerable<T>? excludedValues = null)
    {
        HashSet<T> excluded = excludedValues != null 
            ? new HashSet<T>(excludedValues) 
            : new HashSet<T>();

        return items
            .Where(item => !excluded.Contains(item))
            .GroupBy(item => item)
            .Sum(group => group.Count() - 1);
    }
}