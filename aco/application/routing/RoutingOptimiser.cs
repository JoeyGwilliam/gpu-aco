using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using gpuaco.aco.application.cost;
using gpuaco.aco.core;
using Environment = System.Environment;
using Vector2 = System.Numerics.Vector2;

namespace gpuaco.aco.application.routing;

public class RoutingOptimiser(Farm farm, PossibleConnections possibleConnections)
{
    private readonly RoutingCostCalculator _routingCostCalculator = new();
    
    private static readonly int AntsPerIteration = 100;
    private static readonly int AntsPerSubIteration = 10;
    
    private static readonly int SubProblemRouteCount = 5;
    
    private static readonly float PheromoneEvaporationRate = 0.001f;
    private static readonly float PheromoneSuccessMultiplier = 0.5f;
    private static readonly float PheromoneMin = 0.0001f;
    private static readonly float PheromoneMax = 3.0f;
    private static readonly float PheromoneDeltaMin = 0.001f;
    private static readonly float PheromoneDeltaMax = 0.2f;
    
    private Pheromones _pheromones = GenerateStartingPheromones(farm, possibleConnections);
    public Connection[] OverallBestRouting = [];
    public Connection[] LastBestRouting = [];
    
    public float OverallBestCost = float.MaxValue;
    public float LastBestCost = float.MaxValue;
    
    public void UpdateOptimalCableRouting()
    {
        Random random = new();
        
        Stopwatch stopwatch = new();
        stopwatch.Start();
        
        // Do a dumb update
        (Connection[][][] routings, float[] costs) = GenerateAndCostRoutings(_pheromones, AntsPerIteration);
        (Connection[][] bestRouting, float bestCost) = GetBestRoutingAndCost(routings, costs);
        
        // Now decompose into strings and do more updates, where only some strings are changed at once
        
        // Start by getting the midpoint of each route
        Connection[][] routingToImprove = bestRouting;
        Vector2[] routeMidpoints = new Vector2[routingToImprove.Length];
        for (int i = 0; i < routingToImprove.Length; i++)
        {
            routeMidpoints[i] = GetRouteMidpoint(routingToImprove[i]);
        }

        List<int> removedRoots = [];
        // Every single route has at least 1 re-calculation
        for (int routeIndex = 0; routeIndex < routingToImprove.Length - 1; routeIndex++)
        {
            if (removedRoots.Contains(routeIndex))
            {
                continue;
            }
            
            // Remove this and another route from the routing   
            int subProblemSize = Math.Min(SubProblemRouteCount, routingToImprove.Length - 1);
            
            Connection[][] routingToRemove = new Connection[subProblemSize][];
            routingToRemove[0] = routingToImprove[routeIndex];
            removedRoots.Add(routeIndex);
        
            int[] otherRouteIndices = GetOtherRouteIndices(routeIndex, routingToImprove, routeMidpoints, subProblemSize - 1, random);
            for (int i = 0; i < otherRouteIndices.Length; i++)
            {
                routingToRemove[i + 1] = routingToImprove[otherRouteIndices[i]];
                removedRoots.Add(otherRouteIndices[i]);
            }

            // Generate a new routing filling in the new gaps
            (Connection[][][] subRoutings, float[] subCosts) = GenerateAndCostRoutings(_pheromones, AntsPerSubIteration, bestRouting, routingToRemove);
            (Connection[][] bestSubRouting, float bestSubCost) = GetBestRoutingAndCost(subRoutings, subCosts);
            
            // If an improvement has been made, use it
            if (bestSubCost < bestCost)
            {
                bestRouting = bestSubRouting;
                bestCost = bestSubCost;
            }
        }

        UpdatePheromones(ConnectionUtils.FlattenConnections(bestRouting), bestCost / costs.Average());

        if (bestCost < OverallBestCost)
        {
            OverallBestRouting = ConnectionUtils.FlattenConnections(bestRouting);
            OverallBestCost = bestCost;
        }
 
        LastBestRouting = ConnectionUtils.FlattenConnections(bestRouting);
        LastBestCost = bestCost;
    }

    private int[] GetOtherRouteIndices(int routeIndex, Connection[][] routing, Vector2[] routeMidpoints, int count, Random random)
    {
        if (routing.Length != routeMidpoints.Length)
            throw new ArgumentException("routeMidpoints length must match routing length");

        if (count > routing.Length - 1)
            throw new ArgumentException("Count is larger than the number of available routes");

        float[] weights = new float[routing.Length];
    
        for (int i = 0; i < routing.Length; i++)
        {
            if (i == routeIndex)
            {
                weights[i] = 0; 
            }
            else
            {
                Vector2 offset = routeMidpoints[i] - routeMidpoints[routeIndex];
                weights[i] = 1f / (offset.LengthSquared() + 0.01f);
            }
        }

        int[] indices = new int[count];

        for (int i = 0; i < count; i++)
        {
            int chosen = RandomUtils.WeightedRandomIndex(weights, random);
            indices[i] = chosen;
            weights[chosen] = 0f; // prevent re-selection
        }

        return indices;
    }

