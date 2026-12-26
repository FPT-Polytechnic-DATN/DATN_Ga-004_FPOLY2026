using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Gắn lên object cha của cửa (DoorD_V1). Hai cánh cần có Collider.
public class LockedDoor : MonoBehaviour
{
    public static readonly List<LockedDoor> All = new List<LockedDoor>();

    [Tooltip("Mã chìa cần để mở cửa này")]
    public string requiredKeyId = "do";
    [Tooltip("Tên chìa hiện cho người chơi, nên giống 'Key Name' trên chìa")]
    public string requiredKeyName = "Chìa đỏ";
    [Tooltip("Màu chữ thông báo của cửa này")]
    public Color keyColor = Color.red;

    [Header("Bản lề 2 cánh")]
    public Transform leftPivot;       // cuabvL_Pivot
    public Transform rightPivot;      // cuabvR_Pivot (1)
    public float openAngle = 90f;     // đổi thành -90 để mở về phía ngược lại
    public float openSpeed = 120f;    // độ mỗi giây

    [Header("Âm thanh")]
    public AudioClip openSound;
    public AudioClip lockedSound;

    public bool IsOpen { get; private set; }

    private Collider[] colliders;

    private void Awake()
    {
        colliders = GetComponentsInChildren<Collider>();

        // Chưa kéo pivot vào ô thì tự tìm theo tên trong các object con
        if (leftPivot == null) leftPivot = FindPivot("L_Pivot");
        if (rightPivot == null) rightPivot = FindPivot("R_Pivot");

        if (leftPivot == null || rightPivot == null)
            Debug.LogWarning("LockedDoor: không tìm thấy đủ 2 pivot trên " + name, this);
    }

    private Transform FindPivot(string namePart)
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
            if (t.name.Contains(namePart)) return t;
        return null;
    }

    private void OnEnable() => All.Add(this);
    private void OnDisable() => All.Remove(this);

    // Khoảng cách từ một điểm tới cửa
    public float DistanceTo(Vector3 point)
    {
        if (colliders.Length == 0) return Vector3.Distance(point, transform.position);

        float best = float.MaxValue;
        foreach (Collider c in colliders)
            best = Mathf.Min(best, Vector3.Distance(point, c.bounds.ClosestPoint(point)));
        return best;
    }

    // Trả về true nếu đúng chìa và cửa được mở
    public bool TryOpen(string keyId)
    {
        if (IsOpen) return false;

        if (keyId != requiredKeyId)
        {
            Play(lockedSound);
            return false;
        }

        IsOpen = true;
        Play(openSound);
        StartCoroutine(Swing());
        return true;
    }

    // Hai cánh xoay ngược chiều nhau nên cùng mở về một phía
    private IEnumerator Swing()
    {
        float target = Mathf.Abs(openAngle);
        float sign = Mathf.Sign(openAngle);
        float opened = 0f;

        while (opened < target)
        {
            float next = Mathf.MoveTowards(opened, target, openSpeed * Time.deltaTime);
            float step = (next - opened) * sign;
            Rotate(leftPivot, -step);
            Rotate(rightPivot, step);
            opened = next;
            yield return null;
        }
    }

    private static void Rotate(Transform pivot, float degrees)
    {
        if (pivot != null) pivot.RotateAround(pivot.position, Vector3.up, degrees);
    }

    private void Play(AudioClip clip)
    {
        if (clip != null) AudioSource.PlayClipAtPoint(clip, transform.position);
    }
}