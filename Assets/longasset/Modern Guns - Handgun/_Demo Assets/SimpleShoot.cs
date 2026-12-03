using UnityEngine;

[AddComponentMenu("Nokobot/Modern Guns/Simple Shoot")]
public class SimpleShoot : MonoBehaviour
{
    public enum AimDirectionMode
    {
        BarrelForward,
        CameraForward
    }

    [Header("Prefab References")]
    public GameObject bulletPrefab;
    public GameObject casingPrefab;
    public GameObject muzzleFlashPrefab;

    [Header("Location References")]
    public Animator gunAnimator;
    public Transform casingExitLocation;

    [Header("Đầu nòng (tính từ object gốc của súng, KHÔNG phụ thuộc model bị thu nhỏ)")]
    [Tooltip("X = phải, Y = lên, Z = ra trước (mét)")]
    [SerializeField] private Vector3 muzzleOffset = new Vector3(0f, 0f, 0.2f);
    [Tooltip("Nếu vạch đỏ chĩa ra sau thì đặt Y = 180")]
    [SerializeField] private Vector3 muzzleEuler = Vector3.zero;

    [Header("Settings")]
    [SerializeField] private AimDirectionMode aimMode = AimDirectionMode.CameraForward;
    [SerializeField] private float destroyTimer = 3f;
    [SerializeField] private float bulletSpeed = 60f;
    [SerializeField] private float aimRange = 100f;
    [SerializeField] private float ejectPower = 250f;
    [SerializeField] private float fireCooldown = 0.2f;
    [SerializeField] private float bulletScaleMultiplier = 1f;
    [SerializeField] private bool fireDirectlyInTrigger = true;

    [Header("Sát thương")]
    [SerializeField] private float bulletDamage = 25f;   // máu quái mất mỗi viên (quái mặc định 100 máu)

    [Header("Chống đạn xuất phát sau lưng")]
    [SerializeField] private float minSpawnForward = 0.5f;       // đạn phải xuất phát cách nhân vật ít nhất bấy nhiêu mét về phía hồng tâm
    [SerializeField] private float fallbackSpawnHeight = 1.4f;   // độ cao xuất phát khi phải dùng điểm dự phòng (ngang ngực)

    [Header("Đường đạn")]
    [SerializeField] private bool showTrail = true;
    [SerializeField] private float trailTime = 0.12f;      // vệt sáng tồn tại bao lâu (giây), tăng lên cho dài hơn
    [SerializeField] private float trailWidth = 0.03f;     // độ dày ở đầu viên đạn (mét)
    [SerializeField] private Color trailColor = new Color(1f, 0.85f, 0.4f, 1f);

    [Header("Debug")]
    [SerializeField] private bool showDebugRayAndLog = false;
    [SerializeField] private float debugRayLength = 15f;

    [Header("Animation")]
    [SerializeField] private string fireTrigger = "Fire";

    [Header("Crosshair (để trống sẽ tự tìm)")]
    [SerializeField] private Crosshair crosshair;

    private bool isEquipped;
    private float nextFireTime;

    private void Awake()
    {
        EnsureReferences();
    }

    private void EnsureReferences()
    {
        if (casingExitLocation == null)
        {
            Transform foundCasing = FindChildRecursive(transform, "CasingExitLocation");
            if (foundCasing == null)
            {
                foundCasing = FindChildRecursive(transform, "CasingExit");
            }
            if (foundCasing != null)
            {
                casingExitLocation = foundCasing;
            }
        }

        if (gunAnimator == null)
        {
            gunAnimator = GetComponentInChildren<Animator>();
        }
    }

    private Transform FindChildRecursive(Transform parent, string targetName)
    {
        foreach (Transform child in parent)
        {
            if (child.name == targetName)
                return child;

            Transform result = FindChildRecursive(child, targetName);
            if (result != null)
                return result;
        }
        return null;
    }

    public void SetEquipped(bool equipped)
    {
        // Chỉ đổi hồng tâm khi trạng thái thật sự thay đổi
        if (isEquipped == equipped) return;
        isEquipped = equipped;

        if (crosshair == null)
            crosshair = FindAnyObjectByType<Crosshair>();
        if (crosshair != null)
            crosshair.SetWeapon(equipped ? Crosshair.WeaponType.Gun : Crosshair.WeaponType.Melee);
    }

