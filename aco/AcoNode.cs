using System.Linq;
using Godot;
using gpuaco.aco.application;
using gpuaco.aco.core;
using gpuaco.aco.persistence;
using gpuaco.display;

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
            
        foreach(System.Numerics.Vector2 wtgNode in farm.WtgNodes)
        {
            _pointVisualizer.AddPoint(wtgNode, 50f, new Color(1, 0, 0));
        }
        foreach(System.Numerics.Vector2 ospNode in farm.OspNodes)
        {
            _pointVisualizer.AddPoint(ospNode, 100f, new Color(0, 1, 0));
        }
        
        // Visualise the possible connections
        PossibleConnectionBuilder possibleConnectionBuilder = new(farm);
        Connections possibleConnections = possibleConnectionBuilder.CalculatePossibleConnections();

        foreach (Connection connection in possibleConnections.FlattenConnections(possibleConnections.WtgConnectionsPerWtg))
        {
            (System.Numerics.Vector2, System.Numerics.Vector2) line = (farm.WtgNodes[connection.Node1], farm.WtgNodes[connection.Node2]);
            _pointVisualizer.AddLine(line, 10.0f, new Color(0, 0, 1));
        }
        
        foreach (Connection connection in possibleConnections.FlattenConnections(possibleConnections.OspConnectionsPerWtg))
        {
            (System.Numerics.Vector2, System.Numerics.Vector2) line = (farm.WtgNodes[connection.Node1], farm.OspNodes[connection.Node2]);
            _pointVisualizer.AddLine(line, 10.0f, new Color(0, 1, 1));
        }
        
        // Generate a random route
        RouteFinder routeFinder = new RouteFinder(farm, possibleConnections);
        Connection[] randomRoute = routeFinder.FindRouteToOsp(50);

        for (int i = 0; i < randomRoute.Length - 1; i++)
        {
            Connection connection = randomRoute[i];
            (System.Numerics.Vector2, System.Numerics.Vector2) line = (farm.WtgNodes[connection.Node1], farm.WtgNodes[connection.Node2]);
            _pointVisualizer.AddLine(line, 30.0f, new Color(1, 1, 1));
        }
        
        Connection lastConnection = randomRoute[^1];
        (System.Numerics.Vector2, System.Numerics.Vector2) lastLine = (farm.WtgNodes[lastConnection.Node1], farm.OspNodes[lastConnection.Node2]);
        _pointVisualizer.AddLine(lastLine, 30.0f, new Color(1, 1, 1));
        
    }
    
}
