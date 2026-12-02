using UnityEngine;

public class Crosshair : MonoBehaviour
{
    public enum WeaponType { Melee, Gun } // Melee = tay không hoặc cận chiến

    [Header("Chung")]
    public WeaponType weaponType = WeaponType.Melee;
    public Color normalColor = Color.white;
    public Color enemyColor = Color.red;
    public LayerMask hitMask = ~0;

    [Header("Cận chiến")]
    public float meleeRange = 2.5f;
    public float ringSize = 28f;

    [Header("Súng")]
    public float gunRange = 100f;
    public float baseGap = 6f;
    public float lineLength = 10f;
    public float thickness = 2f;
    public float spreadPerShot = 12f;
    public float maxSpread = 40f;
    public float recoverSpeed = 60f;

    float spread;
    Transform player;
    bool onEnemy;
    Texture2D ring;

    void Awake()
    {
        ring = MakeRing(64, 4f);
        PlayerMovement movement = FindAnyObjectByType<PlayerMovement>();
        if (movement != null) player = movement.transform;
    }

    void OnDestroy()
    {
        Destroy(ring);
    }

    void Update()
    {
        spread = Mathf.MoveTowards(spread, 0f, recoverSpeed * Time.deltaTime);

        onEnemy = false;
        Camera cam = Camera.main;
        if (cam == null) return;

        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        float range = weaponType == WeaponType.Gun ? gunRange : meleeRange;

        // Góc nhìn thứ 3: camera đứng sau lưng, nên cộng thêm khoảng cách tới nhân vật
        if (player != null)
            range += Vector3.Distance(cam.transform.position, player.position + Vector3.up);

        // Lấy vật gần nhất, bỏ qua chính người chơi
        float nearest = float.MaxValue;
        foreach (RaycastHit hit in Physics.RaycastAll(ray, range, hitMask, QueryTriggerInteraction.Ignore))
        {
            if (player != null && hit.transform.IsChildOf(player)) continue;
            if (hit.distance >= nearest) continue;
            nearest = hit.distance;
            onEnemy = hit.collider.CompareTag("Enemy");
        }
    }

    // Gọi hàm này khi người chơi đổi vũ khí
    public void SetWeapon(WeaponType type)
    {
        weaponType = type;
        spread = 0f;
    }

    // Gọi hàm này mỗi lần bắn để tâm súng nở ra
    public void Shoot()
    {
        spread = Mathf.Min(spread + spreadPerShot, maxSpread);
    }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;

        float x = Screen.width * 0.5f;
        float y = Screen.height * 0.5f;
        Color old = GUI.color;
        GUI.color = onEnemy ? enemyColor : normalColor;

        if (weaponType == WeaponType.Melee)
        {
            // Vòng tròn + chấm giữa, to lên khi quái trong tầm đánh
            float size = onEnemy ? ringSize * 1.3f : ringSize;
            GUI.DrawTexture(new Rect(x - size / 2, y - size / 2, size, size), ring);
            Box(x - 2, y - 2, 4, 4);
        }
        else
        {
            // 4 vạch kiểu tâm súng
            float gap = baseGap + spread;
            float half = thickness / 2;
            Box(x - half, y - gap - lineLength, thickness, lineLength); // trên
            Box(x - half, y + gap, thickness, lineLength);              // dưới
            Box(x - gap - lineLength, y - half, lineLength, thickness); // trái
            Box(x + gap, y - half, lineLength, thickness);              // phải
        }

        GUI.color = old;
    }

    void Box(float x, float y, float w, float h)
    {
        GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
    }

    Texture2D MakeRing(int size, float width)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float c = (size - 1) / 2f;
        float radius = c - width;
        for (int i = 0; i < size; i++)
            for (int j = 0; j < size; j++)
            {
                float d = Vector2.Distance(new Vector2(i, j), new Vector2(c, c));
                float a = Mathf.Clamp01(width / 2 - Mathf.Abs(d - radius) + 0.5f);
                tex.SetPixel(i, j, new Color(1, 1, 1, a));
            }
        tex.Apply();
        return tex;
    }
}