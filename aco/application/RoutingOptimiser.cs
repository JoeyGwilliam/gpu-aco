using gpuaco.aco.core;

namespace gpuaco.aco.application;

public class RoutingOptimiser(Farm farm, PossibleConnections possibleConnections)
{
    
    RoutingGenerator _routingGenerator = new RoutingGenerator(farm, possibleConnections);

    public Connection[][] RoutingHistory;
    
    public Connection[] GenerateOptimalCableRouting()
    {
        
        
        return ConnectionUtils.FlattenConnections(_routingGenerator.GenerateRouting());
    }
}