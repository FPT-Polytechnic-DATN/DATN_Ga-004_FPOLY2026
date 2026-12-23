using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// ============================================================================================
// Quái ném cầu lửa - MỘT FILE DUY NHẤT, đầy đủ chức năng:
//   - Thấy người chơi trong tầm thì đứng lại, quay mặt, ném cầu lửa từ tay phải.
//   - Người chơi nấp sau tường thì KHÔNG ném, quái tiếp tục di chuyển cho tới khi nhìn thấy.
//   - Cầu lửa bay thẳng, trúng thì gây sát thương (có vùng nổ nhỏ) và thiêu cháy người chơi.
//     Vùng nổ không xuyên qua tường.
//   - Cháy: mất máu theo từng nhịp trong vài giây (mặc định 5 giây) rồi tự tắt. Bị trúng lại thì tính lại giờ.
//   - Mọi hiệu ứng lửa / ánh sáng đều tạo bằng code, không cần prefab hay asset nào.
// Yêu cầu: EnemyBase và PlayerVitality (script máu người chơi) có sẵn trong dự án của bạn.
// Tường phải có Collider (không phải Is Trigger) và không nằm ở layer Ignore Raycast.
// Dùng thay cho script quái cận chiến (cùng kế thừa EnemyBase).
// Animator cần có: tham số Float "Speed", state "throw" ở Base Layer (chữ thường),
//                  state "walk", và mũi tên throw -> walk (Has Exit Time, Exit Time = 0.77).
// ============================================================================================
public class FireballEnemy : EnemyBase
{
    [Header("Ném cầu lửa")]
    public float throwRange = 12f;         // trong tầm này thì bắt đầu ném
    public float throwDelay = 0.9f;        // chờ bao lâu sau khi bắt đầu animation ném thì cầu lửa rời tay
    public float minThrowInterval = 2.2f;  // khoảng cách tối thiểu giữa 2 lần ném
    [Tooltip("Vị trí cầu lửa bay ra. Để trống = tự tìm xương tay phải (hand_r / RightHand).")]
    public Transform throwPoint;
    [Tooltip("Ngắm vào độ cao này so với chân người chơi.")]
    public float aimHeight = 1f;
    public AudioClip throwSound;

    [Header("Cầu lửa")]
    public float fireballSpeed = 12f;
    public float fireballRadius = 0.3f;
    public float impactDamage = 15f;       // sát thương lúc trúng
    public float splashRadius = 1.5f;      // vùng nổ quanh điểm trúng
    [Tooltip("Cầu lửa va chạm với layer nào (cũng là các layer che tầm nhìn). Mặc định: tất cả trừ Ignore Raycast.")]
    public LayerMask fireballHitMask = ~(1 << 2);

    [Header("Cháy")]
    public float burnDuration = 5f;        // cháy bao nhiêu giây
    public float burnDamagePerSecond = 5f; // mất bao nhiêu máu mỗi giây khi cháy
    public float burnTickInterval = 0.5f;  // cứ mỗi bao nhiêu giây thì trừ máu một lần

    private float lastThrowTime = -999f;
    private float defaultStoppingDistance = -1f;
    private Animator throwAnimator;
    private NavMeshAgent throwAgent;

    private Vector3 EyePosition
    {
        get { return transform.position + Vector3.up * eyeHeight; }
    }

    // ------------------------------------------------------------------------------------
    // Hành vi của quái
    // ------------------------------------------------------------------------------------
    protected override void Awake()
    {
        base.Awake();
        attackRange = throwRange;
        if (throwPoint == null) throwPoint = FindThrowPoint();

        throwAnimator = GetComponentInChildren<Animator>();
        throwAgent = GetComponent<NavMeshAgent>();
        // Cập nhật tốc độ cho Animator 10 lần/giây (không đụng tới Update() của EnemyBase).
        InvokeRepeating(nameof(UpdateAnimSpeed), 0f, 0.1f);
        InvokeRepeating(nameof(UpdateSight), 0f, 0.1f);
    }

