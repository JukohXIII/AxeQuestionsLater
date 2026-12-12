using UnityEngine;

public static class DevTools
{
    public static void ResetEverything()
    {
        GameProgress.ResetAll();
        PlayerStats.ClearPermanent();
        PlayerStats.ClearRun();
        RunCards.Clear();
        RunData.PlayerHealth = RunData.PlayerMaxHealth;
        Debug.Log("[DevTools] Save and run state reset");
    }
}