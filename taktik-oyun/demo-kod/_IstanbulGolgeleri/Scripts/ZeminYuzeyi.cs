using System.Collections.Generic;
using UnityEngine;

namespace IstanbulGolgeleri
{
    /// <summary>
    /// v2.0 · Zemin yüzeyi işareti: arazi, sokak, meydan, rıhtım, avlu. "Yüksekte mi?" sorusu buna göre sorulur.
    /// Eski haritalarda zemin hep y = 0'dı, "yüksekte" = y > 1,5 m idi. Yokuşlu v2 haritasında bu yanlış: yokuş yukarıda çömelen
    /// biri görünmez olur. Şimdi yükseklik, karakterin altındaki zemin yüzeyine göre ölçülür (dam, kalas, duvar üstü yüksektir; yokuş değildir).
    /// </summary>
    public class ZeminYuzeyi : MonoBehaviour
    {
        static readonly List<Collider> hepsi = new List<Collider>();
        Collider col;

        void OnEnable() { col = GetComponent<Collider>(); if (col != null && !hepsi.Contains(col)) hepsi.Add(col); }
        void OnDisable() { if (col != null) hepsi.Remove(col); }

        /// <summary>Noktanın altındaki zemin yüzeyinden yüksekliği (m). Zemin işaretli değilse (eski haritalar) y'nin kendisi.</summary>
        public static float Yukseklik(Vector3 p)
        {
            if (hepsi.Count == 0) return p.y;
            var ray = new Ray(p + Vector3.up * 0.6f, Vector3.down);
            float best = float.NegativeInfinity;
            for (int i = 0; i < hepsi.Count; i++)
            {
                var c = hepsi[i];
                if (c != null && c.Raycast(ray, out var hit, 80f) && hit.point.y > best) best = hit.point.y;
            }
            return float.IsNegativeInfinity(best) ? 0f : p.y - best;
        }

        /// <summary>
        /// Noktayı altındaki yüzeye oturt (ceset, saat, tel tuzağı). Eski düz haritalarda y = 0; v2'de karakterin durduğu yüzey
        /// (sokak, yokuş, dam): yukarıdan aşağı ışın, ilk katı yüzey.
        /// </summary>
        public static Vector3 Yere(Vector3 p)
        {
            if (hepsi.Count == 0) return new Vector3(p.x, 0f, p.z);
            if (Physics.Raycast(p + Vector3.up * 1.0f, Vector3.down, out var hit, 8f, Vision.ObstacleMask, QueryTriggerInteraction.Ignore)) return hit.point;
            return p;
        }

        /// <summary>Dam, kalas, duvar üstü gibi yüksek bir yerde mi (zeminden 1,5 m'den fazla)?</summary>
        public static bool Yuksekte(Vector3 p) => Yukseklik(p) > 1.5f;
    }
}
