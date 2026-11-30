using UnityEngine;

namespace IstanbulGolgeleri
{
    /// <summary>
    /// Sinematik çekim dili (v1.5): konuşmalarda otomatik çekim / karşı çekim.
    /// Çekim türleri: omuz üstü (dinleyenin omzunun üstünden konuşana), yakın plan (konuşanın yüzü, hafif yandan),
    /// ikili çekim (ikisi birden, yandan). 180° kuralı korunur: kamera konuşma çizgisinin hep aynı tarafında kalır.
    /// Duvar ya da nesne kadrajı kapatıyorsa sıradaki çekim türü denenir.
    /// </summary>
    public static class CineCam
    {
        public enum Kind { OverShoulder, CloseUp, TwoShot, Single }

        static int Mask => ~((1 << 2) | (1 << 5)); // Ignore Raycast ve UI hariç her şey kadrajı kapatabilir

        /// <summary>Konuşan ve dinleyene göre kamera konumu, bakış noktası ve görüş açısı. side: +1 / -1 (180° kuralı).</summary>
        public static bool Frame(Mannequin speaker, Mannequin listener, Kind kind, float side, out Vector3 pos, out Vector3 look, out float fov)
        {
            pos = look = Vector3.zero; fov = 30f;
            if (speaker == null) return false;
            Vector3 sh = speaker.HeadPos;
            if (listener == null && kind != Kind.Single && kind != Kind.CloseUp) kind = Kind.Single;
            Vector3 lh = listener != null ? listener.HeadPos : sh + speaker.Facing * 1.5f;
            Vector3 axis = lh - sh; axis.y = 0f;
            if (axis.sqrMagnitude < 0.01f) axis = speaker.Facing;
            float dist = axis.magnitude; axis /= dist;
            Vector3 right = Vector3.Cross(Vector3.up, axis) * side; // çizginin seçilen tarafı
            switch (kind)
            {
                case Kind.OverShoulder:
                    pos = lh + axis * 0.85f + right * 0.42f + Vector3.up * 0.1f;
                    look = Vector3.Lerp(sh, lh, 0.12f) - Vector3.up * 0.06f;
                    fov = 30f;
                    break;
                case Kind.CloseUp:
                    pos = sh + (axis * 0.85f + right * 0.5f).normalized * 1.9f - Vector3.up * 0.04f;
                    look = sh - Vector3.up * 0.1f;
                    fov = 24f;
                    break;
                case Kind.TwoShot:
                {
                    Vector3 mid = (sh + lh) * 0.5f;
                    pos = mid + right * Mathf.Max(3.2f, dist * 1.6f) + Vector3.up * 0.25f;
                    look = mid - Vector3.up * 0.25f;
                    fov = 32f;
                    break;
                }
                default: // tek kişi, orta plan
                    pos = sh + speaker.Facing * 2.6f + Vector3.Cross(Vector3.up, speaker.Facing) * side * 0.9f;
                    look = sh - Vector3.up * 0.2f;
                    fov = 28f;
                    break;
            }
            return Clear(pos, look);
        }

        /// <summary>Kadraj temiz mi: kamera bir nesnenin içinde değil ve konuşanın yüzü görünüyor.</summary>
        public static bool Clear(Vector3 pos, Vector3 look)
        {
            if (Physics.CheckSphere(pos, 0.2f, Mask, QueryTriggerInteraction.Ignore)) return false;
            return !Physics.Linecast(pos, look, Mask, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Repliğe göre çekim türü ve tarafı seç: sırayla dener, ilk temiz kadrajı döndürür.</summary>
        public static bool Pick(Mannequin speaker, Mannequin listener, int lineIndex, float side, out Kind kind, out float usedSide)
        {
            // ilk replik ikili çekimle kurulur, sonra omuz üstü ve yakın plan sırayla (sinema dilinin klasik akışı)
            Kind[] order = lineIndex == 0 ? new[] { Kind.TwoShot, Kind.OverShoulder, Kind.CloseUp, Kind.Single }
                         : lineIndex % 3 == 2 ? new[] { Kind.CloseUp, Kind.OverShoulder, Kind.TwoShot, Kind.Single }
                         : new[] { Kind.OverShoulder, Kind.CloseUp, Kind.TwoShot, Kind.Single };
            foreach (float sd in new[] { side, -side }) // önce 180° kuralının tarafı, olmazsa öteki taraf
                foreach (var k in order)
                    if (Frame(speaker, listener, k, sd, out _, out _, out _)) { kind = k; usedSide = sd; return true; }
            kind = Kind.Single; usedSide = side;
            return false;
        }

        /// <summary>Hafif el kamerası: yavaş Perlin gürültüsüyle küçük açısal salınım.</summary>
        public static Quaternion Handheld(float amount, float seed = 0f)
        {
            if (amount <= 0f) return Quaternion.identity;
            float t = Time.unscaledTime * 0.35f;
            float x = (Mathf.PerlinNoise(t, seed + 1.7f) - 0.5f) * 2f * amount;
            float y = (Mathf.PerlinNoise(seed + 5.1f, t) - 0.5f) * 2f * amount;
            float z = (Mathf.PerlinNoise(t * 0.7f, seed + 9.3f) - 0.5f) * 1.2f * amount;
            return Quaternion.Euler(x, y, z);
        }

        /// <summary>180° kuralının tarafı: sabit bir dünya noktasının (ör. çekimin ilk kamera konumu) bulunduğu taraf.
        /// Konuşan değişince eksen ters döner, ama referans nokta aynı kaldığı için kamera dünyada aynı tarafta kalır.</summary>
        public static float SideOf(Mannequin speaker, Mannequin listener, Vector3 camPos)
        {
            if (speaker == null || listener == null) return 1f;
            Vector3 axis = listener.transform.position - speaker.transform.position; axis.y = 0f;
            Vector3 toCam = camPos - speaker.transform.position; toCam.y = 0f;
            return Vector3.Cross(axis, toCam).y >= 0f ? 1f : -1f; // Frame'deki Cross(up, axis) ile aynı yön
        }
    }
}
