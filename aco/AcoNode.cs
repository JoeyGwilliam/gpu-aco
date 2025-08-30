using Godot;
using gpuaco.aco.application;
using gpuaco.aco.core;
using gpuaco.aco.persistence;
using gpuaco.display;
using Vector2 = System.Numerics.Vector2;

namespace gpuaco.aco;

[Tool]
public partial class AcoNode : Node
{
    PointVisualizer _pointVisualizer = new();
    
    // ======================================== BUTTONS SECTION ============================================ //
    [ExportGroup("Simulation")]
    [Export]
    public bool SimulationPaused;

    private bool _reset = true; 
    [ExportGroup("Simulation")]
    [Export]
    public bool Reset { get => _reset;
        set
        {
            _reset = value;
            ResetSimulation();
        }} 

    // private bool _startSimulation = true; 
    // [ExportGroup("Simulation")]
    // [Export]
    // public bool StartSimulation { get => _startSimulation;
    //     set
    //     {
    //         _startSimulation = value;
    //         RunSimulation();
    //     }} 
    
    // ======================================== BUTTONS SECTION END ========================================= //


    private void ResetSimulation()
    {
        // Add the point visualiser to the node tree if it does not already exist
        PointVisualizer existingVisualizer = GetChild<PointVisualizer>(idx: 0);
        if (existingVisualizer == null)
        {
            AddChild(_pointVisualizer);
        }
        
        // Get a farm
        Farm farm = DefaultFarm.GetDefaultFarm();
        
        // Visualise the WTG and OSP positions
        _pointVisualizer.ClearPoints();
        _pointVisualizer.ClearLines();
            
        foreach(Vector2 wtgNode in farm.WtgNodes)
        {
            _pointVisualizer.AddPoint(wtgNode, 50f, new Color(1, 0, 0));
        }
        foreach(Vector2 ospNode in farm.OspNodes)
        {
            _pointVisualizer.AddPoint(ospNode, 100f, new Color(0, 1, 0));
        }
        
        // Visualise the possible connections
        PossibleConnectionBuilder possibleConnectionBuilder = new(farm);
        PossibleConnections possiblePossibleConnections = possibleConnectionBuilder.CalculatePossibleConnections();

        foreach (Connection connection in ConnectionUtils.FlattenConnections(possiblePossibleConnections.WtgConnectionsPerWtg))
        {
            (Vector2, Vector2) line = (farm.AllNodes[connection.Node1], farm.AllNodes[connection.Node2]);
            _pointVisualizer.AddLine(line, 0.0f, new Color(1, 1, 1));
        }
        
        foreach (Connection connection in ConnectionUtils.FlattenConnections(possiblePossibleConnections.OspConnectionsPerWtg))
        {
            (Vector2, Vector2) line = (farm.AllNodes[connection.Node1], farm.AllNodes[connection.Node2]);
            _pointVisualizer.AddLine(line, 0.0f, new Color(1, 1, 1));
        }
        
        // Generate a random routing
        RoutingGenerator routingGenerator = new RoutingGenerator(farm, possiblePossibleConnections);
        Connection[][] routing = routingGenerator.GenerateRouting();

        foreach (Connection[] route in routing)
        {
            DrawRoute(farm, route);
        }

        Connection[] flatRouting = ConnectionUtils.FlattenConnections(routing);
        RoutingScorer scorer = new RoutingScorer();
        float routingScore = scorer.ScoreRouting(farm, flatRouting);
        GD.Print(routingScore);
        
    }

    private void DrawRoute(Farm farm, Connection[] route)
    {
        foreach (var connection in route)
        {
            (Vector2, Vector2) line = (farm.AllNodes[connection.Node1], farm.AllNodes[connection.Node2]);
            _pointVisualizer.AddLine(line, 50.0f, new Color(0, 0, 1));
        }
    }
    
}
