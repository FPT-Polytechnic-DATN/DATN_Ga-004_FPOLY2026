using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(AudioSource))]
public class PlayerVitality : MonoBehaviour
{
    [Header("Health Settings")]
    public float maxHealth = 100f;
    public float currentHealth = 100f;
    public float invulnerabilityDuration = 0.6f;

    [Header("UI Health Bar")]
    public Slider healthSlider;
    public Image healthFillImage;
    public float uiSmoothSpeed = 8f;

    [Header("Low Health Blood Overlay")]
    public Image lowHealthBloodOverlay;
    [Tooltip("Máu bắt đầu hiện vết đỏ rõ rệt (ví dụ 60 = dưới 60 máu bắt đầu đậm dần).")]
    public float bloodStartThreshold = 60f;
    [Range(0f, 1f)] public float maxBloodAlpha = 0.85f;
    public float bloodFadeSpeed = 6f;

    [Header("Audio (Optional)")]
    public AudioClip hurtSound;
    public AudioClip deathSound;
    [Range(0f, 1f)] public float sfxVolume = 1f;

    private float displayedHealth;
    private float lastHitTime = -999f;
    private bool isDead = false;
    private AudioSource audioSource;

    public bool IsDead => isDead;
    public float CurrentHealth => currentHealth;

    private void Start()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;

        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
        displayedHealth = currentHealth;

        if (healthSlider != null)
        {
            healthSlider.minValue = 0f;
            healthSlider.maxValue = maxHealth;
            healthSlider.value = displayedHealth;
        }

        UpdateVisuals(instant: true);
    }

    private void Update()
    {
        displayedHealth = Mathf.Lerp(displayedHealth, currentHealth, Time.deltaTime * uiSmoothSpeed);
        if (Mathf.Abs(displayedHealth - currentHealth) < 0.01f)
            displayedHealth = currentHealth;

        UpdateVisuals(instant: false);
    }

    public void TakeDamage(float damage)
    {
        if (isDead || damage <= 0f)
            return;

        if (Time.time - lastHitTime < invulnerabilityDuration)
            return;

        lastHitTime = Time.time;
        currentHealth = Mathf.Clamp(currentHealth - damage, 0f, maxHealth);

        if (hurtSound != null && audioSource != null)
            audioSource.PlayOneShot(hurtSound, sfxVolume);

        if (currentHealth <= 0f && !isDead)
        {
            Die();
        }
    }

    public void Heal(float amount)
    {
        if (amount <= 0f)
            return;

        if (isDead && currentHealth <= 0f)
            isDead = false;

        currentHealth = Mathf.Clamp(currentHealth + amount, 0f, maxHealth);
        displayedHealth = currentHealth;
        UpdateVisuals(instant: true);
    }
    private void UpdateVisuals(bool instant)
    {
        if (healthSlider != null)
        {
            healthSlider.value = instant ? currentHealth : displayedHealth;
        }

        float healthRatio = maxHealth > 0f ? Mathf.Clamp01(currentHealth / maxHealth) : 0f;

        if (healthFillImage != null)
        {
            healthFillImage.color = Color.Lerp(Color.red, Color.green, healthRatio);
        }

        if (lowHealthBloodOverlay != null)
        {
            float targetAlpha = 0f;
            if (currentHealth < bloodStartThreshold)
            {
                float lowFactor = 1f - Mathf.Clamp01(currentHealth / Mathf.Max(1f, bloodStartThreshold));
                targetAlpha = lowFactor * maxBloodAlpha;
            }

            Color c = lowHealthBloodOverlay.color;
            c.r = 1f;
            c.g = 1f;
            c.b = 1f;
            c.a = instant ? targetAlpha : Mathf.Lerp(c.a, targetAlpha, Time.deltaTime * bloodFadeSpeed);
            lowHealthBloodOverlay.color = c;
            lowHealthBloodOverlay.raycastTarget = false;
        }
    }

    private void Die()
    {
        isDead = true;
        if (deathSound != null && audioSource != null)
            audioSource.PlayOneShot(deathSound, sfxVolume);

        Debug.Log("[PlayerVitality] Player đã hết máu!");
    }
}