    // Tốc độ di chuyển quyết định quái đang đi hay chạy.
    private void UpdateAnimSpeed()
    {
        if (throwAnimator == null || throwAgent == null) return;
        throwAnimator.SetFloat("Speed", throwAgent.velocity.magnitude);
    }

    // Không nhìn thấy người chơi thì đặt tầm đánh = 0, để EnemyBase tiếp tục đuổi (đi vòng qua tường).
    private void UpdateSight()
    {
        if (isDead || player == null) return;
        if (Time.time - lastThrowTime < throwDelay) return; // đang vung tay thì đứng yên cho xong

        bool canSee = CanThrowAtPlayer();
        attackRange = canSee ? throwRange : 0f;

        if (throwAgent != null)
        {
            if (defaultStoppingDistance < 0f) defaultStoppingDistance = throwAgent.stoppingDistance;
            throwAgent.stoppingDistance = canSee ? defaultStoppingDistance : 0.5f;
        }
    }

    private bool CanThrowAtPlayer()
    {
        if (player == null) return false;
        Vector3 target = player.position + Vector3.up * aimHeight;
        // Quét bằng quả cầu to bằng cầu lửa: thấy nhưng cầu lửa sẽ vướng mép tường thì cũng không ném.
        return IsPathClear(EyePosition, target, fireballRadius, fireballHitMask, transform, player);
    }

    protected override void StartAttack()
    {
        if (isDead || !CanThrowAtPlayer()) return;

        base.StartAttack(); // dừng lại, quay mặt về người chơi

        if (Time.time - lastThrowTime < minThrowInterval) return;
        lastThrowTime = Time.time;

        // Chạy animation ném từ đầu.
        if (throwAnimator != null) throwAnimator.CrossFadeInFixedTime("throw", 0.1f, 0, 0f);

        StartCoroutine(ThrowRoutine());
    }

    // Không đánh cận chiến, chỉ ném lửa.
    public override void DealDamage()
    {
    }

    private IEnumerator ThrowRoutine()
    {
        yield return new WaitForSeconds(throwDelay);

        if (isDead || player == null) yield break;

        // Người chơi kịp nấp trong lúc quái đang vung tay thì hủy cú ném.
        if (!CanThrowAtPlayer())
        {
            if (throwAnimator != null) throwAnimator.CrossFadeInFixedTime("walk", 0.2f, 0);
            yield break;
        }

        LaunchFireball();
    }

    private void LaunchFireball()
    {
        Vector3 origin = throwPoint != null ? throwPoint.position : EyePosition;
        Vector3 target = player.position + Vector3.up * aimHeight;

        // Tay thò xuyên tường hoặc đường bay từ tay bị vướng thì cho cầu lửa bay ra từ ngang mắt.
        if (!IsPathClear(EyePosition, origin, 0f, fireballHitMask, transform, player) ||
            !IsPathClear(origin, target, fireballRadius, fireballHitMask, transform, player))
            origin = EyePosition;

        Vector3 dir = target - origin;
        if (dir.sqrMagnitude < 0.01f) dir = transform.forward;
        dir.Normalize();

        // Gói toàn bộ thông số vào một object riêng để cầu lửa vẫn bay tiếp dù quái bị hủy giữa chừng.
        var shot = new Shot
        {
            owner = transform,
            target = player,
            speed = fireballSpeed,
            radius = fireballRadius,
            maxDistance = throwRange * 2f,
            impactDamage = impactDamage,
            splashRadius = splashRadius,
            burnDuration = burnDuration,
            burnDps = burnDamagePerSecond,
            burnTick = burnTickInterval,
            hitMask = fireballHitMask,
        };

        GameObject ball = Fx.CreateFireball(origin);
        Destroy(ball, 10f); // chốt an toàn: không bao giờ để cầu lửa kẹt lại trong scene

        // Chạy trên script máu của người chơi (luôn còn sống) thay vì trên quái,
        // nên quái chết hoặc bị hủy ngay sau khi ném thì cầu lửa vẫn bay.
        PlayerVitality vit = player.GetComponentInChildren<PlayerVitality>();
        MonoBehaviour host = vit != null ? (MonoBehaviour)vit : this;
        host.StartCoroutine(FireballFlight(ball, dir, shot));

        if (throwSound != null) AudioSource.PlayClipAtPoint(throwSound, origin);
    }

