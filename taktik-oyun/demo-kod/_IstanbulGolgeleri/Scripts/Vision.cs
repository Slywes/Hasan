using UnityEngine;

namespace IstanbulGolgeleri
{
    /// <summary>Görüş kuralları. Tüm muhafızlar aynı koni kurallarını kullanır (tutarlılık ilkesi).</summary>
    public static class Vision
    {
        public const float Fov = 80f;            // derece
        public const float Range = 12f;          // metre
        public const float EliteRange = 14f;
        public const float Near = 6f;            // bu mesafeden sonrası "çizgili": çömelen görünmez
        public const float EyeHeight = 1.65f;
        public const float StandHeight = 1.5f;   // ayaktaki hedefin bakılan noktası
        public const float CrouchHeight = 0.8f;  // çömelmiş hedefin bakılan noktası
        public const float BodyHeight = 0.3f;    // yerdeki ceset
        public const float LowRayHeight = 0.6f;  // koni çiziminde alçak engel ışını
        public const float DetectRate = 4.6f;    // sarı dolum hızı (m/sn) · v1.2: biraz daha sert
        public const float DetectDecay = 3f;

        public const int IgnoreRaycastLayer = 2;
        /// <summary>Görüşü kesebilen her şey (birimler ve saklanma hacimleri hariç).</summary>
        public static int ObstacleMask => ~(1 << IgnoreRaycastLayer);

        public static float RangeOf(Enemy e) => e.rangeOverride > 0f ? e.rangeOverride : e.elite ? EliteRange : Range;
        /// <summary>Görüş açısı. Çatı nişancısı gibi özel muhafızlar dar ve uzun koni kullanır.</summary>
        public static float FovOf(Enemy e) => e.fovOverride > 0f ? e.fovOverride : Fov;

        /// <summary>
        /// Muhafız bir yer noktasını görebiliyor mu? lit=true: hedef yanan bir fenerin ışığında,
        /// çizgili bölgede çömelmek onu gizlemez (siper arkasında çömelmek yine gizler).
        /// </summary>
        public static bool CanSee(Enemy e, Vector3 groundPos, bool crouched, bool isBody, bool lit = false)
        {
            Vector3 origin = e.transform.position;
            Vector3 flat = groundPos - origin; flat.y = 0f;
            float dist = flat.magnitude;
            if (dist > RangeOf(e)) return false;
            if (dist > 0.6f)
            {
                Vector3 fwd = e.transform.forward; fwd.y = 0f;
                if (Vector3.Angle(fwd, flat) > FovOf(e) * 0.5f) return false;
            }
            // Yükseklik kuralı: muhafızdan 1,5 m'den yüksekteysen sadece ayaktayken görünürsün.
            if (!isBody && crouched && groundPos.y - origin.y > 1.5f && ZeminYuzeyi.Yuksekte(groundPos)) return false;     // v2.0: yokuş değil, dam / duvar üstü
            if (!isBody && crouched)
            {
                if (dist > Near && !lit) return false;
                if (HidingSpot.IsInsideConcealment(groundPos)) return false;
            }
            float h = isBody ? BodyHeight : (crouched ? CrouchHeight : StandHeight);
            Vector3 eye = origin + Vector3.up * EyeHeight;
            Vector3 target = new Vector3(groundPos.x, groundPos.y + h, groundPos.z);
            Vector3 dir = target - eye;
            float len = dir.magnitude;
            if (len < 0.01f) return true;
            RaycastHit hit;
            if (Physics.Raycast(eye, dir / len, out hit, len - 0.15f, ObstacleMask, QueryTriggerInteraction.Ignore)) return false;
            return true;
        }

        /// <summary>Koni çizimi için yatay ışın mesafesi.</summary>
        public static float CastFlat(Vector3 origin, float height, Vector3 dir, float max)
        {
            RaycastHit hit;
            Vector3 o = origin + Vector3.up * height;
            if (Physics.Raycast(o, dir, out hit, max, ObstacleMask, QueryTriggerInteraction.Ignore)) return hit.distance;
            return max;
        }
    }
}
