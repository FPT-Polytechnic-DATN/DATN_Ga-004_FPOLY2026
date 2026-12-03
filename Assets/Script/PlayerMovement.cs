using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    public float walkSpeed = 3f;
    public float runSpeed = 6f;
    public float rotationSpeed = 15f;
    public float aimHoldTime = 0.5f; // giữ hướng nhìn theo camera sau khi bắn/đánh

    [Header("Cầm súng")]
    [Tooltip("Bật: khi đang cầm súng, nhân vật luôn quay mặt theo hướng camera (đi lùi, đi ngang vẫn nhìn về phía hồng tâm)")]
    public bool faceCameraWhenArmed = true;

    [Header("Camera")]
    public Transform cameraTransform;

    [Header("Jump & Gravity")]
    public float gravity = -20f;
    public float jumpHeight = 1.2f;
    public Transform groundCheck;
    public float groundDistance = 0.2f;
    public LayerMask groundLayer;

    [Header("Health & Healing")]
    public float maxHealth = 100f;
    public float currentHealth = 100f;
    public float healthPickupRadius = 2.5f;
    public LayerMask healthLayer = ~0;
    public string healthItemId = "binh_mau";
    public string healthItemName = "Bình máu";
    public Sprite healthSlotIcon;
    [Tooltip("Tùy chọn: kéo Slider hoặc Image Fill thanh máu HUD vào đây nếu không dùng PlayerVitality.")]
    public Slider healthSlider;
    public Image healthFillImage;

    [Header("Animation")]
    public Animator animator;
    public string shootTrigger = "Shoot";
    public string attackTrigger = "Attack";
    public string pickerTrigger = "Picker";
    [Tooltip("Tùy chọn: nếu Animator có 2 tham số Float này thì code sẽ gửi hướng di chuyển (-1..1) để làm blend tree đi lùi / đi ngang")]
    public string moveXParam = "MoveX";
    public string moveYParam = "MoveY";

    [Header("Pickup Animation")]
    [Range(0.5f, 3f)]
    public float pickedSpeed = 2f;
    public float pickupDelay = 0.3f;

    [Header("Gun Detection")]
    public Transform pickupCheck;
    public float pickupRadius = 1.5f;
    public LayerMask gunLayer = ~0;

    [Header("Gun References")]
    public Transform gunHoldPoint;

    [Header("Melee Bat Settings")]
    public Transform batHoldPoint;
    public float batPickupRadius = 2.5f;
    public LayerMask batLayer = ~0;
    public bool triggerPickupAnimationForBat = true;

    private CharacterController controller;
    private PlayerVitality vitality;
    private Vector3 velocity;

    private bool isGrounded;
    private bool isRunning;
    private bool isPickingUp;
    private float aimTimer;
    private readonly HashSet<string> animatorParameters = new HashSet<string>();

    private GunPickup nearbyGun;
    private SimpleShoot equippedGun;
    private BatWeapon equippedBat;

    public bool HasEquippedBat => equippedBat != null && equippedBat.IsEquipped;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        vitality = GetComponent<PlayerVitality>();
        if (vitality == null)
            vitality = GetComponentInChildren<PlayerVitality>();
    }

    private void Start()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        SyncHealthFromVitalityIfPresent();
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
        UpdateFallbackHealthUI();

        if (batHoldPoint == null)
        {
            batHoldPoint = FindChildRecursive(transform, "batHoldPoint");
            if (batHoldPoint == null)
                batHoldPoint = FindChildRecursive(transform, "BatHoldPoint");
        }

        if (animator != null && animator.isHuman)
        {
            Transform rightHandBone = animator.GetBoneTransform(HumanBodyBones.RightHand);
            // Nếu bạn đã tự đặt batHoldPoint trong tay thì giữ nguyên vị trí đã chỉnh
            if (rightHandBone != null &&
                (batHoldPoint == null || !batHoldPoint.IsChildOf(rightHandBone)))
            {
                if (batHoldPoint == null)
                {
                    GameObject holdObj = new GameObject("AutoBatHoldPoint");
                    batHoldPoint = holdObj.transform;
                }

                batHoldPoint.SetParent(rightHandBone, worldPositionStays: false);
                batHoldPoint.localPosition = Vector3.zero;
                batHoldPoint.localRotation = Quaternion.identity;
                batHoldPoint.localScale = Vector3.one;
                Debug.Log($"[PlayerMovement] Đã gắn batHoldPoint vào xương tay phải Animator: {rightHandBone.name}");
            }
        }

        if (animator != null)
        {
            foreach (AnimatorControllerParameter parameter in animator.parameters)
                animatorParameters.Add(parameter.name);
        }

        if (HasAnimatorParameter("PickedSpeed"))
        {
            animator.SetFloat("PickedSpeed", pickedSpeed);
        }
        SetPickedSpeedSafe(pickedSpeed);
    }

    private void Update()
    {
        CheckGround();
        JumpPlayer();
        MovePlayer();
        UpdateAnimator();

        SyncHealthFromVitalityIfPresent();
        FindNearbyGun();

        // Nhấn E để nhặt vật phẩm (bình máu, súng, gậy)
        if (Input.GetKeyDown(KeyCode.E))
        {
            TryPickupItem();
        }

        // Nhấn chuột trái để vung gậy hoặc bắn súng
        if (Input.GetMouseButtonDown(0))
        {
            TryPrimaryAction();
        }
    }

    private void SyncHealthFromVitalityIfPresent()
    {
        if (vitality != null)
        {
            maxHealth = vitality.maxHealth;
            currentHealth = vitality.CurrentHealth;
        }
    }

    public void HealToMax()
    {
        if (vitality == null)
        {
            vitality = GetComponent<PlayerVitality>();
            if (vitality == null)
                vitality = GetComponentInChildren<PlayerVitality>();
        }

        if (vitality != null)
        {
            float missingHealth = Mathf.Max(0f, vitality.maxHealth - vitality.CurrentHealth);
            if (missingHealth > 0f)
            {
                vitality.Heal(missingHealth);
            }
            maxHealth = vitality.maxHealth;
            currentHealth = vitality.CurrentHealth;
        }
        else
        {
            currentHealth = maxHealth;
            UpdateFallbackHealthUI();
        }

        Debug.Log($"[PlayerMovement] Đã hồi đầy máu: {currentHealth}/{maxHealth}");
    }

    public void TakeDamage(float amount)
    {
        float dmg = Mathf.Max(0f, amount);
        if (dmg <= 0f)
            return;

        if (vitality != null)
        {
            vitality.TakeDamage(dmg);
            currentHealth = vitality.CurrentHealth;
        }
        else
        {
            currentHealth = Mathf.Clamp(currentHealth - dmg, 0f, maxHealth);
            UpdateFallbackHealthUI();
        }
    }

    private void UpdateFallbackHealthUI()
    {
        // Khi có PlayerVitality, PlayerVitality tự cập nhật healthSlider và healthFillImage
        if (vitality != null)
            return;

        float ratio = maxHealth > 0f ? Mathf.Clamp01(currentHealth / maxHealth) : 0f;

        if (healthSlider != null)
        {
            healthSlider.maxValue = maxHealth;
            healthSlider.value = currentHealth;
        }

        if (healthFillImage != null)
        {
            healthFillImage.fillAmount = ratio;
        }
    }

    private GameObject FindNearbyHealthItem()
    {
        Vector3 checkPosition = pickupCheck != null
            ? pickupCheck.position
            : transform.position + Vector3.up;

        Collider[] hits = Physics.OverlapSphere(
            checkPosition,
            Mathf.Max(pickupRadius, healthPickupRadius),
            healthLayer,
            QueryTriggerInteraction.Collide
        );

        GameObject closestHealth = null;
        float closestDistance = float.MaxValue;

        foreach (Collider hit in hits)
        {
            if (hit == null)
                continue;

            GameObject matchedTarget = GetMatchedHealthTarget(hit.gameObject);
            if (matchedTarget == null)
                continue;

            Vector3 targetPoint = GetSafeClosestPoint(hit, checkPosition);
            float distance = Vector3.Distance(checkPosition, targetPoint);

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestHealth = matchedTarget;
            }
        }

        return closestHealth;
    }

    private GameObject GetMatchedHealthTarget(GameObject obj)
    {
        Transform current = obj.transform;
        while (current != null)
        {
            string lowerName = current.name.ToLower();
            if (lowerName == "mau" || lowerName.Contains("health") || lowerName.Contains("medkit") || lowerName.Contains("potion"))
                return current.gameObject;
            current = current.parent;
        }
        return null;
    }

    private void FindNearbyGun()
    {
        if (isPickingUp || equippedGun != null || equippedBat != null)
            return;

        Vector3 checkPosition = pickupCheck != null
            ? pickupCheck.position
            : transform.position + Vector3.up;

        Collider[] hits = Physics.OverlapSphere(
            checkPosition,
            pickupRadius,
            gunLayer,
            QueryTriggerInteraction.Collide
        );

        GunPickup closestGun = null;
        float closestDistance = float.MaxValue;

        foreach (Collider hit in hits)
        {
            if (hit == null)
                continue;

            GunPickup gun = hit.GetComponentInParent<GunPickup>();

            if (gun == null || gun.IsPickedUp)
                continue;

            Vector3 closestPoint = GetSafeClosestPoint(hit, checkPosition);
            float distance = Vector3.Distance(
                checkPosition,
                closestPoint
            );

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestGun = gun;
            }
        }

        nearbyGun = closestGun;
    }

    private BatWeapon FindNearbyBat()
    {
        Vector3 checkPosition = pickupCheck != null
            ? pickupCheck.position
            : transform.position + Vector3.up;

        Collider[] hits = Physics.OverlapSphere(
            checkPosition,
            Mathf.Max(pickupRadius, batPickupRadius),
            batLayer,
            QueryTriggerInteraction.Collide
        );

        BatWeapon closestBat = null;
        float closestDistance = float.MaxValue;

        foreach (Collider hit in hits)
        {
            if (hit == null)
                continue;

            BatWeapon bat = hit.GetComponentInParent<BatWeapon>();
            if (bat == null || bat.IsEquipped || !bat.CanPickup(transform))
                continue;

            Vector3 closestPoint = GetSafeClosestPoint(hit, checkPosition);
            float distance = Vector3.Distance(checkPosition, closestPoint);

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestBat = bat;
            }
        }

        return closestBat;
    }

    private Vector3 GetSafeClosestPoint(Collider col, Vector3 point)
    {
        if (col == null)
            return point;

        if (col is BoxCollider || col is SphereCollider || col is CapsuleCollider)
            return col.ClosestPoint(point);

        if (col is MeshCollider meshCol && meshCol.convex)
            return meshCol.ClosestPoint(point);

        return col.bounds.ClosestPoint(point);
    }

    private void CheckGround()
    {
        if (groundCheck != null)
        {
            isGrounded = Physics.CheckSphere(
                groundCheck.position,
                groundDistance,
                groundLayer,
                QueryTriggerInteraction.Ignore
            );
        }
        else
        {
            isGrounded = controller.isGrounded;
        }

        if (isGrounded && velocity.y < 0)
            velocity.y = -2f;
    }

    private void MovePlayer()
    {
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");

        if (cameraTransform == null)
            return;

        Vector3 camForward = cameraTransform.forward;
        Vector3 camRight = cameraTransform.right;

        camForward.y = 0;
        camRight.y = 0;

        camForward.Normalize();
        camRight.Normalize();

        Vector3 direction =
            camForward * vertical +
            camRight * horizontal;

        Vector3 horizontalVelocity = Vector3.zero;
        float animationSpeed = 0f;

        if (direction.magnitude >= 0.1f)
        {
            direction.Normalize();
            isRunning = Input.GetKey(KeyCode.LeftShift);
            animationSpeed = isRunning ? runSpeed : walkSpeed;
            horizontalVelocity = direction * animationSpeed;
        }

        // Quay theo camera khi đang bắn/đánh, hoặc khi đang cầm súng (nếu bật faceCameraWhenArmed).
        // Còn lại quay theo hướng đi.
        aimTimer -= Time.deltaTime;
        bool faceCamera = aimTimer > 0f || (faceCameraWhenArmed && equippedGun != null);
        Vector3 facing = faceCamera ? camForward : direction;

        if (facing.sqrMagnitude >= 0.01f)
        {
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                Quaternion.LookRotation(facing),
                rotationSpeed * Time.deltaTime
            );
        }

        velocity.y += gravity * Time.deltaTime;
        controller.Move((horizontalVelocity + velocity) * Time.deltaTime);

        if (animator != null)
        {
            animator.SetFloat("Speed", animationSpeed, 0.1f, Time.deltaTime);

            // Hướng di chuyển theo nhân vật (x = ngang, y = tiến/lùi), dùng cho blend tree nếu có
            bool hasMoveX = HasAnimatorParameter(moveXParam);
            bool hasMoveY = HasAnimatorParameter(moveYParam);
            if (hasMoveX || hasMoveY)
            {
                Vector3 localMove = transform.InverseTransformDirection(horizontalVelocity) / Mathf.Max(runSpeed, 0.01f);
                if (hasMoveX) animator.SetFloat(moveXParam, localMove.x, 0.1f, Time.deltaTime);
                if (hasMoveY) animator.SetFloat(moveYParam, localMove.z, 0.1f, Time.deltaTime);
            }
        }
    }

    private void JumpPlayer()
    {
        if (Input.GetKeyDown(KeyCode.Space) && isGrounded)
        {
            velocity.y = Mathf.Sqrt(
                jumpHeight * -2f * gravity
            );
        }
    }

    private void UpdateAnimator()
    {
        if (animator == null)
            return;

        animator.SetBool("IsGrounded", isGrounded);
        SetPickedSpeedSafe(pickedSpeed);
    }

    private void SetPickedSpeedSafe(float value)
    {
        if (animator != null && HasAnimatorParameter("PickedSpeed"))
        {
            animator.SetFloat("PickedSpeed", value);
        }
    }

    public void SetNearbyGun(GunPickup gun)
    {
        if (gun != null && !gun.IsPickedUp)
            nearbyGun = gun;
    }

    public void RemoveNearbyGun(GunPickup gun)
    {
        if (nearbyGun == gun)
            nearbyGun = null;
    }

    private void TryPickupItem()
    {
        if (isPickingUp)
            return;

        // Ưu tiên nhặt bình máu đưa vào Hotbar (slot 1 -> 5)
        GameObject nearbyHealth = FindNearbyHealthItem();
        if (nearbyHealth != null)
        {
            if (HotbarManager.Instance != null)
            {
                bool added = HotbarManager.Instance.TryAddItem(
                    healthItemId,
                    healthItemName,
                    ItemType.HealthPotion,
                    healthSlotIcon,
                    1
                );

                if (added)
                {
                    string pickedName = nearbyHealth.name;
                    nearbyHealth.SetActive(false);
                    Destroy(nearbyHealth);
                    Debug.Log($"[PlayerMovement] Đã đưa {pickedName} vào slot!");
                }
                else
                {
                    Debug.Log("[PlayerMovement] Hotbar đã đầy 5 slot!");
                }
            }
            return;
        }

        if (equippedGun != null || equippedBat != null)
            return;

        FindNearbyGun();
        if (nearbyGun != null)
        {
            TryPickupGun();
            return;
        }

        BatWeapon nearbyBat = FindNearbyBat();
        if (nearbyBat != null)
        {
            TryPickupBat(nearbyBat);
            return;
        }

        Debug.Log("Không có vật phẩm nào trong phạm vi nhặt!");
    }

    private void TryPickupGun()
    {
        if (isPickingUp || equippedGun != null || equippedBat != null)
            return;

        FindNearbyGun();

        if (nearbyGun == null)
        {
            Debug.Log("Không có súng trong phạm vi nhặt!");
            return;
        }

        if (gunHoldPoint == null)
        {
            Debug.LogError("Chưa gán GunHoldPoint!");
            return;
        }

        RotateTowardsCamera();

        isPickingUp = true;

        if (animator != null)
        {
            animator.ResetTrigger(shootTrigger);
            animator.ResetTrigger(attackTrigger);
            SetPickedSpeedSafe(pickedSpeed);
            animator.SetTrigger(pickerTrigger);
        }

        StartCoroutine(PickupRoutine(nearbyGun));
    }

    private IEnumerator PickupRoutine(GunPickup gun)
    {
        yield return new WaitForSeconds(pickupDelay);

        if (gun != null && !gun.IsPickedUp)
        {
            if (gun.PickUp(gunHoldPoint))
            {
                equippedGun = gun.GetShoot();
                nearbyGun = null;

                Debug.Log("Player đã nhặt súng!");
            }
        }

        isPickingUp = false;
    }

    private void TryPickupBat(BatWeapon bat)
    {
        if (bat == null || bat.IsEquipped)
            return;

        if (batHoldPoint == null)
        {
            batHoldPoint = FindChildRecursive(transform, "batHoldPoint");
            if (batHoldPoint == null)
                batHoldPoint = FindChildRecursive(transform, "DRV_DEF-hand.R");
        }

        if (batHoldPoint == null)
        {
            Debug.LogError("Chưa gán hoặc tìm thấy batHoldPoint!");
            return;
        }

        RotateTowardsCamera();
        isPickingUp = true;

        if (animator != null && triggerPickupAnimationForBat && HasAnimatorParameter(pickerTrigger))
        {
            animator.ResetTrigger(shootTrigger);
            animator.ResetTrigger(attackTrigger);
            SetPickedSpeedSafe(pickedSpeed);
            animator.SetTrigger(pickerTrigger);
        }

        StartCoroutine(PickupBatRoutine(bat));
    }

    private IEnumerator PickupBatRoutine(BatWeapon bat)
    {
        float delay = triggerPickupAnimationForBat ? pickupDelay : 0f;
        if (delay > 0f)
        {
            yield return new WaitForSeconds(delay);
        }

        if (bat != null && !bat.IsEquipped && batHoldPoint != null)
        {
            bat.Equip(transform, batHoldPoint);
            equippedBat = bat;
            Debug.Log($"Player đã nhặt gậy: {bat.name}");
        }

        isPickingUp = false;
    }

    private void TryPrimaryAction()
    {
        if (isPickingUp)
            return;

        if (HasEquippedBat)
        {
            TryBatAttack();
            return;
        }

        if (equippedGun != null)
        {
            TryShoot();
        }
    }

    private void TryBatAttack()
    {
        if (!HasEquippedBat)
            return;

        RotateTowardsCamera();

        if (!equippedBat.TryStartAttack())
            return;

        if (animator != null && !string.IsNullOrEmpty(attackTrigger) && HasAnimatorParameter(attackTrigger))
        {
            animator.ResetTrigger(shootTrigger);
            animator.ResetTrigger(pickerTrigger);
            animator.SetTrigger(attackTrigger);
        }
    }

    private void TryShoot()
    {
        if (equippedGun == null || isPickingUp)
            return;

        RotateTowardsCamera();

        // Chỉ chạy animation khi súng thật sự bắn (hết thời gian hồi)
        if (!equippedGun.TriggerFire())
            return;

        if (animator != null)
        {
            animator.ResetTrigger(pickerTrigger);
            animator.ResetTrigger(attackTrigger);
            animator.SetTrigger(shootTrigger);
        }
    }

    private void RotateTowardsCamera()
    {
        if (cameraTransform == null)
            return;

        aimTimer = aimHoldTime;

        Vector3 direction = cameraTransform.forward;
        direction.y = 0f;

        if (direction.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(direction);
        }
    }

    private Transform FindChildRecursive(Transform parent, string targetName)
    {
        if (parent == null)
            return null;

        foreach (Transform child in parent)
        {
            if (child.name == targetName)
                return child;

            Transform found = FindChildRecursive(child, targetName);
            if (found != null)
                return found;
        }
        return null;
    }

    private bool HasAnimatorParameter(string parameterName)
    {
        return animatorParameters.Contains(parameterName);
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 position = pickupCheck != null
            ? pickupCheck.position
            : transform.position + Vector3.up;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(position, pickupRadius);
    }
}