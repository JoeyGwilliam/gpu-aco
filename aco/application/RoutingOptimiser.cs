using gpuaco.aco.core;

namespace gpuaco.aco.application;

public class RoutingOptimiser(Farm farm, PossibleConnections possibleConnections)
{
    
    RoutingGenerator _routingGenerator = new(farm, possibleConnections);

    public Connection[][] RoutingHistory;
    
    public Connection[] GenerateOptimalCableRouting()
    {
        Pheromones pheromones = GenerateStartingPheromones();

        Connection[][] connections = _routingGenerator.GenerateRouting(pheromones);
        Connection[] flatConnections = ConnectionUtils.FlattenConnections(connections);
        return flatConnections;
    }

    private Pheromones GenerateStartingPheromones()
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