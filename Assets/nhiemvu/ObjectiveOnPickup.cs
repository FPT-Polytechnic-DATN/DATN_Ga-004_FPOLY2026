using UnityEngine;

// Gắn lên chìa khóa (hoặc khẩu súng, vật phẩm). Khi vật bị nhặt (bị ẩn hoặc xóa):
// đổi mục tiêu và bật các object đã chọn, ví dụ nhóm zombie.
public class ObjectiveOnPickup : MonoBehaviour
{
    [TextArea] public string objective;
    public GameObject[] activate;

    private void OnDisable()
    {
        if (!gameObject.scene.isLoaded) return; // đang đổi scene hoặc thoát game

        ClueManager.SetObjective(objective);
        if (activate == null) return;
        foreach (GameObject go in activate)
            if (go != null) go.SetActive(true);
    }
}
