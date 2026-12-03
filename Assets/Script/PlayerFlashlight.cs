using System.Collections.Generic;
using UnityEngine;
using TMPro;

[RequireComponent(typeof(AudioSource))]
public class PlayerFlashlight : MonoBehaviour
{
    [Header("Settings")]
    public float pickupRange = 3f;
    public KeyCode pickupKey = KeyCode.R;
    public KeyCode alternatePickupKey = KeyCode.E;
    public KeyCode turnOnKey = KeyCode.F;

    [Header("Battery Pickup & Hotbar Settings")]
    public bool allowBatteryPickup = true;
    [Tooltip("Để trống nếu chưa tạo Tag trong Tag Manager, hoặc nhập đúng Tag đã tạo (ví dụ Battery).")]
    public string batteryTag = "";
    public string batteryItemId = "pin_aa";
    public string batteryItemName = "Pin";
    public Sprite batterySlotIcon;
    public float batteryRestoreSeconds = 30f;

    [Header("Battery Settings")]
    public float maxBatterySeconds = 60f;
    public float currentBatterySeconds = 60f;
    [Tooltip("Tốc độ tụt pin mỗi giây. Đặt 0.3 - 0.5 để tụt chậm và mượt.")]
    public float drainRatePerSecond = 0.4f;
    [Tooltip("True = bấm slot dùng pin sẽ sạc đầy 100%. False = cộng thêm lượng pin theo batteryRestoreSeconds.")]
    public bool replaceWithFullBattery = true;

    [Header("References & UI")]
    public Transform flashlightHolder;
    public Light flashlightLight;
    [Tooltip("Tùy chọn: thêm đèn phụ góc rộng/cường độ nhẹ để tạo ánh sáng mờ tỏa xung quanh.")]
    public Light ambientFillLight;
    [Range(0f, 1f)] public float ambientFillRatio = 0.25f;
    public Sprite hudFlashlightIcon;
    [Tooltip("Kéo TMP_Text % pin (phantram) vào đây.")]
    public TMP_Text batteryPercentText;

    [Header("Audio")]
    public AudioClip pickupSound;
    public AudioClip toggleSound;
    public AudioClip emptyBatterySound;
    public AudioClip reloadBatterySound;
    [Range(0f, 1f)] public float pickupVolume = 1f;

    private Transform cameraTransform;
    private GameObject worldFlashlight;
    private bool hasFlashlight = false;
    private bool isTurnedOn = false;
    private float baseMainLightIntensity = 1f;
    private float baseAmbientLightIntensity = 1f;
    private AudioSource audioSource;
    private readonly HashSet<GameObject> pickedUpBatteries = new HashSet<GameObject>();

    public bool HasFlashlight => hasFlashlight;
    public bool IsTurnedOn => isTurnedOn;
    public float CurrentBatteryPercent => maxBatterySeconds > 0f
        ? Mathf.Clamp01(currentBatterySeconds / maxBatterySeconds) * 100f
        : 0f;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;

        if (flashlightLight != null)
            baseMainLightIntensity = flashlightLight.intensity;

        if (ambientFillLight != null)
            baseAmbientLightIntensity = ambientFillLight.intensity;

        currentBatterySeconds = Mathf.Clamp(currentBatterySeconds, 0f, maxBatterySeconds);

        GameObject foundLight = GameObject.FindWithTag("Flashlight");
        if (foundLight != null)
            worldFlashlight = foundLight;

        if (Camera.main != null)
            cameraTransform = Camera.main.transform;
        else
            cameraTransform = GetComponentInChildren<Camera>()?.transform;

