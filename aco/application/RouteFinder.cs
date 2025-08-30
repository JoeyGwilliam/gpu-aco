using System;
using gpuaco.aco.core;

namespace gpuaco.aco.application;

public class RouteFinder(Farm farm, Connections possibleConnections)
{
    public Connection[] FindRouteToOsp(int wtgIndex)
    {
        Connection[] route = new Connection[farm.WtgCount * 10];  // Could tour through every other WTG then hit an OSP
        int routeLength = 0;
        
        while (true)
        {
            Connection[] possibleWtgConnections = possibleConnections.WtgConnectionsPerWtg[wtgIndex];
            Connection[] possibleOspConnections = possibleConnections.OspConnectionsPerWtg[wtgIndex];
        
            int possibleWtgCount = possibleWtgConnections.Length;
            int possibleOspCount = possibleOspConnections.Length;
        
            int possibleConnectionCount = possibleWtgCount + possibleOspCount;
        
            Random random = new Random();
            int randomIndex = random.Next(possibleConnectionCount);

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

        Connection[] slicedRoute = route[..routeLength]; 
        
        return slicedRoute;
    }
}
