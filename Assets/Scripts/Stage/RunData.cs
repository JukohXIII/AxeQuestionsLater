using UnityEngine;

// Data that survives between scenes for one run.
public static class RunData
{
    public const float HealNodeFraction = 0.3f; // share of max health restored by a heal node

    public static float PlayerHealth;       // health Lars carries into the next stage
    public static float PlayerMaxHealth;    // max health at the end of the last stage, used by the map; 0 = nothing saved yet (new run)

    public static void HealPlayer(float fractionOfMax)
    {
        float amount = PlayerHealing.Boost(fractionOfMax * PlayerMaxHealth);
        PlayerHealth = Mathf.Min(PlayerMaxHealth, PlayerHealth + amount);
    }

    public static void EndRun()
    {
        PlaytestLog.EndRun();
        RunCards.Clear();
        PlayerHealth = 0f;
        PlayerMaxHealth = 0f;   // hides the health label on the map until the first stage of the next run is over
        RunMap.Generate();
    }
    
    public static void ContinueRun()
    {
        PlaytestLog.EndRun();
        PlayerHealth = 0f;
        PlayerMaxHealth = 0f;
        RunMap.Generate();
    }
}