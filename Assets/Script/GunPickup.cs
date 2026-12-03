using UnityEngine;

[RequireComponent(typeof(Collider))]
[RequireComponent(typeof(Rigidbody))]
public class GunPickup : MonoBehaviour
{
    [Header("Gun Model")]
    public Transform gunModel;

    [Header("Gun Position In Hand")]
    public Vector3 handPositionOffset = Vector3.zero;
    public Vector3 handRotationOffset = Vector3.zero;

    [Header("Gun Scale In Hand")]
    public Vector3 handScale = new Vector3(0.001f, 0.001f, 0.001f);

    [Header("Pickup Settings")]
    public bool disableCollidersAfterPickup = true;

    public bool IsPickedUp { get; private set; }

    private SimpleShoot simpleShoot;

    private void Awake()
    {
        if (gunModel == null)
            gunModel = transform.Find("M1911 Handgun_Model");
        if (gunModel == null)
            Debug.LogError("GunPickup: Không tìm thấy model súng!", this);

        simpleShoot = GetComponentInChildren<SimpleShoot>(true);
        if (simpleShoot == null)
            Debug.LogError("GunPickup: Không tìm thấy SimpleShoot!", this);
        else
            simpleShoot.SetEquipped(false);

        // Súng đứng yên trên đất, collider gốc dùng để phát hiện người chơi
        Rigidbody body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerStay(Collider other)
    {
        if (IsPickedUp) return;

        PlayerMovement player = other.GetComponentInParent<PlayerMovement>();
        if (player != null)
            player.SetNearbyGun(this);
    }

    private void OnTriggerExit(Collider other)
    {
        PlayerMovement player = other.GetComponentInParent<PlayerMovement>();
        if (player != null)
            player.RemoveNearbyGun(this);
    }

    public bool PickUp(Transform holdPoint)
    {
        if (IsPickedUp) return false;

        if (holdPoint == null)
        {
            Debug.LogError("GunPickup: Chưa gán GunHoldPoint!", this);
            return false;
        }
        if (gunModel == null || simpleShoot == null)
        {
            Debug.LogError("GunPickup: Thiếu model súng hoặc SimpleShoot!", this);
            return false;
        }

        IsPickedUp = true;

        // Tắt collider thì OnTriggerExit có thể không được gọi, nên tự báo cho player
        PlayerMovement player = holdPoint.GetComponentInParent<PlayerMovement>();
        if (player != null)
            player.RemoveNearbyGun(this);

        if (disableCollidersAfterPickup)
        {
            foreach (Collider col in GetComponentsInChildren<Collider>(true))
                col.enabled = false;
        }

        transform.SetParent(holdPoint, false);
        transform.localPosition = handPositionOffset;
        transform.localRotation = Quaternion.Euler(handRotationOffset);
        gunModel.localScale = handScale;

        simpleShoot.SetEquipped(true);
        return true;
    }

    public SimpleShoot GetShoot()
    {
        return simpleShoot;
    }
}