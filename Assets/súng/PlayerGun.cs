using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// ============================================================================================
// Gắn lên Player. Lo toàn bộ: nhặt súng, hiện súng trên tay, bắn, hết đạn, nạp đạn, HUD.
// Chuột trái = bắn, R = nạp đạn. Đạn dự trữ lấy từ AmmoPack nhặt được.
// Cầm súng 1 tay, người xoay theo hướng súng, tâm ngắm giật lên khi bắn, bắn liên tục thì đạn tóe ra.
// ============================================================================================
[DefaultExecutionOrder(1000)] // chạy sau animation và camera để súng không bị giật
public class PlayerGun : MonoBehaviour
{
    [Header("Súng")]
    [Tooltip("Kéo khẩu súng (hoặc Active Guns) vào đây. Để trống = tự tìm object có MuzzlePoint.")]
    public Transform gun;
    public bool startWithGun = false;      // false = đi tới gần khẩu súng mới nhặt
    public float pickupRadius = 1.5f;
    [Tooltip("Xóa các script cũ trên khẩu súng (GunPickup, script bắn cũ) để không bị chồng nhau.")]
    public bool removeOldGunScripts = true;

    [Header("Tư thế cầm súng")]
    public bool raiseArm = true;           // tự nâng tay phải lên khi cầm súng
    [Tooltip("Vị trí bàn tay so với vai phải, tính theo chiều dài cánh tay (X phải, Y lên, Z tới trước).")]
    public Vector3 armPose = new Vector3(-0.15f, -0.15f, 0.85f);
    [Tooltip("Vị trí bàn tay trên màn hình khi chơi góc nhìn thứ nhất, tính từ camera (mét: X phải, Y lên, Z tới trước).")]
    public Vector3 firstPersonHandPosition = new Vector3(0.13f, -0.17f, 0.42f);
    [Tooltip("Chỉnh thêm nếu báng súng chưa khít lòng bàn tay (mét: X phải, Y lên, Z tới trước).")]
    public Vector3 gripAdjust = Vector3.zero;
    [Tooltip("Xoay thêm bàn tay nếu cổ tay bị vẹo (độ).")]
    public Vector3 handRotationOffset = Vector3.zero;
    public float fingerCurl = 65f;         // độ nắm của ngón giữa, áp út, út
    public float triggerFingerCurl = 25f;  // ngón trỏ đặt ở cò
    public Vector3 rotationOffset = Vector3.zero;
    [Tooltip("Chỉ dùng khi nhân vật không có xương tay (góc nhìn thứ nhất không có thân).")]
    public Vector3 noHandOffset = new Vector3(0.2f, -0.18f, 0.45f);

    [Header("Đầu nòng")]
    [Tooltip("Tự tính đầu nòng theo hình model. Bỏ tích nếu muốn dùng object MuzzlePoint.")]
    public bool autoMuzzle = true;
    [Tooltip("Chỉnh thêm nếu đạn chưa ra đúng lỗ nòng (mét: X phải, Y lên, Z tới trước).")]
    public Vector3 muzzleAdjust = Vector3.zero;

    [Header("Xoay người theo súng")]
    public bool turnBodyToAim = true;
    public float turnSpeed = 15f;          // càng lớn thì xoay càng nhanh

    [Header("Giật tâm ngắm")]
    public float aimKickUp = 4f;           // mỗi viên tâm nhảy lên bao nhiêu độ
    public float aimKickSide = 0.8f;       // lệch ngang ngẫu nhiên (độ)
    public float aimKickMax = 16f;         // tâm lên cao tối đa (độ)
    public float aimReturnDelay = 0.2f;    // chờ bao lâu sau viên cuối thì tâm bắt đầu hạ (giây)
    public float aimReturnSpeed = 20f;     // tốc độ tâm hạ về (độ mỗi giây)
    public float gunPushBack = 0.08f;      // súng nảy lùi về sau (mét)

