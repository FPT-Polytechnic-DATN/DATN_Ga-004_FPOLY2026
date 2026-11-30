
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;

public class MainStoryTransition : MonoBehaviour
{
    [Header("Scene Settings")]
    public string sceneToLoad = "GameScene";

    [Header("Fade Settings")]
    public Image fadeImage;
    public float fadeDuration = 1.5f;

    [Header("Sound Settings")]
    public AudioClip clickSound;
    [Range(0f, 1f)]
    public float soundVolume = 1f;

    private AudioSource audioSource;
    private bool isLoading = false;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();

        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;

        if (fadeImage != null)
        {
            Color color = fadeImage.color;
            color.a = 0f;
            fadeImage.color = color;
            fadeImage.raycastTarget = false;
        }
    }

    public void StartGame()
    {
        if (isLoading) return;

        isLoading = true;
        StartCoroutine(LoadGame());
    }

    IEnumerator LoadGame()
    {
        // Play click sound
        if (clickSound != null)
            audioSource.PlayOneShot(clickSound, soundVolume);

        // Fade screen to black
        if (fadeImage != null)
        {
            float timer = 0f;
            Color color = fadeImage.color;

            while (timer < fadeDuration)
            {
                timer += Time.unscaledDeltaTime;

                color.a = Mathf.Clamp01(timer / fadeDuration);
                fadeImage.color = color;

                yield return null;
            }

            color.a = 1f;
            fadeImage.color = color;
        }

        // Wait for sound to finish if needed
        if (clickSound != null)
        {
            yield return new WaitForSecondsRealtime(
                Mathf.Max(0f, clickSound.length - fadeDuration)
            );
        }

        SceneManager.LoadScene(sceneToLoad);
    }
}
