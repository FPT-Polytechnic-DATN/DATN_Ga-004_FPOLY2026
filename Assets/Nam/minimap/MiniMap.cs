using System;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Gắn lên Player. Ảnh bản đồ do menu Tools > Map 1 > Tạo bản đồ nhỏ tạo ra.
// Chấm xanh = người chơi (mũi nhọn chỉ hướng đang nhìn), chấm đỏ = quái ngoài sảnh và hành lang.
// Dấu "!" vàng = nơi manh mối gợi ý. M = mở bản đồ lớn, mũi tên trái phải = xem tầng khác.
public class MiniMap : MonoBehaviour
{
    [Serializable]
    public class Room
    {
        public string id;                  // tên object, ví dụ GuardRoom_floor
        public string title;               // tên hiện trên bản đồ
        public Vector2 position;
        public List<Vector2> triangles = new List<Vector2>();
    }

    [Serializable]
    public class Hint
    {
        public string clue;                // tên object manh mối trong Map1_Clues
        public string room;                // phòng được gợi ý
        public string text;
    }

    [Serializable]
    public class Level
    {
        public float height;               // độ cao sàn
        public Texture2D image;
        public List<Vector2> roomTriangles = new List<Vector2>(); // vùng phòng: quái trong đây bị ẩn
        public List<Room> rooms = new List<Room>();
    }

    [Tooltip("Bản đồ hiện được bao nhiêu mét. Số nhỏ = phóng to.")]
    public float viewMeters = 28f;
    [Range(0.15f, 0.45f)] public float screenSize = 0.26f; // so với chiều cao màn hình
    [Tooltip("Khoảng cách tới mép trên và mép phải màn hình (pixel).")]
    public float margin = 10f;

    public bool pauseWhenOpen = true;      // mở bản đồ lớn thì game tạm dừng

    [Tooltip("Nhặt manh mối nào thì đánh dấu phòng nào.")]
    public List<Hint> hints = new List<Hint>
    {
        NewHint("Benh an",    "GuardRoom_floor",    "Lấy súng ở phòng bảo vệ"),
        NewHint("So truc",    "DiningRoom_floor",   "Tìm Nam"),
        NewHint("Khan an",    "Surgery_floor",      "Phòng phẫu thuật"),
        NewHint("Loi nhan H", "Office_floor",       "Tìm bằng chứng"),
        NewHint("Giay nho",   "Stock_floor",        "Hồ sơ gốc"),
        NewHint("Ho so du an","Basement_Stairs",    "Cứu H."),
        NewHint("Anh cuoi",   "Basement_Stairs",    "Cứu H."),
        NewHint("Cap duong",  "KitchenStock_floor", "Đồ dự phòng"),
    };

    [HideInInspector] public Vector2 worldMin;
    [HideInInspector] public Vector2 worldSize;
    [HideInInspector] public List<Level> levels = new List<Level>(); // xếp từ tầng thấp lên cao

    private readonly List<Transform> enemies = new List<Transform>();
    private Texture2D playerMarker, enemyMarker, hintMarker;
    private Camera cam;
    private float nextScan;

    private static MiniMap instance;

    // Mép dưới của bản đồ nhỏ. Bằng 0 khi bản đồ bị tắt hoặc đang mở lớn.
    public static float Bottom
    {
        get
        {
            if (instance == null || !instance.isActiveAndEnabled || instance.open || instance.levels.Count == 0) return 0f;
            return instance.margin + Screen.height * instance.screenSize;
        }
    }

    private readonly List<Hint> activeHints = new List<Hint>();
    private bool open;
    private int shownLevel;
    private float savedTimeScale = 1f, messageUntil;
    private string message;

    private static Hint NewHint(string clue, string room, string text)
    {
        return new Hint { clue = clue, room = room, text = text };
    }

    private void Awake() { instance = this; }

    private void OnDisable() { Close(); }

    // ClueManager gọi hàm này sau khi người chơi đọc xong một manh mối.
    public static void OnClue(string clue)
    {
        if (instance != null) instance.AddHint(clue);
    }

    private void AddHint(string clue)
    {
        Hint hint = hints.Find(h => h.clue == clue);
        if (hint == null || string.IsNullOrEmpty(hint.room)) return;

        Level level;
        if (FindRoom(hint.room, out level) == null)
        {
            Debug.LogWarning("MiniMap: không thấy phòng " + hint.room + " trên bản đồ.", this);
            return;
        }
        activeHints.RemoveAll(h => h.room == hint.room);
        activeHints.Add(hint);
        message = "Bản đồ đã đánh dấu: " + hint.text + "  (nhấn M)";
        messageUntil = Time.unscaledTime + 4f;
    }

