using System;
using System.Collections.Generic;
using System.Linq;
using gpuaco.aco.core;

namespace gpuaco.aco.application;

public class RoutingGenerator(Farm farm, PossibleConnections possiblePossibleConnections)
{
    private bool[] _connectedWtgs = new bool[farm.WtgCount];

    public Connection[][] GenerateRouting()
    {
        List<Connection[]> routing = [];

        while (!AllWtgsConnected())
        {
            int wtgIndex = GetFurthestUnconnectedWtg();
            Connection[] route = FindRouteToOsp(wtgIndex);
            routing.Add(route); 
        }

        ClearConnectedWtgs();
        return routing.ToArray();
    }
    
    private Connection[] FindRouteToOsp(int wtgIndex)
    {
        Connection[] route = new Connection[farm.WtgCount];  // Could tour through every other WTG then hit an OSP
        int routeLength = 0;
        int backtrackCount = 0;
        Random random = new Random();

        bool[] visitedWtgs = new bool[farm.WtgCount];
        
        while (!_connectedWtgs[wtgIndex])
        {
            visitedWtgs[wtgIndex] = true;
            
            // Get the connections this node can connect to
            Connection[] possibleWtgConnections = GetPossibleWtgConnections(wtgIndex, visitedWtgs);
            Connection[] possibleOspConnections = possiblePossibleConnections.OspConnectionsPerWtg[wtgIndex];
            int possibleWtgCount = possibleWtgConnections.Length;
            int possibleOspCount = possibleOspConnections.Length;
            int possibleConnectionCount = possibleWtgCount + possibleOspCount;

            // If visited all neighbours and there is no available OSP, backtrack until this is no longer the case
            if (possibleConnectionCount == 0)
            {
                backtrackCount++;
                wtgIndex = route[routeLength - backtrackCount].Node1;
                continue;
            }

            // Otherwise, select a random one of the available connections
            int randomIndex = random.Next(possibleConnectionCount );

            // If it is a WTG, add it to the route and jump to it
            if (randomIndex < possibleWtgCount)
            {
                int nextWtgIndex = possibleWtgConnections[randomIndex].Node2;
                route[routeLength++] = new Connection(wtgIndex, nextWtgIndex);
                wtgIndex = nextWtgIndex;
            }
            
            // If it is an OSP, add it to the route and terminate
            else
            {
                int ospIndex = possibleOspConnections[randomIndex - possibleWtgCount].Node2;
                route[routeLength++] = new Connection(wtgIndex, ospIndex);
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

    private bool AllWtgsConnected()
    {
        return _connectedWtgs.All(f => f);
    }
    
    public void ClearConnectedWtgs()
    {
        _connectedWtgs = new bool[farm.WtgCount];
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

    private Connection[] GetPossibleWtgConnections(int wtgIndex, bool[] visitedWtgs)
    {
        Connection[] possibleWtgConnections = possiblePossibleConnections.WtgConnectionsPerWtg[wtgIndex];
        Connection[] unvisitedPossibleWtgConnections = new Connection[possibleWtgConnections.Length];

        int unvisitedPossibleWtgConnectionCount = 0;
        for (int i = 0; i < possibleWtgConnections.Length; i++)
        {
            int nextNode = possibleWtgConnections[i].Node2;
            if (visitedWtgs[nextNode]) {continue;}
            unvisitedPossibleWtgConnections[unvisitedPossibleWtgConnectionCount++] = possibleWtgConnections[i];
        }

        return unvisitedPossibleWtgConnections[..unvisitedPossibleWtgConnectionCount];
    }
}
