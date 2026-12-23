using UnityEngine;

// Where the coins are placed in each coin section.
public enum CoinLayout
{
    Ground,            // Easy - just walk through them
    Air,               // Medium - jump (W) at the right time
    AroundObstacles    // Hard - above crates / under spike bars: grab the coin or play it safe
}

// One stage = the coins before an enemy + the enemy itself.
[System.Serializable]
public class StageSettings
{
    [Tooltip("Enemy health = this multiplier x the player's health when the fight starts")]
    public float enemyHealthMultiplier = 1f;

    [Tooltip("How many coins are placed before this enemy")]
    public int coinsBefore = 7;
}

// All the rules of one difficulty in one asset (Easy, Medium, Hard 5/6/7 minutes).
// The game code reads only from here, so a new difficulty is a new asset - not new code.
[CreateAssetMenu(fileName = "Difficulty", menuName = "Final Project/Difficulty Settings")]
public class DifficultySettings : ScriptableObject
{
    [Header("General")]
    [SerializeField] private string displayName = "Easy";
    [SerializeField] private string saveKey = "Easy";          // key for the best score
    [SerializeField] private int startingHealth = 50;

    [Header("Stages (one per enemy)")]
    [SerializeField] private StageSettings[] stages;

    [Header("Coins")]
    [SerializeField] private CoinLayout coinLayout = CoinLayout.Ground;
    [SerializeField] private int minCoinValue = 5;
    [SerializeField] private int maxCoinValue = 20;
    [SerializeField] private float coinSpacing = 3f;           // distance between coins (units)

    [Header("Fights")]
    [Tooltip("How many enemy punches knock the player out (health at the start of the fight)")]
    [SerializeField] private int enemyHitsToKillPlayer = 4;
    [Tooltip("How many player punches knock out an enemy that has the player's own health (x1)")]
    [SerializeField] private int playerHitsForEqualEnemy = 3;
    [SerializeField] private float enemyAttackCooldown = 2f;   // seconds between enemy attacks
    [SerializeField] private float enemyWarningTime = 0.7f;    // the "!" shows this long before a punch
    [SerializeField] private float enemyMoveSpeed = 2.5f;

    [Header("Coin combo")]
    [Tooltip("Coins collected in a row give bonus health")]
    [SerializeField] private bool coinComboEnabled = true;

    [Header("Enemies")]
    [Tooltip("This level's own enemy types, weak to strong. Empty = the spawner's default types.")]
    [SerializeField] private EnemyTier[] enemyTiers = new EnemyTier[0];

    [Header("Deadly spiked sticks (jump over them - touching one = game over)")]
    [Tooltip("The sticks appear from this enemy number on (1 = from the start, 0 = never)")]
    [SerializeField] private int deadlySticksFromEnemy;
    [Tooltip("Every N-th coin of a section is placed above a stick")]
    [SerializeField] private int deadlyStickEveryCoins = 3;
    [Tooltip("Fixed number of sticks before the first enemies (index 0 = before enemy 1). Empty = none.")]
    [SerializeField] private int[] earlyStickCounts = new int[0];

    [Header("Chasing wall")]
    [SerializeField] private float wallSpeed = 2.5f;
    [SerializeField] private float wallStartDistance = 14f;    // behind the player at the start / after a fight
    [SerializeField] private float wallMaxDistance = 22f;      // never falls further behind than this

    [Header("Time limit (Hard)")]
    [SerializeField] private bool hasTimeLimit;
    [SerializeField] private int timeLimitMinutes = 5;

    public string DisplayName => displayName;
    public string SaveKey => saveKey;
    public int StartingHealth => Mathf.Max(1, startingHealth);
    public int StageCount => stages != null ? stages.Length : 0;
    public CoinLayout CoinLayout => coinLayout;
    public float CoinSpacing => Mathf.Max(1f, coinSpacing);
    public int EnemyHitsToKillPlayer => Mathf.Max(1, enemyHitsToKillPlayer);
    public int PlayerHitsForEqualEnemy => Mathf.Max(1, playerHitsForEqualEnemy);
    public float EnemyAttackCooldown => Mathf.Max(0.2f, enemyAttackCooldown);
    public float EnemyWarningTime => Mathf.Max(0f, enemyWarningTime);
    public float EnemyMoveSpeed => Mathf.Max(0f, enemyMoveSpeed);
    public float WallSpeed => Mathf.Max(0f, wallSpeed);
    public float WallStartDistance => wallStartDistance;
    public float WallMaxDistance => Mathf.Max(wallStartDistance, wallMaxDistance);
    public bool HasTimeLimit => hasTimeLimit;
    public bool CoinComboEnabled => coinComboEnabled;
    public EnemyTier[] EnemyTiers => enemyTiers;
    public int DeadlyStickEveryCoins => Mathf.Max(2, deadlyStickEveryCoins);

