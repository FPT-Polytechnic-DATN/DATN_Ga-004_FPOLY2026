
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections;

public class WakeUpBlur : MonoBehaviour
{
    [Header("Volume Settings")]
    public Volume volume;

    [Header("Aperture Settings")]
    public float startAperture = 1f;
    public float endAperture = 32f;

    [Header("Focal Length Settings")]
    public float startFocalLength = 300f;
    public float endFocalLength = 1f;

    [Header("Eye Settings")]
    [Range(0f, 1f)]
    public float eyeOpenThreshold = 0.8f;

    [Header("Fade Settings")]
    public float blurFadeDuration = 5f;

    private DepthOfField depthOfField;
    private bool blurStarted = false;

    void Start()
    {
        if (volume == null)
        {
            Debug.LogError("Chua gan Global Volume!");
            return;
        }

        if (!volume.profile.TryGet(out depthOfField))
        {
            Debug.LogError("Khong tim thay Depth Of Field!");
            return;
        }

        depthOfField.active = true;

        depthOfField.aperture.overrideState = true;
        depthOfField.focalLength.overrideState = true;

        depthOfField.aperture.value = startAperture;
        depthOfField.focalLength.value = startFocalLength;

        Debug.Log("WakeUpBlur Started!");
        Debug.Log("Focal Length: " +
            depthOfField.focalLength.value);
    }

    public void SetEyeOpen(float amount)
    {
        if (depthOfField == null || blurStarted)
            return;

        Debug.Log("Eye Open: " + amount);

        if (amount >= eyeOpenThreshold)
        {
            blurStarted = true;

            Debug.Log("BAT DAU GIAM BLUR!");

            StartCoroutine(RemoveBlur());
        }
    }

    IEnumerator RemoveBlur()
    {
        float timer = 0f;

        float startA = depthOfField.aperture.value;
        float startF = depthOfField.focalLength.value;

        while (timer < blurFadeDuration)
        {
            timer += Time.deltaTime;

            float progress = Mathf.Clamp01(
                timer / blurFadeDuration
            );

            float smooth = Mathf.SmoothStep(
                0f, 1f, progress
            );

            depthOfField.aperture.value = Mathf.Lerp(
                startA, endAperture, smooth
            );

            depthOfField.focalLength.value = Mathf.Lerp(
                startF, endFocalLength, smooth
            );

            Debug.Log("Focal Length: " +
                depthOfField.focalLength.value);

            yield return null;
        }

        depthOfField.aperture.value = endAperture;
        depthOfField.focalLength.value = endFocalLength;

        Debug.Log("DA HOAN THANH BLUR!");
    }
}
