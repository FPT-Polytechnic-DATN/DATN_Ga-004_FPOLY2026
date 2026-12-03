using UnityEngine;

public enum ItemType
{
    HealthPotion, // Bình máu
    Battery       // Pin
}

[System.Serializable]
public class InventoryItem
{
    public string id;          // ID riêng của vật phẩm (ví dụ: "mau", "pin")
    public string itemName;    // Tên hiển thị
    public ItemType itemType;  // Loại vật phẩm
    public Sprite icon;        // Ảnh 2D của vật phẩm
    public int amount;         // Số lượng hiện có (mặc định nhặt là 1)

    public InventoryItem(string id, string name, ItemType type, Sprite icon, int amount = 1)
    {
        this.id = id;
        this.itemName = name;
        this.itemType = type;
        this.icon = icon;
        this.amount = amount;
    }
}