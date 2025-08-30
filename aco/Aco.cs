using System.Linq;
using Godot;
using gpuaco.display;

namespace gpuaco.aco;

[Tool]
public partial class Aco : Node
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
        
        // Visualise the WTG and OSP positions
        _pointVisualizer.ClearPoints();
        _pointVisualizer.ClearLines();
            
        foreach(Vector2 wtgNode in WtgNodes)
        {
            _pointVisualizer.AddPoint(wtgNode, 50f, new Color(1, 0, 0));
        }
        foreach(Vector2 ospNode in OspNodes)
        {
            _pointVisualizer.AddPoint(ospNode, 100f, new Color(0, 1, 0));
        }
        
        // Visualise the possible connections
        ConnectionBuilder connectionBuilder = new(WtgNodes, OspNodes);
        Connections connections = connectionBuilder.CalculatePossibleConnections();

        foreach (Connection connection in connections.WtgConnections)
        {
            (Vector2, Vector2) line = (WtgNodes[connection.Node1], WtgNodes[connection.Node2]);
            _pointVisualizer.AddLine(line, 10.0f, new Color(0, 0, 1));
        }
        
        foreach (Connection connection in connections.OspConnections)
        {
            (Vector2, Vector2) line = (WtgNodes[connection.Node1], OspNodes[connection.Node2]);
            _pointVisualizer.AddLine(line, 10.0f, new Color(0, 1, 1));
        }

    }
    
    
    // https://ietresearch.onlinelibrary.wiley.com/doi/10.1049/rpg2.12593
    private static readonly Vector2[] WtgNodes =
    [
        new(9162.0f, 8866.0f),
        new(9751.0f, 8360.0f),
        new(10366.0f, 7749.0f),
        new(6840.0f, 10077.0f),
        new(7417.0f, 9560.0f),
        new(8012.0f, 8956.0f),
        new(8549.0f, 8369.0f),
        new(9120.0f, 7715.0f),
        new(9714.0f, 7172.0f),
        new(5644.0f, 10171.0f),
        new(6231.0f, 9584.0f),
        new(6802.0f, 8979.0f),
        new(7384.0f, 8375.0f),
        new(7906.0f, 7756.0f),
        new(8539.0f, 7139.0f),
        new(3881.0f, 10694.0f),
        new(4491.0f, 10176.0f),
        new(5061.0f, 9596.0f),
        new(5628.0f, 8986.0f),
        new(6227.0f, 8389.0f),
        new(6810.0f, 7777.0f),
        new(7967.0f, 6607.0f),
        new(2690.0f, 10802.0f),
        new(3273.0f, 10211.0f),
        new(3835.0f, 9600.0f),
        new(4412.0f, 9018.0f),
        new(4990.0f, 8445.0f),
        new(5594.0f, 7867.0f),
        new(6190.0f, 7270.0f),
        new(6767.0f, 6682.0f),
        new(7362.0f, 6066.0f),
        new(2073.0f, 10234.0f),
        new(2662.0f, 9622.0f),
        new(3229.0f, 9004.0f),
        new(3813.0f, 8406.0f),
        new(4417.0f, 7840.0f),
        new(5006.0f, 7271.0f),
        new(5592.0f, 6669.0f),
        new(6172.0f, 6075.0f),
        new(6735.0f, 5527.0f),
        new(7313.0f, 4914.0f),
        new(1459.0f, 9672.0f),
        new(2027.0f, 9056.0f),
        new(2612.0f, 8415.0f),
        new(3158.0f, 7863.0f),
        new(3749.0f, 7313.0f),
        new(4352.0f, 6739.0f),
        new(4923.0f, 6144.0f),
        new(5499.0f, 5556.0f),
        new(6108.0f, 4973.0f),
        new(6713.0f, 4370.0f),
        new(7299.0f, 3769.0f),
        new(839.0f, 9096.0f),
        new(1441.0f, 8473.0f),
        new(2041.0f, 7854.0f),
        new(3146.0f, 6743.0f),
        new(3747.0f, 6164.0f),
        new(4324.0f, 5577.0f),
        new(4886.0f, 4963.0f),
        new(5506.0f, 4412.0f),
        new(6068.0f, 3808.0f),
        new(6679.0f, 3231.0f),
        new(7255.0f, 2641.0f),
        new(7765.0f, 1997.0f),
        new(216.0f, 8521.0f),
        new(785.0f, 7934.0f),
        new(1450.0f, 7307.0f),
        new(2565.0f, 6193.0f),
        new(3159.0f, 5605.0f),
        new(3736.0f, 4985.0f),
        new(4296.0f, 4380.0f),
        new(4908.0f, 3838.0f),
        new(5467.0f, 3212.0f),
        new(6072.0f, 2641.0f),
        new(6622.0f, 2048.0f),
        new(7229.0f, 1426.0f),
        new(7807.0f, 841.0f),
        new(172.0f, 7353.0f),
        new(772.0f, 6782.0f),
        new(1399.0f, 6205.0f),
        new(1979.0f, 5627.0f),
        new(2531.0f, 5025.0f),
        new(3089.0f, 4428.0f),
        new(3682.0f, 3842.0f),
        new(4283.0f, 3277.0f),
        new(4834.0f, 2665.0f),
        new(5427.0f, 2092.0f),
        new(6015.0f, 1465.0f),
        new(6586.0f, 852.0f),
        new(140.0f, 6202.0f),
        new(739.0f, 5644.0f),
        new(1345.0f, 5068.0f),
        new(1892.0f, 4464.0f),
        new(2477.0f, 3872.0f),
        new(3059.0f, 3281.0f),
        new(3652.0f, 2705.0f),
        new(4232.0f, 2112.0f),
        new(4823.0f, 1494.0f),
        new(5426.0f, 883.0f),
        new(119.0f, 5049.0f),
        new(703.0f, 4491.0f),
        new(1287.0f, 3895.0f),
        new(1857.0f, 3300.0f),
        new(2465.0f, 2733.0f),
        new(3051.0f, 2124.0f),
        new(3635.0f, 1534.0f),
        new(4188.0f, 900.0f),
        new(4797.0f, 321.0f),
        new(107.0f, 3894.0f),
        new(680.0f, 3330.0f),
        new(1290.0f, 2700.0f),
        new(1866.0f, 2119.0f),
        new(2447.0f, 1519.0f),
        new(3009.0f, 939.0f),
        new(3588.0f, 335.0f),
        new(96.0f, 2739.0f),
        new(635.0f, 2178.0f),
        new(1239.0f, 1529.0f),
        new(1800.0f, 951.0f),
        new(2402.0f, 350.0f),
        new(87.0f, 1589.0f),
        new(644.0f, 992.0f)
    ];

    private static readonly Vector2[] OspNodes = [new(2000.0f, 5000.0f), new(7000, 6000)];
    
    private static readonly Vector2[] AllNodes = WtgNodes.Concat(OspNodes).ToArray();
}