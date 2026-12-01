using UnityEngine;

[DefaultExecutionOrder(10000)] // chạy sau các script thông thường
[RequireComponent(typeof(SphereCollider))]
public class ForceTrigger : MonoBehaviour
{
    SphereCollider[] colliders;

    void Awake()
    {
        colliders = GetComponents<SphereCollider>();
        Apply();
    }

    void OnEnable() => Apply();
    void Start() => Apply();
    void FixedUpdate() => Apply();
    void LateUpdate() => Apply();

    void Apply()
    {
        if (colliders == null) return;

        foreach (SphereCollider col in colliders)
        {
            if (col != null && !col.isTrigger)
                col.isTrigger = true;
        }
    }
}
