using UnityEngine;

// Plays the levitation of the station's stones while the player is in range of the station.
[RequireComponent(typeof(UpgradeStation))]
public class StationLevitation : MonoBehaviour
{
    private static readonly int Levitating = Animator.StringToHash("Levitating");

    private UpgradeStation station;
    private Animator[] animators;

    void Awake()
    {
        station = GetComponent<UpgradeStation>();
        animators = GetComponentsInChildren<Animator>();   // the stones, found automatically
    }

    void OnEnable() => station.RangeChanged += OnRangeChanged;
    void OnDisable() => station.RangeChanged -= OnRangeChanged;

    void OnRangeChanged(bool inRange)
    {
        foreach (Animator a in animators) a.SetBool(Levitating, inRange);
    }
}
