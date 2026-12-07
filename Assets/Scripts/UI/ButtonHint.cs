using UnityEngine;
using UnityEngine.UI;

public class ButtonHint : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private Sprite keyboard;
    [SerializeField] private Sprite xbox;
    [SerializeField] private Sprite playstation;

    void OnEnable()
    {
        InputDeviceTracker.Changed += Refresh;
        Refresh();
    }

    void OnDisable() => InputDeviceTracker.Changed -= Refresh;

    void Refresh()
    {
        icon.sprite = InputDeviceTracker.Current switch
        {
            ControlFamily.Xbox => xbox,
            ControlFamily.PlayStation => playstation,
            _ => keyboard,
        };
    }
}