    private Room FindRoom(string id, out Level level)
    {
        foreach (Level l in levels)
            foreach (Room r in l.rooms)
                if (string.Equals(r.id, id, StringComparison.OrdinalIgnoreCase)) { level = l; return r; }
        level = null;
        return null;
    }

    // Người chơi đến nơi thì gỡ dấu gợi ý.
    private void RemoveReachedHints()
    {
        if (levels.Count == 0 || activeHints.Count == 0) return;

        Level mine = FindLevel(transform.position);
        var me = new Vector2(transform.position.x, transform.position.z);
        for (int i = activeHints.Count - 1; i >= 0; i--)
        {
            Level level;
            Room room = FindRoom(activeHints[i].room, out level);
            if (room == null || level != mine) continue;

            bool arrived = room.triangles.Count > 0 ? Inside(room.triangles, me)
                                                    : Vector2.Distance(me, room.position) < 2.5f;
            if (arrived) activeHints.RemoveAt(i);
        }
    }

    private void Open()
    {
        if (Time.timeScale == 0f || levels.Count == 0) return; // đang đọc manh mối hoặc tạm dừng
        open = true;
        shownLevel = levels.IndexOf(FindLevel(transform.position));
        if (pauseWhenOpen) { savedTimeScale = Time.timeScale; Time.timeScale = 0f; }
    }

    private void Close()
    {
        if (!open) return;
        open = false;
        if (pauseWhenOpen) Time.timeScale = savedTimeScale;
    }

    private void Start()
    {
        cam = Camera.main;
        playerMarker = CreateMarker(new Color(0f, 0.5f, 1f), true);
        enemyMarker = CreateMarker(new Color(1f, 0.1f, 0.1f), false);
        hintMarker = CreateMarker(Color.white, false); // tô vàng lúc vẽ
        if (levels.Count == 0)
            Debug.LogWarning("MiniMap: chưa có bản đồ. Chạy menu Tools > Map 1 > Tạo bản đồ nhỏ.", this);
    }

    private void Update()
    {
        if (Pressed(0)) { if (open) Close(); else Open(); }
        if (open && Pressed(-1)) shownLevel = Mathf.Max(0, shownLevel - 1);
        if (open && Pressed(1)) shownLevel = Mathf.Min(levels.Count - 1, shownLevel + 1);
        RemoveReachedHints();

        if (Time.unscaledTime < nextScan) return;
        nextScan = Time.unscaledTime + 1f; // mỗi giây tìm quái một lần, kể cả quái mới sinh ra

        enemies.Clear();
        foreach (EnemyBase enemy in FindObjectsByType<EnemyBase>(FindObjectsInactive.Exclude))
            if (!enemy.IsDead) enemies.Add(enemy.transform);

        foreach (EnemyHealth health in FindObjectsByType<EnemyHealth>(FindObjectsInactive.Exclude))
            if (!health.IsDead && health.GetComponentInParent<EnemyBase>() == null)
                enemies.Add(health.transform);
    }

    private Level FindLevel(Vector3 position)
    {
        Level found = levels[0];
        foreach (Level level in levels)
            if (level.height <= position.y + 0.5f) found = level;
        return found;
    }

