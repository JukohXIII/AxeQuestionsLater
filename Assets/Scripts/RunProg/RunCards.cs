using System.Collections.Generic;
using UnityEngine;

public static class RunCards
{
    public static event System.Action Changed;
    
    private static readonly Dictionary<CardDefinition, int> stacks = new();
    private static readonly Dictionary<CardDefinition, List<ICardEffect>> running = new();
    private static CardDefinition[] all;

    private static CardDefinition[] All => all ??= Resources.LoadAll<CardDefinition>("Cards");

    public static int GetStacks(CardDefinition card) => stacks.TryGetValue(card, out int n) ? n : 0;

    public static bool CanTake(CardDefinition card) =>
        card.maxStacks <= 0 || GetStacks(card) < card.maxStacks;

    public static void Take(CardDefinition card)
    {
        if (!CanTake(card)) return;
        stacks[card] = GetStacks(card) + 1;
        // Flat effects first, then percent: this is the order CardDefinition.EffectsText previews
        foreach (var e in card.effects)
            if (e.mode == ModifierMode.Flat) PlayerStats.AddRun(e.stat, e.mode, e.value);
        foreach (var e in card.effects)
            if (e.mode == ModifierMode.Percent) PlayerStats.AddRun(e.stat, e.mode, e.value);

        if (!running.TryGetValue(card, out var list))
        {
            list = new List<ICardEffect>();
            foreach (var behaviour in card.behaviours)
            {
                ICardEffect fx = behaviour.Create();
                fx.Start();
                list.Add(fx);
            }
            running[card] = list;
        }
        foreach (var fx in list) fx.SetStacks(stacks[card]);

        Changed?.Invoke();
    }

    public static void Clear()
    {
        stacks.Clear();
        StopAll();
        PlayerStats.ClearRun();
        Changed?.Invoke();
    }

    public static List<CardDefinition> Draw(int count, CardRarity minRarity = CardRarity.Common)
    {
        float luck = PlayerStats.Apply(StatType.Luck, 0f);
        float Weight(CardDefinition c) => c.weight * RarityRules.Weight(c.rarity, luck);

        var pool = new List<CardDefinition>();
        foreach (var c in All)
            if (c.weight > 0f && c.rarity >= minRarity && CanTake(c)) pool.Add(c);

        var result = new List<CardDefinition>();
        while (result.Count < count && pool.Count > 0)
        {
            float total = 0f;
            foreach (var c in pool) total += Weight(c);

            float roll = UnityEngine.Random.value * total;
            int pick = pool.Count - 1;
            for (int i = 0; i < pool.Count; i++)
            {
                roll -= Weight(pool[i]);
                if (roll <= 0f) { pick = i; break; }
            }
            result.Add(pool[pick]);
            pool.RemoveAt(pick);
        }
        return result;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        StopAll();
        stacks.Clear();
        all = null;
        Changed = null;
    }    

    private static void StopAll()
    {
        foreach (var list in running.Values)
            foreach (var fx in list) fx.Stop();
        running.Clear();
    }
}