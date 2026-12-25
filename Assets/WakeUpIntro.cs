using System;
using UnityEngine;

// Gắn lên Player. Vừa vào game là tự chạy: mở mắt, nhìn trái, nhìn phải, ngồi dậy, đứng lên.
[DefaultExecutionOrder(2000)] // chạy sau mọi script camera khác
public class WakeUpIntro : MonoBehaviour
{
    [Serializable]
    public class Step
    {
        public string name;
        public float duration;     // thời gian chuyển sang tư thế này (giây)
        public float lower;        // camera thấp hơn lúc đứng bao nhiêu mét
        public float back;         // camera lùi về sau bao nhiêu mét
        public Vector3 angle;      // X: âm = nhìn lên, Y: âm = nhìn trái, Z: nghiêng đầu
        public float eyes;         // 0 = nhắm, 1 = mở
    }

    [Tooltip("Kéo vào đây các script di chuyển, xoay chuột, PlayerGun, ClueManager.")]
    public MonoBehaviour[] disableWhileWaking;
    [Tooltip("Kéo vào đây Canvas HUD, tay và súng nếu không muốn thấy lúc đang tỉnh.")]
    public GameObject[] hideWhileWaking;
    public AudioClip wakeSound;

    public Step[] steps =
    {
        New("Nằm, nhắm mắt",   1.5f, 1.00f, 0.3f, -75f,   0f,   0f, 0f),
        New("Hé mắt",          1.2f, 1.00f, 0.3f, -75f,   0f,   0f, 0.4f),
        New("Chớp mắt",        0.4f, 1.00f, 0.3f, -75f,   0f,   0f, 0.05f),
        New("Mở mắt",          1.0f, 1.00f, 0.3f, -70f,   0f,   0f, 1f),
        New("Quay trái",       1.6f, 1.00f, 0.3f, -20f, -60f,  20f, 1f),
        New("Quay phải",       2.2f, 1.00f, 0.3f, -20f,  60f, -20f, 1f),
        New("Nhìn lại giữa",   1.2f, 0.95f, 0.3f, -35f,   0f,   0f, 1f),
        New("Ngồi dậy",        2.0f, 0.55f, 0.1f,  30f,   0f,   0f, 1f),
        New("Ngồi thở",        1.2f, 0.55f, 0.1f,  15f, -10f,   3f, 1f),
        New("Đứng dậy",        1.8f, 0.10f, 0.0f,  12f,   0f,  -5f, 1f),
        New("Đứng vững",       0.8f, 0.00f, 0.0f,   0f,   0f,   0f, 1f),
    };

    private Camera cam;
    private Vector3 standLocalPosition;
    private Quaternion standLocalRotation;
    private bool[] wasEnabled;
    private bool[] wasActive;
    private bool playing;
    private int index = 1;
    private float time;
    private float eyes;
    private Texture2D eyeMask;             // đen xung quanh, trong suốt hình con mắt ở giữa

    private static Step New(string name, float duration, float lower, float back,
                            float x, float y, float z, float eyes)
    {
        return new Step
        {
            name = name,
            duration = duration,
            lower = lower,
            back = back,
            angle = new Vector3(x, y, z),
            eyes = eyes
        };
    }

    private void Start()
    {
        cam = Camera.main;
        if (cam == null || steps.Length < 2) { enabled = false; return; }

        // Ghi nhớ tư thế đứng để kết thúc đúng vị trí này.
        standLocalPosition = cam.transform.localPosition;
        standLocalRotation = cam.transform.localRotation;

        // Khóa điều khiển.
        wasEnabled = new bool[disableWhileWaking != null ? disableWhileWaking.Length : 0];
        for (int i = 0; i < wasEnabled.Length; i++)
        {
            MonoBehaviour script = disableWhileWaking[i];
            if (script == null || script == this) continue;
            wasEnabled[i] = script.enabled;
            script.enabled = false;
        }

        wasActive = new bool[hideWhileWaking != null ? hideWhileWaking.Length : 0];
        for (int i = 0; i < wasActive.Length; i++)
        {
            if (hideWhileWaking[i] == null) continue;
            wasActive[i] = hideWhileWaking[i].activeSelf;
            hideWhileWaking[i].SetActive(false);
        }

        playing = true;
        eyes = steps[0].eyes;
        if (wakeSound != null) AudioSource.PlayClipAtPoint(wakeSound, cam.transform.position);
    }

