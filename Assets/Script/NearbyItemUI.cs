using UnityEngine;
using TMPro;

public class NearbyItemUI : MonoBehaviour
{
    [Header("Item Information")]
    public string itemName = "Flashlight";

    [Header("UI References")]
    public GameObject itemPrompt;
    public TMP_Text itemNameText;

    [Header("Settings")]
    public string playerTag = "Player";

    private bool playerNearby = false;
    private bool isCollected = false;
    private BatWeapon batWeapon; // null nếu là vật phẩm thường

    private void Awake()
    {
        batWeapon = GetComponentInParent<BatWeapon>();
        if (batWeapon == null)
            batWeapon = GetComponentInChildren<BatWeapon>();
    }

    private void Start()
    {
        itemPrompt.SetActive(false);

        // Start chạy sau Awake của BatWeapon nên bật lại trigger tại đây
        SphereCollider sphere = GetComponent<SphereCollider>();
        if (sphere != null)
            sphere.isTrigger = true;
    }

    private void Update()
    {
        if (isCollected)
            return;

        // Gậy: việc nhặt do script gọi BatWeapon.Equip() lo, ở đây chỉ ẩn UI
        if (batWeapon != null)
        {
            if (batWeapon.IsEquipped)
                HideAfterPickup();
            return;
        }

        // Vật phẩm thường: nhấn E để nhặt
        if (playerNearby && Input.GetKeyDown(KeyCode.E))
        {
            PickUpItem();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isCollected || !other.CompareTag(playerTag))
            return;

        if (batWeapon != null && batWeapon.IsEquipped)
            return;

        playerNearby = true;
        itemNameText.text = itemName; // đặt tên mỗi lần hiện, phòng khi dùng chung UI
        itemPrompt.SetActive(true);
    }

    private void OnTriggerExit(Collider other)
    {
        // Chỉ ẩn nếu chính vật phẩm này đang hiện UI
        if (playerNearby && other.CompareTag(playerTag))
        {
            playerNearby = false;
            itemPrompt.SetActive(false);
        }
    }

    private void HideAfterPickup()
    {
        isCollected = true;
        playerNearby = false;
        itemPrompt.SetActive(false);
    }

    private void PickUpItem()
    {
        HideAfterPickup();
        gameObject.SetActive(false);
        Debug.Log("Picked up: " + itemName);
    }
}
