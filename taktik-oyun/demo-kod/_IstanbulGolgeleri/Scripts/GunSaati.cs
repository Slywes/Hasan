using System;
using System.Collections.Generic;
using UnityEngine;

namespace IstanbulGolgeleri
{
    /// <summary>
    /// v2.0 · Günün saati: görev ilerledikçe güneş döner, ışığın rengi ve gökyüzü değişir (sabah → öğle → ikindi → gün batımı → akşam).
    /// Anahtarlar Ch1v2Kurucu'nun sekiz saat ön ayarından gelir (önizlemeyle aynı). Akşam ezanında sokağa çıkma yasağı başlar:
    /// fenerler yanar, pencereler aydınlanır, siviller evlerine döner, her yer yasak bölge olur.
    /// </summary>
    public class GunSaati : MonoBehaviour
    {
        public static GunSaati Instance { get; private set; }

        [Serializable]
        public class Anahtar
        {
            public string ad; public float saat;
            public Vector3 gunesYonu; public Color gunes = Color.white; public float gunesGucu = 1f;
            public float ortam = 1f; public Color sis = Color.gray; public float sisYogunluk = 0.002f;
            public float lambalar, pencereler;
            public Material gokyuzu;
        }

        public List<Anahtar> anahtarlar = new List<Anahtar>();
        public Light gunes;
        [Tooltip("Oyun saati (ör. 8.5 = 08:30)")] public float saat = 8.5f;
        [Tooltip("Kendiliğinden ilerleme: oyun dakikası / gerçek saniye (0 = yalnız görev ilerletir)")] public float hiz = 0.25f;
        public float yasakSaati = 18.3f;
        public List<Light> lambalar = new List<Light>();
        public Material pencere;                 // CamIsik: yayılım rengi saate göre
        public Color pencereTaban = new Color(1f, 0.68f, 0.32f);
        public ReflectionProbe sonda;

        public bool Yasak => saat >= yasakSaati;
        /// <summary>Sokak fenerleri yanıyor mu (saat anahtarlarındaki lamba gücü). GunSaati yoksa hep fener vakti.</summary>
        public static bool FenerVakti => Instance == null || Instance.lambaGucu > 0.05f;
        float lambaGucu = 1f;
        readonly List<Lamp> lambaFener = new List<Lamp>();
        public event Action YasakBasladi;
        public string SaatYazi => string.Format("{0:00}:{1:00}", Mathf.FloorToInt(saat) % 24, Mathf.FloorToInt((saat % 1f) * 60f));

        float hedef = -1f, hedefHiz;
        bool yasakBildirildi;
        readonly List<float> lambaTaban = new List<float>();
        Material lastSky; float giTimer;
        Material pencereKopya;
        readonly Dictionary<PlayerUnit, bool> kalabalikta = new Dictionary<PlayerUnit, bool>();
        float toastCd;

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            anahtarlar.Sort((a, b) => a.saat.CompareTo(b.saat));
            foreach (var l in lambalar) { lambaTaban.Add(l != null ? l.intensity : 0f); lambaFener.Add(l != null ? l.GetComponentInParent<Lamp>() : null); }
            // pencere malzemesinin oyun içi kopyası (asıl varlık Play'de değişmesin)
            if (pencere != null)
            {
                pencereKopya = new Material(pencere);
                foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                {
                    var ms = r.sharedMaterials; bool ch = false;
                    for (int i = 0; i < ms.Length; i++) if (ms[i] == pencere) { ms[i] = pencereKopya; ch = true; }
                    if (ch) r.sharedMaterials = ms;
                }
            }
            yasakBildirildi = Yasak;
            Apply(true);
        }

        /// <summary>Saati verilen süre içinde hedefe akıt (görev aşaması değişince).</summary>
        public void Ilerle(float hedefSaat, float saniye)
        {
            hedef = Mathf.Max(hedefSaat, saat);
            hedefHiz = Mathf.Abs(hedef - saat) / Mathf.Max(0.1f, saniye);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            bool paused = gm != null && (gm.GameOver || gm.Victory || gm.CinematicPause);
            float dt = Time.deltaTime;
            if (hedef >= 0f)
            {
                saat = Mathf.MoveTowards(saat, hedef, hedefHiz * dt);
                if (Mathf.Abs(saat - hedef) < 0.0001f) hedef = -1f;
            }
            else if (!paused) saat += hiz * dt / 60f;
            Apply(false);
            if (Yasak && !yasakBildirildi) { yasakBildirildi = true; YasakBasladi?.Invoke(); }
            CrowdFeedback(dt);
        }