    private void LateUpdate()
    {
        if (!playing) return;

        time += Mathf.Min(Time.deltaTime, 0.05f); // không bị nhảy cóc khi frame đầu tải lâu

        // Bước đầu tiên: nằm yên trong "duration" giây của nó.
        Step from = steps[index - 1];
        Step to = steps[index];
        float wait = index == 1 ? steps[0].duration : 0f;
        float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((time - wait) / Mathf.Max(0.01f, to.duration)));

        Apply(Mathf.Lerp(from.lower, to.lower, t),
              Mathf.Lerp(from.back, to.back, t),
              Quaternion.Slerp(Quaternion.Euler(from.angle), Quaternion.Euler(to.angle), t));
        eyes = Mathf.Lerp(from.eyes, to.eyes, t);

        if (time < wait + to.duration) return;
        time = 0f;
        index++;
        if (index >= steps.Length) Finish();
    }

    private void Apply(float lower, float back, Quaternion look)
    {
        Transform view = cam.transform;
        Transform parent = view.parent;

        Vector3 standPosition = parent != null ? parent.TransformPoint(standLocalPosition) : standLocalPosition;
        Quaternion standRotation = parent != null ? parent.rotation * standLocalRotation : standLocalRotation;

        view.position = standPosition + Vector3.down * lower - transform.forward * back;
        view.rotation = standRotation * look;
    }

    private void Finish()
    {
        playing = false;
        eyes = 1f;
        cam.transform.localPosition = standLocalPosition;
        cam.transform.localRotation = standLocalRotation;

        for (int i = 0; i < wasActive.Length; i++)
            if (hideWhileWaking[i] != null) hideWhileWaking[i].SetActive(wasActive[i]);

        for (int i = 0; i < wasEnabled.Length; i++)
            if (disableWhileWaking[i] != null && disableWhileWaking[i] != this && wasEnabled[i])
                disableWhileWaking[i].enabled = true;
    }

    // Mí mắt cong: chỗ nhìn thấy là hình vòng cung, mép mờ dần, mở to dần cho tới hết màn hình.
    private void OnGUI()
    {
        if (!playing || eyes >= 0.999f) return;

        GUI.depth = -100;
        Color old = GUI.color;
        float w = Screen.width, h = Screen.height;
        float eyeWidth = w * Mathf.Lerp(1.1f, 1.8f, eyes);
        float eyeHeight = h * 1.9f * eyes;

        if (eyeHeight < 2f) // nhắm hẳn
        {
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0f, 0f, w, h), Texture2D.whiteTexture);
            GUI.color = old;
            return;
        }

        if (eyeMask == null) eyeMask = CreateEyeMask(256);
        Rect eye = new Rect((w - eyeWidth) / 2f, (h - eyeHeight) / 2f, eyeWidth, eyeHeight);
        GUI.color = Color.white;
        GUI.DrawTexture(eye, eyeMask, ScaleMode.StretchToFill, true);

        // Tô đen phần màn hình nằm ngoài hình mắt.
        GUI.color = Color.black;
        if (eye.yMin > 0f)
        {
            GUI.DrawTexture(new Rect(0f, 0f, w, eye.yMin + 1f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0f, eye.yMax - 1f, w, h - eye.yMax + 1f), Texture2D.whiteTexture);
        }
        if (eye.xMin > 0f)
        {
            GUI.DrawTexture(new Rect(0f, 0f, eye.xMin + 1f, h), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(eye.xMax - 1f, 0f, w - eye.xMax + 1f, h), Texture2D.whiteTexture);
        }
        GUI.color = old;
    }

    private static Texture2D CreateEyeMask(int size)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (size - 1f) * 2f - 1f;
                float v = y / (size - 1f) * 2f - 1f;
                float distance = Mathf.Sqrt(u * u + v * v);
                float alpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.82f, 1f, distance)); // mép mờ
                texture.SetPixel(x, y, new Color(0f, 0f, 0f, alpha));
            }
        texture.Apply();
        return texture;
    }
}