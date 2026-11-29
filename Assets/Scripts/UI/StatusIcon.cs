using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One icon + label next to the target health bar. Pooled by TargetHealthBar.
public class StatusIcon : MonoBehaviour
{
    [SerializeField] private Image image;
    [SerializeField] private TMP_Text label;

    public void Show(Sprite sprite, string text)
    {
        gameObject.SetActive(true);
        image.sprite = sprite;
        image.enabled = sprite != null;   // no art yet: only the label is shown
        if (label.text != text) label.text = text;
    }

    public void Hide() => gameObject.SetActive(false);
}