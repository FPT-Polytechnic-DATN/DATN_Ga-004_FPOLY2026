using UnityEngine;

public class DebugHitLogger : MonoBehaviour
{
    private string lastLoggedName = "";

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (hit.collider == null)
            return;

        string info = $"{hit.collider.gameObject.name} | Layer: {LayerMask.LayerToName(hit.collider.gameObject.layer)} | Collider: {hit.collider.GetType().Name}";
        if (info != lastLoggedName)
        {
            lastLoggedName = info;
            Debug.Log("[Blocking Hit] " + info);
        }
    }
}