    [Header("Đạn tóe (khi bắn liên tục)")]
    public float spreadPerShot = 1.5f;     // mỗi viên làm đạn lệch thêm (độ)
    public float maxSpread = 7f;           // lệch tối đa (độ)
    public float spreadRecoverDelay = 0.35f; // ngừng bắn bao lâu thì bắt đầu chụm lại (giây)
    public float spreadRecoverSpeed = 12f; // tốc độ chụm lại (độ mỗi giây)

    [Header("Đạn")]
    public int magazineSize = 7;           // số viên trong một băng
    public int reserveAmmo = 0;            // đạn dự trữ lúc bắt đầu
    public int maxReserveAmmo = 70;
    public float reloadTime = 1.5f;
    public float fireInterval = 0.25f;     // thời gian giữa 2 viên

    [Header("Bắn")]
    public float damage = 25f;
    public float range = 80f;
    public LayerMask hitMask = ~(1 << 2);
    public AudioClip shootSound;
    public AudioClip emptySound;
    public AudioClip reloadSound;

    private int ammo;
    private bool equipped, reloading;
    private float nextFireTime;
    private Transform muzzle, hand, lowerArm, upperArm;
    private Camera cam;
    private Material tracerMaterial;
    private float spread, lastShotTime;
    private Vector2 aimKick, aimKickTarget; // x = tâm lệch lên, y = lệch ngang (độ)
    private float pushBackNow;

    private struct FingerJoint { public Transform bone; public Quaternion rest; public float curl; }
    private readonly List<FingerJoint> fingerJoints = new List<FingerJoint>();
    private Transform indexBase, middleBase, ringBase, littleBase;
    private Vector3 gripPoint;             // vị trí báng súng so với tâm (pivot) của khẩu súng
    private Vector3 muzzlePoint;           // vị trí đầu nòng so với tâm (pivot) của khẩu súng

    private void Start()
    {
        ammo = magazineSize;
        cam = Camera.main;
        SetupGun();
        if (gun != null && startWithGun) Equip();
    }

