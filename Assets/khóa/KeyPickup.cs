using UnityEngine;

// Gắn lên object chìa khóa. Người chơi đi tới gần là tự nhặt.
public class KeyPickup : MonoBehaviour
{
    [Tooltip("Mã chìa, phải giống hệt 'Required Key Id' trên cửa")]
    public string keyId = "do";
    [Tooltip("Tên hiện trên màn hình")]
    public string keyName = "Chìa đỏ";
    public float pickupRadius = 1.5f;
    public AudioClip pickupSound;

    private PlayerKeys player;

    private void Start()
    {
        player = FindAnyObjectByType<PlayerKeys>();
        if (player == null) Debug.LogWarning("KeyPickup: chưa gắn PlayerKeys lên Player.", this);
    }

    private void Update()
    {
        if (player == null) return;

        Vector3 offset = transform.position - player.transform.position;
        if (Mathf.Abs(offset.y) > 2f) return; // chìa ở tầng khác
        offset.y = 0f;
        if (offset.magnitude > pickupRadius) return;

        player.AddKey(keyId, keyName);
        if (pickupSound != null) AudioSource.PlayClipAtPoint(pickupSound, transform.position);
        Destroy(gameObject);
    }
}