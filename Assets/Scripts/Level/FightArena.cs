using UnityEngine;

// One arena: a trigger that starts the fight, two gates and the enemy's spawn point.
// The left gate closes behind the player when the fight starts (no going back);
// the right gate opens after the enemy is knocked out.
public class FightArena : MonoBehaviour
{
    [SerializeField] private ArenaGate leftGate;
    [SerializeField] private ArenaGate rightGate;
    [SerializeField] private Transform enemySpawnPoint;
    [SerializeField] private Transform cameraCenter;    // the camera locks here during the fight
    [SerializeField] private float width = 18f;         // distance between the two gates

    private FightController fightController;
    private bool fightStarted;

    public int StageIndex { get; private set; }
    public float EnemyMultiplier { get; private set; }
    public float Width => width;
    public Vector3 EnemySpawnPosition => enemySpawnPoint.position;
    public float CameraCenterX => cameraCenter.position.x;

    private void Awake()
    {
        if (leftGate == null || rightGate == null || enemySpawnPoint == null || cameraCenter == null)
        {
            Debug.LogError("FightArena: a gate, the Enemy Spawn Point or the Camera Center is not assigned.", this);
            enabled = false;
        }
    }

    // Called by the LevelBuilder when it places the arena.
    public void Setup(int stageIndex, float enemyMultiplier, FightController controller)
    {
        StageIndex = stageIndex;
        EnemyMultiplier = enemyMultiplier;
        fightController = controller;
    }

    // The trigger is a few units after the left gate - the player is inside when the fight starts.
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!enabled || fightStarted || fightController == null || !other.CompareTag(Tags.Player))
            return;

        fightStarted = fightController.BeginFight(this);
    }

    public void CloseBehindPlayer()
    {
        leftGate.Close();
    }

    public void OpenWayForward()
    {
        rightGate.Open();
    }
}
