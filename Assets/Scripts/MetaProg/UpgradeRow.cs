using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UpgradeRow : MonoBehaviour
{
    [SerializeField] private TMP_Text nameLabel;
    [SerializeField] private TMP_Text levelLabel;
    [SerializeField] private TMP_Text effectLabel;
    [SerializeField] private TMP_Text descriptionLabel;
    [SerializeField] private TMP_Text costLabel;
    [SerializeField] private Image icon;   // optional
    [SerializeField] private Button buyButton;

    private static readonly Color AffordableColor = Color.white;
    private static readonly Color UnaffordableColor = new Color(1f, 0.35f, 0.35f);
    private static readonly Color MaxedColor = new Color(1f, 0.85f, 0.3f);

    private UpgradeDefinition definition;
    private UpgradePanel panel;

    public Button BuyButton => buyButton;
    
    public void Bind(UpgradeDefinition def, UpgradePanel owner)
    {
        definition = def;
        panel = owner;

        nameLabel.text = def.displayName;
        if (descriptionLabel != null) descriptionLabel.text = def.description;
        if (icon != null)
        {
            icon.sprite = def.icon;
            icon.enabled = def.icon != null;
        }
        buyButton.onClick.AddListener(OnBuyClicked);
    }

    void OnBuyClicked()
    {
        if (UpgradeService.TryBuy(definition))
            AudioManager.Play(Sfx.UiBuy);
            
        panel.Refresh(); // the level changes after the souls are spent, so refresh explicitly
    }

    // The button stays active and selectable even when maxed or unaffordable, so the focus never jumps
    // to another row; TryBuy refuses the purchase and the cost color tells why.
    public void Refresh()
    {
        int level = UpgradeService.GetLevel(definition);
        bool maxed = UpgradeService.IsMaxed(definition);

        levelLabel.text = $"{level}/{definition.maxLevel}";
        effectLabel.text = maxed
            ? $"{definition.FormatBonus(level)} (MAX)"
            : $"{definition.FormatBonus(level)} > {definition.FormatBonus(level + 1)}";
        costLabel.text = maxed ? "MAX" : UpgradeService.GetNextCost(definition).ToString();
        costLabel.color = maxed ? MaxedColor : UpgradeService.CanBuy(definition) ? AffordableColor : UnaffordableColor;
    }
}
