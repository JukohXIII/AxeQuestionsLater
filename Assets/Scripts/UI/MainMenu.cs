using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [SerializeField] private string firstStageScene = "Hub";

    void Start()
    {
        Time.timeScale = 1f;   // safety: un-pause in case we came back from a paused game
    }

    public void StartGame()
    {
        RunData.PlayerHealth = RunData.PlayerMaxHealth;
        RunMap.Generate();
        if (!GameProgress.BeginnerStageDone) { SceneManager.LoadScene(RunMap.HubScene); return; }
        PlaytestLog.StartRun("run");   // returning players skip the hub: the run starts here
        SceneManager.LoadScene(RunMap.IsGenerated ? RunMap.MapScene : firstStageScene);
    }

    public void QuitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;   // Quit does nothing in the Editor, so stop Play mode instead
#endif
    }
}