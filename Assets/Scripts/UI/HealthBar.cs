using UnityEngine;
using TMPro;

public class HealthBar : MonoBehaviour
{
    [SerializeField] private RectTransform fillArea;
    [SerializeField] private RectTransform fillMask;
    [SerializeField] private RectTransform fill;
    [SerializeField] private TMP_Text healthText;

    [Header("Width")]
    [SerializeField] private float baseWidth = 400f;       // bar width at base max health
    [SerializeField] private float baseMaxHealth = 100f;   // Lars's max health without upgrades
    [SerializeField] private float widthPerHealth = 2f;    // extra width per max health point

    private Health health;
    private RectTransform bar;

    void Start()
    {
        // Find Lars by his tag, so this works in every stage without dragging anything
        health = GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();
        bar = (RectTransform)transform;
    }

    void Update()
    {
        float max = health.MaxHealth;
        float current = Mathf.Max(0f, health.CurrentHealth);

        float extra = Mathf.Max(0f, max - baseMaxHealth);                                    // below base HP: no shrinking
        float width = baseWidth + extra * widthPerHealth;
        bar.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);                 // grows with max health

        fill.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, fillArea.rect.width);  // red art always full length
        fillMask.anchorMax = new Vector2(current / max, 1f);                                 // mask crops it to current HP

        healthText.text = Mathf.CeilToInt(current) + " / " + Mathf.CeilToInt(max);
    }
}