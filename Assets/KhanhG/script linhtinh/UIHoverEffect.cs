
using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

public class UIHoverEffect : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerClickHandler
{
    public AudioSource audioSource;
    public AudioClip hoverSound;
    public AudioClip clickSound;

    public TMP_Text targetText;

    private static UIHoverEffect currentSelected;

    private Color normalColor = new Color(148f / 255f, 148f / 255f, 148f / 255f, 1f);
    private Color brightColor = Color.white;

    private bool isSelected = false;

    void Start()
    {
        if (targetText == null)
            targetText = GetComponent<TMP_Text>();

        if (targetText != null)
            targetText.color = normalColor;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!isSelected && targetText != null)
            targetText.color = brightColor;

        if (audioSource != null && hoverSound != null)
            audioSource.PlayOneShot(hoverSound);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!isSelected && targetText != null)
            targetText.color = normalColor;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        // Tắt tab đang được chọn trước đó
        if (currentSelected != null && currentSelected != this)
        {
            currentSelected.isSelected = false;
            currentSelected.targetText.color = normalColor;
        }

        // Chọn tab mới
        currentSelected = this;
        isSelected = true;

        if (targetText != null)
            targetText.color = brightColor;

        if (audioSource != null && clickSound != null)
            audioSource.PlayOneShot(clickSound);
    }
}
