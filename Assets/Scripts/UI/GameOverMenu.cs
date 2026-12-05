using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

public class GameOverMenu : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private string mainMenuScene = "MainMenu";
    [SerializeField] private GameObject firstButton;

    [SerializeField] private string hubScene = "Hub";
    public void Show()
    {
        PlaytestLog.Mark("death");
        panel.SetActive(true);
        EventSystem.current.SetSelectedGameObject(firstButton);
    }

    public void Continue()
    {
        RunData.EndRun();
        SceneManager.LoadScene(hubScene);
    }

    public void MainMenu()
    {
        SceneManager.LoadScene(mainMenuScene);
    }
}