    // ------------------------------------------------------------------------------------
    // Chuẩn bị và nhặt súng
    // ------------------------------------------------------------------------------------
    private void SetupGun()
    {
        if (gun == null)
        {
            GameObject found = GameObject.Find("MuzzlePoint");
            if (found != null) gun = found.transform.parent;
        }
        if (gun == null)
        {
            Debug.LogWarning("PlayerGun: chưa gán khẩu súng vào ô Gun.", this);
            return;
        }

        if (!gun.gameObject.scene.IsValid()) gun = Instantiate(gun); // kéo prefab từ Project vào

        muzzle = FindChild(gun, "MuzzlePoint");
        if (muzzle != null) gun = muzzle.parent;

        // Súng đã đặt sẵn trên người player thì cầm luôn.
        if (gun.IsChildOf(transform)) startWithGun = true;

        if (removeOldGunScripts)
            foreach (MonoBehaviour script in gun.GetComponentsInChildren<MonoBehaviour>(true))
                if (script != null && script != this) Destroy(script);

        // Đã tự kiểm tra khoảng cách nên không cần collider trên súng nữa.
        foreach (Collider c in gun.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        foreach (Rigidbody body in gun.GetComponentsInChildren<Rigidbody>(true)) body.isKinematic = true;
    }

    private void Equip()
    {
        equipped = true;

        // Tách súng ra khỏi mọi object cha để không bị scale của xương tay làm biến mất.
        gun.SetParent(null, true);
        gun.gameObject.SetActive(true);
        gun.localScale = Vector3.one;

        foreach (Transform t in gun.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 0;
        foreach (MeshRenderer r in gun.GetComponentsInChildren<MeshRenderer>(true))
        {
            r.gameObject.SetActive(true);
            r.enabled = true;
        }
        foreach (SkinnedMeshRenderer r in gun.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            r.gameObject.SetActive(true);
            r.enabled = true;
            r.updateWhenOffscreen = true;
        }

        FixGunSize();
        FindGripPoint();
        FindArm();
        if (hand != null) FindFingers();
    }

    // Tìm chỗ báng súng (phía sau, phía dưới) và đầu nòng (phía trước, phía trên) theo hình khối model.
    private void FindGripPoint()
    {
        Quaternion oldRotation = gun.rotation;
        gun.rotation = Quaternion.Euler(rotationOffset); // cho nòng súng hướng theo trục Z

        Renderer[] renderers = gun.GetComponentsInChildren<Renderer>();
        if (renderers.Length > 0)
        {
            Bounds b = renderers[0].bounds;
            foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
            Vector3 grip = new Vector3(b.center.x, b.min.y + b.size.y * 0.3f, b.min.z + b.size.z * 0.22f);
            gripPoint = grip - gun.position;

            Vector3 tip = new Vector3(b.center.x, b.max.y - b.size.y * 0.18f, b.max.z);
            muzzlePoint = tip - gun.position;
        }

        gun.rotation = oldRotation;
    }

    private void FindFingers()
    {
        fingerJoints.Clear();
        indexBase = AddFinger(HumanBodyBones.RightIndexProximal, "index", triggerFingerCurl);
        middleBase = AddFinger(HumanBodyBones.RightMiddleProximal, "middle", fingerCurl);
        ringBase = AddFinger(HumanBodyBones.RightRingProximal, "ring", fingerCurl);
        littleBase = AddFinger(HumanBodyBones.RightLittleProximal, "little", fingerCurl);
        if (littleBase == null) littleBase = AddFinger(HumanBodyBones.RightLittleProximal, "pinky", fingerCurl);

        if (indexBase == null || middleBase == null)
            Debug.LogWarning("PlayerGun: không tìm thấy xương ngón tay nên không nắm được báng súng.", this);
    }

    // Trả về đốt gốc của ngón, đồng thời ghi nhớ cả 3 đốt để gập lại mỗi frame.
    private Transform AddFinger(HumanBodyBones proximal, string keyword, float curl)
    {
        Transform first = null, second = null, third = null;

        foreach (Animator anim in GetComponentsInChildren<Animator>())
        {
            if (!anim.isHuman) continue;
            first = anim.GetBoneTransform(proximal);
            second = anim.GetBoneTransform((HumanBodyBones)((int)proximal + 1));
            third = anim.GetBoneTransform((HumanBodyBones)((int)proximal + 2));
            if (first != null) break;
        }

        if (first == null) // rig không phải Humanoid: tìm theo tên xương
        {
            foreach (Transform t in hand.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToLowerInvariant();
                if (t == hand || !n.Contains(keyword) || n.Contains("meta")) continue;
                first = t;
                break;
            }
            if (first != null && first.childCount > 0) second = first.GetChild(0);
            if (second != null && second.childCount > 0) third = second.GetChild(0);
        }

        AddJoint(first, curl);
        AddJoint(second, curl * 1.1f);
        AddJoint(third, curl * 0.7f);
        return first;
    }

    private void AddJoint(Transform bone, float curl)
    {
        if (bone != null)
            fingerJoints.Add(new FingerJoint { bone = bone, rest = bone.localRotation, curl = curl });
    }

    // Xoay bàn tay theo súng (ngón chĩa tới trước, ngón cái ở trên) rồi gập các ngón ôm báng.
    private void PoseHand(Quaternion hold)
    {
        Transform last = littleBase != null ? littleBase : (ringBase != null ? ringBase : middleBase);
        if (indexBase == null || middleBase == null || last == indexBase) return;

        foreach (FingerJoint j in fingerJoints) j.bone.localRotation = j.rest;

        Quaternion wanted = hold * Quaternion.Euler(handRotationOffset);
        Quaternion current = Quaternion.LookRotation(middleBase.position - hand.position,
                                                     indexBase.position - last.position);
        hand.rotation = wanted * Quaternion.Inverse(current) * hand.rotation;

        Vector3 axis = wanted * Vector3.up;
        foreach (FingerJoint j in fingerJoints)
            j.bone.rotation = Quaternion.AngleAxis(-j.curl, axis) * j.bone.rotation;
    }

    // Súng lục dài khoảng 25cm. Nếu model quá nhỏ hoặc quá to thì chỉnh lại.
    private void FixGunSize()
    {
        Renderer[] renderers = gun.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            Debug.LogWarning("PlayerGun: khẩu súng không có Renderer nào nên không hiện được.", gun);
            return;
        }

        Bounds bounds = renderers[0].bounds;
        foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);

        float size = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        if (size > 0.00001f && (size < 0.1f || size > 0.6f)) gun.localScale = Vector3.one * (0.25f / size);
    }

