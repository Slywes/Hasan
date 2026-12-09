using UnityEngine;

// Oyuncu yürürken fiziksel eşyaları iter (kasa, varil, koli, şişe): eşyanın hızı oyuncunun hızına doğru çekilir —
// hafif eşya yürüme hızıyla kayar/devrilir (fırlamaz), ağır eşya zor kıpırdar. Dokunulan eşyanın sesi "oyuncu kaynaklı" sayılır.
[RequireComponent(typeof(CharacterController))]
public class OyuncuItici : MonoBehaviour
{
    public float guc = 1.6f;
    CharacterController cc;
    void Awake() { cc = GetComponent<CharacterController>(); }
    void OnControllerColliderHit(ControllerColliderHit h)
    {
        var rb = h.collider.attachedRigidbody;
        if (rb == null || rb.isKinematic || h.moveDirection.y < -0.3f) return;
        if (Tasima.Ornek && Tasima.Ornek.Tutulan && Tasima.Ornek.Tutulan.Govde == rb) return;
        var yon = new Vector3(h.moveDirection.x, 0, h.moveDirection.z); if (yon.sqrMagnitude < 1e-4f) return; yon.Normalize();
        float oyuncuHiz = Mathf.Max(0.8f, new Vector3(cc.velocity.x, 0, cc.velocity.z).magnitude) * 1.1f;
        float simdi = Vector3.Dot(rb.linearVelocity, yon);
        if (simdi >= oyuncuHiz) return;
        float pay = Mathf.Clamp(14f / rb.mass, 0.02f, 1f) * Mathf.Clamp01(guc / 1.6f);   // ağır eşya: her karede küçük pay
        rb.AddForceAtPosition(yon * (oyuncuHiz - simdi) * rb.mass * pay, h.point + Vector3.up * 0.05f, ForceMode.Impulse);
        FizikNesne.OyuncuDokundu(rb);
    }
}
