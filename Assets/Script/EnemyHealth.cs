using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

public class EnemyHealth : MonoBehaviour
{
    [Header("Health Settings")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float currentHealth;
    [SerializeField] private float smoothSpeed = 12f;

    [Header("UI & Anchor")]
    [SerializeField] private Transform headAnchor;
    [SerializeField] private Vector3 localOffset = new Vector3(0f, 2.1f, 0f);
    [SerializeField] private Canvas healthCanvas;
    [SerializeField] private Image fillImage;
    [SerializeField] private Slider healthSlider;
    [SerializeField] private Gradient healthGradient;
    [SerializeField] private bool faceCamera = true;
    [SerializeField] private bool hideWhenFull = false;

    [Header("Death Settings")]
    [SerializeField] private bool destroyOnDeath = false;
    [SerializeField] private float deathAnimationDelay = 0.25f;
    [SerializeField] private bool debugLogs = true;

    public float MaxHealth => maxHealth;
    public float CurrentHealth => currentHealth;
    public bool IsDead => currentHealth <= 0f || hasDied;

    private float targetRatio = 1f;
    private float visualRatio = 1f;
    private Camera activeCamera;
    private bool hasDied;
    private Coroutine deathRoutine;

    private void Awake()
    {
        currentHealth = Mathf.Max(1f, maxHealth);
        targetRatio = Mathf.Clamp01(currentHealth / maxHealth);
        visualRatio = targetRatio;
        hasDied = false;

        ResolveUIReferences();
        ConfigureUIElements();
        ResolveCamera();
        UpdateVisualsImmediate(visualRatio);
    }

    private void OnEnable()
    {
        if (hasDied && currentHealth > 0f)
        {
            hasDied = false;
            targetRatio = Mathf.Clamp01(currentHealth / maxHealth);
            visualRatio = targetRatio;
            UpdateVisualsImmediate(visualRatio);
        }
    }

    private void LateUpdate()
    {
        float nextVisual = Mathf.MoveTowards(visualRatio, targetRatio, Time.unscaledDeltaTime * smoothSpeed);
        if (Mathf.Abs(nextVisual - targetRatio) < 0.0005f)
        {
            nextVisual = targetRatio;
        }

        visualRatio = nextVisual;
        UpdateVisualsImmediate(visualRatio);

        if (healthCanvas == null || !healthCanvas.gameObject.activeInHierarchy)
            return;

        Vector3 basePos = headAnchor != null ? headAnchor.position : transform.position;
        healthCanvas.transform.position = basePos + localOffset;

        if (!faceCamera)
            return;

        if (activeCamera == null || !activeCamera.isActiveAndEnabled)
        {
            ResolveCamera();
        }

        if (activeCamera != null)
        {
            Vector3 lookDir = healthCanvas.transform.position - activeCamera.transform.position;
            if (lookDir.sqrMagnitude > 0.0001f)
            {
                healthCanvas.transform.rotation = Quaternion.LookRotation(lookDir);
            }
        }
    }

    private void ResolveUIReferences()
    {
        if (healthCanvas == null)
        {
            healthCanvas = GetComponentInChildren<Canvas>(true);
        }

        if (healthSlider == null && healthCanvas != null)
        {
            healthSlider = healthCanvas.GetComponentInChildren<Slider>(true);
        }

        if (fillImage == null)
        {
            if (healthSlider != null && healthSlider.fillRect != null)
            {
                fillImage = healthSlider.fillRect.GetComponent<Image>();
            }

            if (fillImage == null && healthCanvas != null)
            {
                Image[] images = healthCanvas.GetComponentsInChildren<Image>(true);
                foreach (Image img in images)
                {
                    if (img.gameObject.name.ToLower().Contains("fill"))
                    {
                        fillImage = img;
                        break;
                    }
                }
            }
        }

        if (healthSlider == null && fillImage != null)
        {
            healthSlider = fillImage.GetComponentInParent<Slider>();
        }
    }

    private void ConfigureUIElements()
    {
        if (healthSlider != null)
        {
            healthSlider.minValue = 0f;
            healthSlider.maxValue = 1f;
            healthSlider.wholeNumbers = false;
            healthSlider.value = visualRatio;
        }

        if (fillImage != null)
        {
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImage.fillAmount = visualRatio;
        }

        if (healthCanvas != null && hideWhenFull)
        {
            healthCanvas.gameObject.SetActive(targetRatio < 1f && currentHealth > 0f);
        }
    }

    private void UpdateVisualsImmediate(float ratio)
    {
        float clamped = Mathf.Clamp01(ratio);

        if (fillImage != null)
        {
            fillImage.fillAmount = clamped;
        }

        if (healthSlider != null)
        {
            healthSlider.value = clamped;
        }

        if (fillImage != null && healthGradient != null && healthGradient.colorKeys.Length > 0)
        {
            fillImage.color = healthGradient.Evaluate(clamped);
        }
    }

    private void ResolveCamera()
    {
        activeCamera = Camera.main;
        if (activeCamera == null)
        {
            activeCamera = FindFirstObjectByType<Camera>();
        }
    }

    public void SetMaxHealth(float newMaxHealth, bool refill = true)
    {
        maxHealth = Mathf.Max(1f, newMaxHealth);
        currentHealth = refill ? maxHealth : Mathf.Clamp(currentHealth, 0f, maxHealth);
        targetRatio = Mathf.Clamp01(currentHealth / maxHealth);
        visualRatio = targetRatio;
        UpdateVisualsImmediate(visualRatio);
    }

    public void TakeDamage(int damage)
    {
        TakeDamage((float)damage);
    }

    public void TakeDamage(float damage)
    {
        if (damage <= 0f || hasDied)
            return;

        currentHealth = Mathf.Clamp(currentHealth - damage, 0f, maxHealth);
        targetRatio = maxHealth > 0f ? Mathf.Clamp01(currentHealth / maxHealth) : 0f;

        if (debugLogs)
        {
            Debug.Log($"[EnemyHealth] {name} -{damage} HP -> {currentHealth}/{maxHealth} (ratio={targetRatio:0.00}, fill={(fillImage != null ? fillImage.name : "null")})");
        }

        if (healthCanvas != null && hideWhenFull)
        {
            healthCanvas.gameObject.SetActive(targetRatio < 1f && currentHealth > 0f);
        }

        if (currentHealth <= 0f)
        {
            StartDeathSequence();
        }
    }

    public void Heal(float amount)
    {
        if (amount <= 0f || hasDied)
            return;

        currentHealth = Mathf.Clamp(currentHealth + amount, 0f, maxHealth);
        targetRatio = maxHealth > 0f ? Mathf.Clamp01(currentHealth / maxHealth) : 0f;

        if (healthCanvas != null && hideWhenFull)
        {
            healthCanvas.gameObject.SetActive(targetRatio < 1f && currentHealth > 0f);
        }
    }

    private void StartDeathSequence()
    {
        if (hasDied)
            return;

        hasDied = true;
        targetRatio = 0f;

        if (debugLogs)
        {
            Debug.Log($"[EnemyHealth] {name} đã hết máu!");
        }

        NavMeshAgent agent = GetComponentInChildren<NavMeshAgent>();
        if (agent != null)
        {
            if (agent.isOnNavMesh)
            {
                agent.isStopped = true;
            }
            agent.enabled = false;
        }

        Collider[] cols = GetComponentsInChildren<Collider>(true);
        foreach (Collider col in cols)
        {
            col.enabled = false;
        }

        Rigidbody[] bodies = GetComponentsInChildren<Rigidbody>(true);
        foreach (Rigidbody rb in bodies)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
        }

        if (deathRoutine != null)
        {
            StopCoroutine(deathRoutine);
        }
        deathRoutine = StartCoroutine(FinishDeathAfterBarDrains());
    }

    private IEnumerator FinishDeathAfterBarDrains()
    {
        float waitTimer = 0f;
        float maxWait = Mathf.Max(0.15f, deathAnimationDelay);

        while (visualRatio > 0.01f && waitTimer < maxWait)
        {
            waitTimer += Time.unscaledDeltaTime;
            yield return null;
        }

        visualRatio = 0f;
        UpdateVisualsImmediate(0f);

        if (healthCanvas != null)
        {
            healthCanvas.gameObject.SetActive(false);
        }

        if (destroyOnDeath)
        {
            Destroy(gameObject);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }
}