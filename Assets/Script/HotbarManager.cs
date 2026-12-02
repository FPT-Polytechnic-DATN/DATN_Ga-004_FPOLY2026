using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HotbarManager : MonoBehaviour
{
    public static HotbarManager Instance;

    [Header("UI Slots (Kéo slot1 đến slot5 vào đây)")]
    public Image[] slotIcons = new Image[5];         // Kéo component Icon của slot1 -> slot5
    public TextMeshProUGUI[] slotCounts = new TextMeshProUGUI[5]; // Kéo text số lượng của slot1 -> slot5

    [Header("Sprites Icon vật phẩm (Cấu hình trong Inspector)")]
    public Sprite healthSprite;
    public Sprite batterySprite;

    private InventoryItem[] inventory = new InventoryItem[5];

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        UpdateUI();
    }

    private void Update()
    {
        // Nhấn phím 1 đến 5 để sử dụng
        if (Input.GetKeyDown(KeyCode.Alpha1)) UseItem(0);
        if (Input.GetKeyDown(KeyCode.Alpha2)) UseItem(1);
        if (Input.GetKeyDown(KeyCode.Alpha3)) UseItem(2);
        if (Input.GetKeyDown(KeyCode.Alpha4)) UseItem(3);
        if (Input.GetKeyDown(KeyCode.Alpha5)) UseItem(4);
    }

    // Logic nhặt đồ: Tự động lấp đầy ô trống đầu tiên hoặc cộng dồn
    public bool TryAddItem(string id, string name, ItemType type, Sprite icon, int amount = 1)
    {
        // Kiểm tra xem vật phẩm cùng loại đã có sẵn trong túi chưa để cộng dồn số lượng
        for (int i = 0; i < 5; i++)
        {
            if (inventory[i] != null && inventory[i].id == id)
            {
                inventory[i].amount += amount;
                UpdateUI();
                return true;
            }
        }

        // Nếu chưa có, tìm Slot trống (từ trái qua phải, slot1 -> slot5)
        for (int i = 0; i < 5; i++)
        {
            if (inventory[i] == null) // Tìm thấy ô trống
            {
                inventory[i] = new InventoryItem(id, name, type, icon, amount);
                UpdateUI();
                return true;
            }
        }

        Debug.Log("Túi đồ đã đầy, không thể nhặt thêm!");
        return false;
    }

    // Logic sử dụng vật phẩm bằng phím số
    private void UseItem(int slotIndex)
    {
        if (inventory[slotIndex] == null) return;

        InventoryItem item = inventory[slotIndex];

        if (item.itemType == ItemType.HealthPotion)
        {
            // Tìm và hồi đầy máu cho Player (thay ScriptPlayer của bạn vào đây)
            PlayerMovement player = FindFirstObjectByType<PlayerMovement>();
            if (player != null)
            {
                // Giả sử script PlayerMovement của bạn có hàm hồi máu
                player.HealToMax(); // Gọi hàm hồi máu 100%
                Debug.Log("Đã dùng bình máu, hồi phục 100%!");
            }
        }
        else if (item.itemType == ItemType.Battery)
        {
            PlayerFlashlight flashlight = FindFirstObjectByType<PlayerFlashlight>();
            if (flashlight != null)
            {
                flashlight.UseBatteryFromSlot();
                Debug.Log("Đã dùng pin từ slot, đèn pin đã được sạc!");
            }
        }

        // Giảm số lượng
        item.amount--;
        if (item.amount <= 0)
        {
            inventory[slotIndex] = null; // Xóa khỏi slot nếu hết
        }

        UpdateUI();
    }

    // Cập nhật hiển thị lên 5 ô Slot của Panel
    private void UpdateUI()
    {
        int slotCount = inventory != null ? inventory.Length : 5;

        for (int i = 0; i < slotCount; i++)
        {
            bool hasIcon = slotIcons != null && i < slotIcons.Length && slotIcons[i] != null;
            bool hasCount = slotCounts != null && i < slotCounts.Length && slotCounts[i] != null;

            if (inventory[i] != null)
            {
                if (hasIcon)
                {
                    slotIcons[i].sprite = inventory[i].icon;
                    slotIcons[i].enabled = inventory[i].icon != null;
                }

                if (hasCount)
                {
                    slotCounts[i].text = inventory[i].amount > 1 ? "x" + inventory[i].amount : "";
                    slotCounts[i].enabled = inventory[i].amount > 1;
                }
            }
            else
            {
                if (hasIcon)
                {
                    slotIcons[i].sprite = null;
                    slotIcons[i].enabled = false;
                }

                if (hasCount)
                {
                    slotCounts[i].text = "";
                    slotCounts[i].enabled = false;
                }
            }
        }
    }
}