    private void FindArm()
    {
        foreach (Animator anim in GetComponentsInChildren<Animator>())
        {
            if (!anim.isHuman) continue;
            hand = anim.GetBoneTransform(HumanBodyBones.RightHand);
            lowerArm = anim.GetBoneTransform(HumanBodyBones.RightLowerArm);
            upperArm = anim.GetBoneTransform(HumanBodyBones.RightUpperArm);
            if (hand != null) return;
        }

        string[] endings = { "hand_r", "hand.r", "righthand", "right_hand", "r_hand" };
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            string n = t.name.ToLowerInvariant();
            foreach (string e in endings)
            {
                if (!n.EndsWith(e)) continue;
                hand = t;
                lowerArm = t.parent;
                upperArm = lowerArm != null ? lowerArm.parent : null;
                return;
            }
        }
        Debug.LogWarning("PlayerGun: không tìm thấy xương tay phải.", this);
    }

    private static Transform FindChild(Transform root, string childName)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == childName) return t;
        return null;
    }

    // ------------------------------------------------------------------------------------
    // Mỗi frame
    // ------------------------------------------------------------------------------------
    private void LateUpdate()
    {
        if (gun == null) return;

        if (!equipped)
        {
            if (Vector3.Distance(transform.position, gun.position) <= pickupRadius) Equip();
            return;
        }

        if (Time.timeScale == 0f) // đang tạm dừng
        {
            PlaceGun();
            return;
        }

        RecoverRecoil();
        TurnBody();
        PlaceGun();

        if (ReloadPressed()) TryReload();

        if (FirePressed() && !reloading && Time.time >= nextFireTime)
        {
            nextFireTime = Time.time + fireInterval;
            if (ammo > 0) Fire();
            else
            {
                PlaySound(emptySound);
                TryReload();
            }
        }

        if (ammo == 0 && !reloading && Time.time >= nextFireTime) TryReload(); // hết băng thì tự nạp
    }

    // Chạy trong LateUpdate, tức là sau Animator, nên tư thế tay ở đây đè lên animation.
    private void PlaceGun()
    {
        Vector3 aimPoint = GetAimPoint(0f, out _);

        // Camera nằm sát vai = góc nhìn thứ nhất.
        bool firstPerson = cam != null && upperArm != null &&
                           Vector3.Distance(cam.transform.position, upperArm.position) < 0.8f;

        // Hướng giơ tay: về phía tâm ngắm. Tâm ngắm ở sau lưng hoặc quá gần thì giơ thẳng tới trước.
        Vector3 shoulder = upperArm != null ? upperArm.position : transform.position + Vector3.up * 1.4f;
        Vector3 dir = aimPoint - shoulder;
        Vector3 flat = Vector3.ProjectOnPlane(dir, Vector3.up);
        if (flat.magnitude < 1f || Vector3.Angle(flat, transform.forward) > 100f) dir = transform.forward;
        if (firstPerson) dir = GetAimDirection(cam.transform); // luôn theo camera, kể cả khi đứng sát tường
        Quaternion aim = Quaternion.LookRotation(dir);

        // Lúc nạp đạn thì hạ súng xuống.
        Quaternion tilt = Quaternion.Euler(reloading ? 40f : 0f, 0f, 0f);

        Vector3 pushBack = aim * Vector3.back * pushBackNow;

        if (raiseArm && hand != null && lowerArm != null && upperArm != null)
        {
            float armLength = Vector3.Distance(upperArm.position, lowerArm.position) +
                              Vector3.Distance(lowerArm.position, hand.position);
            Vector3 target = firstPerson
                ? cam.transform.position + aim * (firstPersonHandPosition + Vector3.down * (reloading ? 0.08f : 0f))
                : upperArm.position + aim * tilt * armPose * armLength;
            MoveHandTo(target + pushBack);
        }

        // Nòng súng chỉ đúng vào tâm ngắm.
        Vector3 from = hand != null ? hand.position : gun.position;
        Vector3 toTarget = aimPoint - from;
        Quaternion look = toTarget.magnitude > 1f && Vector3.Angle(toTarget, dir) < 45f
            ? Quaternion.LookRotation(toTarget) : aim;
        Quaternion hold = look * tilt;
        gun.rotation = hold * Quaternion.Euler(rotationOffset);

        if (hand != null)
        {
            PoseHand(hold);

            // Đặt báng súng vào lòng bàn tay (lệch về bên trái các khớp ngón).
            float size = middleBase != null ? Vector3.Distance(hand.position, middleBase.position) : 0.09f;
            Vector3 palm = hand.position + hold * new Vector3(-0.35f, -0.1f, 0.75f) * size;
            gun.position = palm - hold * gripPoint + hold * gripAdjust;
        }
        else
        {
            Transform view = cam != null ? cam.transform : transform;
            gun.position = view.position + view.rotation * noHandOffset + pushBack;
        }
    }

    // Xoay cả người về hướng đang ngắm (chỉ xoay ngang, người không bị ngửa lên cúi xuống).
    private void TurnBody()
    {
        if (!turnBodyToAim || cam == null) return;

        Vector3 flat = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up);
        if (flat.sqrMagnitude < 0.01f) return; // đang nhìn thẳng lên hoặc xuống

        // Camera là con của player thì giữ nguyên nó, nếu không xoay người sẽ kéo camera quay mãi.
        bool cameraIsChild = cam.transform.IsChildOf(transform);
        Vector3 cameraPosition = cam.transform.position;
        Quaternion cameraRotation = cam.transform.rotation;

        float t = 1f - Mathf.Exp(-turnSpeed * Time.deltaTime);
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flat), t);

        if (cameraIsChild)
        {
            cam.transform.position = cameraPosition;
            cam.transform.rotation = cameraRotation;
        }
    }

    // ------------------------------------------------------------------------------------
    // Độ giật
    // ------------------------------------------------------------------------------------
    private void RecoverRecoil()
    {
        if (Time.time - lastShotTime > aimReturnDelay)
            aimKickTarget = Vector2.MoveTowards(aimKickTarget, Vector2.zero, aimReturnSpeed * Time.deltaTime);

        aimKick = Vector2.Lerp(aimKick, aimKickTarget, 1f - Mathf.Exp(-30f * Time.deltaTime));
        pushBackNow *= Mathf.Exp(-10f * Time.deltaTime);

        if (Time.time - lastShotTime > spreadRecoverDelay)
            spread = Mathf.MoveTowards(spread, 0f, spreadRecoverSpeed * Time.deltaTime);
    }

    // Hướng đang ngắm = hướng camera cộng thêm độ giật tâm.
    private Vector3 GetAimDirection(Transform view)
    {
        return view.rotation * Quaternion.Euler(-aimKick.x, aimKick.y, 0f) * Vector3.forward;
    }

    // Xoay bắp tay và cẳng tay để bàn tay tới đúng vị trí (IK 2 khớp).
    private void MoveHandTo(Vector3 target)
    {
        Vector3 root = upperArm.position;
        float upper = Vector3.Distance(root, lowerArm.position);
        float lower = Vector3.Distance(lowerArm.position, hand.position);
        Vector3 toTarget = target - root;
        if (upper < 0.001f || lower < 0.001f || toTarget.sqrMagnitude < 0.0001f) return;

        float length = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(upper - lower) + 0.001f, (upper + lower) * 0.999f);
        Vector3 dir = toTarget.normalized;

        // Khuỷu tay chĩa xuống và hơi ra ngoài.
        Vector3 bend = Vector3.ProjectOnPlane(transform.right * 0.5f - transform.up, dir).normalized;
        float cos = Mathf.Clamp((upper * upper + length * length - lower * lower) / (2f * upper * length), -1f, 1f);
        Vector3 elbow = root + (dir * cos + bend * Mathf.Sqrt(1f - cos * cos)) * upper;

        upperArm.rotation = Quaternion.FromToRotation(lowerArm.position - root, elbow - root) * upperArm.rotation;
        lowerArm.rotation = Quaternion.FromToRotation(hand.position - lowerArm.position,
                                                      root + dir * length - lowerArm.position) * lowerArm.rotation;
    }

    // ------------------------------------------------------------------------------------
    // Bắn
    // ------------------------------------------------------------------------------------
    private void Fire()
    {
        ammo--;

        Vector3 muzzlePos = GetMuzzlePosition();
        Collider target;
        Vector3 end = GetAimPoint(spread, out target); // viên đầu chính xác, các viên sau lệch dần

        if (target != null) DamageEnemy(target, damage);

        ShowShot(muzzlePos, end);
        PlaySound(shootSound);

        spread = Mathf.Min(spread + spreadPerShot, maxSpread);
        lastShotTime = Time.time;

        // Viên này đã bay theo tâm cũ, bây giờ mới đẩy tâm lên cho viên sau.
        aimKickTarget.x = Mathf.Min(aimKickTarget.x + aimKickUp, aimKickMax);
        aimKickTarget.y = UnityEngine.Random.Range(-aimKickSide, aimKickSide);
        pushBackNow = gunPushBack;
    }

    // Vị trí lỗ nòng trong thế giới, đi theo hướng và vị trí của súng.
    private Vector3 GetMuzzlePosition()
    {
        if (!autoMuzzle && muzzle != null) return muzzle.position;

        Quaternion hold = gun.rotation * Quaternion.Inverse(Quaternion.Euler(rotationOffset));
        return gun.position + hold * (muzzlePoint + muzzleAdjust);
    }

    // Điểm nằm ở tâm ngắm (chỉ đọc camera, không thay đổi gì trên camera).
    // spreadAngle > 0 thì tia bị lệch ngẫu nhiên trong một hình nón.
    private Vector3 GetAimPoint(float spreadAngle, out Collider target)
    {
        Transform view = cam != null ? cam.transform : transform;
        Vector3 dir = GetAimDirection(view);
        Vector3 origin = cam != null ? view.position : transform.position + Vector3.up * 1.4f;
        // Bỏ qua khoảng từ camera tới người chơi.
        origin += dir * Mathf.Max(0f, Vector3.Dot(transform.position - origin, dir));

        if (spreadAngle > 0f)
        {
            Vector2 offset = UnityEngine.Random.insideUnitCircle * Mathf.Tan(spreadAngle * Mathf.Deg2Rad);
            dir = (dir + view.right * offset.x + view.up * offset.y).normalized;
        }

        Vector3 end = origin + dir * range;
        float best = range;
        target = null;

        foreach (RaycastHit h in Physics.RaycastAll(origin, dir, range, hitMask, QueryTriggerInteraction.Ignore))
        {
            if (h.collider.transform.IsChildOf(transform) || h.collider.transform.IsChildOf(gun)) continue;
            if (h.distance >= best) continue;
            best = h.distance;
            end = h.point;
            target = h.collider;
        }
        return end;
    }

    // Trừ máu quái qua EnemyHealth. Trúng tường hay vật khác thì không làm gì.
    private static void DamageEnemy(Collider target, float amount)
    {
        EnemyHealth health = target.GetComponentInParent<EnemyHealth>();
        EnemyBase enemy = target.GetComponentInParent<EnemyBase>();

        // Phòng trường hợp EnemyHealth nằm ở object con của quái
        if (health == null && enemy != null) health = enemy.GetComponentInChildren<EnemyHealth>();

        if (health != null)
            health.TakeDamage(amount);
        else if (enemy != null)
            Debug.LogWarning("PlayerGun: quái " + enemy.name + " chưa gắn script EnemyHealth.", enemy);
    }

    // Vệt đạn và chớp sáng đầu nòng.
    private void ShowShot(Vector3 from, Vector3 to)
    {
        if (tracerMaterial == null) tracerMaterial = new Material(Shader.Find("Sprites/Default"));

        var go = new GameObject("Tracer");
        var line = go.AddComponent<LineRenderer>();
        line.sharedMaterial = tracerMaterial;
        line.positionCount = 2;
        line.SetPosition(0, from);
        line.SetPosition(1, to);
        line.startWidth = 0.02f;
        line.endWidth = 0.005f;
        line.startColor = new Color(1f, 0.85f, 0.4f, 1f);
        line.endColor = new Color(1f, 0.85f, 0.4f, 0.2f);
        Destroy(go, 0.05f);

        var flash = new GameObject("MuzzleFlash");
        flash.transform.position = from;
        var light = flash.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.7f, 0.3f);
        light.range = 4f;
        light.intensity = 3f;
        Destroy(flash, 0.05f);
    }

    // ------------------------------------------------------------------------------------
    // Đạn và nạp đạn
    // ------------------------------------------------------------------------------------
    private void TryReload()
    {
        if (reloading || ammo >= magazineSize || reserveAmmo <= 0) return;
        StartCoroutine(Reload());
    }

    private IEnumerator Reload()
    {
        reloading = true;
        PlaySound(reloadSound);
        yield return new WaitForSeconds(reloadTime);

        int take = Mathf.Min(magazineSize - ammo, reserveAmmo);
        ammo += take;
        reserveAmmo -= take;
        reloading = false;
    }

    // AmmoPickup gọi hàm này. Trả về false nếu đạn dự trữ đã đầy (hộp đạn được giữ lại).
    public bool AddAmmo(int amount)
    {
        if (reserveAmmo >= maxReserveAmmo) return false;
        reserveAmmo = Mathf.Min(reserveAmmo + amount, maxReserveAmmo);
        return true;
    }

    private void PlaySound(AudioClip clip)
    {
        if (clip != null) AudioSource.PlayClipAtPoint(clip, gun.position);
    }

    // ------------------------------------------------------------------------------------
    // Phím bấm (chạy được cả Input System mới lẫn Input cũ)
    // ------------------------------------------------------------------------------------
    private static bool FirePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
        return Input.GetMouseButtonDown(0);
