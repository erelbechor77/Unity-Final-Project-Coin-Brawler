using System.Collections;
using UnityEngine;

// The Boss's special attack: every few seconds it raises its hand (Cast animation)
// and a dark spell falls where the player stands. A red mark on the ground shows where -
// move away before it strikes.
public class BossSpecialAttack : MonoBehaviour
{
    [SerializeField] private Enemy enemy;
    [SerializeField] private EnemyAttack attack;
    [SerializeField] private Animator animator;          // on the "Visual" child
    [SerializeField] private SpellStrike spellPrefab;
    [SerializeField] private float timeBetweenSpells = 6f;
    [SerializeField] private float castDuration = 0.9f;  // the boss stands still while casting

    private Transform playerTransform;
    private float spellCooldown;

    private void Awake()
    {
        if (enemy == null || attack == null || animator == null || spellPrefab == null)
        {
            Debug.LogError("BossSpecialAttack: a reference is not assigned in the Inspector.", this);
            enabled = false;
            return;
        }

        spellCooldown = timeBetweenSpells;
    }

    private void Start()
    {
        GameObject player = GameObject.FindGameObjectWithTag(Tags.Player);
        if (player != null)
            playerTransform = player.transform;
    }

    private void Update()
    {
        if (playerTransform == null || !GameManager.IsPlayable() || enemy.Health.IsDead())
            return;

        if (spellCooldown > 0f)
        {
            spellCooldown -= Time.deltaTime;
            return;
        }

        // cast only between attacks, never in the middle of a punch or while hurt
        if (attack.IsCommitted() || enemy.IsHurt)
            return;

        StartCoroutine(CastRoutine());
        spellCooldown = timeBetweenSpells;
    }

    private IEnumerator CastRoutine()
    {
        enemy.SetCasting(true);
        attack.StopAttacking();
        UtilityFunctions.PlayAnimation(animator, AnimationNames.CastState, true);

        SpellStrike spell = Instantiate(spellPrefab, new Vector3(playerTransform.position.x, 0f, 0f), Quaternion.identity);
        spell.Initialize(attack.PunchDamage);

        yield return new WaitForSeconds(castDuration);

        if (!enemy.Health.IsDead())
            enemy.SetCasting(false);
    }
}
