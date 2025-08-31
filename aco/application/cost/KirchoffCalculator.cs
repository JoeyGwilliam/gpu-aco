using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Google.OrTools.LinearSolver;
using gpuaco.aco.core;

// For Vector2


namespace gpuaco.aco.application.cost;

public static class KirchoffCalculator
{
public sealed class Result
        {
            public Dictionary<Connection, double> FlowByConnectionMw { get; } = new();
            public double ObjectiveValue { get; init; }
        }

        /// <summary>
        /// Solve flows such that KCL holds at every node:
        /// sum_in - sum_out = load - generation
        /// All connection flows are >= 0 (directed).
        /// Objective minimizes total flow (tie-breaker).
        /// </summary>
public static Result Solve(
    IReadOnlyList<Vector2> nodePositions,
    IReadOnlyList<Connection> connections,
    IReadOnlyDictionary<int, double> generationMw,
    IReadOnlyCollection<int> ospNodeIndices) // OSP nodes as sinks
{
    Solver solver = Solver.CreateSolver("GLOP_LINEAR_PROGRAMMING");
    if (solver == null) throw new InvalidOperationException("Solver not available.");

    // Flow variables
    var flowByConnection = new Dictionary<Connection, Variable>();
    foreach (Connection conn in connections)
        flowByConnection[conn] = solver.MakeNumVar(0.0, double.PositiveInfinity, $"f[{conn.Node1}->{conn.Node2}]");

    // Build adjacency lists
    int nodeCount = nodePositions.Count;
    var arcsFrom = new List<List<Connection>>(nodeCount);
    var arcsTo = new List<List<Connection>>(nodeCount);
    for (int i = 0; i < nodeCount; i++)
    {
        arcsFrom.Add(new List<Connection>());
        arcsTo.Add(new List<Connection>());
    }
    foreach (var conn in connections)
    {
        arcsFrom[conn.Node1].Add(conn);
        arcsTo[conn.Node2].Add(conn);
    }

    // KCL constraints
    for (int node = 0; node < nodeCount; node++)
    {
        double generationAtNode = generationMw.GetValueOrDefault(node, 0.0);

        // If node is an OSP sink, allow any incoming flow to “stop” there
        if (ospNodeIndices.Contains(node))
        {
            // sum_out = 0, sum_in >= 0 automatically by variable bounds
            continue; // no KCL constraint needed
        }

        double rhs = 0.0 - generationAtNode; // sum_in - sum_out = -generation
        Constraint kcl = solver.MakeConstraint(rhs, rhs, $"kcl_node_{node}");
        foreach (Connection incoming in arcsTo[node])
            kcl.SetCoefficient(flowByConnection[incoming], 1.0);
        foreach (Connection outgoing in arcsFrom[node])
            kcl.SetCoefficient(flowByConnection[outgoing], -1.0);
    }

    // Objective: minimize total flow
    Objective obj = solver.Objective();
    foreach (Connection conn in connections)
        obj.SetCoefficient(flowByConnection[conn], 1.0);
    obj.SetMinimization();

    Solver.ResultStatus status = solver.Solve();
    if (status != Solver.ResultStatus.OPTIMAL && status != Solver.ResultStatus.FEASIBLE)
        throw new InvalidOperationException($"No feasible solution. Solver status: {status}");

    var result = new Result { ObjectiveValue = solver.Objective().Value() };
    foreach (var conn in connections)
        result.FlowByConnectionMw[conn] = flowByConnection[conn].SolutionValue();

    return result;
    }
}
