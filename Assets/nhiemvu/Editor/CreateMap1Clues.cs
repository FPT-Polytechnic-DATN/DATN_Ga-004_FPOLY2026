using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Đặt trong thư mục "Editor".
// Cách dùng: chọn ảnh giấy (hoặc prefab giấy) trong cửa sổ Project, rồi bấm menu Tools > Map 1.
public static class CreateMap1Paper
{
    [InitializeOnLoadMethod]
    private static void KiemTra() => Debug.Log("CreateMiniMap đã được biên dịch");

    [MenuItem("Tools/Map 1/Đổi hình tờ giấy")]
    private static void ReplacePapers() { Replace(false, 0.3f); }

    [MenuItem("Tools/Map 1/Đổi hình tấm ảnh")]
    private static void ReplacePhotos() { Replace(true, 0.18f); }

    // size = cạnh dài nhất, tính bằng mét.
    private static void Replace(bool photos, float size)
    {
        var sources = new List<Object>();
        foreach (Object o in Selection.objects)
            if (o is Texture2D || (o is GameObject && EditorUtility.IsPersistent(o))) sources.Add(o);

        GameObject root = GameObject.Find("Map1_Clues");
        if (sources.Count == 0 || root == null)
        {
            EditorUtility.DisplayDialog("Map 1",
                "Hãy tạo manh mối trước, rồi chọn ảnh hoặc prefab giấy trong cửa sổ Project.", "OK");
            return;
        }

        int used = 0;
        foreach (ClueNote note in root.GetComponentsInChildren<ClueNote>(true))
        {
            bool isPhoto = note.name.StartsWith("Anh") || note.name.StartsWith("Manh anh");
            if (isPhoto != photos) continue;

            Clear(note.transform);
            Object source = sources[used++ % sources.Count]; // chọn nhiều mục thì chia lần lượt
            if (source is Texture2D) AddFlatPaper(note.transform, (Texture2D)source, size);
            else AddModel(note.transform, (GameObject)source, size);
        }
        EditorSceneManager.MarkSceneDirty(root.scene);
    }

    // Bỏ khối trắng ban đầu (hoặc hình đã đổi lần trước), giữ nguyên vị trí và nội dung manh mối.
    private static void Clear(Transform paper)
    {
        MeshRenderer renderer = paper.GetComponent<MeshRenderer>();
        if (renderer != null) Undo.DestroyObjectImmediate(renderer);
        MeshFilter filter = paper.GetComponent<MeshFilter>();
        if (filter != null) Undo.DestroyObjectImmediate(filter);

        Transform old = paper.Find("Model");
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        Undo.RecordObject(paper, "Đổi hình giấy");
        paper.localScale = Vector3.one;
    }

    private static void AddFlatPaper(Transform paper, Texture2D texture, float size)
    {
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "Model";
        Undo.RegisterCreatedObjectUndo(quad, "Đổi hình giấy");
        Object.DestroyImmediate(quad.GetComponent<Collider>());

        quad.transform.SetParent(paper, false);
        quad.transform.localPosition = new Vector3(0f, 0.003f, 0f);
        quad.transform.localRotation = Quaternion.Euler(90f, Random.Range(-25f, 25f), 0f); // nằm ngửa, hơi lệch
        float aspect = (float)texture.width / texture.height;
        quad.transform.localScale = new Vector3(size * aspect, size, 1f);
        quad.GetComponent<MeshRenderer>().sharedMaterial = GetMaterial(texture);
    }

    private static Material GetMaterial(Texture2D texture)
    {
        string path = Path.ChangeExtension(AssetDatabase.GetAssetPath(texture), ".mat");
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;

        Shader shader = GraphicsSettings.currentRenderPipeline != null
            ? GraphicsSettings.currentRenderPipeline.defaultShader
            : Shader.Find("Standard");
        material = new Material(shader);
        material.mainTexture = texture;

        // Cắt bỏ phần trong suốt để thấy mép giấy rách.
        material.SetFloat("_AlphaClip", 1f);            // URP
        material.SetFloat("_Cutoff", 0.5f);
        material.SetFloat("_AlphaCutoffEnable", 1f);    // HDRP
        material.SetFloat("_Mode", 1f);                 // Built-in
        material.EnableKeyword("_ALPHATEST_ON");
        material.renderQueue = (int)RenderQueue.AlphaTest;
        material.SetFloat("_Smoothness", 0f);           // giấy không bóng

        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void AddModel(Transform paper, GameObject prefab, float size)
    {
        var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, paper.gameObject.scene);
        Undo.RegisterCreatedObjectUndo(model, "Đổi hình giấy");
        model.name = "Model";
        model.transform.position = paper.position;

        // Không để giấy chặn đạn, chặn người chơi hay tự rơi.
        foreach (Collider c in model.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        foreach (Rigidbody body in model.GetComponentsInChildren<Rigidbody>(true)) body.isKinematic = true;

        // Chỉnh cỡ và đặt đáy của model đúng vị trí tờ giấy, dù model có pivot lệch.
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
        if (renderers.Length > 0)
        {
            Bounds b = Combine(renderers);
            float longest = Mathf.Max(b.size.x, b.size.y, b.size.z);
            if (longest > 0.0001f) model.transform.localScale *= size / longest;

            b = Combine(renderers);
            model.transform.position += paper.position - new Vector3(b.center.x, b.min.y, b.center.z);
        }
        model.transform.SetParent(paper, true);
    }

    private static Bounds Combine(Renderer[] renderers)
    {
        Bounds b = renderers[0].bounds;
        foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
        return b;
    }
}