    // True when the coins before this stage (0-based) include deadly sticks.
    public bool HasDeadlySticks(int stageIndex)
    {
        return GetEarlyStickCount(stageIndex) > 0 ||
               (deadlySticksFromEnemy > 0 && stageIndex + 1 >= deadlySticksFromEnemy);
    }

    // How many sticks the coins before this stage get by a fixed count (Medium: 1,1,1,2,2), 0 = none / use the regular pattern.
    public int GetEarlyStickCount(int stageIndex)
    {
        if (earlyStickCounts == null || stageIndex < 0 || stageIndex >= earlyStickCounts.Length)
            return 0;

        return Mathf.Max(0, earlyStickCounts[stageIndex]);
    }
    public int TimeLimitMinutes => Mathf.Max(1, timeLimitMinutes);

    // Returns the stage or null when the index is out of range.
    public StageSettings GetStage(int index)
    {
        if (stages == null || index < 0 || index >= stages.Length)
            return null;

        return stages[index];
    }

    // How many enemy punches knock the player out in a fight that starts with this health.
    // The base (Easy 4, Medium 3, Hard 2) grows by 1 for every extra "starting health" the player
    // collected, up to double the base - so collecting coins really helps, but the level stays hard.
    //   Medium (base 3, starting health 150): 210 -> 3 hits, 450 -> 5 hits, 900 -> 6 hits (max)
    public int GetEnemyHitsToKillPlayer(int playerHealth)
    {
        int baseHits = EnemyHitsToKillPlayer;
        int extraHits = Mathf.Max(0, (playerHealth - StartingHealth) / StartingHealth);
        return Mathf.Min(baseHits + extraHits, baseHits * 2);
    }

    // A random coin value between the min and max (both included).
    public int GetRandomCoinValue()
    {
        int min = Mathf.Min(minCoinValue, maxCoinValue);
        int max = Mathf.Max(minCoinValue, maxCoinValue);
        return Random.Range(min, max + 1);
    }

#if UNITY_EDITOR
    // Used only by the editor builder to fill in the assets.
    public void EditorSetup(string newName, string newSaveKey, int health, StageSettings[] newStages,
        CoinLayout layout, int minCoin, int maxCoin, float spacing, int enemyHits, float cooldown,
        float warning, float enemySpeed, float newWallSpeed, float newWallStart, float newWallMax, bool timeLimit, int minutes)
    {
        displayName = newName;
        saveKey = newSaveKey;
        startingHealth = health;
        stages = newStages;
        coinLayout = layout;
        minCoinValue = minCoin;
        maxCoinValue = maxCoin;
        coinSpacing = spacing;
        enemyHitsToKillPlayer = enemyHits;
        playerHitsForEqualEnemy = 3;
        enemyAttackCooldown = cooldown;
        enemyWarningTime = warning;
        enemyMoveSpeed = enemySpeed;
        wallSpeed = newWallSpeed;
        wallStartDistance = newWallStart;
        wallMaxDistance = newWallMax;
        hasTimeLimit = timeLimit;
        timeLimitMinutes = minutes;
    }

    public void EditorSetEarlySticks(int[] counts)
    {
        earlyStickCounts = counts ?? new int[0];
    }

    public void EditorSetEnemyTiers(EnemyTier[] tiers)
    {
        enemyTiers = tiers ?? new EnemyTier[0];
    }

    public void EditorSetCoinCombo(bool enabled)
    {
        coinComboEnabled = enabled;
    }

    public void EditorSetDeadlySticks(int fromEnemy, int everyCoins)
    {
        deadlySticksFromEnemy = fromEnemy;
        deadlyStickEveryCoins = everyCoins;
    }
#endif
}
