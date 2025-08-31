namespace gpuaco.aco.core;

public class CableSpecs(float capacity, float costPerMetre, float resistance)
{
    public readonly float Capacity = capacity;
    public readonly float CostPerMetre = costPerMetre;
    public float ResistancePerMetre = resistance;
}
