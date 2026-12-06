using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class CardButton : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
{
    private const float SelectedScale = 1.1f;   // visual only: the layout does not move
    private const float ScaleSpeed = 14f;

    [SerializeField] private TMP_Text nameLabel;
    [SerializeField] private TMP_Text descriptionLabel;
    [SerializeField] private TMP_Text stackLabel;
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text effectsLabel;
    [SerializeField] private Outline border;
    private Button button;
    private float targetScale = 1f;

    void Awake() => button = GetComponent<Button>();

    void OnEnable()
    {
        targetScale = 1f;
        transform.localScale = Vector3.one;
    }

    // Keyboard / gamepad focus
    public void OnSelect(BaseEventData eventData) => targetScale = SelectedScale;
    public void OnDeselect(BaseEventData eventData) => targetScale = 1f;

    // Mouse: hovering a card gives it the focus
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (button != null && button.IsInteractable()) button.Select();
    }

    // Scale is not part of the layout (Child Scale is off), so the other cards stay where they are
    void Update()
    {
        float current = transform.localScale.x;
        if (Mathf.Approximately(current, targetScale)) return;
        float next = Mathf.Lerp(current, targetScale, 1f - Mathf.Exp(-ScaleSpeed * Time.unscaledDeltaTime));
        if (Mathf.Abs(next - targetScale) < 0.002f) next = targetScale;
        transform.localScale = Vector3.one * next;
    }

    public void Bind(CardDefinition card, System.Action<CardDefinition> onPick)
    {
        if (button == null) button = GetComponent<Button>();

        nameLabel.text = card.displayName;
        nameLabel.color = RarityRules.TextColor(card.rarity);
        if (border != null) border.effectColor = RarityRules.TextColor(card.rarity);
        descriptionLabel.text = card.description;
        if (effectsLabel != null) effectsLabel.text = card.EffectsText();
        
        int owned = RunCards.GetStacks(card);
        stackLabel.text = (card.maxStacks == 1 || owned == 0) ? "" : $"x{owned} > x{owned + 1}";

        if (icon != null)
        {
            icon.sprite = card.icon;
            icon.enabled = card.icon != null;
        }

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => onPick(card));
    }
}