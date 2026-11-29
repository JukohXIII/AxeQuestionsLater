using UnityEngine;


public enum StatusKind { Burn, Poison }

// One asset per status: everything the game needs to show it. Adding a status effect visual = creating an asset
[CreateAssetMenu(menuName = "Game/Status Definition", fileName = "Status_")]
public class StatusDefinition : ScriptableObject
{
    public StatusKind kind;
    public GameObject visual;
    public Sprite icon;
    [Range(0.2f, 2f)] public float heightRatio = 1f;
}