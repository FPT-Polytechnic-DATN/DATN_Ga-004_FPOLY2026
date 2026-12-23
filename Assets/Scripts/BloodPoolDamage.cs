using UnityEngine;

/// <summary>
/// Put on the PLAYER. While the player's feet are inside a big blood pool left by an exploding zombie,
/// the player loses health over time. Needs an IDamageable (e.g. PlayerHealth) on the same object or a parent/child.
/// </summary>
public class BloodPoolDamage : MonoBehaviour
{
    public float damagePerSecond = 8f;
    [Tooltip("How often (seconds) the pool is checked.")]
    public float tickInterval = 0.25f;

    [Tooltip("Print enter/leave messages to the Console (turn off when everything works).")]
    public bool debugLog = true;

    public bool InBlood { get; private set; }

    IDamageable target;
    float timer;
    float debugTimer;

    void Awake()
    {
        target = GetComponentInParent<IDamageable>();
        if (target == null) target = GetComponentInChildren<IDamageable>();
        if (target == null)
            Debug.LogWarning("BloodPoolDamage: no IDamageable (health script) found on this object.", this);
        else if (debugLog)
            Debug.Log("[BloodPoolDamage] health target: " + target);
    }

    void Update()
    {
        timer += Time.deltaTime;
        if (timer < tickInterval) return;
        float dt = timer;
        timer = 0f;

        if (debugLog && BloodDecalManager.Instance.HasHazards)
        {
            debugTimer += dt;
            if (debugTimer >= 2f)
            {
                debugTimer = 0f;
                Debug.Log("[BloodPoolDamage] t=" + Time.time.ToString("0.0") + " player at " + transform.position +
                          " | " + BloodDecalManager.Instance.DebugHazards(transform.position));
            }
        }

        bool now = BloodDecalManager.Instance.IsInHazard(transform.position);
        if (debugLog && now != InBlood)
            Debug.Log("[BloodPoolDamage] t=" + Time.time.ToString("0.0") + " " + (now ? "ENTERED" : "LEFT") + " a blood pool");
        InBlood = now;
        if (InBlood && target != null) target.TakeDamage(damagePerSecond * dt);
    }
}
