using Farkle.Core;
using System.Collections.Generic;
using UnityEngine;

public class DiceCup : MonoBehaviour
{
    public List<DieInstance> current = new(); // на столе
    public List<DieInstance> bank = new();    // взятые в банк (фиксируются на ход)

    public void FillFromBag(Bag bag, int count)
    {
        current = bag.Draw(count);
        bank.Clear();
    }

    public void KeepToBank(IEnumerable<DieInstance> picked)
    {
        foreach (var d in picked.ToList())
        {
            if (current.Remove(d)) bank.Add(d);
        }
    }

    public bool AllBankedThisThrow => current.Count == 0;
}
