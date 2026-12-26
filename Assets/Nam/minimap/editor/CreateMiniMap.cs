using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Đặt trong thư mục "Editor". Menu: Tools > Map 1 > Tạo bản đồ nhỏ.
// Đọc các object "..._floor" trong scene để vẽ bản đồ từng tầng. Dời model thì chạy lại.
public static class CreateMiniMap
{
    private const float PixelsPerMeter = 12f;
    private const string Folder = "Assets/Map1/BanDo";

    // Tên hiện trên bản đồ. Muốn đổi tên phòng thì sửa ở đây rồi tạo lại bản đồ.
    private static readonly Dictionary<string, string> Titles = new Dictionary<string, string>
    {
        { "examroom", "Phòng khám" }, { "surgery", "Phòng phẫu thuật" }, { "office", "Văn phòng nghiên cứu" },
        { "kitchen", "Bếp nhỏ" }, { "bedroom", "Phòng bệnh nhân" }, { "bathroom", "Phòng tắm" },
        { "classroom", "Lớp học" }, { "toilets", "WC" }, { "toiletsa", "WC" }, { "guardroom", "Phòng bảo vệ" },
        { "gatehouse", "Cổng" }, { "visitroom", "Phòng thăm nuôi" }, { "officea", "Văn phòng" },
        { "dayroom", "Phòng sinh hoạt" }, { "diningroom", "Phòng ăn" }, { "kitchena", "Bếp" },
        { "kitchenstock", "Kho bếp" }, { "stock", "Phòng lưu trữ" }, { "morgue", "Nhà xác" },
        { "seclusionroom", "Phòng biệt giam" }, { "machineroom", "Phòng máy" },
    };

    private class Floor
    {
        public string name;
        public bool hall;
        public float height;
        public List<Vector2> triangles = new List<Vector2>(); // cứ 3 điểm là 1 tam giác (X, Z)
    }

    [MenuItem("Tools/Map 1/Tạo bản đồ nhỏ")]
    private static void Create()
    {
        List<Floor> floors = ReadFloors();
        PlayerGun player = Object.FindAnyObjectByType<PlayerGun>();
        if (floors.Count == 0 || player == null)
        {
            EditorUtility.DisplayDialog("Map 1",
                "Cần mở scene có model bệnh viện (các object ..._floor) và Player có PlayerGun.", "OK");
            return;
        }

        // Khung chung cho mọi tầng, chừa lề 3m.
        Vector2 min = floors[0].triangles[0], max = min;
        foreach (Floor f in floors)
            foreach (Vector2 p in f.triangles) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
        min -= Vector2.one * 3f;
        max += Vector2.one * 3f;

        MiniMap map = player.GetComponent<MiniMap>();
        if (map == null) map = Undo.AddComponent<MiniMap>(player.gameObject);
        Undo.RecordObject(map, "Tạo bản đồ");
        map.worldMin = min;
        map.worldSize = max - min;
        map.levels = new List<MiniMap.Level>();

        // Gom các sàn thành từng tầng theo độ cao.
        floors.Sort((a, b) => a.height.CompareTo(b.height));
        var group = new List<Floor>();
        foreach (Floor f in floors)
        {
            if (group.Count > 0 && f.height - group[group.Count - 1].height > 1.5f)
            {
                map.levels.Add(BuildLevel(group, min, max, map.levels.Count));
                group.Clear();
            }
            group.Add(f);
        }
        map.levels.Add(BuildLevel(group, min, max, map.levels.Count));
        AddStairs(map);

        EditorUtility.SetDirty(map);
        EditorSceneManager.MarkSceneDirty(map.gameObject.scene);
        Debug.Log("Map 1: đã tạo bản đồ cho " + map.levels.Count + " tầng trong " + Folder);
    }

