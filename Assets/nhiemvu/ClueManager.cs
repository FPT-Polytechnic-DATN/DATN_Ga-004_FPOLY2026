using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Gắn lên Player. E = nhặt và đọc, Tab = sổ manh mối, mũi tên = chọn trong sổ.
public class ClueManager : MonoBehaviour
{
    private static ClueManager instance;

    public string startObjective = "Tìm cách ra khỏi phòng khám";
    public float readDistance = 2.2f;
    public int memoryTotal = 3;
    [TextArea(4, 10)]
    public string finalMemory = "Hai tay bạn bị giữ chặt. Mũi kim cắm vào cổ.\n\nNgoài cửa, Hà đập kính và gọi tên bạn: “Khang! Khang!”\n\nRồi mọi thứ tối đi.";

    private struct Entry { public string title, content; }
    private readonly List<Entry> journal = new List<Entry>();

    private Camera cam;
    private ClueNote nearest;
    private Entry current;
    private bool reading, journalOpen, paused, finalShown;
    private int selected, memories;
    private float savedTimeScale = 1f;
    private string objective, pendingObjective, pendingClue;
    private AudioClip pendingSound;

    public static void SetObjective(string text)
    {
        if (instance != null && !string.IsNullOrEmpty(text)) instance.objective = text;
    }

    private void Awake()
    {
        instance = this;
        objective = startObjective;
    }

    private void Start() { cam = Camera.main; }

    private void OnDisable() { Resume(); }

    private void Update()
    {
        if (reading)
        {
            if (Pressed(Button.Use)) CloseReader();
            return;
        }

        if (journalOpen)
        {
            if (Pressed(Button.Journal)) { journalOpen = false; Resume(); }
            else if (Pressed(Button.Up)) selected = (selected + journal.Count - 1) % journal.Count;
            else if (Pressed(Button.Down)) selected = (selected + 1) % journal.Count;
            else if (Pressed(Button.Use)) { journalOpen = false; current = journal[selected]; reading = true; }
            return;
        }

        if (Time.timeScale == 0f) return; // game đang tạm dừng bởi menu khác

        if (Pressed(Button.Journal) && journal.Count > 0) { journalOpen = true; Pause(); return; }

        nearest = FindNote();
        if (nearest != null && Pressed(Button.Use)) Collect(nearest);
    }

    // Tờ giấy gần tâm màn hình nhất, đủ gần và không bị tường che.
    private ClueNote FindNote()
    {
        if (cam == null) return null;

        ClueNote best = null;
        float bestAngle = 35f;
        Vector3 eye = cam.transform.position;

        foreach (ClueNote note in ClueNote.All)
        {
            Vector3 to = note.transform.position - eye;
            if (to.magnitude > readDistance) continue;

            float angle = Vector3.Angle(cam.transform.forward, to);
            if (angle >= bestAngle) continue;

            RaycastHit hit;
            if (Physics.Linecast(eye, note.transform.position, out hit, ~(1 << 2), QueryTriggerInteraction.Ignore) &&
                !hit.transform.IsChildOf(transform) &&
                Vector3.Distance(hit.point, note.transform.position) > 0.3f) continue;

            best = note;
            bestAngle = angle;
        }
        return best;
    }

    private void Collect(ClueNote note)
    {
        current = new Entry { title = note.title, content = note.content };
        journal.Add(current);
        pendingObjective = note.nextObjective;
        pendingSound = note.soundAfterReading;
        pendingClue = note.name;
        if (note.isMemory) memories++;

        reading = true;
        Pause();
        note.gameObject.SetActive(false);
        nearest = null;
    }

    private void CloseReader()
    {
        reading = false;
        SetObjective(pendingObjective);
        if (pendingSound != null && cam != null) AudioSource.PlayClipAtPoint(pendingSound, cam.transform.position);
        pendingObjective = null;
        pendingSound = null;

        if (!finalShown && memories >= memoryTotal)
        {
            finalShown = true;
            current = new Entry { title = "Ký ức", content = finalMemory };
            journal.Add(current);
            reading = true;
            return;
        }
        Resume();
        MiniMap.OnClue(pendingClue); // đánh dấu gợi ý trên bản đồ
        pendingClue = null;
    }

