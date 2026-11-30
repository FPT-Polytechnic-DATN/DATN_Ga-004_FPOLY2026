
using UnityEngine;
using System.Collections;

public class EyeOpening : MonoBehaviour
{
    [Header("Eyelid References")]
    public RectTransform topEyelid;
    public RectTransform bottomEyelid;

    [Header("Blur Settings")]
    public WakeUpBlur wakeUpBlur;

    [Header("Blink Settings")]
    public int blinkCount = 2;
    public float blinkSpeed = 1.5f;
    public float waitBetweenBlink = 0.8f;

    [Header("Eyelid Movement")]
    public float topMoveDistance = 600f;
    public float bottomMoveDistance = 600f;

    [Header("Final Opening Effect")]
    public float hideDuration = 2f;
    public float hideDistance = 1500f;

    private Vector2 topOpenPosition;
    private Vector2 bottomOpenPosition;

    private bool isPlaying = false;

    void Start()
    {
        if (topEyelid == null || bottomEyelid == null)
        {
            Debug.LogError("Chua gan Top Eyelid hoac Bottom Eyelid!");
            return;
        }

        // Luu vi tri khi mat mo
        topOpenPosition = topEyelid.anchoredPosition;
        bottomOpenPosition = bottomEyelid.anchoredPosition;

        // Bat dau voi mat nham
        SetEye(0f);

        StartCoroutine(OpeningSequence());
    }

    IEnumerator OpeningSequence()
    {
        if (isPlaying)
            yield break;

        isPlaying = true;

        yield return new WaitForSeconds(waitBetweenBlink);

        // Mo mat lan dau
        yield return StartCoroutine(AnimateEye(0f, 1f));

        // Chop mat
        for (int i = 0; i < blinkCount; i++)
        {
            yield return new WaitForSeconds(waitBetweenBlink);

            yield return StartCoroutine(AnimateEye(1f, 0f));
            yield return StartCoroutine(AnimateEye(0f, 1f));
        }

        // Dam bao mat mo hoan toan
        SetEye(1f);

        yield return new WaitForSeconds(0.3f);

        // Hai tam den tach ra hai huong
        yield return StartCoroutine(HideEyelidsSmoothly());

        isPlaying = false;
    }

    IEnumerator AnimateEye(float from, float to)
    {
        float timer = 0f;

        while (timer < blinkSpeed)
        {
            timer += Time.deltaTime;

            float progress = Mathf.Clamp01(timer / blinkSpeed);
            float smooth = Mathf.SmoothStep(0f, 1f, progress);

            float amount = Mathf.Lerp(from, to, smooth);

            SetEye(amount);

            yield return null;
        }

        SetEye(to);
    }

    void SetEye(float amount)
    {
        amount = Mathf.Clamp01(amount);

        // Mi mat tren
        if (topEyelid != null)
        {
            Vector2 closedPosition =
                topOpenPosition + Vector2.down * topMoveDistance;

            topEyelid.anchoredPosition = Vector2.Lerp(
                closedPosition,
                topOpenPosition,
                amount
            );
        }

        // Mi mat duoi
        if (bottomEyelid != null)
        {
            Vector2 closedPosition =
                bottomOpenPosition + Vector2.up * bottomMoveDistance;

            bottomEyelid.anchoredPosition = Vector2.Lerp(
                closedPosition,
                bottomOpenPosition,
                amount
            );
        }

        // Gui do mo mat sang WakeUpBlur
        if (wakeUpBlur != null)
        {
            wakeUpBlur.SetEyeOpen(amount);
        }
    }

    IEnumerator HideEyelidsSmoothly()
    {
        float timer = 0f;

        Vector2 topStart = topEyelid.anchoredPosition;
        Vector2 bottomStart = bottomEyelid.anchoredPosition;

        // Tam den tren di len
        Vector2 topEnd =
            topStart + Vector2.up * hideDistance;

        // Tam den duoi di xuong
        Vector2 bottomEnd =
            bottomStart + Vector2.down * hideDistance;

        while (timer < hideDuration)
        {
            timer += Time.deltaTime;

            float progress = Mathf.Clamp01(timer / hideDuration);

            // Chuyen dong cham dan muot
            float smooth = Mathf.SmoothStep(
                0f,
                1f,
                progress
            );

            // Di chuyen tam tren len
            topEyelid.anchoredPosition = Vector2.Lerp(
                topStart,
                topEnd,
                smooth
            );

            // Di chuyen tam duoi xuong
            bottomEyelid.anchoredPosition = Vector2.Lerp(
                bottomStart,
                bottomEnd,
                smooth
            );

            yield return null;
        }

        // Dam bao di chuyen het vi tri
        topEyelid.anchoredPosition = topEnd;
        bottomEyelid.anchoredPosition = bottomEnd;

        // Tat hai tam den
        topEyelid.gameObject.SetActive(false);
        bottomEyelid.gameObject.SetActive(false);

        Debug.Log("Da mo toan bo man hinh!");
    }
}
