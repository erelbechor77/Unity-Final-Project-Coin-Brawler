using UnityEngine;

// Particle Spawner (as shown in class): creates a particle effect prefab, plays it,
// and destroys it after it finished.
public class ParticleSpawner : MonoBehaviour
{
    [SerializeField] private ParticleSystem particlePrefab;

    private void Awake()
    {
        if (particlePrefab == null)
        {
            Debug.LogError("ParticleSpawner: Particle Prefab is not assigned in the Inspector.", this);
            enabled = false;
        }
    }

    // Spawn particles at a specific position
    public void SpawnParticles(Vector3 position)
    {
        if (!enabled)
            return;

        ParticleSystem particles = Instantiate(particlePrefab, position, Quaternion.identity);
        particles.Play();

        // Destroy after the particles' duration + lifetime to avoid cutting it early
        ParticleSystem.MainModule main = particles.main;
        Destroy(particles.gameObject, main.duration + main.startLifetime.constantMax);
    }

    // Overload to spawn at the current transform position
    public void SpawnParticles()
    {
        SpawnParticles(transform.position);
    }
}
