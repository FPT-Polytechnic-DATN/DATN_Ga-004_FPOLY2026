using System.Collections;
using UnityEngine;

// Quái bụng bự: lại gần người chơi thì đứng lại, phình to rồi phát nổ.
public class ExploderEnemy : EnemyBase
{
    [Header("Phát nổ")]
    public float triggerRange = 2.5f;      // tới gần cỡ này thì bắt đầu kích nổ
    public float fuseTime = 1.2f;          // thời gian chờ trước khi nổ
    public float explosionRadius = 4f;     // đứng trong bán kính này thì mất máu
    public float explosionDamage = 40f;
    public float swellScale = 1.25f;       // phình to bao nhiêu lần trước khi nổ
    public GameObject explosionEffectPrefab;

    private bool fusing;

    protected override void Awake()
    {
        base.Awake();
        attackRange = triggerRange;
    }

    protected override void StartAttack()
    {
        if (fusing || isDead) return;

        base.StartAttack(); // dừng lại, quay mặt về người chơi, chạy animation Attack
        fusing = true;
        StartCoroutine(Fuse());
    }

    // Đang kích nổ thì đứng yên, không đuổi theo nữa
    protected override void CheckVisionAndStates()
    {
        if (fusing)
        {
            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.velocity = Vector3.zero;
            }
            return;
        }

        base.CheckVisionAndStates();
    }

    // Không gây sát thương kiểu cận chiến
    public override void DealDamage()
    {
    }

    private IEnumerator Fuse()
    {
        Vector3 startScale = transform.localScale;
        float t = 0f;

        while (t < fuseTime)
        {
            // Bị bắn chết trước khi nổ thì thôi
            if (isDead)
            {
                transform.localScale = startScale;
                yield break;
            }

            t += Time.deltaTime;
            transform.localScale = startScale * Mathf.Lerp(1f, swellScale, t / fuseTime);
            yield return null;
        }

        Explode();
    }

    private void Explode()
    {
        isDead = true;

        if (player != null &&
            Vector3.Distance(transform.position, player.position) <= explosionRadius)
        {
            PlayerVitality vitality = player.GetComponentInChildren<PlayerVitality>();
            if (vitality != null)
                vitality.TakeDamage(explosionDamage);
        }

        // Hiệu ứng nổ tung: mảnh xác văng ra, máu phun và bắn lên sàn.
        // Sát thương nổ đã tính ở trên nên tắt phần sát thương của ZombieExplosion để không trừ máu 2 lần.
        ZombieExplosion boom = GetComponentInChildren<ZombieExplosion>();
        if (boom != null)
        {
            boom.explosionDamage = 0f;
            boom.ExplodeNow();
        }

        if (explosionEffectPrefab != null)
        {
            GameObject fx = Instantiate(explosionEffectPrefab,
                transform.position + Vector3.up, Quaternion.identity);
            Destroy(fx, 3f);
        }

        Destroy(gameObject);
    }

    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, explosionRadius);
    }
}
