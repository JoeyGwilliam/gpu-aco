using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using gpuaco.aco.core;
using Vector2 = System.Numerics.Vector2;

namespace gpuaco.aco.application;

public class RoutingGenerator(Farm farm, PossibleConnections possibleConnections)
{
    private bool[] _connectedWtgs = new bool[farm.WtgCount];
    private List<Connection[]> _routing = [];

    private const float ExploratoryExponent = 1.5f;
    private const float PheromoneExponent = 0.5f;

    public void SetRouting(Connection[][] routing)
    {
        // TODO - validate all wtgs are hit by this routing
        _routing = routing.ToList();

        for (int i = 0; i < farm.WtgCount; i++)
        {
            _connectedWtgs[i] = true;
        }
    }
    public void RemoveRoutes(Connection[] routes)
    {
        foreach (Connection connection in routes)
        {
            if (farm.GetNodeType(connection.Node1) is NodeType.Wtg)
            {
                _connectedWtgs[connection.Node1] = false;
            }
            if (farm.GetNodeType(connection.Node2) is NodeType.Wtg)
            {
                _connectedWtgs[connection.Node2] = false;
            }
        }
        
        // More chatgpt shite
        HashSet<Connection> removeSet = [..routes];

        _routing = new List<Connection[]>(_routing
            .Select(route => route.Where(connection => !removeSet.Contains(connection)).ToArray())
            .ToArray());
    }
    
    public Connection[][] GenerateRouting(Pheromones pheromones)
    {
        while (!AllWtgsConnected())
        {
            int wtgIndex = GetFurthestUnconnectedWtg();
            Connection[] route = GenerateRoutingFromWtg(wtgIndex, pheromones);
            _routing.Add(route); 
        }
        
        return _routing.ToArray();
    }
    
    public Connection[] GenerateRoutingFromWtg(int wtgIndex, Pheromones pheromones)
    {
        Connection[] route = new Connection[farm.WtgCount * 10];  // Could tour through every other WTG then hit an OSP
        int routeLength = 0;
        Random random = new Random();

        bool[] visitedWtgs = new bool[farm.WtgCount];
        
        while (!_connectedWtgs[wtgIndex])
        {
            visitedWtgs[wtgIndex] = true;
            
            // Get the connections this node can connect to, and the pheromones for each
            (Connection[] validConnections, float[] possiblePheromones) = GetValidConnectionsAndPheromones(wtgIndex, visitedWtgs, pheromones);
            
            // Get the next node    
            (int nextIndex, NodeType nodeType) = GetNextIndex(validConnections, possiblePheromones, random);

            // If it is a WTG, add it to the route and jump to it
            if (nodeType == NodeType.Wtg)
            {
                route[routeLength++] = new Connection(wtgIndex, nextIndex);
                wtgIndex = nextIndex;
            }
            
            // If it is an OSP, add it to the route and terminate
            else
            {
                route[routeLength++] = new Connection(wtgIndex, nextIndex);
                break;
            }
            
        }

        // Mark the route as visited
        for (int i = 0; i < farm.WtgCount; i++)
        {
            if (visitedWtgs[i]) _connectedWtgs[i] = true;
        }
        
        return route[..routeLength];
    }

    private (int, NodeType) GetNextIndex(Connection[] validConnections, float[] pheromones, Random random)
    {
        float[] connectionDistanceWeighting = GetConnectionDistanceWeighting(validConnections);
        float[] pheromoneWeighting = GetPheromoneWeighting(pheromones);
        
        float connectionDistanceWeightingSum = connectionDistanceWeighting.Sum();
        float pheromoneWeightingSum = pheromoneWeighting.Sum();
        
        float[] weighting = new float[pheromones.Length];

        for (int i = 0; i < pheromones.Length; i++)
        {
            float numerator = connectionDistanceWeighting[i] + pheromoneWeighting[i];
            float denominator = connectionDistanceWeightingSum + pheromoneWeightingSum;
            weighting[i] = numerator / denominator;
        }
        
        int randomIndex = RandomUtils.WeightedRandomIndex(weighting, random);
        int nextNode = validConnections[randomIndex].Node2;
        
        return (nextNode, farm.GetNodeType(nextNode));
    }