    private Vector2 GetRouteMidpoint(Connection[] route)
    {
        Vector2 midpoint = new Vector2(0.0f, 0.0f);

        for (int i = 0; i < route.Length; i++)
        {
            midpoint += farm.AllNodes[route[i].Node1];  
        }
        midpoint += farm.AllNodes[route[^1].Node2];
        
        return midpoint / (route.Length + 1);
    }

    private (Connection[][], float) GetBestRoutingAndCost(Connection[][][] routings, float[] costs)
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
    
    private (Connection[][][], float[]) GenerateAndCostRoutings(Pheromones pheromones, int count,
        Connection[][]? routing = null, Connection[][]? routingToRemove = null)
    {
        Connection[][][] routings = new Connection[count][][];
        float[] costs = new float[count];

        // Use dynamic partitioning for better load balancing
        var rangePartitioner = Partitioner.Create(0, count, 1);

        Parallel.ForEach(rangePartitioner,
            new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount },
            (range, _) =>
            {
                for (int i = range.Item1; i < range.Item2; i++)
                {
                    (Connection[][] routingResult, float cost) = GenerateAndCostSingleRouting(
                        pheromones, routing, routingToRemove);

                    routings[i] = routingResult;
                    costs[i] = cost;
                }
            });

        return (routings, costs);
    }
    
    private (Connection[][], float) GenerateAndCostSingleRouting(Pheromones pheromones, 
        Connection[][]? routing = null, Connection[][]? routingToRemove = null)
    {
        RoutingGenerator routingGenerator = new(farm, possibleConnections);
        
        if (routing != null) {routingGenerator.SetRouting(routing);}
        if (routingToRemove != null) {routingGenerator.RemoveRouting(routingToRemove);}
        
        Connection[][] connections = routingGenerator.GenerateRouting(pheromones);
        Connection[] flatConnections = ConnectionUtils.FlattenConnections(connections);
        
        return (connections, _routingCostCalculator.CalculateCost(farm, flatConnections));
    }

    private void UpdatePheromones(Connection[] bestRouting, float bestCostOverAverageCost)
    {
        float deltaPheromone = PheromoneSuccessMultiplier / bestCostOverAverageCost;
        deltaPheromone = Mathf.Clamp(deltaPheromone, PheromoneDeltaMin, PheromoneDeltaMax);

        // Boost all pheromones in route
        foreach (Connection connection in bestRouting)
        {
            int wtgIndex = connection.Node1;
            
            // Boost WTG Connection pheromones
            float[] wtgPheromones = _pheromones.WtgConnectionPheromonesPerWtg[wtgIndex];
            Connection[] wtgConnections = possibleConnections.WtgConnectionsPerWtg[wtgIndex];
            
            for (int i = 0; i < wtgPheromones.Length; i++)
            {      
                Connection wtgConnection = wtgConnections[i];
                if (wtgConnection.Node2 == connection.Node2)
                {
                    wtgPheromones[i] += deltaPheromone;
                    break;
                }
            }
            
            // Boost OSP Connection pheromones
            float[] ospPheromones = _pheromones.OspConnectionPheromonesPerWtg[wtgIndex];
            Connection[] ospConnections = possibleConnections.OspConnectionsPerWtg[wtgIndex];
            for (int i = 0; i < ospPheromones.Length; i++)
            {      
                Connection ospConnection = ospConnections[i];
                if (ospConnection.Node2 == connection.Node2)
                {
                    ospPheromones[i] += deltaPheromone;
                    break;
                }
            }

            // Evaporate and cap all pheromones
            for (int i = 0; i < farm.WtgCount; i++)
            {
                for (int j = 0; j < _pheromones.WtgConnectionPheromonesPerWtg[i].Length; j++)
                {
                    _pheromones.WtgConnectionPheromonesPerWtg[i][j] *= 1 - PheromoneEvaporationRate;
                    _pheromones.WtgConnectionPheromonesPerWtg[i][j] = Mathf.Clamp(_pheromones.WtgConnectionPheromonesPerWtg[i][j], PheromoneMin, PheromoneMax);

                }
                for (int j = 0; j < _pheromones.OspConnectionPheromonesPerWtg[i].Length; j++)
                {
                    _pheromones.OspConnectionPheromonesPerWtg[i][j] *= 1 - PheromoneEvaporationRate;
                    _pheromones.OspConnectionPheromonesPerWtg[i][j] = Mathf.Clamp(_pheromones.OspConnectionPheromonesPerWtg[i][j], PheromoneMin, PheromoneMax);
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