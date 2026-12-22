using System.Collections;
using UnityEngine;

// The Boss's spell: a red mark blinks on the ground, then a dark hand strikes from above.
// It hurts the player only during the strike frames, and only once.
public class SpellStrike : MonoBehaviour
{
    [SerializeField] private SpriteRenderer marker;        // red mark on the ground
    [SerializeField] private Collider2D strikeTrigger;     // turned on only during the strike
    [SerializeField] private float strikeStart = 0.6f;     // seconds after spawning
    [SerializeField] private float strikeEnd = 1.25f;
    [SerializeField] private float lifetime = 1.7f;

    private int damage;
    private bool hasHit;

    private void Awake()
    {
        if (marker == null || strikeTrigger == null)
        {
            Debug.LogError("SpellStrike: Marker or Strike Trigger is not assigned in the Inspector.", this);
            enabled = false;
            return;
        }

        strikeTrigger.enabled = false;
    }

    public void Initialize(int spellDamage)
    {
        damage = Mathf.Max(1, spellDamage);
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(SoundEffect.Spell);
        StartCoroutine(StrikeRoutine());
    }

    private IEnumerator StrikeRoutine()
    {
        float elapsed = 0f;
        while (elapsed < strikeStart)
        {
            marker.enabled = Mathf.FloorToInt(elapsed * 10f) % 2 == 0;   // blink
            elapsed += Time.deltaTime;
            yield return null;
        }

        marker.enabled = false;
        strikeTrigger.enabled = true;
        yield return new WaitForSeconds(strikeEnd - strikeStart);
        strikeTrigger.enabled = false;

        yield return new WaitForSeconds(Mathf.Max(0f, lifetime - strikeEnd));
        Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hasHit || !other.CompareTag(Tags.Player))
            return;

        Player player = other.GetComponent<Player>();
        if (player == null)
            return;

        hasHit = true;
        player.TakeHit(damage);
    }
}