#endif
    }

    private static bool ReloadPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.R);
#endif
    }

    // ------------------------------------------------------------------------------------
    // HUD
    // ------------------------------------------------------------------------------------
    private void OnGUI()
    {
        if (!equipped) return;

        var style = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold };
        style.alignment = TextAnchor.LowerRight;
        style.normal.textColor = ammo > 0 ? Color.white : Color.red;

        string text = "Đạn: " + ammo + " / " + reserveAmmo;
        if (reloading) text = "Đang nạp đạn...\n" + text;
        else if (ammo == 0 && reserveAmmo == 0) text = "Hết đạn! Tìm Ammo Pack\n" + text;

        GUI.Label(new Rect(Screen.width - 420, Screen.height - 110, 400, 90), text, style);

        DrawCrosshair();
    }

    // Tâm ngắm: 4 vạch nở ra theo độ tóe của đạn.
    private void DrawCrosshair()
    {
        float x = Screen.width / 2f, y = Screen.height / 2f;
        if (cam != null)
        {
            // Vẽ tâm đúng chỗ đạn sẽ bay tới. Toạ độ GUI tính từ trên xuống nên phải đảo trục Y.
            Vector3 screen = cam.WorldToScreenPoint(cam.transform.position + GetAimDirection(cam.transform) * 10f);
            x = screen.x;
            y = Screen.height - screen.y;
        }
        float fov = cam != null ? cam.fieldOfView : 60f;
        float gap = 5f + Mathf.Tan(spread * Mathf.Deg2Rad) / Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * (Screen.height / 2f);

        Texture2D tex = Texture2D.whiteTexture;
        GUI.DrawTexture(new Rect(x - 1f, y - 1f, 2f, 2f), tex);
        GUI.DrawTexture(new Rect(x - gap - 8f, y - 1f, 8f, 2f), tex);
        GUI.DrawTexture(new Rect(x + gap, y - 1f, 8f, 2f), tex);
        GUI.DrawTexture(new Rect(x - 1f, y - gap - 8f, 2f, 8f), tex);
        GUI.DrawTexture(new Rect(x - 1f, y + gap, 2f, 8f), tex);
    }
}