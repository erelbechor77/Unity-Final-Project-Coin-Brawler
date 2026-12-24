using UnityEngine;

// Builds the level at the start of the Game scene from the chosen DifficultySettings:
// for every stage a section of coins (and obstacles on Hard), then an arena with an enemy.
// The ground is stretched to the length of the level.
// Runs before the other scripts' Start, so the HUD already sees the starting health and stage count.
[DefaultExecutionOrder(-50)]
public class LevelBuilder : MonoBehaviour
{
    [Header("Scene references")]
    [SerializeField] private Player player;
    [SerializeField] private ChasingWall chasingWall;
    [SerializeField] private FightController fightController;
    [SerializeField] private SpriteRenderer groundRenderer;     // Tiled draw mode
    [SerializeField] private BoxCollider2D groundCollider;
    [SerializeField] private Transform levelRoot;              // parent of everything created here

    [Header("Prefabs")]
    [SerializeField] private Coin coinPrefab;
    [SerializeField] private FightArena arenaPrefab;
    [SerializeField] private GameObject cratePrefab;           // low obstacle - jump over it
    [SerializeField] private GameObject spikeBarPrefab;        // high obstacle - duck under it
    [SerializeField] private GameObject spikeStickPrefab;      // deadly - jump over it, touching = game over
    [SerializeField] private HintTrigger hintPrefab;            // tutorial hint before the first obstacle of each kind

    [Header("Layout (units)")]
    [SerializeField] private float groundThickness = 3f;
    [SerializeField] private float sectionPadding = 4f;        // empty space before the first coin
    private const int HardPatternLength = 5;   // crate, coin, spike bar, coin, coin/stick

    [SerializeField] private float groundCoinHeight = 0.9f;    // Easy
    [SerializeField] private float lowAirCoinHeight = 3.1f;    // Medium - reachable only by jumping
    [SerializeField] private float highAirCoinHeight = 3.6f;
    [SerializeField] private float coinAboveCrateHeight = 3.8f; // Hard - needs a well-timed jump
    [SerializeField] private float coinUnderBarHeight = 0.55f;  // Hard - duck to grab it
    [SerializeField] private float coinAboveStickHeight = 3.5f; // grabbed only by jumping right over the stick
    [SerializeField] private float extraGroundAtEnds = 30f;

    private DifficultySettings difficulty;
    private readonly System.Collections.Generic.HashSet<string> shownHints = new System.Collections.Generic.HashSet<string>();
    private const float HintDistance = 5f;   // the hint appears this far before the obstacle
    private float levelStartX;

    private void Start()
    {
        difficulty = GameManager.Instance != null ? GameManager.Instance.Difficulty : null;
        if (!HasValidReferences())
            return;

        levelStartX = player.transform.position.x;
        player.Health.SetHealth(difficulty.StartingHealth);

        float levelEndX = BuildStages();
        StretchGround(levelStartX - extraGroundAtEnds, levelEndX + extraGroundAtEnds);
        chasingWall.Configure(difficulty.WallSpeed, difficulty.WallStartDistance, difficulty.WallMaxDistance);
    }

    // Null checks on everything the builder needs.
    private bool HasValidReferences()
    {
        bool sceneOk = player != null && chasingWall != null && fightController != null &&
                       groundRenderer != null && groundCollider != null && levelRoot != null;
        bool prefabsOk = coinPrefab != null && arenaPrefab != null && cratePrefab != null && spikeBarPrefab != null &&
                         spikeStickPrefab != null && hintPrefab != null;

        if (!sceneOk || !prefabsOk)
        {
            Debug.LogError("LevelBuilder: a scene reference or a prefab is not assigned in the Inspector.", this);
            return false;
        }

        if (difficulty == null || difficulty.StageCount == 0)
        {
            Debug.LogError("LevelBuilder: no difficulty settings, or the difficulty has no stages.", this);
            return false;
        }

        return true;
    }

    // Places every stage one after the other and returns where the level ends.
    private float BuildStages()
    {
        float x = levelStartX;
        fightController.SetTotalStages(difficulty.StageCount);

        for (int i = 0; i < difficulty.StageCount; i++)
        {
            StageSettings stage = difficulty.GetStage(i);
            if (stage == null)
            {
                Debug.LogError($"LevelBuilder: stage {i + 1} of {difficulty.DisplayName} is empty.", this);
                continue;
            }

            x = BuildCoinSection(x, stage.coinsBefore, difficulty.HasDeadlySticks(i), difficulty.GetEarlyStickCount(i));
            x = BuildArena(x, i, stage.enemyHealthMultiplier);
        }

        return x;
    }

    // Coins (and obstacles) from x onward. Returns the x after the section.
    private float BuildCoinSection(float x, int coinCount, bool withSticks, int fixedStickCount)
    {
        if (coinCount <= 0)
            return x + sectionPadding;   // no coins between these two enemies (Easy 6 -> 7)

        float firstCoinX = x + sectionPadding;
        for (int c = 0; c < coinCount; c++)
        {
            float coinX = firstCoinX + c * difficulty.CoinSpacing;
            if (withSticks && IsStickSpot(c, coinCount, fixedStickCount))
                PlaceStickWithCoin(coinX);
            else
                PlaceCoinGroup(coinX, c);
        }

        return firstCoinX + coinCount * difficulty.CoinSpacing;
    }