    private void Pause()
    {
        if (paused) return;
        savedTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        paused = true;
    }

    private void Resume()
    {
        if (!paused) return;
        Time.timeScale = savedTimeScale;
        paused = false;
    }

    // ------------------------------------------------------------------------------------
    // Phím bấm
    // ------------------------------------------------------------------------------------
    private enum Button { Use, Journal, Up, Down }

    private static bool Pressed(Button button)
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard k = Keyboard.current;
        if (k == null) return false;
        if (button == Button.Use) return k.eKey.wasPressedThisFrame;
        if (button == Button.Journal) return k.tabKey.wasPressedThisFrame;
        if (button == Button.Up) return k.upArrowKey.wasPressedThisFrame;
        return k.downArrowKey.wasPressedThisFrame;
#else
        if (button == Button.Use) return Input.GetKeyDown(KeyCode.E);
        if (button == Button.Journal) return Input.GetKeyDown(KeyCode.Tab);
        if (button == Button.Up) return Input.GetKeyDown(KeyCode.UpArrow);
        return Input.GetKeyDown(KeyCode.DownArrow);
#endif
    }

    // ------------------------------------------------------------------------------------
    // Giao diện
    // ------------------------------------------------------------------------------------
    private void OnGUI()
    {
        GUI.depth = -10; // vẽ đè lên HUD súng
        float w = Screen.width, h = Screen.height;
        int size = Mathf.RoundToInt(h / 42f);

        var text = new GUIStyle(GUI.skin.label) { fontSize = size, wordWrap = true, richText = true };

        if (!reading && !journalOpen)
        {
            text.alignment = TextAnchor.UpperRight;
            text.normal.textColor = Color.white;
            GUI.Label(new Rect(w * 0.6f - 20f, MiniMap.Bottom + 15f, w * 0.4f, h * 0.2f), "Mục tiêu: " + objective, text);

            if (nearest != null && Time.timeScale > 0f)
            {
                text.alignment = TextAnchor.MiddleCenter;
                GUI.Label(new Rect(0f, h * 0.6f, w, size * 2f), "Nhấn E để xem " + nearest.title, text);
            }
            return;
        }

        Color old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.85f);
        GUI.DrawTexture(new Rect(0f, 0f, w, h), Texture2D.whiteTexture);
        Rect page = new Rect(w * 0.22f, h * 0.07f, w * 0.56f, h * 0.86f);
        GUI.color = new Color(0.86f, 0.82f, 0.7f, 1f);
        GUI.DrawTexture(page, Texture2D.whiteTexture);
        GUI.color = old;

        text.normal.textColor = new Color(0.1f, 0.08f, 0.06f);
        float x = page.x + 40f, width = page.width - 80f;

        var title = new GUIStyle(text) { fontSize = size + 6, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperCenter };
        GUI.Label(new Rect(x, page.y + 25f, width, size * 3f), reading ? current.title : "Sổ manh mối", title);

        float top = page.y + 25f + size * 3.2f;
        if (reading)
        {
            GUI.Label(new Rect(x, top, width, page.yMax - top - size * 2f), current.content, text);
        }
        else
        {
            for (int i = 0; i < journal.Count; i++)
                GUI.Label(new Rect(x, top + i * size * 1.6f, width, size * 1.8f),
                          (i == selected ? "►  " : "     ") + journal[i].title, text);
        }

        text.alignment = TextAnchor.LowerCenter;
        GUI.Label(new Rect(x, page.yMax - size * 2.5f, width, size * 2f),
                  reading ? "E: đóng" : "↑ ↓: chọn    E: đọc    Tab: đóng", text);
    }
}