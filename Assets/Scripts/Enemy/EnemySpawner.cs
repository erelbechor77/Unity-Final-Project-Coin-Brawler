using UnityEngine;

// One enemy type and the highest health multiplier it is used for.
[System.Serializable]
public class EnemyTier
{
    [Tooltip("This type is used for multipliers up to (and including) this value")]
    public float maxMultiplier = 1f;
    public Enemy prefab;
}

// Creates the arena enemies. The type (Prefab Variant) depends on how strong the enemy is:
// Weak below x1, Normal up to x1.5, Strong above - and the last enemy is always the Boss.
public class EnemySpawner : MonoBehaviour
{
    [SerializeField] private EnemyTier[] tiers;     // sorted from weak to strong
    [SerializeField] private Enemy bossPrefab;      // the last enemy of every level

    private void Awake()
    {
        if (!HasValidPrefabs())
            enabled = false;
    }

    // Creates the enemy at the given position and returns it (null when something is missing).
    public Enemy Spawn(Vector3 position, float multiplier, bool isBoss)
    {
        if (!enabled)
            return null;

        Enemy prefab = isBoss && bossPrefab != null ? bossPrefab : GetPrefabFor(multiplier);
        Enemy enemy = Instantiate(prefab, position, Quaternion.identity);
        enemy.name = prefab.name;   // "Enemy_Strong" instead of "Enemy_Strong(Clone)" in the health log
        UtilityFunctions.FaceDirection(enemy.transform, -1f);   // look left, toward the player
        return enemy;
    }

    // The first tier whose max multiplier is not below the given one (or the strongest tier).
    private Enemy GetPrefabFor(float multiplier)
    {
        foreach (EnemyTier tier in tiers)
        {
            if (multiplier <= tier.maxMultiplier)
                return tier.prefab;
        }

        return tiers[tiers.Length - 1].prefab;
    }

    // The array must not be empty, and every entry must have a prefab.
    private bool HasValidPrefabs()
    {
        if (tiers == null || tiers.Length == 0)
        {
            Debug.LogError("EnemySpawner: the Tiers array is empty.", this);
            return false;
        }

        foreach (EnemyTier tier in tiers)
        {
            if (tier == null || tier.prefab == null)
            {
                Debug.LogError("EnemySpawner: every tier must have an Enemy prefab.", this);
                return false;
            }
        }

        if (bossPrefab == null)
            Debug.LogWarning("EnemySpawner: Boss Prefab is not assigned - the last enemy uses a normal tier.", this);

        return true;
    }
}
