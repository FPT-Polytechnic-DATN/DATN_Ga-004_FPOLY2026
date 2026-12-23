using UnityEngine;

/// <summary>
/// Added to every flying body-part chunk: leaves a blood smear where it slams into a surface,
/// and shrinks away then destroys itself after <see cref="lifetime"/> seconds.
/// </summary>
public class GibBlood : MonoBehaviour
{
    [Tooltip("Seconds before the chunk shrinks away. 0 = never.")]
    public float lifetime = 25f;
    public int maxSplats = 6;
    public float minImpactSpeed = 2f;

    float age;
    int splats;
    float nextAllowed;
    Vector3 baseScale;

    void Awake()
    {
        baseScale = transform.localScale;
    }

    void Update()
    {
        if (lifetime <= 0f) return;
        age += Time.deltaTime;
        const float fade = 2f;
        if (age >= lifetime)
        {
            Destroy(gameObject);
            return;
        }
        if (age > lifetime - fade)
            transform.localScale = baseScale * Mathf.Clamp01((lifetime - age) / fade);
    }

    void OnCollisionEnter(Collision c)
    {
        if (splats >= maxSplats || Time.time < nextAllowed) return;
        if (c.rigidbody != null) return; // only splat on static geometry (floor, walls)

        float speed = c.relativeVelocity.magnitude;
        if (speed < minImpactSpeed) return;

        ContactPoint cp = c.GetContact(0);
        splats++;
        nextAllowed = Time.time + 0.1f;
        BloodDecalManager.Instance.Spawn(cp.point, cp.normal, Mathf.Clamp(0.25f + speed * 0.05f, 0.25f, 0.9f), 0.12f);
    }
}
