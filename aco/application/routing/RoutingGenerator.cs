using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Godot;
using gpuaco.aco.core;
using Vector2 = System.Numerics.Vector2;

namespace gpuaco.aco.application.routing;

public class RoutingGenerator(Farm farm, PossibleConnections possibleConnections)
{
    private bool[] _connectedWtgs = new bool[farm.WtgCount];
    private List<Connection[]> _routing = [];

    private const float ExploratoryExponent = 1.5f;
    private const float PheromoneExponent = 2f;
    
    // Priority queue item
    private record struct WtgDistance(int Index, float DistanceSq);

    // Max-heap (priority queue)
    private PriorityQueue<WtgDistance, float> _furthestQueue = null!;
    private float[] _maxWtgToOspDistances = null!;


    public void SetRouting(Connection[][] routing)
    {
        // TODO - validate all wtgs are hit by this routing
        _routing = routing.ToList();

        for (int i = 0; i < farm.WtgCount; i++)
        {
            _connectedWtgs[i] = true;
        }
    }
    public void RemoveRouting(Connection[][] routing)
    {
        foreach (Connection[] route in routing)
        {
            _routing = _routing.Where(r => r != route).ToList();
        }
        
        Connection[] flatRouting = ConnectionUtils.FlattenConnections(_routing.ToArray());
        HashSet<int> connectedNodes = ConnectionUtils.FindConnectedNodes(flatRouting, farm.GetOspNodeIndices());
        
        _connectedWtgs = new bool[farm.WtgCount];
        foreach (var connectedNode in connectedNodes.Where(connectedNode => farm.GetNodeType(connectedNode) == NodeType.Wtg))
        {
            _connectedWtgs[connectedNode] = true;
        }
    }
    
    public Connection[][] GenerateRouting(Pheromones pheromones)
    {
        Random random = new Random();
        PrecomputeWtgToOspDistances();
        
        while (!AllWtgsConnected())
        {
            int wtgIndex = GetFurthestUnconnectedWtg();
            Connection[] route = GenerateRoutingFromWtg(wtgIndex, pheromones, random);
            _routing.Add(route); 
        }
        
        return _routing.ToArray();
    }

    private Connection[] GenerateRoutingFromWtg(int wtgIndex, Pheromones pheromones, Random random)
    {
        List<Connection> route = new();
        bool[] visitedWtgs = new bool[farm.WtgCount];
        
        while (!_connectedWtgs[wtgIndex])
        {
            visitedWtgs[wtgIndex] = true;
            
            // Get the connections this node can connect to, and the pheromones for each
            (Connection[] validConnections, float[] possiblePheromones) = GetValidConnectionsAndPheromones(wtgIndex, visitedWtgs, pheromones);
            
            // Get the next node    
            (int nextIndex, NodeType nodeType) = GetNextIndex(validConnections, possiblePheromones, random);
            route.Add(new Connection(wtgIndex, nextIndex));
            wtgIndex = nextIndex;
            
            // If it is an OSP, terminate
            if (nodeType == NodeType.Osp)
            {
                break;
            }
        }

        // Mark the route as visited
        for (int i = 0; i < farm.WtgCount; i++)
        {
            if (visitedWtgs[i]) _connectedWtgs[i] = true;
        }
        
        return route.ToArray();
    }

    private (int, NodeType) GetNextIndex(Connection[] validConnections, float[] pheromones, Random random)
    {
        int n = validConnections.Length;
        float[] combinedWeighting = new float[n];

        float distanceWeightSum = 0f;
        float pheromoneWeightSum = 0f;

        // 1. Compute distance weighting + sum
        for (int i = 0; i < n; i++)
        {
            Vector2 offset = farm.AllNodes[validConnections[i].Node1] - farm.AllNodes[validConnections[i].Node2];
            float distanceWeight = 1f / offset.Length(); // or LengthSquared() for faster approx
            distanceWeightSum += distanceWeight;
            combinedWeighting[i] = distanceWeight;
        }

        // 2. Apply distance exponent and normalize
        for (int i = 0; i < n; i++)
        {
            float normalizedDistanceWeight = combinedWeighting[i] / distanceWeightSum;
            combinedWeighting[i] = Mathf.Pow(normalizedDistanceWeight, ExploratoryExponent);
        }

        // 3. Apply pheromone weighting
        for (int i = 0; i < n; i++)
        {
            float pheromoneWeight = Mathf.Pow(pheromones[i], PheromoneExponent);
            combinedWeighting[i] += pheromoneWeight; // sum with distance weighting
            pheromoneWeightSum += pheromoneWeight;
        }

        // 4. Normalize combined weighting
        float totalSum = distanceWeightSum + pheromoneWeightSum; // optional, could skip if relative weights are fine
        for (int i = 0; i < n; i++)
        {
            combinedWeighting[i] /= totalSum;
        }

        int randomIndex = RandomUtils.WeightedRandomIndex(combinedWeighting, random);
        int nextNode = validConnections[randomIndex].Node2;

        return (nextNode, farm.GetNodeType(nextNode));
    }

