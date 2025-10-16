using Farkle.Core;
using System.Collections.Generic;
using UnityEngine;

public class RollResolver : MonoBehaviour
{
    public RNGService rng;

    // Ёффекты собираютс€ с костей на столе/в банке/карт и т.д.
    public RollResult Roll(List<DieInstance> dice, List<EffectDefinition> effects)
    {
        var ctx = new RollContext(dice);
        // PreRoll
        foreach (var e in effects.OrderBy(e => e.priority)) e.OnPreRoll(ctx);

        foreach (var di in dice)
        {
            var baseWeights = new Dictionary<FaceDefinition, int>();
            foreach (var f in di.def.faces)
                baseWeights[f] = Mathf.Max(0, f.weight);

            var sampleCtx = new SampleContext(di.def, baseWeights);
            foreach (var e in effects.OrderBy(e => e.priority)) e.OnSampleFace(sampleCtx);

            var picked = rng.WeightedPick(sampleCtx.faceWeights);
            di.lastFace = picked;
        }

        var result = new RollResult(dice);
        foreach (var e in effects.OrderBy(e => e.priority)) e.OnPostRoll(result);
        return result;
    }
}