    // 0 = phím M, -1 = mũi tên trái, 1 = mũi tên phải
    private static bool Pressed(int key)
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard k = Keyboard.current;
        if (k == null) return false;
        if (key == 0) return k.mKey.wasPressedThisFrame;
        return key < 0 ? k.leftArrowKey.wasPressedThisFrame : k.rightArrowKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(key == 0 ? KeyCode.M : key < 0 ? KeyCode.LeftArrow : KeyCode.RightArrow);
#endif
    }

    private void OnGUI()
    {
        if (levels.Count == 0 || worldSize.x <= 0f) return;

        Color old = GUI.color;
        float w = Screen.width, h = Screen.height;
        GUI.depth = open ? -5 : 5;

        if (open)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.92f);
            GUI.DrawTexture(new Rect(0f, 0f, w, h), Texture2D.whiteTexture);
            GUI.color = Color.white;

            Rect area = new Rect(w * 0.05f, h * 0.1f, w * 0.9f, h * 0.8f);
            float scale = Mathf.Min(area.width / worldSize.x, area.height / worldSize.y);
            DrawMap(area, worldMin + worldSize * 0.5f, scale, levels[shownLevel], true);

            Text(new Vector2(w / 2f, h * 0.06f), LevelName(shownLevel), Mathf.RoundToInt(h / 30f), Color.white);
            Text(new Vector2(w / 2f, h * 0.95f), "← → : đổi tầng      M : đóng", Mathf.RoundToInt(h / 45f), Color.white);
        }
        else
        {
            float size = h * screenSize;
            Rect area = new Rect(w - size - margin, margin, size, size);
            GUI.color = new Color(0f, 0f, 0f, 0.65f);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = Color.white;

            var me = new Vector2(transform.position.x, transform.position.z);
            DrawMap(area, me, size / viewMeters, FindLevel(transform.position), false);

            if (Time.unscaledTime < messageUntil)
                Text(new Vector2(w / 2f, h * 0.78f), message, Mathf.RoundToInt(h / 42f), Color.yellow);
        }
        GUI.color = old;
    }

    // worldCenter = điểm nằm giữa khung, scale = số điểm ảnh cho mỗi mét.
    private void DrawMap(Rect area, Vector2 worldCenter, float scale, Level level, bool big)
    {
        Vector2 half = new Vector2(area.width / 2f, area.height / 2f);
        float dot = Screen.height * (big ? 0.018f : 0.014f);
        int font = Mathf.RoundToInt(Screen.height / (big ? 60f : 75f));
        Level mine = FindLevel(transform.position);

        GUI.BeginGroup(area); // cắt bỏ phần nằm ngoài khung

        if (level.image != null)
        {
            Vector2 topLeft = ToScreen(new Vector2(worldMin.x, worldMin.y + worldSize.y), worldCenter, scale, half);
            GUI.DrawTexture(new Rect(topLeft.x, topLeft.y, worldSize.x * scale, worldSize.y * scale), level.image);
        }

        foreach (Room room in level.rooms)
            RoomName(room, worldCenter, scale, half, font);

        if (level == mine)
            foreach (Transform enemy in enemies)
            {
                if (enemy == null || !enemy.gameObject.activeInHierarchy) continue;

                Vector3 p = enemy.position;
                var flat = new Vector2(p.x, p.z);
                if (FindLevel(p) != level || Inside(level.roomTriangles, flat)) continue;

                Vector2 s = ToScreen(flat, worldCenter, scale, half);
                GUI.DrawTexture(new Rect(s.x - dot / 2f, s.y - dot / 2f, dot, dot), enemyMarker);
            }

        DrawHints(area, worldCenter, scale, level, big, font);
        GUI.EndGroup();

        if (level != mine) return;
        Vector3 forward = cam != null ? cam.transform.forward : transform.forward;
        float angle = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
        Vector2 local = ToScreen(new Vector2(transform.position.x, transform.position.z), worldCenter, scale, half);
        Vector2 center = new Vector2(area.x + local.x, area.y + local.y);
        float marker = dot * 2.6f;
        Matrix4x4 matrix = GUI.matrix;
        GUIUtility.RotateAroundPivot(angle, center);
        GUI.DrawTexture(new Rect(center.x - marker / 2f, center.y - marker / 2f, marker, marker), playerMarker);
        GUI.matrix = matrix;
    }

    // Dấu "!" nhấp nháy. Ở xa thì bám mép khung để chỉ hướng, khác tầng thì ghi thêm lên hay xuống.
    private void DrawHints(Rect area, Vector2 worldCenter, float scale, Level level, bool big, int font)
    {
        Vector2 half = new Vector2(area.width / 2f, area.height / 2f);
        float size = Screen.height * 0.03f * (1f + 0.2f * Mathf.Sin(Time.unscaledTime * 6f));

        foreach (Hint hint in activeHints)
        {
            Level target;
            Room room = FindRoom(hint.room, out target);
            if (room == null) continue;

            Vector2 s = ToScreen(room.position, worldCenter, scale, half);
            s.x = Mathf.Clamp(s.x, size, area.width - size);
            s.y = Mathf.Clamp(s.y, size, area.height - size * 1.8f);

            GUI.color = new Color(1f, 0.82f, 0.1f, 1f);
            GUI.DrawTexture(new Rect(s.x - size / 2f, s.y - size / 2f, size, size), hintMarker);
            GUI.color = Color.white;
            Text(s, "!", Mathf.RoundToInt(size * 0.7f), Color.black, false);

            string note = big ? hint.text : "";
            if (target != level)
                note += levels.IndexOf(target) > levels.IndexOf(level) ? " ▲ tầng trên" : " ▼ tầng dưới";
            if (note.Length > 0) Text(new Vector2(s.x, s.y + size), note, font, Color.yellow);
        }
    }

    // Tên phòng tự xuống dòng và thu nhỏ cho vừa phòng.
    private void RoomName(Room room, Vector2 worldCenter, float scale, Vector2 half, int fontSize)
    {
        Vector2 middle = room.position;
        float width = 120f, height = 60f; // cho mục không có sàn, như "Xuống hầm"

        if (room.triangles.Count > 0)
        {
            Vector2 min = room.triangles[0], max = min;
            foreach (Vector2 p in room.triangles)
            {
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            middle = (min + max) / 2f;
            width = (max.x - min.x) * scale - 4f;
            height = (max.y - min.y) * scale - 4f;
        }

        var style = new GUIStyle(GUI.skin.label)
        {
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true,
            padding = new RectOffset()
        };
        var content = new GUIContent(room.title);

        // Giảm cỡ chữ đến khi vừa phòng
        int font = fontSize;
        for (; font >= 8; font--)
        {
            style.fontSize = font;
            bool fits = style.CalcHeight(content, width) <= height;
            foreach (string word in room.title.Split(' '))
                if (style.CalcSize(new GUIContent(word)).x > width) fits = false;
            if (fits) break;
        }
        if (font < 8) return; // phòng quá nhỏ thì ẩn tên

        Vector2 s = ToScreen(middle, worldCenter, scale, half);
        var rect = new Rect(s.x - width / 2f, s.y - height / 2f, width, height);
        style.normal.textColor = Color.black; // bóng chữ
        GUI.Label(new Rect(rect.x + 1f, rect.y + 1f, width, height), content, style);
        style.normal.textColor = Color.white;
        GUI.Label(rect, content, style);
    }

    private Vector2 ToScreen(Vector2 world, Vector2 worldCenter, float scale, Vector2 half)
    {
        return new Vector2(half.x + (world.x - worldCenter.x) * scale, half.y - (world.y - worldCenter.y) * scale);
    }

    private string LevelName(int index)
    {
        if (levels.Count != 3) return "Tầng " + (index + 1);
        return index == 0 ? "Tầng hầm" : index == 1 ? "Tầng trệt" : "Tầng trên";
    }

    // Chữ canh giữa, có bóng đen cho dễ đọc.
    private static void Text(Vector2 center, string text, int fontSize, Color color, bool shadow = true)
    {
        var style = new GUIStyle(GUI.skin.label) { fontSize = fontSize, fontStyle = FontStyle.Bold };
        style.alignment = TextAnchor.MiddleCenter;
        Rect rect = new Rect(center.x - 300f, center.y - fontSize, 600f, fontSize * 2f);
        if (shadow)
        {
            style.normal.textColor = Color.black;
            GUI.Label(new Rect(rect.x + 1.5f, rect.y + 1.5f, rect.width, rect.height), text, style);
        }
        style.normal.textColor = color;
        GUI.Label(rect, text, style);
    }

    private static bool Inside(List<Vector2> t, Vector2 p)
    {
        for (int i = 0; i + 2 < t.Count; i += 3)
        {
            float a = Side(p, t[i], t[i + 1]);
            float b = Side(p, t[i + 1], t[i + 2]);
            float c = Side(p, t[i + 2], t[i]);
            bool negative = a < 0f || b < 0f || c < 0f;
            bool positive = a > 0f || b > 0f || c > 0f;
            if (!(negative && positive)) return true;
        }
        return false;
    }

    private static float Side(Vector2 p, Vector2 a, Vector2 b)
    {
        return (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
    }

    // Chấm tròn viền trắng. Người chơi có thêm mũi nhọn chỉ lên trên.
    private static Texture2D CreateMarker(Color color, bool pointer)
    {
        const int size = 64;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        float radius = pointer ? 15f : 30f;

        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x - 31.5f, dy = y - 31.5f;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                Color pixel = Color.clear;
                if (distance <= radius) pixel = distance > radius - 4f ? Color.white : color;
                else if (pointer && y > 44 && Mathf.Abs(dx) <= (63 - y) * 0.75f) pixel = color;
                texture.SetPixel(x, y, pixel);
            }
        texture.Apply();
        return texture;
    }
}