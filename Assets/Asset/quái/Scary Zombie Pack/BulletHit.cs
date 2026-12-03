using System.Collections.Generic;
using UnityEngine;

// Tự được SimpleShoot gắn vào viên đạn khi bắn, không cần gắn tay vào prefab.
// Mỗi khung hình quét đoạn đường đạn vừa bay qua, nên đạn nhanh cũng không xuyên qua quái,
// và vẫn trúng quái dù collider của quái là Trigger.
public class BulletHit : MonoBehaviour
{
    public float damage = 25f;
    public float radius = 0.05f;
    public bool debugLogs = false;

    private Transform owner;
    private Vector3 lastPosition;
    private bool hasHit;
    private Collider[] ownColliders;

    public void Init(float bulletDamage, bool log, Transform ownerTransform)
    {
        damage = bulletDamage;
        debugLogs = log;
        owner = ownerTransform;
        lastPosition = transform.position;
        ownColliders = GetComponentsInChildren<Collider>();
    }

    private void LateUpdate()
    {
        if (hasHit) return;

        Vector3 current = transform.position;
        Vector3 delta = current - lastPosition;
        float distance = delta.magnitude;

        if (distance > 0.0001f)
        {
            RaycastHit[] hits = Physics.SphereCastAll(
                lastPosition, radius, delta / distance, distance,
                ~0, QueryTriggerInteraction.Collide);

            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (RaycastHit h in hits)
            {
                if (ShouldIgnore(h.collider)) continue;

                EnemyHealth enemy = h.collider.GetComponentInParent<EnemyHealth>();

                // Vùng trigger không phải quái (vùng nhặt súng, vùng phát hiện...) thì bỏ qua
                if (enemy == null && h.collider.isTrigger) continue;

                Hit(h.collider, enemy);
                return;
            }
        }

        lastPosition = current;
    }

    // Dự phòng: nếu sweep bỏ sót thì va chạm vật lý vẫn báo trúng
    private void OnCollisionEnter(Collision collision)
    {
        if (hasHit || ShouldIgnore(collision.collider)) return;
        Hit(collision.collider, collision.collider.GetComponentInParent<EnemyHealth>());
    }

    private bool ShouldIgnore(Collider col)
    {
        if (col == null) return true;
        if (owner != null && col.transform.IsChildOf(owner)) return true;

        if (ownColliders != null)
        {
            foreach (Collider own in ownColliders)
                if (own == col) return true;
        }
        return false;
    }

    private bool quitting;

    private void OnApplicationQuit()
    {
        quitting = true;
    }

    private void OnDestroy()
    {
        // Đạn bị hủy theo thời gian mà chưa trúng gì
        if (debugLogs && !hasHit && !quitting)
            Debug.Log($"[BulletHit] Đạn hết tầm, không trúng gì (vị trí cuối {transform.position})");
    }

    private void Hit(Collider other, EnemyHealth enemy)
    {
        if (hasHit) return;
        hasHit = true;

        if (enemy != null && !enemy.IsDead)
        {
            enemy.TakeDamage(damage);
            if (debugLogs)
                Debug.Log($"[BulletHit] Trúng {enemy.name} (collider '{other.name}'): -{damage} máu");
        }
        else if (debugLogs)
        {
            Debug.Log($"[BulletHit] Trúng '{other.name}' (không có EnemyHealth hoặc quái đã chết)");
        }

        Destroy(gameObject);
    }
}