    // Trả về true nếu phát bắn được thực hiện
    public bool TriggerFire()
    {
        if (!isEquipped || Time.time < nextFireTime)
            return false;

        nextFireTime = Time.time + fireCooldown;
        EnsureReferences();

        if (gunAnimator != null)
            gunAnimator.SetTrigger(fireTrigger);

        if (FiresFromCode())
        {
            Fire();
            EjectCasing();
        }

        return true;
    }

    private bool FiresFromCode()
    {
        return fireDirectlyInTrigger || gunAnimator == null;
    }

    // Hai hàm này dành cho Animation Event.
    // Nếu code đã tự bắn thì bỏ qua, tránh ra 2 viên / 2 vỏ đạn.
    public void Shoot()
    {
        if (isEquipped && !FiresFromCode())
            Fire();
    }

    public void CasingRelease()
    {
        if (isEquipped && !FiresFromCode())
            EjectCasing();
    }

    // Điểm bắn và hướng nòng tính từ object gốc (không dùng scale), nên model thu nhỏ 0.001 không ảnh hưởng
    private Quaternion MuzzleRotation => transform.rotation * Quaternion.Euler(muzzleEuler);
    private Vector3 MuzzlePosition => transform.position + transform.rotation * muzzleOffset;
    private Vector3 MuzzleForward => MuzzleRotation * Vector3.forward;

    // Trả về vị trí đạn xuất phát và hướng bay
    private void GetAim(out Vector3 spawnPos, out Vector3 dir)
    {
        spawnPos = MuzzlePosition;

        Camera cam = Camera.main;
        if (aimMode != AimDirectionMode.CameraForward || cam == null)
        {
            dir = MuzzleForward;
            return;
        }

        // Tìm điểm mà hồng tâm (giữa màn hình) đang chỉ vào
        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        Transform owner = GetOwner();

        // Đầu nòng nằm sau lưng nhân vật so với hướng ngắm thì cho đạn xuất phát phía trước ngực
        float ahead = Vector3.Dot(spawnPos - owner.position, ray.direction);
        if (ahead < minSpawnForward)
            spawnPos = owner.position + Vector3.up * fallbackSpawnHeight + ray.direction * minSpawnForward;

        // Bỏ qua mọi thứ nằm giữa camera và nhân vật (tường, vật sát camera, chính nhân vật)
        float startDist = Mathf.Max(0f, Vector3.Dot(owner.position + Vector3.up - ray.origin, ray.direction));
        Vector3 aimOrigin = ray.GetPoint(startDist);
        float nearest = aimRange;

        foreach (RaycastHit hit in Physics.RaycastAll(aimOrigin, ray.direction, aimRange, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform.IsChildOf(owner)) continue; // bỏ qua người chơi và súng
            nearest = Mathf.Min(nearest, hit.distance);
        }

        // Hướng đạn từ điểm xuất phát tới điểm hồng tâm chỉ
        Vector3 toTarget = aimOrigin + ray.direction * nearest - spawnPos;

        // Mục tiêu sát hoặc sau điểm xuất phát thì bắn thẳng theo camera
        dir = Vector3.Dot(toTarget, ray.direction) <= 0f ? ray.direction : toTarget.normalized;
    }

    private Transform GetOwner()
    {
        PlayerMovement player = GetComponentInParent<PlayerMovement>();
        return player != null ? player.transform : transform;
    }

    private void IgnoreOwnerCollision(GameObject projectile)
    {
        Collider[] ownerColliders = GetOwner().GetComponentsInChildren<Collider>();
        foreach (Collider mine in projectile.GetComponentsInChildren<Collider>())
        {
            foreach (Collider other in ownerColliders)
                Physics.IgnoreCollision(mine, other, true);
        }
    }