    private static List<Floor> ReadFloors()
    {
        var floors = new List<Floor>();
        foreach (MeshFilter filter in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude))
        {
            string name = filter.name.ToLowerInvariant();
            if (!name.Contains("_floor") || filter.sharedMesh == null) continue;

            Vector3[] vertices = filter.sharedMesh.vertices;
            for (int i = 0; i < vertices.Length; i++) vertices[i] = filter.transform.TransformPoint(vertices[i]);
            int[] indices = filter.sharedMesh.triangles;

            // Chỉ lấy mặt ngửa lên (nếu model bị lật thì lấy mặt còn lại).
            var floor = new Floor { name = filter.name, hall = name.StartsWith("hall"), height = float.MinValue };
            for (int direction = 1; direction >= -1 && floor.triangles.Count == 0; direction -= 2)
                for (int i = 0; i + 2 < indices.Length; i += 3)
                {
                    Vector3 a = vertices[indices[i]], b = vertices[indices[i + 1]], c = vertices[indices[i + 2]];
                    if (Vector3.Cross(b - a, c - a).normalized.y * direction < 0.5f) continue;

                    floor.triangles.Add(new Vector2(a.x, a.z));
                    floor.triangles.Add(new Vector2(b.x, b.z));
                    floor.triangles.Add(new Vector2(c.x, c.z));
                    floor.height = Mathf.Max(floor.height, a.y, b.y, c.y);
                }
            if (floor.triangles.Count > 0) floors.Add(floor);
        }
        return floors;
    }

    private static MiniMap.Level BuildLevel(List<Floor> floors, Vector2 min, Vector2 max, int index)
    {
        int width = Mathf.CeilToInt((max.x - min.x) * PixelsPerMeter);
        int height = Mathf.CeilToInt((max.y - min.y) * PixelsPerMeter);
        var pixels = new Color[width * height];
        var level = new MiniMap.Level { height = floors[floors.Count - 1].height };

        // Vẽ hành lang trước, phòng đè lên sau, cuối cùng là đường viền.
        foreach (Floor f in floors)
            if (f.hall) Fill(pixels, width, height, min, f, new Color(0.62f, 0.6f, 0.55f, 1f));
        foreach (Floor f in floors)
            if (!f.hall)
            {
                Fill(pixels, width, height, min, f, new Color(0.34f, 0.34f, 0.32f, 1f));
                level.roomTriangles.AddRange(f.triangles);
                level.rooms.Add(MakeRoom(f));
            }
        foreach (Floor f in floors) Outline(pixels, width, height, min, f);

        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.SetPixels(pixels);
        texture.Apply();

        Directory.CreateDirectory(Folder);
        string path = Folder + "/tang" + index + ".png";
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path);

        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();

        level.image = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        return level;
    }

    private static MiniMap.Room MakeRoom(Floor floor)
    {
        // Đặt tên ở trọng tâm của sàn.
        List<Vector2> t = floor.triangles;
        Vector2 sum = Vector2.zero;
        float total = 0f;
        for (int i = 0; i + 2 < t.Count; i += 3)
        {
            float area = Mathf.Abs(Side(t[i + 2], t[i], t[i + 1]));
            sum += (t[i] + t[i + 1] + t[i + 2]) / 3f * area;
            total += area;
        }

        string key = floor.name.ToLowerInvariant();
        key = key.Substring(0, key.IndexOf("_floor"));
        string title;
        if (!Titles.TryGetValue(key, out title)) title = floor.name.Substring(0, key.Length);

        return new MiniMap.Room
        {
            id = floor.name,
            title = title,
            triangles = t,
            position = total > 0f ? sum / total : t[0]
        };
    }

    // Cầu thang xuống hầm không có sàn riêng nên thêm vào tầng có phòng bảo vệ.
    private static void AddStairs(MiniMap map)
    {
        GameObject stairs = GameObject.Find("Basement_Stairs");
        Renderer renderer = stairs != null ? stairs.GetComponentInChildren<Renderer>() : null;
        if (renderer == null) return;

        MiniMap.Level ground = map.levels[Mathf.Min(1, map.levels.Count - 1)];
        foreach (MiniMap.Level level in map.levels)
            if (level.rooms.Exists(r => r.id.StartsWith("GuardRoom"))) ground = level;

        Vector3 center = renderer.bounds.center;
        ground.rooms.Add(new MiniMap.Room
        {
            id = "Basement_Stairs",
            title = "Xuống hầm",
            position = new Vector2(center.x, center.z)
        });
    }

    private static void Fill(Color[] pixels, int width, int height, Vector2 min, Floor floor, Color color)
    {
        List<Vector2> t = floor.triangles;
        for (int i = 0; i + 2 < t.Count; i += 3)
        {
            Vector2 a = (t[i] - min) * PixelsPerMeter;
            Vector2 b = (t[i + 1] - min) * PixelsPerMeter;
            Vector2 c = (t[i + 2] - min) * PixelsPerMeter;
            float area = Side(c, a, b);
            if (Mathf.Abs(area) < 0.001f) continue;

            int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, b.x, c.x)));
            int x1 = Mathf.Min(width - 1, Mathf.CeilToInt(Mathf.Max(a.x, b.x, c.x)));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, b.y, c.y)));
            int y1 = Mathf.Min(height - 1, Mathf.CeilToInt(Mathf.Max(a.y, b.y, c.y)));

            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float u = Side(p, a, b) / area, v = Side(p, b, c) / area, w = Side(p, c, a) / area;
                    if (u >= -0.001f && v >= -0.001f && w >= -0.001f) pixels[y * width + x] = color;
                }
        }
    }

    private static float Side(Vector2 p, Vector2 a, Vector2 b)
    {
        return (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
    }

    // Cạnh chỉ thuộc về 1 tam giác là mép sàn, vẽ thành đường viền.
    private static void Outline(Color[] pixels, int width, int height, Vector2 min, Floor floor)
    {
        var count = new Dictionary<(Vector2Int, Vector2Int), int>();
        List<Vector2> t = floor.triangles;
        for (int i = 0; i + 2 < t.Count; i += 3)
            for (int e = 0; e < 3; e++)
            {
                Vector2Int a = Vector2Int.RoundToInt(t[i + e] * 100f);
                Vector2Int b = Vector2Int.RoundToInt(t[i + (e + 1) % 3] * 100f);
                var key = a.x < b.x || (a.x == b.x && a.y < b.y) ? (a, b) : (b, a);
                int n;
                count.TryGetValue(key, out n);
                count[key] = n + 1;
            }

        foreach (var pair in count)
        {
            if (pair.Value != 1) continue;
            Vector2 a = ((Vector2)pair.Key.Item1 / 100f - min) * PixelsPerMeter;
            Vector2 b = ((Vector2)pair.Key.Item2 / 100f - min) * PixelsPerMeter;
            int steps = Mathf.CeilToInt(Vector2.Distance(a, b) * 2f) + 1;
            for (int s = 0; s <= steps; s++)
            {
                Vector2 p = Vector2.Lerp(a, b, (float)s / steps);
                for (int dy = 0; dy < 2; dy++)
                    for (int dx = 0; dx < 2; dx++)
                    {
                        int x = (int)p.x + dx, y = (int)p.y + dy;
                        if (x >= 0 && y >= 0 && x < width && y < height)
                            pixels[y * width + x] = new Color(0.92f, 0.92f, 0.86f, 1f);
                    }
            }
        }
    }
}