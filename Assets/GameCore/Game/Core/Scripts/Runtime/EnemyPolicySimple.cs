using Farkle.Core;
using System.Collections.Generic;
using UnityEngine;

public class EnemyPolicySimple : MonoBehaviour, IEnemyPolicy
{
    [Range(250, 3000)] public int minAggressiveThreshold = 750;

    public bool ShouldKeepRolling(AIContext ctx)
    {
        if (ctx.bankPoints < ctx.minBankToStop) return true;  // правило 250 Ч об€зан
                                                              // ѕроста€ эвристика: если меньше порога Ч рискуем, иначе стоп
        return ctx.bankPoints < Mathf.Max(ctx.minBankToStop, minAggressiveThreshold);
    }

    public IEnumerable<DieInstance> PickForBank(AIContext ctx, List<ScoreEntry> entries)
    {
        // MVP: берЄм все кости, которые дают очки в текущем подсчЄте
        return entries.SelectMany(e => e.used).Distinct();
    }
}
