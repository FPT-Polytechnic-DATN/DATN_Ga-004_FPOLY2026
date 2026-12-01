
using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

public class MenuHover : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler
{
    [Header("Hover Settings")]
    public float hoverScale = 1.12f;
    public float transitionSpeed = 12f;

    [Header("Color Settings")]
    public Color hoverColor = Color.white;

    [Header("Sound Settings")]
    public AudioClip hoverSound;
    [Range(0f, 1f)]
    public float hoverVolume = 0.7f;

    private TMP_Text text;
    private RectTransform rect;
    private Vector3 originalScale;
    private Color originalColor;

    private bool isHovering = false;
    private AudioSource audioSource;

    void Awake()
    {
        text = GetComponent<TMP_Text>();
        rect = GetComponent<RectTransform>();

        originalScale = rect.localScale;
        originalColor = text.color;

        text.raycastTarget = true;

        audioSource = GetComponent<AudioSource>();

        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
        audioSource.volume = hoverVolume;
    }

    void Update()
    {
        Vector3 targetScale = isHovering
            ? originalScale * hoverScale
            : originalScale;

        Color targetColor = isHovering
            ? hoverColor
            : originalColor;

        rect.localScale = Vector3.Lerp(
            rect.localScale,
            targetScale,
            Time.unscaledDeltaTime * transitionSpeed
        );

        text.color = Color.Lerp(
            text.color,
            targetColor,
            Time.unscaledDeltaTime * transitionSpeed
        );
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (isHovering) return;

        isHovering = true;

        if (hoverSound != null)
        {
            audioSource.PlayOneShot(
                hoverSound,
                hoverVolume
            );
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovering = false;
    }
}
