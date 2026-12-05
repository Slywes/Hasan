using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace IstanbulGolgeleri
{
    /// <summary>
    /// Arayüz sanatı (v1.5): dışarıdan dosya yok. Yetenek simgeleri işaretli uzaklık alanlarıyla (SDF) kenarı yumuşatılmış
    /// beyaz glifler olarak çizilir ve GUI.color ile boyanır. Paneller dikey gradyan dokusuyla çizilir.
    /// </summary>
    public static class HudArt
    {
        const int N = 64;
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        // ---------------- SDF yardımcıları (piksel cinsinden, içi negatif) ----------------
        static float Seg(Vector2 p, Vector2 a, Vector2 b, float w)
        {
            Vector2 pa = p - a, ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude - w * 0.5f;
        }
        static float Disc(Vector2 p, Vector2 c, float r) => (p - c).magnitude - r;
        static float Ring(Vector2 p, Vector2 c, float r, float w) => Mathf.Abs((p - c).magnitude - r) - w * 0.5f;
        static float Box(Vector2 p, Vector2 c, Vector2 half, float round = 0f)
        {
            Vector2 d = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - half + Vector2.one * round;
            return new Vector2(Mathf.Max(d.x, 0f), Mathf.Max(d.y, 0f)).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f) - round;
        }
        static float Tri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d = Mathf.Min(Seg(p, a, b, 0f), Mathf.Min(Seg(p, b, c, 0f), Seg(p, c, a, 0f)));
            float s1 = Cross(b - a, p - a), s2 = Cross(c - b, p - b), s3 = Cross(a - c, p - c);
            bool inside = (s1 >= 0 && s2 >= 0 && s3 >= 0) || (s1 <= 0 && s2 <= 0 && s3 <= 0);
            return inside ? -d : d;
        }
        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
        static float Arc(Vector2 p, Vector2 c, float r, float w, float halfAngleDeg, float dirDeg)
        {
            Vector2 d = p - c;
            float ang = Mathf.DeltaAngle(dirDeg, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            if (Mathf.Abs(ang) > halfAngleDeg)
            {
                float e1 = (dirDeg + halfAngleDeg) * Mathf.Deg2Rad, e2 = (dirDeg - halfAngleDeg) * Mathf.Deg2Rad;
                Vector2 p1 = c + new Vector2(Mathf.Cos(e1), Mathf.Sin(e1)) * r, p2 = c + new Vector2(Mathf.Cos(e2), Mathf.Sin(e2)) * r;
                return Mathf.Min((p - p1).magnitude, (p - p2).magnitude) - w * 0.5f;
            }
            return Ring(p, c, r, w);
        }
        static float U(params float[] d) { float m = float.MaxValue; foreach (var x in d) m = Mathf.Min(m, x); return m; }
        static float Sub(float a, float b) => Mathf.Max(a, -b);

        static Texture2D Make(string key, Func<Vector2, float> sdf)
        {
            if (cache.TryGetValue(key, out var t) && t != null) return t;
            t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Simge_" + key };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float d = sdf(new Vector2(x + 0.5f, y + 0.5f));
                    byte a = (byte)(Mathf.Clamp01(0.5f - d) * 255f);
                    px[y * N + x] = new Color32(255, 255, 255, a);
                }
            t.SetPixels32(px); t.Apply(false, true);
            cache[key] = t;
            return t;
        }

        // ---------------- Simgeler ----------------
        public static Texture2D Icon(AbilityKind k)
        {
            switch (k)
            {
                case AbilityKind.MeleeLethal: // kanca / bıçak
                    return Make("bicak", p => U(Seg(p, new Vector2(22, 20), new Vector2(46, 52), 6f), Tri(p, new Vector2(43, 47), new Vector2(51, 57), new Vector2(49, 46)),
                                                Seg(p, new Vector2(14, 10), new Vector2(22, 20), 8f), Seg(p, new Vector2(15, 26), new Vector2(29, 14), 4f)));
                case AbilityKind.MeleeKnockout: // yumruk / boğma eli
                    return Make("yumruk", p => U(Box(p, new Vector2(32, 28), new Vector2(13, 10), 5f), Disc(p, new Vector2(22, 40), 5.5f), Disc(p, new Vector2(30, 42), 5.5f),
                                                 Disc(p, new Vector2(38, 42), 5.5f), Disc(p, new Vector2(45, 39), 5f), Seg(p, new Vector2(18, 26), new Vector2(26, 34), 7f), Box(p, new Vector2(32, 12), new Vector2(9, 6), 2f)));
                case AbilityKind.Shout: // ses dalgaları
                    return Make("nara", p => U(Tri(p, new Vector2(10, 24), new Vector2(10, 40), new Vector2(26, 32)) - 1f, Box(p, new Vector2(10, 32), new Vector2(4, 6), 1f),
                                               Arc(p, new Vector2(22, 32), 12f, 3.5f, 45f, 0f), Arc(p, new Vector2(22, 32), 20f, 3.5f, 45f, 0f), Arc(p, new Vector2(22, 32), 28f, 3.5f, 45f, 0f)));
                case AbilityKind.ThrowBlind: // kolonya şişesi ve damlalar
                    return Make("kolonya", p => U(Box(p, new Vector2(24, 24), new Vector2(8, 13), 3f), Box(p, new Vector2(24, 41), new Vector2(3.5f, 4), 1f), Box(p, new Vector2(24, 47), new Vector2(5, 2), 1f),
                                                  Disc(p, new Vector2(44, 46), 4f), Disc(p, new Vector2(50, 34), 3f), Disc(p, new Vector2(42, 28), 2.5f), Disc(p, new Vector2(52, 52), 2.5f)));
                case AbilityKind.Rifle: // nişangâh
                    return Make("nisan", p => U(Ring(p, new Vector2(32, 32), 18f, 3.5f), Seg(p, new Vector2(32, 6), new Vector2(32, 20), 3f), Seg(p, new Vector2(32, 44), new Vector2(32, 58), 3f),
                                                Seg(p, new Vector2(6, 32), new Vector2(20, 32), 3f), Seg(p, new Vector2(44, 32), new Vector2(58, 32), 3f), Disc(p, new Vector2(32, 32), 3f)));
                case AbilityKind.Clock: // çalar saat
                    return Make("saat", p => U(Ring(p, new Vector2(32, 30), 18f, 4f), Seg(p, new Vector2(32, 30), new Vector2(32, 42), 3.5f), Seg(p, new Vector2(32, 30), new Vector2(41, 27), 3.5f),
                                               Disc(p, new Vector2(18, 50), 5.5f), Disc(p, new Vector2(46, 50), 5.5f), Seg(p, new Vector2(22, 10), new Vector2(18, 5), 4f), Seg(p, new Vector2(42, 10), new Vector2(46, 5), 4f)));
                case AbilityKind.Lockpick: // anahtar
                    return Make("anahtar", p => U(Ring(p, new Vector2(20, 42), 9f, 5f), Seg(p, new Vector2(27, 35), new Vector2(52, 12), 5f), Seg(p, new Vector2(44, 19), new Vector2(50, 25), 4f), Seg(p, new Vector2(39, 24), new Vector2(44, 29), 4f)));
                case AbilityKind.Glance: // göz
                    return Make("goz", p => U(Sub(Mathf.Max(Disc(p, new Vector2(32, 14), 28f), Disc(p, new Vector2(32, 50), 28f)), Disc(p, new Vector2(32, 32), 9f)), Disc(p, new Vector2(32, 32), 5f)));
                case AbilityKind.Heal: // haç
                    return Make("sargi", p => U(Box(p, new Vector2(32, 32), new Vector2(7, 20), 2f), Box(p, new Vector2(32, 32), new Vector2(20, 7), 2f)));
                case AbilityKind.Sling: // sapan
                    return Make("sapan", p => U(Seg(p, new Vector2(32, 8), new Vector2(32, 30), 6f), Seg(p, new Vector2(32, 30), new Vector2(18, 52), 5f), Seg(p, new Vector2(32, 30), new Vector2(46, 52), 5f),
                                                Seg(p, new Vector2(18, 50), new Vector2(32, 40), 2f), Seg(p, new Vector2(46, 50), new Vector2(32, 40), 2f), Disc(p, new Vector2(32, 40), 3.5f)));
                case AbilityKind.Shotgun: // çifte
                    return Make("cifte", p => U(Seg(p, new Vector2(8, 38), new Vector2(42, 38), 5f), Seg(p, new Vector2(8, 31), new Vector2(42, 31), 5f), Tri(p, new Vector2(40, 40), new Vector2(40, 26), new Vector2(58, 18)) - 1f,
                                                Seg(p, new Vector2(36, 28), new Vector2(34, 22), 3f)));
                case AbilityKind.Charm: // konuşma balonu
                    return Make("sohbet", p => Sub(U(Box(p, new Vector2(32, 36), new Vector2(22, 14), 8f), Tri(p, new Vector2(18, 24), new Vector2(28, 24), new Vector2(14, 10))),
                                                   U(Disc(p, new Vector2(22, 36), 3f), Disc(p, new Vector2(32, 36), 3f), Disc(p, new Vector2(42, 36), 3f))));
                case AbilityKind.Bahsis: // mecidiye: iki üst üste sikke
                    return Make("bahsis", p => U(Sub(Disc(p, new Vector2(26, 38), 15f), Disc(p, new Vector2(26, 38), 9f)), Disc(p, new Vector2(26, 38), 5f),
                                                 Sub(Disc(p, new Vector2(40, 24), 15f), Disc(p, new Vector2(40, 24), 9f)), Disc(p, new Vector2(40, 24), 5f)));
                case AbilityKind.Trap: // tel tuzağı
                    return Make("tel", p => U(Seg(p, new Vector2(12, 14), new Vector2(12, 46), 5f), Seg(p, new Vector2(52, 14), new Vector2(52, 46), 5f), Tri(p, new Vector2(9, 14), new Vector2(15, 14), new Vector2(12, 7)),
                                              Tri(p, new Vector2(49, 14), new Vector2(55, 14), new Vector2(52, 7)), Seg(p, new Vector2(12, 32), new Vector2(22, 38), 2.5f), Seg(p, new Vector2(22, 38), new Vector2(32, 28), 2.5f),
                                              Seg(p, new Vector2(32, 28), new Vector2(42, 38), 2.5f), Seg(p, new Vector2(42, 38), new Vector2(52, 32), 2.5f)));
            }
            return Make("nokta", p => Disc(p, new Vector2(32, 32), 12f));
        }

        /// <summary>Genel eylem simgeleri: crouch, carry, tie, plan, play.</summary>
        public static Texture2D Action(string key)
        {
            switch (key)
            {
                case "comel": return Make("comel", p => U(Disc(p, new Vector2(30, 44), 6.5f), Seg(p, new Vector2(30, 36), new Vector2(26, 22), 7f), Seg(p, new Vector2(26, 22), new Vector2(38, 18), 6f), Seg(p, new Vector2(38, 18), new Vector2(34, 6), 6f),
                                                                 Seg(p, new Vector2(26, 22), new Vector2(18, 8), 6f), Seg(p, new Vector2(29, 33), new Vector2(42, 28), 5f)));
                case "kalk": return Make("kalk", p => U(Disc(p, new Vector2(32, 52), 6.5f), Seg(p, new Vector2(32, 44), new Vector2(32, 26), 7f), Seg(p, new Vector2(32, 26), new Vector2(26, 6), 6f), Seg(p, new Vector2(32, 26), new Vector2(38, 6), 6f),
                                                               Seg(p, new Vector2(32, 42), new Vector2(22, 30), 5f), Seg(p, new Vector2(32, 42), new Vector2(42, 30), 5f)));
                case "tasi": return Make("tasi", p => U(Disc(p, new Vector2(24, 46), 6f), Seg(p, new Vector2(24, 38), new Vector2(24, 22), 7f), Seg(p, new Vector2(24, 22), new Vector2(18, 6), 6f), Seg(p, new Vector2(24, 22), new Vector2(30, 6), 6f),
                                                               Box(p, new Vector2(34, 44), new Vector2(15, 5.5f), 4f), Disc(p, new Vector2(52, 46), 5.5f), Seg(p, new Vector2(24, 36), new Vector2(34, 40), 5f)));
                case "bagla": return Make("bagla", p => U(Ring(p, new Vector2(24, 32), 11f, 4.5f), Ring(p, new Vector2(40, 32), 11f, 4.5f), Seg(p, new Vector2(8, 14), new Vector2(18, 24), 4f), Seg(p, new Vector2(46, 40), new Vector2(56, 50), 4f)));
                case "plan": return Make("plan", p => U(Box(p, new Vector2(24, 32), new Vector2(5, 16), 1.5f), Box(p, new Vector2(40, 32), new Vector2(5, 16), 1.5f)));
                case "uygula": return Make("uygula", p => Tri(p, new Vector2(20, 14), new Vector2(20, 50), new Vector2(50, 32)) - 1.5f);
                case "halka": return Make("halka", p => Ring(p, new Vector2(32, 32), 29f, 2.5f));
            }
            return Make("nokta", p => Disc(p, new Vector2(32, 32), 12f));
        }

        /// <summary>Dikey gradyan (panel zemini): üst ve alt renk.</summary>
        public static Texture2D Gradient(Color top, Color bottom)
        {
            string key = "g" + top + bottom;
            if (cache.TryGetValue(key, out var t) && t != null) return t;
            t = new Texture2D(1, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < 32; y++) t.SetPixel(0, y, Color.Lerp(bottom, top, y / 31f));
            t.Apply(); cache[key] = t;
            return t;
        }

        /// <summary>Portre maskesi: ortası saydam, köşeleri yuvarlatılmış çerçeve (portrenin üstüne çizilir).</summary>
        public static Texture2D PortraitMask(Color edge)
        {
            string key = "m" + edge;
            if (cache.TryGetValue(key, out var t) && t != null) return t;
            t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float d = Box(new Vector2(x + 0.5f, y + 0.5f), new Vector2(32, 32), new Vector2(30, 30), 9f);
                    float outside = Mathf.Clamp01(0.5f + d);                 // köşeler: panel rengiyle örtülür
                    float rim = Mathf.Clamp01(1f - Mathf.Abs(d + 1.2f) / 1.2f); // ince kenar çizgisi
                    float vign = Mathf.Clamp01((-d) / 30f); vign = (1f - vign) * 0.35f; // içe doğru hafif karartma
                    Color c = Color.Lerp(new Color(0f, 0f, 0f, vign), edge, Mathf.Max(outside, rim * 0.9f));
                    if (outside > 0.99f) c = new Color(0.05f, 0.06f, 0.1f, 0f);
                    t.SetPixel(x, y, c);
                }
            t.Apply(); cache[key] = t;
            return t;
        }
    }

    /// <summary>
    /// Canlı portreler (v1.5): her oyuncu karakterinin yüzüne bakan küçük bir kamera, RenderTexture'a çizer.
    /// Sadece karakter katmanını (Ignore Raycast) ve 2,5 m'yi görür; çizerken yüze yumuşak bir dolgu ışığı yakar
    /// (oyun dünyasını aydınlatmaz). Seçili karakter her kare, diğerleri saniyede ~8 kez güncellenir.
    /// </summary>
    public class Portraits : MonoBehaviour
    {
        class Entry { public PlayerUnit unit; public Mannequin man; public Camera cam; public RenderTexture rt; public float next; }
        static Portraits inst;
        readonly List<Entry> entries = new List<Entry>();
        Light fill, rim;
        public PlayerUnit Selected { get; set; }

        public static RenderTexture Get(PlayerUnit u)
        {
            if (inst == null || u == null) return null;
            foreach (var e in inst.entries) if (e.unit == u) return e.rt;
            return inst.Add(u)?.rt;
        }

        void Awake()
        {
            inst = this;
            fill = MakeLight("Portre_Dolgu", new Color(1f, 0.86f, 0.7f), 1.6f);
            rim = MakeLight("Portre_Kenar", new Color(0.55f, 0.65f, 1f), 1.1f);
            RenderPipelineManager.beginCameraRendering += OnBegin;
            RenderPipelineManager.endCameraRendering += OnEnd;
            Camera.onPreRender += OnPre;
            Camera.onPostRender += OnPost;
        }

        void OnDestroy()
        {
            RenderPipelineManager.beginCameraRendering -= OnBegin;
            RenderPipelineManager.endCameraRendering -= OnEnd;
            Camera.onPreRender -= OnPre;
            Camera.onPostRender -= OnPost;
            foreach (var e in entries) if (e.rt != null) { e.rt.Release(); Destroy(e.rt); }
            if (inst == this) inst = null;
        }

        Light MakeLight(string n, Color c, float i)
        {
            var l = new GameObject(n).AddComponent<Light>();
            l.transform.SetParent(transform, false);
            l.type = LightType.Point; l.color = c; l.intensity = i; l.range = 2.2f; l.shadows = LightShadows.None; l.enabled = false;
            l.cullingMask = 1 << Vision.IgnoreRaycastLayer;
            return l;
        }

        Entry Add(PlayerUnit u)
        {
            var man = u.GetComponentInChildren<Mannequin>();
            if (man == null) return null;
            var go = new GameObject("Portre_" + u.displayName);
            go.transform.SetParent(transform, false);
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(u.color.r * 0.22f, u.color.g * 0.22f, u.color.b * 0.22f, 1f);
            cam.cullingMask = 1 << Vision.IgnoreRaycastLayer;
            cam.nearClipPlane = 0.25f; cam.farClipPlane = 2.5f; cam.fieldOfView = 26f;
            cam.depth = -50; cam.allowHDR = false; cam.allowMSAA = false;
            var rt = new RenderTexture(160, 160, 16) { name = "Portre_" + u.displayName, antiAliasing = 2 };
            rt.Create();
            cam.targetTexture = rt;
            cam.enabled = false;
            var e = new Entry { unit = u, man = man, cam = cam, rt = rt };
            entries.Add(e);
            return e;
        }

        void LateUpdate()
        {
            float now = Time.unscaledTime;
            foreach (var e in entries)
            {
                if (e.unit == null || e.man == null || !e.man.isActiveAndEnabled) { if (e.cam != null) e.cam.enabled = false; continue; }
                bool sel = e.unit == Selected;
                bool due = sel || now >= e.next;
                e.cam.enabled = due && !e.unit.IsDead;
                if (!due) continue;
                e.next = now + 0.12f;
                Vector3 head = e.man.HeadPos, f = e.man.Facing;
                Vector3 side = Vector3.Cross(Vector3.up, f);
                Vector3 pos = head + f * 0.95f + side * 0.22f + Vector3.up * 0.02f;
                e.cam.transform.position = pos;
                e.cam.transform.rotation = Quaternion.LookRotation(head - Vector3.up * 0.07f - pos);
            }
        }

        Entry Find(Camera c) { foreach (var e in entries) if (e.cam == c) return e; return null; }

        void SetLights(Camera c, bool on)
        {
            var e = Find(c);
            if (e == null) return;
            if (on)
            {
                Vector3 head = e.man.HeadPos, f = e.man.Facing, side = Vector3.Cross(Vector3.up, f);
                fill.transform.position = head + f * 0.7f + side * 0.45f + Vector3.up * 0.25f;
                rim.transform.position = head - f * 0.6f - side * 0.5f + Vector3.up * 0.3f;
            }
            fill.enabled = on; rim.enabled = on;
        }

        void OnBegin(ScriptableRenderContext ctx, Camera c) => SetLights(c, true);
        void OnEnd(ScriptableRenderContext ctx, Camera c) => SetLights(c, false);
        void OnPre(Camera c) => SetLights(c, true);
        void OnPost(Camera c) => SetLights(c, false);
    }
}