        isTurnedOn = false;
        ApplyLightState();
        SyncHUD();
    }

    void Update()
    {
        bool pressedPickup = Input.GetKeyDown(pickupKey) || Input.GetKeyDown(alternatePickupKey);

        if (!hasFlashlight && worldFlashlight != null)
        {
            float distance = Vector3.Distance(
                transform.position, worldFlashlight.transform.position);

            if (distance <= pickupRange && pressedPickup)
                PickUpFlashlight();
        }

        if (allowBatteryPickup && pressedPickup)
        {
            TryPickupNearbyBattery();
        }

        if (hasFlashlight && Input.GetKeyDown(turnOnKey))
        {
            ToggleLight();
        }

        if (hasFlashlight && isTurnedOn)
        {
            currentBatterySeconds -= drainRatePerSecond * Time.deltaTime;

            if (currentBatterySeconds <= 0f)
            {
                currentBatterySeconds = 0f;
                isTurnedOn = false;
                ApplyLightState();

                if (emptyBatterySound != null && audioSource != null)
                    audioSource.PlayOneShot(emptyBatterySound, pickupVolume);
            }
        }

        if (isTurnedOn && flashlightLight != null && cameraTransform != null)
        {
            flashlightLight.transform.position = cameraTransform.position;
            flashlightLight.transform.rotation = cameraTransform.rotation;
        }

        if (isTurnedOn && ambientFillLight != null && cameraTransform != null)
        {
            ambientFillLight.transform.position = cameraTransform.position + cameraTransform.forward * 0.5f;
            ambientFillLight.transform.rotation = cameraTransform.rotation;
        }

        if (hasFlashlight)
        {
            SyncHUD();
        }
    }

    // Nhặt pin đưa vào Hotbar (không sạc pin ngay khi nhặt)
    private void TryPickupNearbyBattery()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, pickupRange, ~0, QueryTriggerInteraction.Collide);
        GameObject nearestBattery = null;
        float bestDist = float.MaxValue;

        foreach (Collider col in hits)
        {
            if (col == null)
                continue;

            GameObject candidate = col.gameObject;
            if (pickedUpBatteries.Contains(candidate) || !IsBatteryObject(candidate))
                continue;

            float dist = Vector3.Distance(transform.position, candidate.transform.position);
            if (dist < bestDist)
            {
                bestDist = dist;
                nearestBattery = candidate;
            }
        }

        if (nearestBattery != null)
        {
            if (HotbarManager.Instance != null)
            {
                bool added = HotbarManager.Instance.TryAddItem(
                    batteryItemId,
                    batteryItemName,
                    ItemType.Battery,
                    batterySlotIcon,
                    1
                );

                if (!added)
                {
                    Debug.Log("Hotbar đã đầy, không thể nhặt thêm pin!");
                    return;
                }
            }

            pickedUpBatteries.Add(nearestBattery);

            if (pickupSound != null && audioSource != null)
                audioSource.PlayOneShot(pickupSound, pickupVolume);

            nearestBattery.SetActive(false);
            Destroy(nearestBattery);
            Debug.Log($"Đã cất pin vào slot: {nearestBattery.name}");
        }
    }

    // Gọi hàm này khi người chơi bấm phím slot (1-5) chứa pin trên Hotbar
    public void UseBatteryFromSlot()
    {
        AddBattery(replaceWithFullBattery ? -1f : batteryRestoreSeconds);
        Debug.Log("Đã lắp pin từ slot, pin đèn pin đã được sạc!");
    }

    private bool IsBatteryObject(GameObject obj)
    {
        if (!string.IsNullOrWhiteSpace(batteryTag))
        {
            try
            {
                if (obj.CompareTag(batteryTag))
                    return true;
            }
            catch
            {
            }
        }

        Transform current = obj.transform;
        while (current != null)
        {
            string lowerName = current.name.ToLower();
            if (lowerName.Contains("battery"))
                return true;
            current = current.parent;
        }

        return false;
    }

    void PickUpFlashlight()
    {
        hasFlashlight = true;

        if (pickupSound != null && audioSource != null)
            audioSource.PlayOneShot(pickupSound, pickupVolume);

        if (worldFlashlight != null)
        {
            Collider col = worldFlashlight.GetComponent<Collider>();
            if (col != null) col.enabled = false;

            Rigidbody rb = worldFlashlight.GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = true;

            if (flashlightHolder != null)
            {
                worldFlashlight.transform.SetParent(flashlightHolder);
                worldFlashlight.transform.localPosition = Vector3.zero;
                worldFlashlight.transform.localRotation = Quaternion.identity;
            }
            else
            {
                Debug.LogWarning("Chưa gán Flashlight Holder trong Inspector.");
            }
        }

        isTurnedOn = false;
        ApplyLightState();
        SyncHUD();

        Debug.Log("Đã nhặt đèn pin cầm trên tay!");
    }

    public void ToggleLight()
    {
        if (!hasFlashlight)
            return;

        if (!isTurnedOn)
        {
            if (currentBatterySeconds <= 0.01f)
            {
                if (emptyBatterySound != null && audioSource != null)
                    audioSource.PlayOneShot(emptyBatterySound, pickupVolume);
                SyncHUD();
                Debug.Log("Đèn pin đã hết pin, cần dùng pin trong slot để sạc lại!");
                return;
            }

            isTurnedOn = true;
            if (toggleSound != null && audioSource != null)
                audioSource.PlayOneShot(toggleSound, pickupVolume);
            Debug.Log("Đã bật sáng đèn!");
        }
        else
        {
            isTurnedOn = false;
            if (toggleSound != null && audioSource != null)
                audioSource.PlayOneShot(toggleSound, pickupVolume);
            Debug.Log("Đã tắt đèn!");
        }

        ApplyLightState();
        SyncHUD();
    }

    public void AddBattery(float customRestoreSeconds = -1f)
    {
        if (!hasFlashlight)
            hasFlashlight = true;

        if (replaceWithFullBattery && customRestoreSeconds < 0f)
        {
            currentBatterySeconds = maxBatterySeconds;
        }
        else
        {
            float addAmount = customRestoreSeconds >= 0f ? customRestoreSeconds : batteryRestoreSeconds;
            currentBatterySeconds = Mathf.Clamp(currentBatterySeconds + addAmount, 0f, maxBatterySeconds);
        }

        if (reloadBatterySound != null && audioSource != null)
            audioSource.PlayOneShot(reloadBatterySound, pickupVolume);

        ApplyLightState();
        SyncHUD();
    }

    private void ApplyLightState()
    {
        bool activeLight = hasFlashlight && isTurnedOn && currentBatterySeconds > 0.01f;

        float batteryFactor = maxBatterySeconds > 0f
            ? Mathf.Clamp01(currentBatterySeconds / (maxBatterySeconds * 0.15f))
            : 1f;
        float dimMultiplier = Mathf.Lerp(0.45f, 1f, batteryFactor);

        if (flashlightLight != null)
        {
            flashlightLight.enabled = activeLight;
            flashlightLight.intensity = baseMainLightIntensity * dimMultiplier;
        }

        if (ambientFillLight != null)
        {
            ambientFillLight.enabled = activeLight;
            ambientFillLight.intensity = baseAmbientLightIntensity * ambientFillRatio * dimMultiplier;
        }
    }

    private void SyncHUD()
    {
        int percentInt = Mathf.FloorToInt(CurrentBatteryPercent);

        if (batteryPercentText != null)
        {
            batteryPercentText.gameObject.SetActive(hasFlashlight);
            batteryPercentText.text = $"{percentInt}%";
            batteryPercentText.color = percentInt <= 20 ? Color.red : Color.white;
        }

        if (PlayerStatusHUD.Instance != null)
        {
            PlayerStatusHUD.Instance.SetFlashlightAvailable(hasFlashlight, hudFlashlightIcon);
            PlayerStatusHUD.Instance.UpdateBatteryUI(currentBatterySeconds, maxBatterySeconds, isTurnedOn);
        }
    }
}