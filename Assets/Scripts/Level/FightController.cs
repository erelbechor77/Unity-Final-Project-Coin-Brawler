using System.Collections;
using UnityEngine;

// Runs the fights: when the player walks into an arena it spawns the enemy with health relative to
// the player's health at that moment, sets the punch damage of both sides, locks the camera,
// and after the knockout opens the way forward (or wins the game after the last enemy).
//   enemy health  = multiplier x player health
//   enemy punch   = player health / hits-to-kill (Easy 4, Medium 3, Hard 2,
//                   +1 hit for every extra "starting health" collected, up to double)
//   player punch  = player health / 3  (an enemy with x1 falls after 3 punches)
public class FightController : MonoBehaviour
{
    public delegate void FightHandler(int stageNumber, int totalStages);

    public event FightHandler FightStarted;
    public event FightHandler FightWon;

    [SerializeField] private Player player;
    [SerializeField] private EnemySpawner enemySpawner;
    [SerializeField] private CameraController cameraController;
    [SerializeField] private ChasingWall chasingWall;
    [SerializeField] private float delayAfterKnockout = 1.2f;   // seconds before the gate opens

    private FightArena currentArena;
    private Enemy currentEnemy;

    public int StagesCleared { get; private set; }
    public int CurrentHitsToKnockout { get; private set; }   // enemy punches the player can take in this fight
    public int CurrentEnemyPunchDamage { get; private set; }
    public int CurrentPlayerPunchDamage { get; private set; }
    public Enemy CurrentEnemy => currentEnemy;
    public bool IsBossFight { get; private set; }
    public int TotalStages { get; private set; }

    private void Awake()
    {
        if (player == null || enemySpawner == null || cameraController == null || chasingWall == null)
        {
            Debug.LogError("FightController: Player, Enemy Spawner, Camera Controller or Chasing Wall is not assigned.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        Enemy.Defeated += OnEnemyDefeated;
    }

    private void OnDisable()
    {
        Enemy.Defeated -= OnEnemyDefeated;
    }

    // Called by the LevelBuilder.
    public void SetTotalStages(int total)
    {
        TotalStages = total;
    }

    // Called by an arena's trigger. Returns false if the fight could not start.
    public bool BeginFight(FightArena arena)
    {
        if (!enabled || currentArena != null || GameManager.Instance == null || !GameManager.IsPlayable())
            return false;

        DifficultySettings difficulty = GameManager.Instance.Difficulty;
        int playerHealth = player.Health.GetCurrentHealth();
        bool isBoss = arena.StageIndex == TotalStages - 1;

        Enemy enemy = enemySpawner.Spawn(arena.EnemySpawnPosition, arena.EnemyMultiplier, isBoss);
        if (enemy == null)
            return false;

        int enemyHealth = Mathf.Max(1, Mathf.RoundToInt(arena.EnemyMultiplier * playerHealth));
        CurrentHitsToKnockout = difficulty.GetEnemyHitsToKillPlayer(playerHealth);
        int enemyDamage = UtilityFunctions.DamagePerHit(playerHealth, CurrentHitsToKnockout);
        CurrentEnemyPunchDamage = enemyDamage;
        IsBossFight = isBoss;
        int playerDamage = UtilityFunctions.DamagePerHit(playerHealth, difficulty.PlayerHitsForEqualEnemy);
        CurrentPlayerPunchDamage = playerDamage;

        enemy.Initialize(enemyHealth, enemyDamage, difficulty.EnemyAttackCooldown, difficulty.EnemyWarningTime, difficulty.EnemyMoveSpeed);
        player.SetPunchDamage(playerDamage);

        currentArena = arena;
        currentEnemy = enemy;
        arena.CloseBehindPlayer();
        cameraController.LockAt(arena.CameraCenterX);
        GameManager.Instance.StartFight();

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(SoundEffect.FightStart);

        Debug.Log($"Fight {arena.StageIndex + 1}: enemy health {enemyHealth} (x{arena.EnemyMultiplier}), " +
                  $"enemy punch {enemyDamage} ({CurrentHitsToKnockout} hits), player punch {playerDamage}");
        FightStarted?.Invoke(arena.StageIndex + 1, TotalStages);
        return true;
    }

    private void OnEnemyDefeated(Enemy enemy)
    {
        if (enemy == currentEnemy)
            StartCoroutine(FinishFight());
    }

    // Waits for the knockout animation, then wins the game or opens the way to the next stage.
    private IEnumerator FinishFight()
    {
        FightArena arena = currentArena;
        currentEnemy = null;
        StagesCleared++;
        FightWon?.Invoke(StagesCleared, TotalStages);

        yield return new WaitForSeconds(delayAfterKnockout);

        if (GameManager.IsGameOver())
            yield break;

        if (StagesCleared >= TotalStages)
        {
            GameManager.Instance.Win();
            yield break;
        }

        arena.OpenWayForward();
        cameraController.Unlock();
        chasingWall.PlaceBehindPlayer();
        currentArena = null;
        GameManager.Instance.EndFight();
    }
}
