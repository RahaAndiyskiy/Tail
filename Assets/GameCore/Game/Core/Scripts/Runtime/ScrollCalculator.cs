using Farkle.Core;
using System.Collections.Generic;
using UnityEngine;

public class ScoreCalculator : MonoBehaviour
{
    public ScoringSet set;

    public int Calculate(RollResult result, List<EffectDefinition> effects, out List<ScoreEntry> entries)
    {
        var ctx = new ScoreContext(result);
        foreach (var e in effects.OrderBy(e => e.priority)) e.OnScoreCalc(ctx);
        foreach (var r in set.rules) r.Evaluate(ctx);
        entries = ctx.entries;
        return ctx.Total;
    }

    public bool CanScore(RollResult result)
    {
        // Быстрый чек: есть ли хотя бы 1 или 5, либо хотя бы тройка
        var groups = result.dice.GroupBy(d => d.lastFace?.baseValue ?? 0).ToDictionary(g => g.Key, g => g.Count());
        bool has15 = groups.ContainsKey(1) && groups[1] > 0 || groups.ContainsKey(5) && groups[5] > 0;
        bool hasTriple = groups.Any(kv => kv.Key > 0 && kv.Value >= 3);
        return has15 || hasTriple;
    }
}