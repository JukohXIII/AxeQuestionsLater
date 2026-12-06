using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ComboCounter : MonoBehaviour
{
    [SerializeField] private GameObject comboRoot;   // shown only during a combo (the "Combo xN" text)
    [SerializeField] private Image rankImage;        // the letter inside the rank circle
    [SerializeField] private TMP_Text comboText;
    [SerializeField] private float resetTime = 2f;
    [SerializeField] private int minHitsToShow = 2;

    [Header("Ranks (same order in both: D, C, B, A, S)")]
    [SerializeField] private Sprite[] rankSprites;
    [SerializeField] private int[] rankHits = { 5, 10, 20, 35, 50 };

    private static ComboCounter instance;
    private int count;
    private float timer;

    void Awake()
    {
        instance = this;
        comboRoot.SetActive(false);
        rankImage.sprite = rankSprites[0];   // start at the lowest rank
    }

    public static void AddHit() { if (instance != null) instance.Add(); }
    public static void Break()  { if (instance != null) instance.ResetCombo(); }

    void Add()
    {
        count++;
        timer = resetTime;
        if (count >= minHitsToShow)
        {
            comboRoot.SetActive(true);
            comboText.text = "Combo x" + count;
        }

        rankImage.sprite = rankSprites[RankIndex()];
    }

    void Update()
    {
        if (count == 0) return;
        timer -= Time.deltaTime;   // pauses during hitstop and the pause menu
        if (timer <= 0f) ResetCombo();
    }

    void ResetCombo()
    {
        count = 0;
        comboRoot.SetActive(false);
        rankImage.sprite = rankSprites[0];   // back to lowest rank
    }

    int RankIndex()   // 0 = D (default)
    {
        int rank = 0;
        for (int i = 1; i < rankHits.Length; i++)
            if (count >= rankHits[i]) rank = i;
        return rank;
    }
}