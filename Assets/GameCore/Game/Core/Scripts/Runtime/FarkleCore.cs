// FarkleCore.cs
// Мини-ядро для быстрого старта. Unity 2021.3+
// Содержит: данные (SO), RNG, эффекты (хуки), бросок, подсчёт, мешок/стакан, TurnManager, простой ИИ.

using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace Farkle.Core
{
    #region ====== Data: Faces / Dice / Cards / Scoring ======

    [CreateAssetMenu(menuName = "Farkle/Face")]
    public class FaceDefinition : ScriptableObject
    {
        public string id = "1";
        public int baseValue = 1;
        public int weight = 1; // Базовый вес выпадения
    }

    [CreateAssetMenu(menuName = "Farkle/Effect")]
    public class EffectDefinition : ScriptableObject
    {
        public int priority = 0;
        public virtual void OnTurnStart(TurnContext ctx) { }
        public virtual void OnPreRoll(RollContext ctx) { }
        public virtual void OnSampleFace(SampleContext ctx) { } // Модифицируй ctx.faceWeights
        public virtual void OnPostRoll(RollResult result) { }
        public virtual void OnScoreCalc(ScoreContext ctx) { }
        public virtual void OnTurnEnd(TurnContext ctx) { }
    }

    [CreateAssetMenu(menuName = "Farkle/Die")]
    public class DieDefinition : ScriptableObject
    {
        public string id = "Basic_d6";
        public List<FaceDefinition> faces = new List<FaceDefinition>();
        public List<EffectDefinition> effects = new List<EffectDefinition>();
    }

    [CreateAssetMenu(menuName = "Farkle/Card")]
    public class CardDefinition : ScriptableObject
    {
        public string id = "LuckSpell";
        public List<EffectDefinition> effects = new List<EffectDefinition>();
        public bool consumeOnUse = true;
    }

    public abstract class ScoringRule : ScriptableObject
    {
        public abstract void Evaluate(ScoreContext ctx);
    }

    [CreateAssetMenu(menuName = "Farkle/ScoringSet")]
    public class ScoringSet : ScriptableObject
    {
        public List<ScoringRule> rules = new List<ScoringRule>();
    }

    #endregion

    #region ====== Runtime Models / Contexts ======

    [Serializable]
    public class DieInstance
    {
        public DieDefinition def;
        public FaceDefinition lastFace; // для UI/логики
        public DieInstance(DieDefinition d) { def = d; }
    }

    public class RollContext
    {
        public List<DieInstance> dice;
        public RollContext(List<DieInstance> dice) { this.dice = dice; }
    }

    public class SampleContext
    {
        public DieDefinition die;
        // Модифицируемый словарь весов: Face -> Weight
        public Dictionary<FaceDefinition, int> faceWeights;

        public SampleContext(DieDefinition die, Dictionary<FaceDefinition, int> w)
        { this.die = die; faceWeights = w; }

        public void SetWeight(FaceDefinition face, int w)
        {
            if (faceWeights.ContainsKey(face)) faceWeights[face] = Mathf.Max(0, w);
        }
    }

    public class RollResult
    {
        public List<DieInstance> dice; // с заполненными lastFace
        public RollResult(List<DieInstance> dice) { this.dice = dice; }
    }

    public class ScoreEntry
    {
        public int points;
        public List<DieInstance> used = new();
        public ScoreEntry(int points, IEnumerable<DieInstance> used) { this.points = points; this.used = used.ToList(); }
    }

    public class ScoreContext
    {
        public RollResult result;
        public List<ScoreEntry> entries = new();
        public int Total => entries.Sum(e => e.points);
        public ScoreContext(RollResult r) { result = r; }

        // Утилита: сгруппировать по значению грани
        public Dictionary<int, List<DieInstance>> GroupByValue()
        {
            var dict = new Dictionary<int, List<DieInstance>>();
            foreach (var d in result.dice)
            {
                int v = d.lastFace != null ? d.lastFace.baseValue : 0;
                if (!dict.ContainsKey(v)) dict[v] = new List<DieInstance>();
                dict[v].Add(d);
            }
            return dict;
        }
    }

    public class TurnContext
    {
        public bool isPlayer;
        public int bankPointsThisTurn;
        public TurnContext(bool isPlayer, int bank) { this.isPlayer = isPlayer; bankPointsThisTurn = bank; }
    }

    #endregion

    #region ====== Services: RNG / EventBus (простая версия) ======

    #endregion

    #region ====== Dice: Bag / Cup / RollResolver ======

    #endregion

    #region ====== Scoring (Rules + Calculator) ======

    [CreateAssetMenu(menuName = "Farkle/Rule/OnesAndFives")]
    public class Rule_OnesAndFives : ScoringRule
    {
        public int pointsPerOne = 100;
        public int pointsPerFive = 50;

        public override void Evaluate(ScoreContext ctx)
        {
            var leftover = new List<DieInstance>(ctx.result.dice);
            // 1-ки
            var ones = leftover.Where(d => d.lastFace?.baseValue == 1).ToList();
            if (ones.Count > 0) ctx.entries.Add(new ScoreEntry(pointsPerOne * ones.Count, ones));
            leftover = leftover.Except(ones).ToList();
            // 5-ки
            var fives = leftover.Where(d => d.lastFace?.baseValue == 5).ToList();
            if (fives.Count > 0) ctx.entries.Add(new ScoreEntry(pointsPerFive * fives.Count, fives));
        }
    }

    [CreateAssetMenu(menuName = "Farkle/Rule/Triples")]
    public class Rule_Triples : ScoringRule
    {
        public override void Evaluate(ScoreContext ctx)
        {
            var groups = ctx.GroupByValue();
            foreach (var kv in groups)
            {
                int val = kv.Key;
                var list = kv.Value;
                if (val <= 0) continue;
                if (list.Count >= 3)
                {
                    int pts = (val == 1) ? 1000 : val * 100;
                    // Берём только тройку, без дополнительных (MVP)
                    ctx.entries.Add(new ScoreEntry(pts, list.Take(3)));
                }
            }
        }
    }

    #endregion

    #region ====== Effects: CursedToOne90 / DoublerTarget (MVP) ======

    [CreateAssetMenu(menuName = "Farkle/Effect/CursedToOne90")]
    public class CursedToOne90 : EffectDefinition
    {
        [Range(0, 100)] public int chanceAsOne = 90;

        public override void OnSampleFace(SampleContext ctx)
        {
            // Простая интерпретация: увеличим вес грани "1" так, чтобы ≈chance%
            var one = ctx.faceWeights.Keys.FirstOrDefault(f => f.baseValue == 1);
            if (one == null) return;

            int others = ctx.faceWeights.Where(kv => kv.Key != one).Sum(kv => Mathf.Max(0, kv.Value));
            int targetTotal = (int)Mathf.Max(1, (others * chanceAsOne) / Mathf.Max(1, 100 - chanceAsOne));
            ctx.SetWeight(one, targetTotal);
        }
    }

    [CreateAssetMenu(menuName = "Farkle/Effect/DoublerTarget")]
    public class DoublerTarget : EffectDefinition
    {
        public override void OnScoreCalc(ScoreContext ctx)
        {
            if (ctx.entries.Count == 0) return;
            var best = ctx.entries.OrderByDescending(e => e.points).First();
            best.points *= 2;
        }
    }

    #endregion

    #region ====== Turn / AI ======

    public enum TurnState { Start, PreRoll, Roll, PostRoll, Decision, End }

    public interface IEnemyPolicy
    {
        bool ShouldKeepRolling(AIContext ctx);
        IEnumerable<DieInstance> PickForBank(AIContext ctx, List<ScoreEntry> entries);
    }

    public class AIContext
    {
        public int bankPoints;
        public int minBankToStop;
        public List<DieInstance> currentDice;
    }

    public class EnemyPolicySimple : MonoBehaviour, IEnemyPolicy
    {
        [Range(250, 3000)] public int minAggressiveThreshold = 750;

        public bool ShouldKeepRolling(AIContext ctx)
        {
            if (ctx.bankPoints < ctx.minBankToStop) return true;  // правило 250 — обязан
            // Простая эвристика: если меньше порога — рискуем, иначе стоп
            return ctx.bankPoints < Mathf.Max(ctx.minBankToStop, minAggressiveThreshold);
        }

        public IEnumerable<DieInstance> PickForBank(AIContext ctx, List<ScoreEntry> entries)
        {
            // MVP: берём все кости, которые дают очки в текущем подсчёте
            return entries.SelectMany(e => e.used).Distinct();
        }
    }

    #endregion
}
