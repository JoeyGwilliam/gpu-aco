using Godot;
using gpuaco.aco.core;

namespace gpuaco.aco.application.cost;

public static class CableSelector
{
    private static readonly CableSpecs[] CableSpecs = [
        new(60.0f, 1400.0f, 0.03f),
        new(90.0f, 1750.0f, 0.014f),
        new(100.0f, 1870.0f, 0.011f),
    ];
    
    public static CableSpecs GetCableSpecs(float powerFlow)
    {
        foreach (CableSpecs cableSpec in CableSpecs)
        {
            if (cableSpec.Capacity >= powerFlow)
            {
                return cableSpec;
            }
        }

        // highly penalised if no suitable cables
        return new CableSpecs((float)1e9, (float)1e12, (float)1e9); 
    }
}
