using System.Collections;
using UnityEngine;

// Quái ném cầu lửa. Thay thế EnemyBase trên quái (kế thừa EnemyBase nên đi tuần, đuổi theo,
// trúng đòn, chết đều giữ nguyên). Khác ở chỗ: tới tầm "Attack Range" là đứng lại ném lửa.
public class FireballEnemy : EnemyBase
{
    [Header("Cầu lửa")]
    [Tooltip("Để trống sẽ tự tạo một quả cầu lửa đơn giản bằng code")]
    public GameObject fireballPrefab;
    [Tooltip("Vị trí tay ném (tùy chọn, ví dụ xương bàn tay). Để trống sẽ ném từ trước ngực quái")]
    public Transform throwPoint;
    [Tooltip("Sau bao lâu kể từ lúc bắt đầu animation thì cầu lửa rời tay (giây)")]
    public float castDelay = 0.6f;
    public float fireballSpeed = 12f;
    public int fireballDamage = 15;
    [Tooltip("Ngắm vào độ cao này tính từ chân người chơi (1 = ngang ngực)")]
    public float aimHeight = 1f;

    protected override void StartAttack()
    {
        if (isAtking || isDead)
            return;

        base.StartAttack(); // quay mặt về người chơi, chạy animation Attack

        if (isAtking)
            StartCoroutine(ThrowAfterDelay());
    }

    // Quái này không đánh cận chiến, nên bỏ qua đoạn gây sát thương của EnemyBase
    public override void DealDamage()
    {
    }

    private IEnumerator ThrowAfterDelay()
    {
        yield return new WaitForSeconds(castDelay);

        // Quái đã chết hoặc bị trúng đạn ngắt đòn thì không ném nữa
        if (isDead || !isAtking || player == null)
            yield break;

        ThrowFireball();
    }

    private void ThrowFireball()
    {
        Vector3 spawn = throwPoint != null
            ? throwPoint.position
            : transform.position + Vector3.up * 1.5f + transform.forward * 0.6f;

        Vector3 target = player.position + Vector3.up * aimHeight;
        Vector3 dir = (target - spawn).normalized;

        GameObject go = fireballPrefab != null
            ? Instantiate(fireballPrefab, spawn, Quaternion.LookRotation(dir))
            : CreateDefaultFireball(spawn);

        Fireball fireball = go.GetComponent<Fireball>();
        if (fireball == null)
            fireball = go.AddComponent<Fireball>();

        fireball.Launch(dir, transform, fireballDamage, fireballSpeed);
    }

    // Cầu lửa tạm khi chưa có prefab: quả cầu cam sáng, có đèn và vệt lửa
    private GameObject CreateDefaultFireball(Vector3 position)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Fireball";
        go.transform.position = position;
        go.transform.localScale = Vector3.one * 0.5f;

        Collider col = go.GetComponent<Collider>();
        if (col != null)
            Destroy(col);

        Color orange = new Color(1f, 0.45f, 0.05f, 1f);

        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
            shader = Shader.Find("Sprites/Default");

        if (shader != null)
        {
            Material mat = new Material(shader) { color = orange };
            go.GetComponent<Renderer>().material = mat;

            TrailRenderer trail = go.AddComponent<TrailRenderer>();
            trail.time = 0.25f;
            trail.widthMultiplier = 0.4f;
            trail.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
            trail.material = new Material(Shader.Find("Sprites/Default") ?? shader);
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(orange, 0f), new GradientColorKey(new Color(1f, 0.1f, 0f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = gradient;
        }

        Light light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = orange;
        light.range = 6f;
        light.intensity = 3f;

        return go;
    }
}