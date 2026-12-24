using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Gắn lên object chìa khóa. Đến gần sẽ hiện tên chìa, bấm E để nhặt.
[DefaultExecutionOrder(-10)] // chạy trước PlayerKeys để phím E ưu tiên nhặt chìa
public class KeyPickup : MonoBehaviour
{
    [Tooltip("Mã chìa, phải giống hệt 'Required Key Id' trên cửa")]
    public string keyId = "do";
    [Tooltip("Tên hiện trên màn hình")]
    public string keyName = "Chìa đỏ";
    public float pickupRadius = 1.5f;
    public AudioClip pickupSound;

    public static int LastPickupFrame { get; private set; } = -1;
    private static readonly List<KeyPickup> All = new List<KeyPickup>();

    private PlayerKeys player;

    private void OnEnable() => All.Add(this);
    private void OnDisable() => All.Remove(this);

    private void Start()
    {
        player = FindAnyObjectByType<PlayerKeys>();
        if (player == null) Debug.LogWarning("KeyPickup: chưa gắn PlayerKeys lên Player.", this);
    }

    private void Update()
    {
        if (LastPickupFrame == Time.frameCount) return; // mỗi lần bấm E chỉ nhặt 1 chìa
        if (Time.timeScale == 0f || !InteractPressed() || !IsTarget()) return;

        LastPickupFrame = Time.frameCount;
        player.AddKey(keyId, keyName);
        if (pickupSound != null) AudioSource.PlayClipAtPoint(pickupSound, transform.position);
        Destroy(gameObject);
    }

    // Khoảng cách ngang tới người chơi
    private float DistanceToPlayer()
    {
        if (player == null) return float.MaxValue;

        Vector3 offset = transform.position - player.transform.position;
        if (Mathf.Abs(offset.y) > 2f) return float.MaxValue; // chìa ở tầng khác
        offset.y = 0f;
        return offset.magnitude;
    }

    // Trong tầm nhặt và gần người chơi hơn các chìa khác
    private bool IsTarget()
    {
        float mine = DistanceToPlayer();
        if (mine > pickupRadius) return false;

        foreach (KeyPickup other in All)
        {
            if (other == this) continue;
            float distance = other.DistanceToPlayer();
            if (distance < mine && distance <= other.pickupRadius) return false;
        }
        return true;
    }

    private void OnGUI()
    {
        if (Time.timeScale == 0f || !IsTarget()) return;

        var style = new GUIStyle(GUI.skin.label)
        {
            fontSize = 26,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        style.normal.textColor = Color.white;
        GUI.Label(new Rect(0, Screen.height * 0.58f, Screen.width, 40), keyName + " - Nhấn E để nhặt", style);
    }

    private static bool InteractPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.E);
#endif
    }
}