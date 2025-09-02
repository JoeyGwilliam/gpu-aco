using System.Collections.Generic;
using Godot;
using gpuaco.aco.application;
using gpuaco.aco.application.cost;
using gpuaco.aco.application.routing;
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

    // Get a farm
    private static readonly Farm Farm = DefaultFarm.GetDefaultFarm(50);
    
    private static readonly PossibleConnectionBuilder PossibleConnectionBuilder = new(Farm);
    private static readonly PossibleConnections PossibleConnections = PossibleConnectionBuilder.CalculatePossibleConnections();
    private RoutingOptimiser _routingOptimiser = new(Farm, PossibleConnections);

    private void ResetSimulation()
    {
        // Add the point visualiser to the node tree if it does not already exist
        PointVisualizer existingVisualizer = GetChild<PointVisualizer>(idx: 0);
        if (existingVisualizer == null)
        {
            AddChild(_pointVisualizer);
        }
        
        _routingOptimiser = new RoutingOptimiser(Farm, PossibleConnections);
        _routingOptimiser.UpdateOptimalCableRouting();
        UpdateDrawing();
    }

    public override void _Process(double delta)
    {
        
        if (SimulationPaused)
        {
            return;
        }

        _routingOptimiser.UpdateOptimalCableRouting();
        UpdateDrawing();
    }

    private void UpdateDrawing()
    {
        ClearDrawing();
        
        DrawFarm();
        DrawRouteWithPower(Farm, _routingOptimiser.OverallBestRouting);
        
        Vector2 offset = new Vector2(1.0f, 0.0f) * 15000;
        DrawFarm(offset);
        DrawRoute(Farm, _routingOptimiser.LastBestRouting, offset);
        
        GD.Print(_routingOptimiser.OverallBestCost, " ", _routingOptimiser.LastBestCost); // TODO - draw to screen
    }

    private void ClearDrawing()
    {
        _pointVisualizer.ClearPoints();
        _pointVisualizer.ClearLines();
    }

    private void DrawRoute(Farm farm, Connection[] route, Vector2 offset = default)
    {
        foreach (var connection in route)
        {
            (Vector2, Vector2) line = (farm.AllNodes[connection.Node1], farm.AllNodes[connection.Node2]);
            _pointVisualizer.AddLine(GetOffsetLine(line, offset), 50.0f, new Color(0, 0, 1));
        }
        
    }
    private void DrawRouteWithPower(Farm farm, Connection[] route, Vector2 offset = default)
    {
        Dictionary<int, double> generation = new();
        
        int[] wtgIndices = farm.GetWtgNodeIndices();
        foreach (int wtgIndex in wtgIndices)
        {
            generation[wtgIndex] = 8.0f;  // TODO - get actual value
        }
        
        int[] ospIndices = farm.GetOspNodeIndices();
        
        KirchoffCalculator.Result result = KirchoffCalculator.Solve(farm.AllNodes, route, generation, ospIndices);
        
        float maxPowerFlow = 0;
        foreach (var connection in route)
        {
            float powerflow = (float)result.FlowByConnectionMw[connection];
            maxPowerFlow = Mathf.Max(maxPowerFlow, powerflow);
        }
        
        foreach (var connection in route)
        {
            float relativePowerFlow = (float)result.FlowByConnectionMw[connection] / maxPowerFlow;
            (Vector2, Vector2) line = (farm.AllNodes[connection.Node1], farm.AllNodes[connection.Node2]);
            _pointVisualizer.AddLine(GetOffsetLine(line, offset), 50.0f, new Color(1, 1 - relativePowerFlow, 1 - relativePowerFlow));
        }
    }

    private void DrawFarm(Vector2 offset = default)
    {
        foreach (Vector2 wtgNode in Farm.WtgNodes)
        {
            _pointVisualizer.AddPoint(GetOffsetNode(wtgNode, offset), 50f, new Color(1, 0, 0));
        }

        foreach (Vector2 ospNode in Farm.OspNodes)
        {
            _pointVisualizer.AddPoint(GetOffsetNode(ospNode, offset), 100f, new Color(0, 1, 0));
        }
    }

    private void DrawPossibleConnections(Vector2 offset = default)
    {
        foreach (Connection connection in ConnectionUtils.FlattenConnections(PossibleConnections.WtgConnectionsPerWtg))
        {
            (Vector2, Vector2) line = (Farm.AllNodes[connection.Node1], Farm.AllNodes[connection.Node2]);
            _pointVisualizer.AddLine(GetOffsetLine(line, offset), 0.0f, new Color(1, 1, 1));
        }
        
        foreach (Connection connection in ConnectionUtils.FlattenConnections(PossibleConnections.OspConnectionsPerWtg))
        {
            (Vector2, Vector2) line = (Farm.AllNodes[connection.Node1], Farm.AllNodes[connection.Node2]);
            _pointVisualizer.AddLine(GetOffsetLine(line, offset), 0.0f, new Color(1, 1, 1));
        }
    }


    private Vector2 GetOffsetNode(Vector2 node, Vector2 offset)
    {
        return node + offset;
    }
    private (Vector2, Vector2) GetOffsetLine((Vector2, Vector2) line, Vector2 offset)
    {
        return (GetOffsetNode(line.Item1, offset), GetOffsetNode(line.Item2, offset));
    }
    
}