    public float[] GetPheromoneWeighting(float[] pheromones)
    {
        float[] pheromoneWeights = new float[pheromones.Length];

        for (int i = 0; i < pheromones.Length; i++)
        {
            pheromoneWeights[i] = Mathf.Pow(pheromones[i], PheromoneExponent);
        }
        
        return pheromoneWeights;
    }
    
    private float[] GetConnectionDistanceWeighting(Connection[] connections)
    {
        float[] connectionDistancesReciprocals = new float[connections.Length];

        for (int i = 0; i < connections.Length; i++)
        {
            Vector2 offset = farm.AllNodes[connections[i].Node1] - farm.AllNodes[connections[i].Node2];
            connectionDistancesReciprocals[i] = 1 / offset.Length();
        }

        float reciprocalSum = connectionDistancesReciprocals.Sum();
        
        for (int i = 0; i < connections.Length; i++)
        {
            connectionDistancesReciprocals[i] /= reciprocalSum;
            connectionDistancesReciprocals[i] = Mathf.Pow(connectionDistancesReciprocals[i], ExploratoryExponent);
        }

        return connectionDistancesReciprocals;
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

    public int GetFurthestUnconnectedWtg()
    {
        if (AllWtgsConnected())
        {
            throw new Exception("All wtgs connected.");
        }
        
        int furthestUnconnectedWtgIndex = 0;
        float furthestUnconnectedWtgDistance = -1;

        for (int wtgIndex = 0; wtgIndex < farm.WtgCount; wtgIndex++)
        {
            if (_connectedWtgs[wtgIndex]) {continue;}

            float unconnectedWtgDistance = -1;
            for (int ospIndex = 0; ospIndex < farm.OspCount; ospIndex++)
            {
                int ospNodeIndex = farm.GetOspNodeIndex(ospIndex);
                float distanceToOsp = (farm.AllNodes[wtgIndex] - farm.AllNodes[ospNodeIndex]).Length();
                unconnectedWtgDistance = Math.Max(distanceToOsp, unconnectedWtgDistance);
            }

            if (unconnectedWtgDistance > furthestUnconnectedWtgDistance)
            {
                furthestUnconnectedWtgIndex = wtgIndex;
                furthestUnconnectedWtgDistance = unconnectedWtgDistance;
            }
        }

        return furthestUnconnectedWtgIndex;
    }

    private (Connection[], float[]) GetValidConnectionsAndPheromones(int wtgIndex, bool[] visitedWtgs, Pheromones pheromones)
    {
        // Get unvisited WTGs this WTG can connect to
        Connection[] possibleWtgConnections = possibleConnections.WtgConnectionsPerWtg[wtgIndex];
        
        Connection[] unvisitedPossibleWtgConnections = new Connection[possibleWtgConnections.Length];
        float[] wtgPheromones = new float[possibleWtgConnections.Length];

        int unvisitedPossibleWtgConnectionCount = 0;
        for (int i = 0; i < possibleWtgConnections.Length; i++)
        {
            int nextNode = possibleWtgConnections[i].Node2;
            if (visitedWtgs[nextNode]) {continue;}
            
            unvisitedPossibleWtgConnections[unvisitedPossibleWtgConnectionCount] = possibleWtgConnections[i];
            wtgPheromones[unvisitedPossibleWtgConnectionCount] = pheromones.WtgConnectionPheromonesPerWtg[wtgIndex][i];
            
            unvisitedPossibleWtgConnectionCount++;
        }
        
        unvisitedPossibleWtgConnections = unvisitedPossibleWtgConnections[..unvisitedPossibleWtgConnectionCount];
        wtgPheromones = wtgPheromones[..unvisitedPossibleWtgConnectionCount];

        // Get OSPs this WTG can connect to
        Connection[] possibleOspConnections = possibleConnections.OspConnectionsPerWtg[wtgIndex];
        float[] ospPheromones = pheromones.OspConnectionPheromonesPerWtg[wtgIndex];

        // Combine
        Connection[] combinedConnections = unvisitedPossibleWtgConnections.Concat(possibleOspConnections).ToArray();
        float[] combinedPheromones = wtgPheromones.Concat(ospPheromones).ToArray();

        // If there are no available WTGs or OSPs, allow a connection to a previously visited WTG
        if (combinedPheromones.Length == 0)
        {
            return (possibleWtgConnections, pheromones.WtgConnectionPheromonesPerWtg[wtgIndex]);
        }
        
        return (combinedConnections, combinedPheromones);
    }
}
