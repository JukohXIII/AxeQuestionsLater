using UnityEngine;

//Shows the "go next" arrow after the player closes the upgrade panel for the first time
public class HubGoSign : MonoBehaviour
{
    [SerializeField] private GameObject upgradePanel;
    [SerializeField] private GameObject goSign;

    private bool wasOpen;

    void Start()
    {
        if (GameProgress.SeenHubUpgrades)   //if not the first visit > show it right away
        {
            goSign.SetActive(true);
            enabled = false;
        }
    }

    void Update()
    {
        bool open = upgradePanel.activeSelf;
        if (wasOpen && !open)
        {
            GameProgress.MarkHubUpgradesSeen();
            goSign.SetActive(true);
            enabled = false;
        }
        wasOpen = open;
    }
}