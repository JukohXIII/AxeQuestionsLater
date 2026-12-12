using UnityEngine;

public class StageExit : MonoBehaviour
{
    private bool triggered;
    [Tooltip("Used when no map exists (a stage opened on its own for testing).")]
    [SerializeField] private string nextSceneName;
    [SerializeField] private ScreenTransition fader;
    [SerializeField] private bool startsRun;
    [SerializeField] private bool completesBeginnerStage;
    void OnTriggerEnter2D(Collider2D other)
    {
        if (triggered || !other.CompareTag("Player")) return;
        var health = other.GetComponent<Health>();
        var combat = other.GetComponent<PlayerCombat>();
        if (combat != null && combat.state == PlayerCombat.PlayerState.Defeated) return;
        triggered = true;
        if (RunMap.AtBoss)
        {
            RunData.EndRun();   // checked before anything else: it generates a new map
            fader.FadeToScene(RunMap.HubScene);
            return;
        }
        PlaytestLog.Mark("stage_exit", "", health.CurrentHealth);   // health left when the stage was cleared
        if (completesBeginnerStage)
        {
            PlaytestLog.Mark("beginner_cleared");
            PlaytestLog.StartRun("run");   // closes the beginner log, opens the first real run
        }
        else if (startsRun)
        {
            PlaytestLog.StartRun(GameProgress.BeginnerStageDone ? "run" : "beginner");
        }
        if (completesBeginnerStage) GameProgress.CompleteBeginnerStage();
        RunData.PlayerHealth = completesBeginnerStage ? health.MaxHealth : health.CurrentHealth;
        RunData.PlayerMaxHealth = health.MaxHealth;
        fader.FadeToScene(DestinationScene());
    }

    string DestinationScene()
    {
        if (startsRun && !GameProgress.BeginnerStageDone) return RunMap.BeginnerScene;
        return RunMap.IsGenerated ? RunMap.MapScene : nextSceneName;
    } 
}