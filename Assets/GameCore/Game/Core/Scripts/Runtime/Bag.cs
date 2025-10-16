using Farkle.Core;
using System.Collections.Generic;
using UnityEngine;

public class Bag : MonoBehaviour
{
    [SerializeField] public List<DieDefinition> dicePool = new(); // наполн€етс€ в инспекторе

    public List<DieInstance> Draw(int count)
    {
        var res = new List<DieInstance>(count);
        for (int i = 0; i < count; i++)
        {
            // ѕростой равноверо€тный выбор типа кости из мешка
            var def = dicePool[Mathf.Clamp(UnityEngine.Random.Range(0, dicePool.Count), 0, dicePool.Count - 1)];
            res.Add(new DieInstance(def));
        }
        return res;
    }

    // ѕересемплировать типы оставшихс€ костей (их замен€ем новыми из мешка)
    public void ResampleTypesFor(List<DieInstance> remaining)
    {
        for (int i = 0; i < remaining.Count; i++)
        {
            var def = dicePool[Mathf.Clamp(UnityEngine.Random.Range(0, dicePool.Count), 0, dicePool.Count - 1)];
            remaining[i].def = def;
            remaining[i].lastFace = null;
        }
    }
}
