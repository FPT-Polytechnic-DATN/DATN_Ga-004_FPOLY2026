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

    [Header("Battery Pickup Settings")]
    public bool allowBatteryPickup = true;
    public string batteryTag = "";
    public float batteryRestoreSeconds = 30f;

    [Header("Battery Settings")]
    public float maxBatterySeconds = 60f;
    public float currentBatterySeconds = 60f;
    public float drainRatePerSecond = 0.4f;
    public bool replaceWithFullBattery = true;

    [Header("References & UI")]
    public Light flashlightLight;
    public Light ambientFillLight;
    [Range(0f, 1f)] public float ambientFillRatio = 0.25f;
    public Sprite hudFlashlightIcon;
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
        worldFlashlight = GameObject.FindWithTag("Flashlight");

        cameraTransform = Camera.main != null
            ? Camera.main.transform
            : GetComponentInChildren<Camera>()?.transform;

        isTurnedOn = false;
        ApplyLightState();
        SyncHUD();
    }

    void Update()
    {
        bool pressedPickup = Input.GetKeyDown(pickupKey) || Input.GetKeyDown(alternatePickupKey);

        if (!hasFlashlight && worldFlashlight != null)
        {
            if (Vector3.Distance(transform.position, worldFlashlight.transform.position) <= pickupRange && pressedPickup)
                PickUpFlashlight();
        }

        if (allowBatteryPickup && pressedPickup)
            TryPickupNearbyBattery();

        if (hasFlashlight && Input.GetKeyDown(turnOnKey))
            ToggleLight();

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
            SyncHUD();
    }

    void PickUpFlashlight()
    {
        hasFlashlight = true;

        if (pickupSound != null && audioSource != null)
            audioSource.PlayOneShot(pickupSound, pickupVolume);

        // Tắt luôn đèn pin trên bàn
        if (worldFlashlight != null)
            worldFlashlight.SetActive(false);

        isTurnedOn = false;
        ApplyLightState();
        SyncHUD();
    }

    public void ToggleLight()
    {
        if (!hasFlashlight) return;

        if (!isTurnedOn)
        {
            if (currentBatterySeconds <= 0.01f)
            {
                if (emptyBatterySound != null && audioSource != null)
                    audioSource.PlayOneShot(emptyBatterySound, pickupVolume);
                SyncHUD();
                return;
            }
            isTurnedOn = true;
        }
        else
        {
            isTurnedOn = false;
        }

        if (toggleSound != null && audioSource != null)
            audioSource.PlayOneShot(toggleSound, pickupVolume);

        ApplyLightState();
        SyncHUD();
    }

    public void AddBattery(float customRestoreSeconds = -1f)
    {
        if (!hasFlashlight) hasFlashlight = true;

        if (replaceWithFullBattery && customRestoreSeconds < 0f)
            currentBatterySeconds = maxBatterySeconds;
        else
        {
            float addAmount = customRestoreSeconds >= 0f ? customRestoreSeconds : batteryRestoreSeconds;
            currentBatterySeconds = Mathf.Clamp(currentBatterySeconds + addAmount, 0f, maxBatterySeconds);
        }

        if (reloadBatterySound != null && audioSource != null)
            audioSource.PlayOneShot(reloadBatterySound, pickupVolume);

        SyncHUD();
    }

    private void TryPickupNearbyBattery()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, pickupRange, ~0, QueryTriggerInteraction.Collide);
        GameObject nearestBattery = null;
        float bestDist = float.MaxValue;

        foreach (Collider col in hits)
        {
            if (col == null) continue;
            GameObject candidate = col.gameObject;
            if (pickedUpBatteries.Contains(candidate) || !IsBatteryObject(candidate)) continue;

            float dist = Vector3.Distance(transform.position, candidate.transform.position);
            if (dist < bestDist)
            {
                bestDist = dist;
                nearestBattery = candidate;
            }
        }

        if (nearestBattery != null)
        {
            pickedUpBatteries.Add(nearestBattery);
            AddBattery(batteryRestoreSeconds);
            nearestBattery.SetActive(false);
            Destroy(nearestBattery);
        }
    }

    private bool IsBatteryObject(GameObject obj)
    {
        if (!string.IsNullOrWhiteSpace(batteryTag))
        {
            try { if (obj.CompareTag(batteryTag)) return true; }
            catch { }
        }

        Transform current = obj.transform;
        while (current != null)
        {
            if (current.name.ToLower().Contains("battery")) return true;
            current = current.parent;
        }
        return false;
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
            flashlightLight.gameObject.SetActive(true);
            flashlightLight.enabled = activeLight;
            flashlightLight.intensity = baseMainLightIntensity * dimMultiplier;
        }

        if (ambientFillLight != null)
        {
            ambientFillLight.gameObject.SetActive(true);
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