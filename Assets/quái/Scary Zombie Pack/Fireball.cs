using System.Collections.Generic;
using UnityEngine;

// Quả cầu lửa: bay vòng cung, trúng vật cản hoặc người chơi thì nổ.
public class Fireball : MonoBehaviour
{
    public float speed = 8f;              // tốc độ theo phương ngang
    public float gravity = 9.81f;         // càng lớn cung càng cao
    public int damage = 15;
    public float lifeTime = 6f;
    public float radius = 0.25f;
    public float splashRadius = 1.5f;
    public GameObject impactEffectPrefab;

    private Transform owner;
    private Vector3 velocity;
    private bool exploded;

    public void Launch(Vector3 target, Transform ownerTransform, int dmg, float spd)
    {
        owner = ownerTransform;
        damage = dmg;
        speed = spd;

        Vector3 offset = target - transform.position;
        float flat = new Vector2(offset.x, offset.z).magnitude;
        float time = Mathf.Max(flat / Mathf.Max(speed, 0.1f), 0.2f);

        // Vận tốc ban đầu để sau đúng "time" giây thì rơi tới đích
        velocity = offset / time + Vector3.up * (0.5f * gravity * time);

        Destroy(gameObject, lifeTime);
    }

    private void Update()
    {
        if (exploded) return;

        float dt = Time.deltaTime;
        Vector3 move = velocity * dt + Vector3.down * (0.5f * gravity * dt * dt);
        velocity += Vector3.down * (gravity * dt);

        float step = move.magnitude;
        if (step <= 0f) return;
        Vector3 direction = move / step;

        RaycastHit[] hits = Physics.SphereCastAll(
            transform.position, radius, direction, step,
            ~0, QueryTriggerInteraction.Ignore);

        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            Collider col = hit.collider;
            if (col == null) continue;
            if (owner != null && col.transform.IsChildOf(owner)) continue;
            if (col.GetComponentInParent<EnemyBase>() != null) continue;

            Explode(transform.position + direction * hit.distance);
            return;
        }

        transform.position += move;
        transform.rotation = Quaternion.LookRotation(direction);
    }

    private void Explode(Vector3 point)
    {
        exploded = true;

        HashSet<PlayerVitality> damaged = new HashSet<PlayerVitality>();
        foreach (Collider c in Physics.OverlapSphere(point, splashRadius, ~0, QueryTriggerInteraction.Ignore))
        {
            PlayerVitality vitality = c.GetComponentInParent<PlayerVitality>();
            if (vitality != null && damaged.Add(vitality))
                vitality.TakeDamage(damage);
        }

        if (impactEffectPrefab != null)
        {
            GameObject fx = Instantiate(impactEffectPrefab, point, Quaternion.identity);
            Destroy(fx, 3f);
        }

        Destroy(gameObject);
    }
}