using System;
using System.Linq;

namespace gpuaco.aco.application;

public static class RandomUtils
{
    public static int WeightedRandomIndex(float[] weights, Random random)
    {
        float total = weights.Sum();
        float threshold = (float)(random.NextDouble() * total);

        float cumulative = 0;
        for (int i = 0; i < weights.Length; i++)
        {
            cumulative += weights[i];
            if (threshold < cumulative)
            {
                return i;
            }
        }

        return weights.Length - 1; // fallback
    }
}
