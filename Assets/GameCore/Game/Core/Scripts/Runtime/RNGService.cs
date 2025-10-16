using System.Collections.Generic;
using UnityEngine;

public class RNGService : MonoBehaviour
{
    System.Random _rng = new System.Random(12345);
    public void Init(int seed) => _rng = new System.Random(seed);
    public int NextInt(int min, int max) => _rng.Next(min, max); // [min, max)
    public double NextDouble() => _rng.NextDouble();
    public T WeightedPick<T>(Dictionary<T, int> weights)
    {
        int total = Mathf.Max(0, weights.Values.Sum());
        if (total <= 0) return weights.Keys.First(); // fallback
        int pick = NextInt(0, total);
        foreach (var kv in weights)
        {
            pick -= Mathf.Max(0, kv.Value);
            if (pick < 0) return kv.Key;
        }
        return weights.Keys.Last();
    }
}