using System.Collections;
using UnityEngine;

// "Hit-stop": the game freezes for a split second when a punch lands, so every hit feels strong.
// Uses real time (Time.timeScale is 0 during the freeze) and never un-pauses a paused game.
public class HitStop : MonoBehaviour
{
    [SerializeField] private float freezeDuration = 0.06f;   // seconds of real time

    private bool isFrozen;

    private void OnEnable()
    {
        Health.AnyDamageTaken += OnDamageTaken;
    }

    private void OnDisable()
    {
        Health.AnyDamageTaken -= OnDamageTaken;
        if (isFrozen)
            Time.timeScale = 1f;
    }

    private void OnDamageTaken(Health health, int amount)
    {
        if (!isFrozen && GameManager.IsPlayable())
            StartCoroutine(FreezeRoutine());
    }

    private IEnumerator FreezeRoutine()
    {
        isFrozen = true;
        Time.timeScale = 0f;
        yield return new WaitForSecondsRealtime(freezeDuration);

        // the game may have been paused or ended during the freeze - only resume a running game
        if (GameManager.IsPlayable() || GameManager.IsGameOver())
            Time.timeScale = 1f;
        isFrozen = false;
    }
}
