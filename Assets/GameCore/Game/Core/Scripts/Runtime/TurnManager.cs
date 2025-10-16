using Farkle.Core;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class TurnManager : MonoBehaviour
{
    [Header("Config")]
    public int handSize = 6;
    public int minBankToStop = 250;

    [Header("Refs")]
    public RNGService rng;
    public Bag bag;
    public DiceCup cup;
    public RollResolver resolver;
    public ScoreCalculator scorer;
    public EnemyPolicySimple enemyPolicy;

    [Header("State")]
    public TurnState State;
    public bool isPlayerTurn = true;
    public int bankPointsThisTurn = 0;
    public int totalPlayer = 0;
    public int totalEnemy = 0;

    // Собираем активные эффекты (MVP: эффекты только с текущих костей + их дефов + из банка)
    List<EffectDefinition> CollectEffects()
    {
        var list = new List<EffectDefinition>();
        foreach (var d in cup.current) if (d.def?.effects != null) list.AddRange(d.def.effects);
        foreach (var d in cup.bank) if (d.def?.effects != null) list.AddRange(d.def.effects);
        // TODO: карты/перки игрока
        return list.OrderBy(e => e.priority).ToList();
    }

    public void StartMatch(int seed = 12345)
    {
        rng.Init(seed);
        StartPlayerTurn();
    }

    public void StartPlayerTurn()
    {
        isPlayerTurn = true;
        bankPointsThisTurn = 0;
        cup.FillFromBag(bag, handSize);
        State = TurnState.PreRoll;
    }

    public void StartEnemyTurn()
    {
        isPlayerTurn = false;
        bankPointsThisTurn = 0;
        cup.FillFromBag(bag, handSize);
        State = TurnState.PreRoll;
    }

    // === Player Actions (вызывай из UI) ===
    public void ActionRoll()
    {
        if (State != TurnState.PreRoll && State != TurnState.Decision) return;

        // Пересемплируем типы оставшихся при пере-бросе (если это не первый бросок)
        if (State == TurnState.Decision && cup.current.Count > 0)
            bag.ResampleTypesFor(cup.current);

        State = TurnState.Roll;
        var fx = CollectEffects();
        var result = resolver.Roll(cup.current, fx);

        State = TurnState.PostRoll;

        // Farkle?
        if (!scorer.CanScore(result))
        {
            // потерять банк хода
            bankPointsThisTurn = 0;
            EndTurn();
            return;
        }

        State = TurnState.Decision;
    }

    public void ActionBankSelected(IEnumerable<DieInstance> selected)
    {
        if (State != TurnState.Decision) return;
        cup.KeepToBank(selected);

        // Подсчитать очки по текущим кубам банка (MVP: пересчёт по всем кубам на столе)
        var fx = CollectEffects();
        var rr = new RollResult(cup.bank); // считаем только по банку
        var gained = scorer.Calculate(rr, fx, out var entries);
        bankPointsThisTurn = gained;

        // Горячие кости (все 6 ушли в банк) — сразу берём новые 6
        if (cup.current.Count == 0)
        {
            cup.current = bag.Draw(handSize);
        }
    }

    public void ActionStop()
    {
        if (bankPointsThisTurn < minBankToStop) return; // правило 250
        if (!isPlayerTurn) return;
        totalPlayer += bankPointsThisTurn;
        EndTurn();
    }

    void EndTurn()
    {
        State = TurnState.End;

        if (isPlayerTurn)
        {
            // передаём ход врагу
            StartEnemyTurn();
            EnemyAutoPlay();
        }
        else
        {
            // обратно игроку
            StartPlayerTurn();
        }
    }

    // === Enemy Auto (MVP) ===
    void EnemyAutoPlay()
    {
        // Простой цикл до решения "стоп" или фаркла
        while (!isPlayerTurn)
        {
            // ROLL
            State = TurnState.PreRoll;
            ActionRoll();
            if (State == TurnState.End) break; // фаркл

            // PICK for bank
            var fx = CollectEffects();
            var rr = new RollResult(cup.current);
            scorer.Calculate(rr, fx, out var entries);
            var ctx = new AIContext { bankPoints = bankPointsThisTurn, minBankToStop = minBankToStop, currentDice = cup.current };
            var toBank = enemyPolicy.PickForBank(ctx, entries) ?? Enumerable.Empty<DieInstance>();
            ActionBankSelected(toBank);

            // STOP?
            ctx.bankPoints = bankPointsThisTurn;
            bool keep = enemyPolicy.ShouldKeepRolling(ctx);

            if (!keep && bankPointsThisTurn >= minBankToStop)
            {
                totalEnemy += bankPointsThisTurn;
                EndTurn();
                break;
            }

            // иначе продолжаем цикл (пере-брос)
            State = TurnState.Decision;
            continue;
        }
    }
}
