using UnityEngine;

// What a stage throws at the player: the waves and how many enemies can be alive at once.
// Decoupled from the stage scene (level design + spawn points), so the same stage can be easy early in the run
// and dense late. RunMap picks one per map node, EnemySpawner plays it.
[CreateAssetMenu(fileName = "Enc_", menuName = "Run/Encounter")]
public class EncounterDefinition : ScriptableObject
{
    [Header("Where it can appear")]
    [Tooltip("Map floors it can be picked on (0 = first stage of the run, last floor = boss).")]
    [Min(0)] public int minFloor = 0;
    [Min(0)] public int maxFloor = 4;
    [Tooltip("Relative chance among the encounters valid on the same floor.")]
    [Min(0f)] public float weight = 1f;

    [Header("Content")]
    [Tooltip("Max enemies alive at once. The rest of the wave waits.")]
    [Min(1)] public int maxAlive = 2;
    public Wave[] waves;

    public bool IsValidOn(int floor) => weight > 0f && floor >= minFloor && floor <= maxFloor;
}
