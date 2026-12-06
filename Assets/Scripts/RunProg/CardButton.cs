using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class CardButton : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
{
    private const float SelectedScale = 1.1f;   // visual only: the layout does not move
    private const float ScaleSpeed = 14f;
    private static readonly Color BodyNormal = new Color(0.13f, 0.13f, 0.14f);
    private static readonly Color BodySelected = new Color(0.24f, 0.24f, 0.26f);

    [SerializeField] private TMP_Text nameLabel;
    [SerializeField] private TMP_Text descriptionLabel;
    [SerializeField] private TMP_Text stackLabel;
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text effectsLabel;
    [SerializeField] private Image border;      // the frame: a plain Image behind the tinted body, so the button tint doesn't dim it
    [SerializeField] private Image divider;
    [SerializeField] private Image body;        // neutral card background, tinted here instead of by the Button
    private Button button;
    private float targetScale = 1f;

    void Awake() => button = GetComponent<Button>();

    void OnEnable()
    {
        targetScale = 1f;
        transform.localScale = Vector3.one;
        if (body != null) body.color = BodyNormal;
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
        if (body != null) body.color = Color.Lerp(body.color, targetScale > 1f ? BodySelected : BodyNormal, 1f - Mathf.Exp(-ScaleSpeed * Time.unscaledDeltaTime));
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
        Color frame = RarityRules.BorderColor(card.rarity);
        if (border != null) border.color = frame;
        if (divider != null) divider.color = frame;
        descriptionLabel.text = card.description;
        if (effectsLabel != null) effectsLabel.text = card.EffectsText();
        
        int owned = RunCards.GetStacks(card);
        stackLabel.text = (card.maxStacks == 1 || owned == 0) ? "" : $"x{owned} > x{owned + 1}";

        if (icon != null)
        {
            icon.sprite = card.icon;
            icon.enabled = card.icon != null;   // the square slot stays, empty, until the card has an icon
        }

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => onPick(card));
    }
}