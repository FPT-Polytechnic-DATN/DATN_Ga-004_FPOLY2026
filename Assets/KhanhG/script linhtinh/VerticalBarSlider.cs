
using UnityEngine;
using UnityEngine.EventSystems;

public class VerticalBarSlider : MonoBehaviour,
    IPointerDownHandler,
    IDragHandler
{
    [Header("UI References")]
    public RectTransform track;
    public RectTransform whiteBar;

    [Header("Settings")]
    public float scrollStep = 15f;
    public bool invertScroll = false;

    void Update()
    {
        // Nhận lăn chuột ở bất kỳ đâu trên màn hình
        float scroll = Input.mouseScrollDelta.y;

        if (scroll != 0)
        {
            float direction = invertScroll ? -1f : 1f;

            float newY = whiteBar.anchoredPosition.y
                + scroll * scrollStep * direction;

            MoveBar(newY);
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        UpdateBar(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        UpdateBar(eventData);
    }

    void UpdateBar(PointerEventData eventData)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
            track,
            eventData.position,
            eventData.pressEventCamera,
            out Vector2 localPoint))
            return;

        MoveBar(localPoint.y);
    }

    void MoveBar(float y)
    {
        y = Mathf.Clamp(y, -33.6f, 36f);

        whiteBar.anchoredPosition = new Vector2(
            whiteBar.anchoredPosition.x,
            y
        );
    }
}
