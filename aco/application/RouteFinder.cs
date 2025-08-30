using System;
using System.Collections.Generic;
using System.Linq;
using gpuaco.aco.core;

namespace gpuaco.aco.application;

public class RouteFinder(Farm farm, PossibleConnections possiblePossibleConnections)
{
    public bool[] ConnectedWtgs = new bool[farm.WtgCount];

    public bool AllWtgsConnected()
    {
        return ConnectedWtgs.All(f => f);
    }

    public Connection[][] GenerateRouting()
    {
        List<Connection[]> routing = [];

        while (!AllWtgsConnected())
        {
            int wtgIndex = GetFurthestUnconnectedWtg();
            Connection[] route = FindRouteToOsp(wtgIndex);
            routing.Add(route); 
        }

        return routing.ToArray();
    }
    
    public Connection[] FindRouteToOsp(int wtgIndex)
    {
        Connection[] route = new Connection[farm.WtgCount * 10];  // Could tour through every other WTG then hit an OSP
        int routeLength = 0;
        int backtrackCount = 0;
        Random random = new Random();

        bool[] visitedWtgs = new bool[farm.WtgCount];
        
        while (!ConnectedWtgs[wtgIndex])
        {
            visitedWtgs[wtgIndex] = true;
            
            Connection[] possibleWtgConnections = GetPossibleWtgConnections(wtgIndex, visitedWtgs);
            Connection[] possibleOspConnections = possiblePossibleConnections.OspConnectionsPerWtg[wtgIndex];
            int possibleWtgCount = possibleWtgConnections.Length;
            int possibleOspCount = possibleOspConnections.Length;
            int possibleConnectionCount = possibleWtgCount + possibleOspCount;

            // If visited all neighbours + no available OSP, backtrack
            if (possibleConnectionCount == 0)
            {
                backtrackCount++;
                wtgIndex = route[routeLength - backtrackCount].Node1;
                continue;
            }

            // Otherwise, select a random one of the available connections
            int randomIndex = random.Next(possibleConnectionCount );

            if (randomIndex < possibleWtgCount)
            {
                int nextWtgIndex = possibleWtgConnections[randomIndex].Node2;
                route[routeLength++] = new Connection(wtgIndex, nextWtgIndex);
                wtgIndex = nextWtgIndex;
            }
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
            if (visitedWtgs[i]) ConnectedWtgs[i] = true;
        }
        
        if (routeLength == 0)
        {
            throw new Exception("Empty route found??");
        }
        
        return route[..routeLength];
    }

    public void ClearConnectedWtgs()
    {
        ConnectedWtgs = new bool[farm.WtgCount];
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
            if (ConnectedWtgs[wtgIndex]) {continue;}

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
