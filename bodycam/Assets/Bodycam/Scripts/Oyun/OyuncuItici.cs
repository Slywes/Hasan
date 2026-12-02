using UnityEngine;

// Oyuncu yürürken fiziksel eşyaları iter (kasa, varil, koli); ağır eşya az, hafif eşya çok kayar.
[RequireComponent(typeof(CharacterController))]
public class OyuncuItici : MonoBehaviour
{
    public float guc = 1.6f;
    void OnControllerColliderHit(ControllerColliderHit h)
    {
        var rb = h.collider.attachedRigidbody;
        if (rb == null || rb.isKinematic || h.moveDirection.y < -0.3f) return;
        var yon = new Vector3(h.moveDirection.x, 0, h.moveDirection.z);
        rb.AddForceAtPosition(yon * guc * Mathf.Clamp(60f / rb.mass, 0.2f, 4f), h.point, ForceMode.Impulse);
    }
}
