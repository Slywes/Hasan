using UnityEngine;

namespace IstanbulGolgeleri
{
    /// <summary>
    /// Bina içine bir karakter girince çatıyı (ve üst katları) gizler, içerisi görünür.
    /// interiorBounds dünya koordinatlarında binanın iç hacmidir.
    /// </summary>
    public class RoofCutaway : MonoBehaviour
    {
        public Renderer[] roofRenderers;
        public Vector3 interiorCenter;
        public Vector3 interiorSize = new Vector3(10f, 4f, 10f);
        bool hidden;

        void LateUpdate()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            var b = new Bounds(interiorCenter, interiorSize);
            bool inside = false;
            foreach (var p in gm.Players)
                if (p != null && !p.IsDead && b.Contains(p.transform.position + Vector3.up * 0.5f)) { inside = true; break; }
            if (inside != hidden)
            {
                hidden = inside;
                foreach (var r in roofRenderers) if (r != null) r.enabled = !hidden;
            }
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.4f);
            Gizmos.DrawWireCube(interiorCenter, interiorSize);
        }
    }
}
