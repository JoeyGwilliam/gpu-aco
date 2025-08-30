using System.Threading.Tasks;
using Godot;
using gpuaco.aco.core;

namespace gpuaco.aco.application;

public class RoutingOptimiser(Farm farm, PossibleConnections possibleConnections)
{
    private readonly RoutingCostCalculator _routingCostCalculator = new();
    
    private static readonly int AntsPerIteration = 100;
    private static readonly float PheromoneEvaporationRate = 0.001f;
    private static readonly float PheromoneSuccessMultiplier = 1.01f;
    
    private Pheromones _pheromones = GenerateStartingPheromones(farm, possibleConnections);
    
    public Connection[] UpdateOptimalCableRouting()
    {
        (Connection[][] routings, float[] costs) = GenerateAndCostRoutings(_pheromones, AntsPerIteration);
        (Connection[] bestRouting, float bestCost) = GetBestRoutingAndCost(routings, costs);
        UpdatePheromones(ref _pheromones, bestRouting, bestCost);
        GD.Print(bestCost);
        return bestRouting;
    }

    public (Connection[], float) GetBestRoutingAndCost(Connection[][] routings, float[] costs)
    {
        int bestIndex = 0;
        float bestCost = float.MaxValue;

        for (int i = 1; i < costs.Length; i++)
        {
            if (costs[i] < bestCost)
            {
                bestCost = costs[i];
                bestIndex = i;
            }
        }

        return (routings[bestIndex], bestCost);
    }


    public (Connection[][], float[]) GenerateAndCostRoutings(Pheromones pheromones, int count)
    {
        (Connection[], float)[] results = new (Connection[], float)[count];

        Parallel.For((long)0, count, i =>
        {
            results[i] = GenerateAndCostSingleRouting(pheromones);
        });

        // Split into two arrays
        Connection[][] routings = new Connection[count][];
        float[] costs = new float[count];

        for (int i = 0; i < count; i++)
        {
            routings[i] = results[i].Item1;
            costs[i] = results[i].Item2;
        }

        return (routings, costs);
    }
    
    private (Connection[], float) GenerateAndCostSingleRouting(Pheromones pheromones)
    {
        RoutingGenerator routingGenerator = new(farm, possibleConnections);
        Connection[][] connections = routingGenerator.GenerateRouting(pheromones);
        Connection[] flatConnections = ConnectionUtils.FlattenConnections(connections);
        return (flatConnections, _routingCostCalculator.CalculateCost(farm, flatConnections));
    }

    private void UpdatePheromones(ref Pheromones pheromones, Connection[] bestRouting, float bestCost)
    {
        // Evaporate all pheromones
        for (int i = 0; i < farm.WtgCount; i++)
        {
            for (int j = 0; j < pheromones.WtgConnectionPheromonesPerWtg[i].Length; j++)
            {
                pheromones.WtgConnectionPheromonesPerWtg[i][j] *= 1 - PheromoneEvaporationRate;
            }
            for (int j = 0; j < pheromones.OspConnectionPheromonesPerWtg[i].Length; j++)
            {
                pheromones.OspConnectionPheromonesPerWtg[i][j] *= 1 - PheromoneEvaporationRate;
            }
        }
        
        // Boost all pheromones in route
        foreach (Connection connection in bestRouting)
        {
            int wtgIndex = connection.Node1;
            
            // Boost WTG Connection pheromones
            float[] wtgPheromones = pheromones.WtgConnectionPheromonesPerWtg[wtgIndex];
            Connection[] wtgConnections = possibleConnections.WtgConnectionsPerWtg[wtgIndex];
            
            for (int i = 0; i < wtgPheromones.Length; i++)
            {      
                Connection wtgConnection = wtgConnections[i];
                if (wtgConnection.Node2 == connection.Node2)
                {
                    wtgPheromones[i] *= PheromoneSuccessMultiplier;
                    break;
                }
            }
            
            // Boost OSP Connection pheromones
            float[] ospPheromones = pheromones.OspConnectionPheromonesPerWtg[wtgIndex];
            Connection[] ospConnections = possibleConnections.OspConnectionsPerWtg[wtgIndex];
            for (int i = 0; i < ospPheromones.Length; i++)
            {      
                Connection ospConnection = ospConnections[i];
                if (ospConnection.Node2 == connection.Node2)
                {
                    ospPheromones[i] *= PheromoneSuccessMultiplier;
                    break;
                }
            }

        }
    }
    
    private static Pheromones GenerateStartingPheromones(Farm farm, PossibleConnections possibleConnections)
    {
        float[][] wtgPheromonesPerWtg = new float[farm.WtgCount][];
        float[][] ospPheromonesPerWtg = new float[farm.WtgCount][];

        for (int i = 0; i < farm.WtgCount; i++)
        {
            wtgPheromonesPerWtg[i] = new float[possibleConnections.WtgConnectionsPerWtg[i].Length];
            ospPheromonesPerWtg[i] = new float[possibleConnections.OspConnectionsPerWtg[i].Length];

            for (int j = 0; j < wtgPheromonesPerWtg[i].Length; j++)
            {
                wtgPheromonesPerWtg[i][j] = 1;
            }
            
            for (int j = 0; j < ospPheromonesPerWtg[i].Length; j++)
            {
                ospPheromonesPerWtg[i][j] = 1;
            }
        }
        
        return new Pheromones(wtgPheromonesPerWtg, ospPheromonesPerWtg);
    }
}