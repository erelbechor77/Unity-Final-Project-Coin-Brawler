using UnityEngine;

// One enemy type and the highest health multiplier it is used for.
[System.Serializable]
public class EnemyTier
{
    [Tooltip("This type is used for multipliers up to (and including) this value")]
    public float maxMultiplier = 1f;
    public Enemy prefab;
}

// Creates the arena enemies. The type (Prefab Variant) depends on how strong the enemy is.
// Each difficulty can bring its own types (Medium / Hard); otherwise the default tiers are used
// (Weak below x1, Normal up to x1.5, Strong above). The last enemy is always the Boss.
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
        EnemyTier[] activeTiers = GetActiveTiers();
        foreach (EnemyTier tier in activeTiers)
        {
            if (multiplier <= tier.maxMultiplier)
                return tier.prefab;
        }

        return activeTiers[activeTiers.Length - 1].prefab;
    }

    // The chosen difficulty's own enemy types when it has valid ones, else the default tiers.
    private EnemyTier[] GetActiveTiers()
    {
        DifficultySettings difficulty = GameManager.Instance != null ? GameManager.Instance.Difficulty : null;
        if (difficulty != null && AreValid(difficulty.EnemyTiers))
            return difficulty.EnemyTiers;

        return tiers;
    }

    private static bool AreValid(EnemyTier[] tierList)
    {
        if (tierList == null || tierList.Length == 0)
            return false;

        foreach (EnemyTier tier in tierList)
        {
            if (tier == null || tier.prefab == null)
                return false;
        }

        return true;
    }

    // The array must not be empty, and every entry must have a prefab.
    private bool HasValidPrefabs()
    {
        if (!AreValid(tiers))
        {
            Debug.LogError("EnemySpawner: the Tiers array is empty, or a tier has no Enemy prefab.", this);
            return false;
        }

        if (bossPrefab == null)
            Debug.LogWarning("EnemySpawner: Boss Prefab is not assigned - the last enemy uses a normal tier.", this);

        return true;
    }
}