    private void Fire()
    {
        EnsureReferences();

        GetAim(out Vector3 muzzlePos, out Vector3 shootDir);
        Quaternion shootRot = Quaternion.LookRotation(shootDir);

        if (crosshair != null)
            crosshair.Shoot();

        if (showDebugRayAndLog)
        {
            Debug.DrawRay(muzzlePos, shootDir * debugRayLength, Color.yellow, 3f);
            Camera dbgCam = Camera.main;
            Debug.Log($"[SimpleShoot] Bắn tại {muzzlePos} | dir={shootDir} | mode={aimMode}" +
                      $" | camera='{(dbgCam != null ? dbgCam.name : "KHÔNG CÓ")}' camForward={(dbgCam != null ? dbgCam.transform.forward : Vector3.zero)}" +
                      $" | dot(dir, camForward)={(dbgCam != null ? Vector3.Dot(shootDir, dbgCam.transform.forward) : 0f):F2}" +
                      $" | player={GetOwner().name}");
        }

        if (muzzleFlashPrefab != null)
        {
            // Tia lửa quay theo hướng nòng súng, đạn thì theo hướng ngắm
            GameObject flash = Instantiate(muzzleFlashPrefab, muzzlePos, MuzzleRotation);
            Destroy(flash, destroyTimer);
        }

        if (bulletPrefab == null)
        {
            Debug.LogWarning("[SimpleShoot] Chưa gán Bullet Prefab trên Inspector của súng!");
            return;
        }

        GameObject bullet = Instantiate(bulletPrefab, muzzlePos, shootRot);

        if (!Mathf.Approximately(bulletScaleMultiplier, 1f))
        {
            bullet.transform.localScale *= bulletScaleMultiplier;
        }

        // Đạn phải có collider mới va chạm được với quái
        if (bullet.GetComponentInChildren<Collider>() == null)
        {
            SphereCollider sc = bullet.AddComponent<SphereCollider>();
            sc.radius = 0.05f;
        }

        BulletHit hit = bullet.GetComponent<BulletHit>();
        if (hit == null)
            hit = bullet.AddComponent<BulletHit>();
        hit.Init(bulletDamage, showDebugRayAndLog, GetOwner());

        IgnoreOwnerCollision(bullet);
        if (showTrail)
            AddTrail(bullet);
        Destroy(bullet, destroyTimer);

        Rigidbody bulletRb = bullet.GetComponent<Rigidbody>();
        if (bulletRb != null)
        {
            bulletRb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; // tránh đạn xuyên quái
            bulletRb.linearVelocity = shootDir * bulletSpeed;
        }
        else
        {
            Debug.LogWarning("[SimpleShoot] Bullet Prefab chưa có Rigidbody!");
        }
    }

    // Gắn vệt sáng kéo theo viên đạn, nhỏ dần về đuôi
    private void AddTrail(GameObject bullet)
    {
        // Bù scale của đạn để vệt không bị phóng to hay thu nhỏ theo prefab
        float scale = Mathf.Max(bullet.transform.lossyScale.x, 0.0001f);

        TrailRenderer trail = bullet.GetComponent<TrailRenderer>();
        if (trail == null)
            trail = bullet.AddComponent<TrailRenderer>();

        trail.time = trailTime;
        trail.minVertexDistance = 0.02f;
        trail.alignment = LineAlignment.View;
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        trail.receiveShadows = false;
        trail.widthMultiplier = trailWidth / scale;
        trail.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));

        Shader shader = Shader.Find("Sprites/Default");
        if (shader != null)
            trail.material = new Material(shader);

        Color tail = trailColor;
        tail.a = 0f;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(trailColor, 0f), new GradientColorKey(trailColor, 1f) },
            new[] { new GradientAlphaKey(trailColor.a, 0f), new GradientAlphaKey(0f, 1f) });
        trail.colorGradient = gradient;

        trail.Clear();
    }

    // Chọn súng trong scene sẽ thấy chấm đỏ tại đầu nòng và vạch đỏ chỉ hướng nòng
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawSphere(MuzzlePosition, 0.02f);
        Gizmos.DrawRay(MuzzlePosition, MuzzleForward * 0.3f);
    }

    private void EjectCasing()
    {
        if (casingExitLocation == null || casingPrefab == null)
            return;

        GameObject casing = Instantiate(
            casingPrefab,
            casingExitLocation.position,
            casingExitLocation.rotation
        );

        IgnoreOwnerCollision(casing);

        Rigidbody casingRb = casing.GetComponent<Rigidbody>();

        if (casingRb != null)
        {
            casingRb.AddExplosionForce(
                Random.Range(ejectPower * 0.7f, ejectPower),
                casingExitLocation.position
                - casingExitLocation.right * 0.3f
                - casingExitLocation.up * 0.6f,
                1f
            );

            casingRb.AddTorque(
                new Vector3(
                    0,
                    Random.Range(100f, 500f),
                    Random.Range(100f, 1000f)
                ),
                ForceMode.Impulse
            );
        }

        Destroy(casing, destroyTimer);
    }
}