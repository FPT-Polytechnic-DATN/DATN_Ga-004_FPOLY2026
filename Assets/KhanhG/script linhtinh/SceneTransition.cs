
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class SceneTransition : MonoBehaviour
{
    public static SceneTransition Instance;

    public float duration = 0.5f;

    private bool isMoving = false;

    private RectTransform menuCanvas;
    private RectTransform settingsCanvas;

    private Scene menuScene;
    private Scene settingsScene;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)
            && !isMoving
            && SceneManager.GetActiveScene().name == "Menu3")
        {
            BackToMenu();
        }
    }

    public void OpenSettings()
    {
        if (!isMoving &&
            SceneManager.GetActiveScene().name == "menu")
        {
            StartCoroutine(LoadSettings());
        }
    }

    public void BackToMenu()
    {
        if (!isMoving &&
            SceneManager.GetActiveScene().name == "Menu3")
        {
            StartCoroutine(LoadMenu());
        }
    }

    RectTransform GetSceneCanvas(Scene scene)
    {
        foreach (GameObject obj in scene.GetRootGameObjects())
        {
            Canvas canvas = obj.GetComponentInChildren<Canvas>();

            if (canvas != null)
                return canvas.transform as RectTransform;
        }

        return null;
    }

    IEnumerator LoadSettings()
    {
        isMoving = true;

        menuScene = SceneManager.GetActiveScene();
        menuCanvas = GetSceneCanvas(menuScene);

        AsyncOperation load =
            SceneManager.LoadSceneAsync("Menu3", LoadSceneMode.Additive);

        while (!load.isDone)
            yield return null;

        settingsScene = SceneManager.GetSceneByName("Menu3");
        settingsCanvas = GetSceneCanvas(settingsScene);

        if (menuCanvas == null || settingsCanvas == null)
        {
            Debug.LogError("Không tìm thấy Canvas!");
            isMoving = false;
            yield break;
        }

        SceneManager.SetActiveScene(settingsScene);

        float width = settingsCanvas.rect.width;

        settingsCanvas.anchoredPosition =
            new Vector2(width, 0);

        yield return Animate(
            menuCanvas, new Vector2(-width, 0),
            settingsCanvas, Vector2.zero
        );

        yield return SceneManager.UnloadSceneAsync(menuScene);

        isMoving = false;
    }

    IEnumerator LoadMenu()
    {
        isMoving = true;

        settingsScene = SceneManager.GetActiveScene();

        AsyncOperation load =
            SceneManager.LoadSceneAsync("menu", LoadSceneMode.Additive);

        while (!load.isDone)
            yield return null;

        menuScene = SceneManager.GetSceneByName("menu");
        menuCanvas = GetSceneCanvas(menuScene);

        if (menuCanvas == null || settingsCanvas == null)
        {
            Debug.LogError("Không tìm thấy Canvas!");
            isMoving = false;
            yield break;
        }

        SceneManager.SetActiveScene(menuScene);

        float width = menuCanvas.rect.width;

        menuCanvas.anchoredPosition =
            new Vector2(-width, 0);

        yield return Animate(
            settingsCanvas, new Vector2(width, 0),
            menuCanvas, Vector2.zero
        );

        yield return SceneManager.UnloadSceneAsync(settingsScene);

        isMoving = false;
    }

    IEnumerator Animate(
        RectTransform oldCanvas, Vector2 oldEnd,
        RectTransform newCanvas, Vector2 newEnd)
    {
        Vector2 oldStart = oldCanvas.anchoredPosition;
        Vector2 newStart = newCanvas.anchoredPosition;

        float time = 0;

        while (time < duration)
        {
            time += Time.unscaledDeltaTime;

            float t = Mathf.SmoothStep(
                0, 1, Mathf.Clamp01(time / duration)
            );

            oldCanvas.anchoredPosition =
                Vector2.Lerp(oldStart, oldEnd, t);

            newCanvas.anchoredPosition =
                Vector2.Lerp(newStart, newEnd, t);

            yield return null;
        }

        oldCanvas.anchoredPosition = oldEnd;
        newCanvas.anchoredPosition = newEnd;
    }
}