    // Which coin sits above a stick: a fixed count spread evenly (Medium enemies 1-5),
    // otherwise every N-th coin (Medium) or the last slot of the obstacle pattern (Hard).
    private bool IsStickSpot(int indexInSection, int coinCount, int fixedStickCount)
    {
        if (fixedStickCount > 0)
            return IsEvenlySpreadSpot(indexInSection, coinCount, fixedStickCount);

        if (difficulty.CoinLayout == CoinLayout.AroundObstacles)
            return indexInSection % HardPatternLength == HardPatternLength - 1;

        return indexInSection % difficulty.DeadlyStickEveryCoins == difficulty.DeadlyStickEveryCoins - 1;
    }

    // 1 stick of 10 coins -> coin 5, 2 sticks -> coins 3 and 6, ...
    private static bool IsEvenlySpreadSpot(int index, int count, int spots)
    {
        for (int k = 1; k <= spots; k++)
        {
            if (index == Mathf.RoundToInt(k * count / (float)(spots + 1)))
                return true;
        }

        return false;
    }

    private void PlaceStickWithCoin(float x)
    {
        PlaceHintOnce(x, "SPIKED STICK!  Jump right over it - touching it = Game Over");
        Spawn(spikeStickPrefab, x);
        SpawnCoin(x, coinAboveStickHeight);
    }

    // One coin, placed according to the difficulty's layout.
    private void PlaceCoinGroup(float x, int indexInSection)
    {
        switch (difficulty.CoinLayout)
        {
            case CoinLayout.Ground:
                SpawnCoin(x, groundCoinHeight);
                break;

            case CoinLayout.Air:
                PlaceHintOnce(x, "W - Jump to grab the coins in the air!");
                SpawnCoin(x, GetMediumCoinHeight(indexInSection));
                break;

            case CoinLayout.AroundObstacles:
                PlaceObstacleWithCoin(x, indexInSection);
                break;
        }
    }

    // Medium: every third coin lies on the floor, the rest float (low / high).
    private float GetMediumCoinHeight(int indexInSection)
    {
        if (indexInSection % 3 == 0)
            return groundCoinHeight;

        return indexInSection % 2 == 0 ? lowAirCoinHeight : highAirCoinHeight;
    }

    // Hard: crate, free coin, spike bar, free coin, free coin (a stick from the 5th enemy).
    // After the spike bar there are always two free spaces, so there is time to stand up before the next jump.
    private void PlaceObstacleWithCoin(float x, int indexInSection)
    {
        switch (indexInSection % HardPatternLength)
        {
            case 0:
                PlaceHintOnce(x, "W - Jump over the crate");
                Spawn(cratePrefab, x);
                SpawnCoin(x, coinAboveCrateHeight);
                break;
            case 2:
                PlaceHintOnce(x, "Hold S - Duck under the spike bar!");
                Spawn(spikeBarPrefab, x);
                SpawnCoin(x, coinUnderBarHeight);
                break;
            default:
                SpawnCoin(x, lowAirCoinHeight);
                break;
        }
    }

    // Places a tutorial hint before the first obstacle of each kind (once per level).
    private void PlaceHintOnce(float obstacleX, string message)
    {
        if (!shownHints.Add(message))
            return;

        HintTrigger hint = Instantiate(hintPrefab, new Vector3(obstacleX - HintDistance, 0f, 0f), Quaternion.identity, levelRoot);
        hint.Setup(message);
    }

    private void SpawnCoin(float x, float height)
    {
        Coin coin = Instantiate(coinPrefab, new Vector3(x, height, 0f), Quaternion.identity, levelRoot);
        coin.Initialize(difficulty.GetRandomCoinValue());
    }

    private void Spawn(GameObject prefab, float x)
    {
        Instantiate(prefab, new Vector3(x, 0f, 0f), Quaternion.identity, levelRoot);
    }

    // Places an arena that starts at x. Returns the x after it.
    private float BuildArena(float x, int stageIndex, float multiplier)
    {
        PlaceHintOnce(x + 3f, "ARENA!  Left Mouse - Punch.  Watch the \"!\" and jump away");
        FightArena arena = Instantiate(arenaPrefab, new Vector3(x, 0f, 0f), Quaternion.identity, levelRoot);
        arena.name = $"Arena_{stageIndex + 1}";
        arena.Setup(stageIndex, multiplier, fightController);
        return x + arena.Width;
    }

    // The ground's top is at y = 0; the sprite is tiled along the whole level.
    private void StretchGround(float fromX, float toX)
    {
        float width = toX - fromX;
        groundRenderer.transform.position = new Vector3((fromX + toX) / 2f, -groundThickness / 2f, 0f);
        groundRenderer.size = new Vector2(width, groundThickness);
        groundCollider.size = new Vector2(width, groundThickness);
        groundCollider.offset = Vector2.zero;
    }
}
