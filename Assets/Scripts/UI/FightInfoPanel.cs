using TMPro;
using UnityEngine;
using UnityEngine.UI;

// During a fight: shows who you fight, the enemy's health (bar + numbers),
// how much one enemy hit takes from you and how much your punch takes from it.
public class FightInfoPanel : MonoBehaviour
{
    [SerializeField] private FightController fightController;
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text enemyNameText;
    [SerializeField] private Image enemyHealthFill;          // Filled image
    [SerializeField] private TMP_Text enemyHealthText;
    [SerializeField] private TMP_Text damageText;

    private Health enemyHealth;

    private void Awake()
    {
        if (fightController == null || panel == null || enemyNameText == null || enemyHealthFill == null ||
            enemyHealthText == null || damageText == null)
        {
            Debug.LogError("FightInfoPanel: a reference is not assigned in the Inspector.", this);
            enabled = false;
            return;
        }

        panel.SetActive(false);
    }

    private void OnEnable()
    {
        if (fightController == null)
            return;

        fightController.FightStarted += OnFightStarted;
        fightController.FightWon += OnFightWon;
    }

    private void OnDisable()
    {
        if (fightController != null)
        {
            fightController.FightStarted -= OnFightStarted;
            fightController.FightWon -= OnFightWon;
        }

        StopWatchingEnemy();
    }

    private void Update()
    {
        // hide the panel when the run ends in the middle of a fight
        if (panel.activeSelf && GameManager.IsGameOver())
            panel.SetActive(false);
    }

    private void OnFightStarted(int stageNumber, int totalStages)
    {
        Enemy enemy = fightController.CurrentEnemy;
        if (enemy == null)
            return;

        StopWatchingEnemy();
        enemyHealth = enemy.Health;
        enemyHealth.HealthChanged += OnEnemyHealthChanged;

        enemyNameText.text = stageNumber == totalStages ? $"BOSS: {enemy.DisplayName}" : enemy.DisplayName;
        damageText.text =
            $"Enemy hit: <color=#FF5544>-{fightController.CurrentEnemyPunchDamage}</color> (you can take {fightController.CurrentHitsToKnockout})" +
            $"     Your punch: <color=#66FF77>-{fightController.CurrentPlayerPunchDamage}</color>";
        OnEnemyHealthChanged(enemyHealth.GetCurrentHealth(), enemyHealth.GetMaxHealth());
        panel.SetActive(true);
    }

    private void OnFightWon(int stagesCleared, int totalStages)
    {
        StopWatchingEnemy();
        panel.SetActive(false);
    }

    private void OnEnemyHealthChanged(int current, int max)
    {
        enemyHealthFill.fillAmount = max > 0 ? (float)current / max : 0f;
        enemyHealthText.text = $"{current} / {max}";
    }

    private void StopWatchingEnemy()
    {
        if (enemyHealth != null)
            enemyHealth.HealthChanged -= OnEnemyHealthChanged;
        enemyHealth = null;
    }
}