        void Apply(bool force)
        {
            if (anahtarlar.Count == 0) return;
            Anahtar a = anahtarlar[0], b = anahtarlar[anahtarlar.Count - 1];
            if (saat <= a.saat) b = a;
            else if (saat >= b.saat) a = b;
            else for (int i = 0; i < anahtarlar.Count - 1; i++) if (saat >= anahtarlar[i].saat && saat <= anahtarlar[i + 1].saat) { a = anahtarlar[i]; b = anahtarlar[i + 1]; break; }
            float t = a == b ? 0f : Mathf.InverseLerp(a.saat, b.saat, saat);
            float s = t * t * (3f - 2f * t);
            if (gunes != null)
            {
                Vector3 d = Vector3.Slerp(a.gunesYonu.normalized, b.gunesYonu.normalized, s);
                gunes.transform.rotation = Quaternion.LookRotation(-d);
                gunes.color = Color.Lerp(a.gunes, b.gunes, s);
                gunes.intensity = Mathf.Lerp(a.gunesGucu, b.gunesGucu, s);
            }
            RenderSettings.ambientIntensity = Mathf.Lerp(a.ortam, b.ortam, s);
            RenderSettings.reflectionIntensity = Mathf.Clamp(Mathf.Lerp(a.ortam, b.ortam, s), 0.15f, 1f);
            RenderSettings.fogColor = Color.Lerp(a.sis, b.sis, s);
            RenderSettings.fogDensity = Mathf.Lerp(a.sisYogunluk, b.sisYogunluk, s);
            var sky = s < 0.5f ? a.gokyuzu : b.gokyuzu;
            if (sky != null && sky != lastSky) { RenderSettings.skybox = sky; lastSky = sky; giTimer = 0f; if (sonda != null) sonda.RenderProbe(); }
            giTimer -= Time.unscaledDeltaTime;
            if (force || giTimer <= 0f) { DynamicGI.UpdateEnvironment(); giTimer = 1.5f; }
            float lf = Mathf.Lerp(a.lambalar, b.lambalar, s);
            lambaGucu = lf;
            for (int i = 0; i < lambalar.Count; i++)
            {
                var l = lambalar[i]; if (l == null) continue;
                bool ates = l.name.Contains("ates");
                var fener = i < lambaFener.Count ? lambaFener[i] : null;
                l.enabled = ates || (lf > 0.05f && (fener == null || fener.Lit));
                if (!ates) l.intensity = lambaTaban[i] * Mathf.Max(lf, 0.05f);
            }
            if (pencereKopya != null) pencereKopya.SetColor("_EmissionColor", pencereTaban * Mathf.Max(0.04f, Mathf.Lerp(a.pencereler, b.pencereler, s)) * 1.6f);
        }

        // ---------------- kalabalık bildirimi ----------------
        void CrowdFeedback(float dt)
        {
            var gm = GameManager.Instance; if (gm == null) return;
            toastCd -= dt;
            foreach (var p in gm.Players)
            {
                if (p == null || p.IsDead) continue;
                bool now = SivilKural.Kalabalikta(p);
                kalabalikta.TryGetValue(p, out bool was);
                if (now && !was && toastCd <= 0f && !p.SuspiciousNow) { gm.Push(p.displayName + " kalabalığa karıştı: koşmadıkça ve çömelmedikçe muhafızlar fark etmez.", ToastKind.Info); toastCd = 8f; }
                kalabalikta[p] = now;
            }
        }
    }

    /// <summary>Yasak bölge (karakol, Liman İdaresi, kule çevresi, kontrol noktası): gündüz yalnız burada görülen yakalanır. Yerde kırmızı çizgiyle gösterilir.</summary>
    public class YasakBolge : MonoBehaviour
    {
        public string ad = "Yasak bölge";
        [Tooltip("Gündüz hamal (küfeli Haldun) burada serbestçe dolaşabilir: liman bölgesi")] public bool hamalSerbest;
        public List<Vector2> cokgen = new List<Vector2>();
        public static readonly List<YasakBolge> Hepsi = new List<YasakBolge>();
        void OnEnable() { Hepsi.Add(this); }
        void OnDisable() { Hepsi.Remove(this); }

        public bool Icinde(Vector3 p)
        {
            bool inside = false;
            for (int i = 0, j = cokgen.Count - 1; i < cokgen.Count; j = i++)
            {
                Vector2 a = cokgen[i], b = cokgen[j];
                if ((a.y > p.z) != (b.y > p.z) && p.x < (b.x - a.x) * (p.z - a.y) / (b.y - a.y + 1e-6f) + a.x) inside = !inside;
            }
            return inside;
        }

        public static YasakBolge Bul(Vector3 p)
        {
            foreach (var z in Hepsi) if (z.Icinde(p)) return z;
            return null;
        }

        public static bool HerhangiIcinde(Vector3 p)
        {
            foreach (var z in Hepsi) if (z.Icinde(p)) return true;
            return false;
        }
    }

    /// <summary>Gündüz kuralları: sivil bölgede şüpheli bir şey yapmayan ekip üyesi görülmez; kalabalığa karışan yasak bölgede de görülmez.</summary>
    public static class SivilKural
    {
        public static bool Kalabalikta(PlayerUnit p)
        {
            var gs = GunSaati.Instance;
            if (gs == null || gs.Yasak) return false;
            Vector3 pp = p.transform.position; int n = 0;
            foreach (var s in Sivil.Hepsi)
            {
                if (s == null || s.Evde || s.Panikte) continue;
                Vector3 q = s.transform.position;
                if (Mathf.Abs(q.y - pp.y) < 1.6f && (q.x - pp.x) * (q.x - pp.x) + (q.z - pp.z) * (q.z - pp.z) < 2.2f * 2.2f && ++n >= 2) return true;
            }
            return false;
        }

        /// <summary>Muhafız bu ekip üyesini görmezden gelsin mi (gündüz, sivil bölge / kalabalık)?</summary>
        public static bool Gormezden(PlayerUnit p, bool elite, float dist)
        {
            var gs = GunSaati.Instance;
            if (gs == null || p.Carrying.Count > 0 || p.SuspiciousNow) return false;
            if (Kalabalikta(p) && !(elite && dist < 4f)) return true;
            if (gs.Yasak) return false;
            if (p.Hamal)          // küfeli hamal: sivil bölgede ve kontrol noktasında görülmez (subay 6 m'den tanır)
            {
                var z = YasakBolge.Bul(p.transform.position);
                if (z == null) return true;
                return z.hamalSerbest && !(elite && dist < 6f);
            }
            return !YasakBolge.HerhangiIcinde(p.transform.position);
        }
    }
}
