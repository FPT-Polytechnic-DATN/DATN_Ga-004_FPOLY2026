using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Gắn lên prefab Ammo_Pack_00. Player lại gần và nhấn E thì nhặt, đạn cộng vào kho dự trữ của PlayerGun.
// Không cần Collider hay Rigidbody.
public class AmmoPickup : MonoBehaviour
{
    public int ammoAmount = 14;
    public float pickupRadius = 1.5f;
    public AudioClip pickupSound;

    private PlayerGun playerGun;
    private bool inRange;

    private void Update()
    {
        inRange = false;

        if (playerGun == null)
        {
            playerGun = FindAnyObjectByType<PlayerGun>();
            if (playerGun == null) return;
        }

        Vector3 offset = playerGun.transform.position - transform.position;
        float height = Mathf.Abs(offset.y);
        offset.y = 0f;
        if (height > 2f || offset.magnitude > pickupRadius) return;

        inRange = true;

        if (Time.timeScale == 0f || !PickupPressed()) return;
        if (!playerGun.AddAmmo(ammoAmount)) return; // đạn đầy thì để lại

        if (pickupSound != null) AudioSource.PlayClipAtPoint(pickupSound, transform.position);
        Destroy(gameObject);
    }

    private static bool PickupPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.E);
#endif
    }

    // Dòng nhắc hiện khi đứng đủ gần.
    private void OnGUI()
    {
        if (!inRange) return;

        var style = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold };
        style.alignment = TextAnchor.MiddleCenter;
        style.normal.textColor = Color.white;

        string text = playerGun.reserveAmmo >= playerGun.maxReserveAmmo ? "Đạn dự trữ đã đầy" : "Nhấn E để nhặt đạn";
        GUI.Label(new Rect(Screen.width / 2f - 200f, Screen.height * 0.65f, 400f, 40f), text, style);
    }
}