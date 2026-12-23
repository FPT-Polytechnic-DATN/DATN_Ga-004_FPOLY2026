using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Put on a ParticleSystem that has Collision (Send Collision Messages) enabled.
/// Turns some of the particles that hit a surface into blood decals.
/// Added automatically by BloodFX.
/// </summary>
[RequireComponent(typeof(ParticleSystem))]
public class BloodParticleDecal : MonoBehaviour
{
    [Range(0f, 1f)] public float chance = 0.3f;
    public float minSize = 0.15f;
    public float maxSize = 0.6f;

    ParticleSystem ps;
    readonly List<ParticleCollisionEvent> events = new List<ParticleCollisionEvent>();

    void OnParticleCollision(GameObject other)
    {
        // Don't paint blood onto flying gibs.
        if (other.GetComponent<Rigidbody>() != null) return;

        if (ps == null) ps = GetComponent<ParticleSystem>();
        int n = ps.GetCollisionEvents(other, events);
        BloodDecalManager mgr = BloodDecalManager.Instance;
        for (int i = 0; i < n; i++)
        {
            if (Random.value > chance) continue;
            ParticleCollisionEvent e = events[i];
            mgr.Spawn(e.intersection, e.normal, Random.Range(minSize, maxSize), 0.1f);
        }
    }
}