    // Tìm tay phải: ưu tiên Humanoid Avatar, không có thì tìm theo tên xương.
    private Transform FindThrowPoint()
    {
        Animator anim = GetComponentInChildren<Animator>();
        if (anim != null && anim.isHuman)
        {
            Transform hand = anim.GetBoneTransform(HumanBodyBones.RightHand);
            if (hand != null) return hand;
        }

        string[] endings = { "hand_r", "hand.r", "righthand", "right_hand", "r_hand" };
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            string n = t.name.ToLowerInvariant();
            foreach (string e in endings)
                if (n.EndsWith(e)) return t;
        }
        return null;
    }

    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();
        Gizmos.color = new Color(1f, 0.5f, 0.1f);
        Gizmos.DrawWireSphere(transform.position, throwRange);

        // Khi đang chơi: đường xanh = nhìn thấy, đường đỏ = bị che.
        if (Application.isPlaying && player != null)
        {
            Gizmos.color = CanThrowAtPlayer() ? Color.green : Color.red;
            Gizmos.DrawLine(EyePosition, player.position + Vector3.up * aimHeight);
        }
    }

    // ------------------------------------------------------------------------------------
    // Kiểm tra vật cản
    // ------------------------------------------------------------------------------------
    private static readonly RaycastHit[] sightBuffer = new RaycastHit[32];

    // true = từ "from" tới "to" không có gì chắn trước người chơi. radius > 0 thì quét bằng quả cầu.
    private static bool IsPathClear(Vector3 from, Vector3 to, float radius, LayerMask mask,
                                    Transform owner, Transform target)
    {
        Vector3 delta = to - from;
        float distance = delta.magnitude;
        if (distance < 0.01f) return true;
        Vector3 dir = delta / distance;

        int n = radius > 0f
            ? Physics.SphereCastNonAlloc(from, radius, dir, sightBuffer, distance, mask, QueryTriggerInteraction.Ignore)
            : Physics.RaycastNonAlloc(from, dir, sightBuffer, distance, mask, QueryTriggerInteraction.Ignore);

        float nearestWall = float.MaxValue;
        float nearestTarget = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            Collider c = sightBuffer[i].collider;
            if (owner != null && c.transform.IsChildOf(owner)) continue; // bỏ qua chính quái

            bool isTarget = (target != null && c.transform.IsChildOf(target)) ||
                            c.GetComponentInParent<PlayerVitality>() != null;
            if (isTarget) nearestTarget = Mathf.Min(nearestTarget, sightBuffer[i].distance);
            else nearestWall = Mathf.Min(nearestWall, sightBuffer[i].distance);
        }

        return nearestWall == float.MaxValue || nearestTarget < nearestWall;
    }

    // ------------------------------------------------------------------------------------
    // Cầu lửa bay, va chạm, gây sát thương
    // (các hàm bên dưới là static, không phụ thuộc vào quái nên chạy tiếp khi quái đã bị hủy)
    // ------------------------------------------------------------------------------------
    private class Shot
    {
        public Transform owner, target;
        public float speed, radius, maxDistance;
        public float impactDamage, splashRadius;
        public float burnDuration, burnDps, burnTick;
        public LayerMask hitMask;
    }

    private static IEnumerator FireballFlight(GameObject ball, Vector3 dir, Shot s)
    {
        Light glow = ball.GetComponentInChildren<Light>();
        float baseIntensity = glow != null ? glow.intensity : 0f;
        var buffer = new RaycastHit[16];
        float traveled = 0f;
        float age = 0f;

        while (ball != null)
        {
            float dt = Time.deltaTime;
            age += dt;
            float step = s.speed * dt;

            if (glow != null)
                glow.intensity = baseIntensity * (0.8f + 0.4f * Mathf.PerlinNoise(Time.time * 20f, 0.3f));

            // Quét một quả cầu dọc đường đi của frame này để cầu lửa nhanh cũng không xuyên qua vật mỏng.
            int n = Physics.SphereCastNonAlloc(ball.transform.position, s.radius, dir, buffer, step,
                                               s.hitMask, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            Vector3 hitPoint = Vector3.zero;
            bool hit = false;
            for (int i = 0; i < n; i++)
            {
                RaycastHit h = buffer[i];
                if (s.owner != null && h.collider.transform.IsChildOf(s.owner)) continue; // bỏ qua chính quái
                if (h.distance < best)
                {
                    best = h.distance;
                    hitPoint = h.distance <= 0f ? ball.transform.position : h.point; // distance 0 = đang chồng lên vật thể
                    hit = true;
                }
            }

            if (hit)
            {
                // Tâm vụ nổ nằm ngay trước mặt vật bị trúng, dùng để kiểm tra tường che.
                Vector3 center = ball.transform.position + dir * Mathf.Max(0f, best - 0.02f);
                FireballImpact(ball, hitPoint, center, s);
                yield break;
            }

            ball.transform.position += dir * step;
            traveled += step;
            if (traveled >= s.maxDistance || age >= 6f)
            {
                FireballImpact(ball, ball.transform.position, ball.transform.position, s);
                yield break;
            }

            yield return null;
        }
    }

    private static void FireballImpact(GameObject ball, Vector3 point, Vector3 center, Shot s)
    {
        Collider[] cols = Physics.OverlapSphere(point, Mathf.Max(s.splashRadius, s.radius), s.hitMask,
                                                QueryTriggerInteraction.Ignore);
        var done = new HashSet<PlayerVitality>();
        foreach (Collider c in cols)
        {
            if (s.owner != null && c.transform.IsChildOf(s.owner)) continue;

            // Chỉ xét collider của người chơi (tránh tường chung object cha với player bị tính là player).
            bool isPlayer = (s.target != null && c.transform.IsChildOf(s.target)) ||
                            c.GetComponentInParent<PlayerVitality>() != null;
            if (!isPlayer) continue;

            PlayerVitality v = FindVitality(c);
            if (v == null || done.Contains(v)) continue; // mỗi nạn nhân chỉ trúng một lần

            // Có tường chắn giữa vụ nổ và người chơi thì không mất máu.
            if (!IsPathClear(center, c.bounds.center, 0f, s.hitMask, s.owner, s.target)) continue;

            done.Add(v);
            v.TakeDamage(s.impactDamage);
            IgniteTarget(v, c.transform, s);
        }

        Fx.ImpactBurst(point, 1f);
        if (ball != null) Object.Destroy(ball);
    }

    private static PlayerVitality FindVitality(Component c)
    {
        PlayerVitality v = c.GetComponentInParent<PlayerVitality>();
        if (v == null) v = c.transform.root.GetComponentInChildren<PlayerVitality>();
        return v;
    }

    // ------------------------------------------------------------------------------------
    // Cháy
    // ------------------------------------------------------------------------------------
    private class BurnState
    {
        public float endTime;
        public float dps;
    }

    private static readonly Dictionary<PlayerVitality, BurnState> burning = new Dictionary<PlayerVitality, BurnState>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        burning.Clear();
    }

    // Đang cháy mà bị trúng tiếp thì chỉ tính lại giờ (không cộng dồn, không tạo thêm lửa).
    private static void IgniteTarget(PlayerVitality v, Transform body, Shot s)
    {
        BurnState st;
        if (burning.TryGetValue(v, out st) && st != null)
        {
            st.endTime = Time.time + s.burnDuration;
            st.dps = Mathf.Max(st.dps, s.burnDps);
            return;
        }

        st = new BurnState { endTime = Time.time + s.burnDuration, dps = s.burnDps };
        burning[v] = st;
        v.StartCoroutine(BurnRoutine(v, body, st, s.burnTick));
    }

    private static IEnumerator BurnRoutine(PlayerVitality v, Transform body, BurnState st, float tick)
    {
        tick = Mathf.Max(0.05f, tick);

        // Lửa bám theo người, đặt ở ngang ngực.
        float h = 1f;
        var cc = body.GetComponent<CharacterController>();
        if (cc != null) h = cc.center.y;

        var fx = new GameObject("BurnFX");
        fx.transform.SetParent(body, false);
        fx.transform.localPosition = new Vector3(0f, h, 0f);

        ParticleSystem[] systems =
        {
            Fx.Flames(fx.transform, Vector3.zero, 1.6f, 35f),
            Fx.Sparks(fx.transform, Vector3.zero, 1.2f, 12f),
        };
        Light light = Fx.CreateLight(fx.transform, Vector3.zero, 5f, 1.6f);
        float baseIntensity = light.intensity;

        float nextTick = Time.time; // nhịp đầu tiên trừ ngay, nên tổng sát thương = dps x thời gian cháy
        while (Time.time < st.endTime && v != null)
        {
            if (Time.time >= nextTick)
            {
                nextTick += tick;
                v.TakeDamage(st.dps * tick);
            }
            if (light != null)
                light.intensity = baseIntensity * (0.8f + 0.4f * Mathf.PerlinNoise(Time.time * 18f, 0.5f));
            yield return null;
        }

        // Hết cháy: ngừng sinh lửa, để ngọn lửa cuối tàn dần rồi xóa.
        foreach (var ps in systems) if (ps != null) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        if (light != null) light.enabled = false;
        Object.Destroy(fx, 2f);
        burning.Remove(v);
    }

    // ------------------------------------------------------------------------------------
    // Hiệu ứng lửa tạo bằng code (dùng shader "Sprites/Default" nên chạy trên Built-in, URP, HDRP)
    // ------------------------------------------------------------------------------------
    private static class Fx
    {
        static Material material;
        static Texture2D softTexture;

        static Texture2D SoftTexture
        {
            get
            {
                if (softTexture == null)
                {
                    const int S = 32;
                    softTexture = new Texture2D(S, S, TextureFormat.RGBA32, true);
                    var px = new Color[S * S];
                    for (int y = 0; y < S; y++)
                    {
                        for (int x = 0; x < S; x++)
                        {
                            float dx = (x + 0.5f) / S * 2f - 1f;
                            float dy = (y + 0.5f) / S * 2f - 1f;
                            float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                            a = a * a * (3f - 2f * a);
                            px[y * S + x] = new Color(1f, 1f, 1f, a);
                        }
                    }
                    softTexture.SetPixels(px);
                    softTexture.wrapMode = TextureWrapMode.Clamp;
                    softTexture.Apply(true);
                }
                return softTexture;
            }
        }

        static Material Mat
        {
            get
            {
                if (material == null)
                {
                    Shader s = Shader.Find("Sprites/Default");
                    if (s == null) s = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                    if (s == null) s = Shader.Find("Particles/Standard Unlit");
                    material = new Material(s);
                    material.mainTexture = SoftTexture;
                }
                return material;
            }
        }

        static ParticleSystem NewSystem(string name, Transform parent, Vector3 pos)
        {
            var go = new GameObject(name);
            if (parent != null)
            {
                go.transform.SetParent(parent, false);
                go.transform.localPosition = pos;
            }
            else
            {
                go.transform.position = pos;
            }
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); // phải dừng trước khi đổi duration
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Mat;
            return ps;
        }

        static Gradient FireGradient()
        {
            var g = new Gradient();
            g.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.95f, 0.55f), 0f),
                    new GradientColorKey(new Color(1f, 0.45f, 0.08f), 0.4f),
                    new GradientColorKey(new Color(0.35f, 0.08f, 0.03f), 1f),
                },
                new[]
                {
                    new GradientAlphaKey(0.9f, 0f),
                    new GradientAlphaKey(0.6f, 0.7f),
                    new GradientAlphaKey(0f, 1f),
                });
            return g;
        }

        // Quả cầu lửa: ngọn lửa + tàn lửa + ánh sáng.
        public static GameObject CreateFireball(Vector3 position)
        {
            var go = new GameObject("Fireball");
            go.transform.position = position;
            Flames(go.transform, Vector3.zero, 1.3f, 70f);
            Sparks(go.transform, Vector3.zero, 1f, 20f);
            CreateLight(go.transform, Vector3.zero, 6f, 2.5f);
            return go;
        }

        // Ngọn lửa lặp liên tục, mô phỏng trong không gian world nên để lại vệt khi di chuyển.
        public static ParticleSystem Flames(Transform parent, Vector3 localPos, float scale, float rate)
        {
            ParticleSystem ps = NewSystem("Flames", parent, localPos);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f * scale, 1.2f * scale);
            main.startSize = new ParticleSystem.MinMaxCurve(0.3f * scale, 0.6f * scale);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.gravityModifier = -0.3f; // lửa bốc lên
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 300;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = rate;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.15f * scale;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.1f)));

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = FireGradient();

            ps.Play();
            return ps;
        }

        // Tàn lửa nhỏ.
        public static ParticleSystem Sparks(Transform parent, Vector3 localPos, float scale, float rate)
        {
            ParticleSystem ps = NewSystem("Sparks", parent, localPos);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f * scale, 2.5f * scale);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f * scale, 0.07f * scale);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.8f, 0.3f, 1f), new Color(1f, 0.45f, 0.1f, 1f));
            main.gravityModifier = -0.15f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 100;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = rate;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.2f * scale;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            ps.Play();
            return ps;
        }

        // Vụ nổ lửa lúc cầu lửa trúng: bùng lửa + tàn lửa + chớp sáng, tự dọn dẹp.
        public static void ImpactBurst(Vector3 position, float scale)
        {
            ParticleSystem ps = NewSystem("FireImpact", null, position);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.4f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f * scale, 6f * scale);
            main.startSize = new ParticleSystem.MinMaxCurve(0.3f * scale, 0.7f * scale);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.gravityModifier = -0.2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 100;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)40) });

            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 0.2f * scale;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.1f)));

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = FireGradient();
            ps.Play();

            ParticleSystem sp = NewSystem("FireSparks", null, position);
            var sm = sp.main;
            sm.loop = false;
            sm.playOnAwake = false;
            sm.duration = 0.3f;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.2f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(3f * scale, 9f * scale);
            sm.startSize = new ParticleSystem.MinMaxCurve(0.03f * scale, 0.08f * scale);
            sm.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.35f, 1f), new Color(1f, 0.4f, 0.1f, 1f));
            sm.gravityModifier = 1.2f;
            sm.simulationSpace = ParticleSystemSimulationSpace.World;
            sm.maxParticles = 60;
            sm.stopAction = ParticleSystemStopAction.Destroy;

            var se = sp.emission;
            se.enabled = true;
            se.rateOverTime = 0f;
            se.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)30) });

            var ss = sp.shape;
            ss.enabled = true;
            ss.shapeType = ParticleSystemShapeType.Sphere;
            ss.radius = 0.15f * scale;
            sp.Play();

            var lightGo = new GameObject("FireFlash");
            lightGo.transform.position = position;
            var flash = lightGo.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.color = new Color(1f, 0.55f, 0.15f);
            flash.intensity = 4f;
            flash.range = 7f * scale;
            Object.Destroy(lightGo, 0.15f);
        }

        public static Light CreateLight(Transform parent, Vector3 localPos, float range, float intensity)
        {
            var go = new GameObject("FireLight");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.55f, 0.15f);
            light.range = range;
            light.intensity = intensity;
            return light;
        }
    }
}
