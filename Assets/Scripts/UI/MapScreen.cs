using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MapScreen : MonoBehaviour
{
    private const float FloorSpacing = 280f;
    private const float NodeSpacing = 140f;
    private const float LineThickness = 6f;
    private const float DimLineThickness = 3f;
    private const float NodeRadius = 56f;   // links stop at the edge of the nodes
    private static readonly Color AvailableLink = Color.white;
    private static readonly Color TakenLink = new Color(1f, 0.85f, 0.3f);
    private static readonly Color DimLink = new Color(1f, 1f, 1f, 0.15f);
    [SerializeField] private RectTransform container; 
    [SerializeField] private MapNodeButton nodePrefab;
    [SerializeField] private Image linePrefab;
    [SerializeField] private ScreenTransition fader;
    [SerializeField] private TMP_Text statusLabel;

    private readonly Dictionary<MapNode, MapNodeButton> buttons = new();
    private readonly List<(MapNode from, MapNode to, Image image)> links = new();
    private bool leaving;
    private MapNodeButton firstReachable;   // fallback focus

    void Start()
    {
        if (!RunMap.IsGenerated) RunMap.Generate();

        if (RunMap.Current == null)
            Debug.Log(RunMap.Describe());   // first time the map is shown for this run

        Build();
        Refresh();
    }

    void Build()
    {
        foreach (var floor in RunMap.Floors)
        {
            foreach (var node in floor)
            {
                foreach (var next in node.next)
                    links.Add((node, next, DrawLine(PositionOf(node), PositionOf(next))));

                var button = Instantiate(nodePrefab, container);
                ((RectTransform)button.transform).anchoredPosition = PositionOf(node);
                buttons[node] = button;
            }
        }
    }

    // Lines are created first and pushed behind the nodes
    Image DrawLine(Vector2 a, Vector2 b)
    {
        Image line = Instantiate(linePrefab, container);
        RectTransform rect = line.rectTransform;
        rect.anchoredPosition = (a + b) / 2f;
        rect.sizeDelta = new Vector2(Mathf.Max(0f, Vector2.Distance(a, b) - 2f * NodeRadius), LineThickness);
        rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
        rect.SetAsFirstSibling();
        return line;
    }

    // Gold: the route already taken. White: the links you can follow now. Faint: everything else.
    void RefreshLinks()
    {
        foreach (var (from, to, image) in links)
        {
            bool taken = RunMap.WasTaken(from, to);
            bool available = !taken && from == RunMap.Current;

            image.color = taken ? TakenLink : available ? AvailableLink : DimLink;
            RectTransform rect = image.rectTransform;
            rect.sizeDelta = new Vector2(rect.sizeDelta.x, taken || available ? LineThickness : DimLineThickness);
        }
    }

    Vector2 PositionOf(MapNode node)
    {
        int floorCount = RunMap.Floors.Count;
        int nodesInFloor = RunMap.Floors[node.floor].Count;
        float x = (node.floor - (floorCount - 1) / 2f) * FloorSpacing;
        float y = ((nodesInFloor - 1) / 2f - node.index) * NodeSpacing;
        return new Vector2(x, y);
    }

    void Refresh()
    {
        firstReachable = null;
        RefreshLinks();

        foreach (var pair in buttons)
        {
            bool reachable = RunMap.CanChoose(pair.Key);
            pair.Value.Bind(pair.Key, reachable, pair.Key == RunMap.Current, OnPick);
            if (reachable && firstReachable == null) firstReachable = pair.Value;
        }

        if (firstReachable != null) firstReachable.Select();

        if (statusLabel != null)
        {
            float max = CurrentMaxHealth();
            statusLabel.gameObject.SetActive(max > 0f);
            float hp = RunData.PlayerMaxHealth > 0f ? RunData.PlayerHealth : max;
            statusLabel.text = $"Health {hp:0} / {max:0}";
        }
    }

    // Before the first stage of a run the max health is not saved yet: compute it from the stats instead
    static float CurrentMaxHealth()
    {
        if (RunData.PlayerMaxHealth > 0f) return RunData.PlayerMaxHealth;
        return StatBases.TryGet(StatType.MaxHealth, out float baseValue) ? PlayerStats.Apply(StatType.MaxHealth, baseValue) : 0f;
    }

    // Navigation does nothing without a selected object (e.g. after a click on the background): restore the focus
    void Update()
    {
        if (leaving || firstReachable == null) return;
        if (EventSystem.current.currentSelectedGameObject == null)
            firstReachable.Select();
    }

    void OnPick(MapNode node)
    {
        if (leaving || !RunMap.Choose(node)) return;
        Debug.Log($"[Map] picked {node.floor}.{node.index} ({node.reward}) -> {(node.stage != null ? node.stage.sceneName : "no stage")}");
        PlaytestLog.Mark("node", node.reward.ToString(), node.floor);

        if (node.reward == StageReward.Heal)
        {
            RunData.HealPlayer(RunData.HealNodeFraction);
            Refresh();
            return;
        }

        leaving = true;
        fader.FadeToScene(node.stage.sceneName);
    }
}