    private bool AllWtgsConnected()
    {
        return _connectedWtgs.All(f => f);
    }
    
    public void ClearRouting()
    {
        _connectedWtgs = new bool[farm.WtgCount];
        _routing = [];
    }
    
    private void PrecomputeWtgToOspDistances()
    {
        _maxWtgToOspDistances = new float[farm.WtgCount];
        _furthestQueue = new PriorityQueue<WtgDistance, float>();

        for (int wtgIndex = 0; wtgIndex < farm.WtgCount; wtgIndex++)
        {
            float maxDistanceSq = -1f;
            for (int ospIndex = 0; ospIndex < farm.OspCount; ospIndex++)
            {
                int ospNodeIndex = farm.GetOspNodeIndex(ospIndex);
                float distanceSq = (farm.AllNodes[wtgIndex] - farm.AllNodes[ospNodeIndex]).LengthSquared();
                if (distanceSq > maxDistanceSq)
                {
                    maxDistanceSq = distanceSq;
                }
            }

            _maxWtgToOspDistances[wtgIndex] = maxDistanceSq;
            // PriorityQueue is a min-heap by default → use negative distance to simulate max-heap
            _furthestQueue.Enqueue(new WtgDistance(wtgIndex, maxDistanceSq), -maxDistanceSq);
        }
    }

    private int GetFurthestUnconnectedWtg()
    {
        if (AllWtgsConnected())
            throw new Exception("All WTGs connected.");

        while (_furthestQueue.Count > 0)
        {
            WtgDistance candidate = _furthestQueue.Dequeue();
            if (!_connectedWtgs[candidate.Index])
            {
                return candidate.Index;
            }
            // else skip, it’s already connected
        }

        throw new Exception("No unconnected WTG found (logic error).");
    }

    private (Connection[], float[]) GetValidConnectionsAndPheromones(
        int wtgIndex, bool[] visitedWtgs, Pheromones pheromones)
    {
        // Get unvisited WTG connections
        Connection[] possibleWtgConnections = possibleConnections.WtgConnectionsPerWtg[wtgIndex];
        float[] wtgConnectionPheromones = pheromones.WtgConnectionPheromonesPerWtg[wtgIndex];

        int unvisitedCount = 0;
        Connection[] unvisitedConnections = new Connection[possibleWtgConnections.Length];
        float[] unvisitedPheromones = new float[possibleWtgConnections.Length];

        for (int i = 0; i < possibleWtgConnections.Length; i++)
        {
            int nextNode = possibleWtgConnections[i].Node2;
            if (visitedWtgs[nextNode]) { continue; }

            unvisitedConnections[unvisitedCount] = possibleWtgConnections[i];
            unvisitedPheromones[unvisitedCount] = wtgConnectionPheromones[i];
            unvisitedCount++;
        }

        // Get OSP connections
        Connection[] ospConnections = possibleConnections.OspConnectionsPerWtg[wtgIndex];
        float[] ospPheromones = pheromones.OspConnectionPheromonesPerWtg[wtgIndex];

        int totalCount = unvisitedCount + ospConnections.Length;

        if (totalCount == 0)
        {
            // fallback: allow revisiting WTGs
            return (possibleWtgConnections, wtgConnectionPheromones);
        }

        Connection[] combinedConnections = new Connection[totalCount];
        float[] combinedPheromones = new float[totalCount];

        // Copy unvisited
        Array.Copy(unvisitedConnections, 0, combinedConnections, 0, unvisitedCount);
        Array.Copy(unvisitedPheromones, 0, combinedPheromones, 0, unvisitedCount);

        // Copy OSPs
        Array.Copy(ospConnections, 0, combinedConnections, unvisitedCount, ospConnections.Length);
        Array.Copy(ospPheromones, 0, combinedPheromones, unvisitedCount, ospConnections.Length);

        return (combinedConnections, combinedPheromones);
    }
}
