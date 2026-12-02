using UnityEngine;

public class ItemPickup : MonoBehaviour
{
    [Header("Item Data")]
    public string itemId = "pin";
    public string itemName = "Pin";
    public ItemType itemType = ItemType.Battery;
    public Sprite itemIcon;
    public int amount = 1;

    [Header("Pickup Input")]
    public bool requireKeyE = true;
    public float pickupRadius = 2.5f;
    public KeyCode pickupKey = KeyCode.E;

    private bool isPicked;

    private void Update()
    {
        if (isPicked || !requireKeyE)
            return;

        if (!Input.GetKeyDown(pickupKey))
            return;

        Transform player = FindPlayerInRange();
        if (player != null)
        {
            TryCollect();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isPicked || requireKeyE)
            return;

        if (other.CompareTag("Player"))
        {
            TryCollect();
        }
    }

    private Transform FindPlayerInRange()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj == null)
            return null;

        float dist = Vector3.Distance(transform.position, playerObj.transform.position);
        return dist <= pickupRadius ? playerObj.transform : null;
    }

    public bool TryCollect()
    {
        if (isPicked)
            return false;

        if (HotbarManager.Instance == null)
        {
            Debug.LogWarning("[ItemPickup] Chưa có HotbarManager.Instance trong scene!");
            return false;
        }

        Sprite icon = ResolveIcon();
        bool canPickup = HotbarManager.Instance.TryAddItem(itemId, itemName, itemType, icon, amount);

        if (canPickup)
        {
            isPicked = true;
            gameObject.SetActive(false);
            Destroy(gameObject);
            return true;
        }

        return false;
    }

    private Sprite ResolveIcon()
    {
        if (itemIcon != null)
            return itemIcon;

        if (HotbarManager.Instance == null)
            return null;

        return itemType switch
        {
            ItemType.HealthPotion => HotbarManager.Instance.healthSprite,
            ItemType.Battery => HotbarManager.Instance.batterySprite,
            _ => null
        };
    }
}