using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerStatusHUD : MonoBehaviour
{
    public static PlayerStatusHUD Instance { get; private set; }

    [Header("Health UI (Dùng Slider hoặc Fill Image)")]
    [SerializeField] private Slider healthSlider;
    [SerializeField] private Image healthFillImage;
    [SerializeField] private TMP_Text healthText;

    [Header("Stick / Bat UI")]
    [SerializeField] private GameObject stickIconRoot;
    [SerializeField] private Image stickIconImage;

    [Header("Flashlight & Battery UI")]
    [SerializeField] private GameObject flashlightIconRoot;
    [SerializeField] private Image flashlightIconImage;
    [SerializeField] private Slider batterySlider;
    [SerializeField] private TMP_Text batteryPercentText;

    [Header("Battery Colors")]
    [SerializeField] private Color normalBatteryColor = Color.white;
    [SerializeField] private Color lowBatteryColor = Color.red;
    [SerializeField] private float lowBatteryThreshold = 20f;

    private bool hasStick;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (healthFillImage == null && healthSlider != null && healthSlider.fillRect != null)
        {
            healthFillImage = healthSlider.fillRect.GetComponent<Image>();
        }

        SetHasStick(false);
    }

    public void UpdateHealth(float currentHealth, float maxHealth)
    {
        float safeMax = Mathf.Max(1f, maxHealth);
        float clamped = Mathf.Clamp(currentHealth, 0f, safeMax);
        float ratio = clamped / safeMax;

        if (healthSlider != null)
        {
            healthSlider.minValue = 0f;
            healthSlider.maxValue = safeMax;
            healthSlider.value = clamped;
        }

        if (healthFillImage != null)
        {
            if (healthFillImage.type == Image.Type.Filled)
            {
                healthFillImage.fillAmount = ratio;
            }
        }

        if (healthText != null)
        {
            healthText.text = $"{Mathf.CeilToInt(clamped)}/{Mathf.CeilToInt(safeMax)}";
        }
    }

    public void SetHasStick(bool collected, Sprite customIcon = null)
    {
        hasStick = collected;

        if (stickIconRoot != null)
        {
            stickIconRoot.SetActive(hasStick);
        }

        if (stickIconImage != null && customIcon != null)
        {
            stickIconImage.sprite = customIcon;
        }
    }

    public bool HasStick() => hasStick;

    public void SetFlashlightAvailable(bool available, Sprite customIcon = null)
    {
        if (flashlightIconRoot != null)
        {
            flashlightIconRoot.SetActive(available);
        }

        if (flashlightIconImage != null && customIcon != null)
        {
            flashlightIconImage.sprite = customIcon;
        }
    }

    public void UpdateBatteryUI(float currentBattery, float maxBattery, bool isFlashlightOn)
    {
        float safeMax = Mathf.Max(0.01f, maxBattery);
        float clamped = Mathf.Clamp(currentBattery, 0f, safeMax);
        float percent = (clamped / safeMax) * 100f;

        if (batterySlider != null)
        {
            batterySlider.minValue = 0f;
            batterySlider.maxValue = safeMax;
            batterySlider.value = clamped;
        }

        if (batteryPercentText != null)
        {
            batteryPercentText.text = $"{Mathf.FloorToInt(percent)}%";
            batteryPercentText.color = percent <= lowBatteryThreshold ? lowBatteryColor : normalBatteryColor;
        }

        if (flashlightIconImage != null)
        {
            Color c = isFlashlightOn ? Color.white : new Color(0.55f, 0.55f, 0.55f, 1f);
            if (clamped <= 0.01f)
            {
                c = new Color(0.3f, 0.3f, 0.3f, 1f);
            }
            flashlightIconImage.color = c;
        }
    }
}