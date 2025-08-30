using System;
using System.Linq;
using Godot;
using gpuaco.aco.core;

namespace gpuaco.aco.application;

public class RouteFinder(Farm farm, Connections possibleConnections)
{
    public bool[] ConnectedWtgs = new bool[farm.WtgCount];
    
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
            Connection[] possibleOspConnections = possibleConnections.OspConnectionsPerWtg[wtgIndex];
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
        
        return route[..routeLength];
    }

    public void ClearConnectedWtgs()
    {
        ConnectedWtgs = new bool[farm.WtgCount];
    }

    private Connection[] GetPossibleWtgConnections(int wtgIndex, bool[] visitedWtgs)
    {
        Connection[] possibleWtgConnections = possibleConnections.WtgConnectionsPerWtg[wtgIndex];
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
