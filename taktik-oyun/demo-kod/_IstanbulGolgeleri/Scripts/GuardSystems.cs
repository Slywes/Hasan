using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace IstanbulGolgeleri
{
    /// <summary>Muhafız kişilikleri. Oyuncu imleci muhafızın üstüne getirince görür ve planını buna göre yapar.</summary>
    public enum Trait { Normal, Dikkatli, Tembel, Korkak, Cesur, Merakli }

    public static class Traits
    {
        public static string Name(Trait t)
        {
            switch (t)
            {
                case Trait.Dikkatli: return "Dikkatli";
                case Trait.Tembel: return "Tembel";
                case Trait.Korkak: return "Korkak";
                case Trait.Cesur: return "Cesur";
                case Trait.Merakli: return "Meraklı";
                default: return "Sıradan";
            }
        }

        public static string Description(Trait t)
        {
            switch (t)
            {
                case Trait.Dikkatli: return "Hızlı fark eder, uzağı duyar, araştırırken uzun bakınır. Sönen feneri hemen görür.";
                case Trait.Tembel: return "Geç fark eder, ayak sesine aldırmaz, araştırmayı çabuk bırakır. Feneri ancak yakından fark eder.";
                case Trait.Korkak: return "Seni görünce dövüşmez, alarm çanına koşar. Önce onu durdur.";
                case Trait.Cesur: return "Asla çana koşmaz, tek başına üstüne gelir ve çabuk nişan alır. Sesleri koşarak araştırır.";
                case Trait.Merakli: return "Her sese gider, ayak sesini bile. Yemlemesi en kolay muhafız.";
                default: return "Kurallara uyar, sürpriz yapmaz.";
            }
        }

        /// <summary>Sarı dolum hızı çarpanı.</summary>
        public static float DetectMul(Trait t) => t == Trait.Dikkatli ? 1.25f : t == Trait.Tembel ? 0.8f : 1f;

        /// <summary>Duyma mesafesi çarpanı (ses halkası yarıçapına uygulanır).</summary>
        public static float HearingMul(Trait t) => t == Trait.Dikkatli ? 1.2f : t == Trait.Merakli ? 1.35f : t == Trait.Tembel ? 0.75f : 1f;

        /// <summary>Araştırma noktasına varınca kaç saniye etrafa bakınır.</summary>
        public static float LookTime(Trait t) => t == Trait.Dikkatli ? 6.5f : t == Trait.Tembel ? 2f : t == Trait.Merakli ? 5f : 4f;

        /// <summary>Sönen feneri fark ettiği en uzak mesafe.</summary>
        public static float LampNoticeRange(Trait t, float visionRange) => t == Trait.Tembel ? 6f : t == Trait.Dikkatli ? visionRange + 2f : visionRange;
    }

    /// <summary>
    /// Alarm çanı. Muhafız seni görünce önce çevresine bağırır (yerel alarm). Biri çana koşar:
    /// çan çalarsa bütün harita alarma geçer. Koşucuyu yolda durdurabilir ya da çanın ipini önceden kesebilirsin.
    /// </summary>
    public class AlarmBell : Interactable
    {
        public Transform bellVisual;
        public LineRenderer rope;
        public float ringDuration = 1.6f; // muhafızın ipi çekme süresi

        public bool RopeCut { get; private set; }
        public bool Rung => GameManager.Instance != null && GameManager.Instance.BellRung;
        public bool Usable => !RopeCut;

        public override bool StateFlag { get => RopeCut; set => SetRopeCut(value); }
        public override bool CanUse(PlayerUnit u) => !RopeCut;

        public override void Use(PlayerUnit u)
        {
            if (RopeCut) return;
            SetRopeCut(true);
            Noise.Emit(InteractPosition, 2f, NoiseKind.Scuffle, true);
            GameManager.Instance.Push("Çanın ipi kesildi. Artık kimse genel alarm veremez.", ToastKind.Good);
            Barks.Say(u, "ropecut", true);
        }

        void SetRopeCut(bool cut)
        {
            RopeCut = cut;
            if (rope != null) rope.enabled = !cut;
            label = cut ? "Çan (ipi kesik)" : "Çanın ipini kes (sabotaj)";
        }

        /// <summary>Koşucu muhafız çana vardı ve ipi çekti.</summary>
        public bool TryRing(Enemy e)
        {
            if (RopeCut) return false;
            AudioManager.Instance?.Play("bell", transform.position, 1.3f, 0f, 120f);
            GameManager.Instance.Shake(0.35f);
            GameManager.Instance.OnBellRung(e);
            StopAllCoroutines();
            StartCoroutine(Swing());
            return true;
        }

        IEnumerator Swing()
        {
            if (bellVisual == null) yield break;
            Quaternion rest = bellVisual.localRotation;
            float t = 0f;
            while (t < 6f)
            {
                t += Time.deltaTime;
                bellVisual.localRotation = rest * Quaternion.Euler(Mathf.Sin(t * 9f) * 28f * (1f - t / 6f), 0f, 0f);
                yield return null;
            }
            bellVisual.localRotation = rest;
        }
    }

    /// <summary>
    /// Sokak feneri. Işık halkasının içinde çömelmek seni gizlemez (çizgili bölgede de görünürsün) ve daha hızlı fark edilirsin.
    /// Herkes söndürebilir. Sönen feneri gören muhafız gelip yeniden yakar: bu da bir yem olarak kullanılabilir.
    /// </summary>
    public class Lamp : Interactable
    {
        public static readonly List<Lamp> All = new List<Lamp>();

        public Light lightSource;
        public Renderer glass;
        public float radius = 4.5f;

        public bool Lit { get; private set; } = true;
        public Enemy ClaimedBy { get; set; }
        [Tooltip("v2.0 sokak feneri: yalnız günün saati fener vaktiyse (akşam) yanar; gündüz sönük ve dokunulmaz")] public bool saateBagli;
        /// <summary>Gerçekten ışık veriyor mu (söndürülmemiş ve fener vakti).</summary>
        public bool On => Lit && (!saateBagli || GunSaati.FenerVakti);
        bool lastOn = true;

        Material discMat;
        GameObject disc;
        Color glassOn, glassOff;
        static Material sharedDiscMat;

        public override bool StateFlag { get => Lit; set => SetLit(value); }
        public override bool CanUse(PlayerUnit u) => On;
        public override string WhyNot(PlayerUnit u) => saateBagli && Lit && !GunSaati.FenerVakti ? "Gündüz fenerler yanmıyor: akşam yakılır." : null;

        void Update()
        {
            if (!saateBagli) return;
            bool on = On;
            if (on == lastOn) return;
            lastOn = on;
            if (disc != null) disc.SetActive(on);
            label = on ? "Feneri söndür" : Lit ? "Sokak feneri (gündüz)" : "Fener (sönük)";
        }

        void Awake()
        {
            if (glass != null) { glassOn = glass.sharedMaterial.color; glassOff = new Color(0.18f, 0.16f, 0.14f); }
            BuildDisc();
        }

        protected override void OnEnable() { base.OnEnable(); if (!All.Contains(this)) All.Add(this); }
        protected override void OnDisable() { base.OnDisable(); All.Remove(this); }

        public override void Use(PlayerUnit u)
        {
            if (!Lit) return;
            SetLit(false);
            AudioManager.Instance?.Play("puff", transform.position, 0.8f);
            GameManager.Instance.LampsOut++;
            GameManager.Instance.Push("Fener söndü. Gören muhafız yakmaya gelecek.", ToastKind.Info);
            Barks.Say(u, "lamp", false);
        }

        public void Relight()
        {
            SetLit(true);
            ClaimedBy = null;
        }

        void SetLit(bool on)
        {
            Lit = on;
            if (on) ClaimedBy = null;
            if (lightSource != null) lightSource.enabled = on;
            if (glass != null)
            {
                // Paylaşılan malzemeyi bozmamak için örnek malzeme
                glass.material.color = on ? glassOn : glassOff;
                if (glass.material.HasProperty("_EmissionColor")) glass.material.SetColor("_EmissionColor", on ? glassOn * 2f : Color.black);
            }
            if (disc != null) disc.SetActive(On);
            lastOn = On;
            label = On ? "Feneri söndür" : Lit ? "Sokak feneri (gündüz)" : "Fener (sönük)";
        }

        /// <summary>Bir yer noktası yanan bir fenerin ışık halkasında mı?</summary>
        public static bool IsLitAt(Vector3 p)
        {
            for (int i = 0; i < All.Count; i++)
            {
                var l = All[i];
                if (l == null || !l.On) continue;
                Vector3 d = p - l.transform.position; d.y = 0f;
                if (d.sqrMagnitude <= l.radius * l.radius) return true;
            }
            // Fenerli devriyelerin taşıdığı ışık
            var gm = GameManager.Instance;
            if (gm != null)
                for (int i = 0; i < gm.Enemies.Count; i++)
                {
                    var e = gm.Enemies[i];
                    if (e == null || !e.LanternLit) continue;
                    Vector3 d = p - e.LanternCenter; d.y = 0f;
                    if (d.sqrMagnitude <= e.lanternRadius * e.lanternRadius) return true;
                }
            return Searchlight.IsLitAt(p);
        }

        void BuildDisc()
        {
            disc = new GameObject("IsikHalkasi");
            disc.transform.SetParent(transform, false);
            disc.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            disc.layer = Vision.IgnoreRaycastLayer;
            const int seg = 40;
            var v = new Vector3[seg + 2];
            var c = new Color[seg + 2];
            var tri = new int[seg * 3];
            v[0] = Vector3.zero; c[0] = new Color(1f, 0.85f, 0.45f, 0.16f);
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                v[i + 1] = new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
                c[i + 1] = new Color(1f, 0.85f, 0.45f, 0.05f);
            }
            for (int i = 0; i < seg; i++) { tri[i * 3] = 0; tri[i * 3 + 1] = i + 2; tri[i * 3 + 2] = i + 1; }
            var mesh = new Mesh { name = "IsikHalkasi" };
            mesh.vertices = v; mesh.colors = c; mesh.triangles = tri; mesh.RecalculateBounds();
            disc.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = disc.AddComponent<MeshRenderer>();
            if (sharedDiscMat == null) sharedDiscMat = new Material(Shader.Find("Sprites/Default"));
            discMat = sharedDiscMat;
            mr.sharedMaterial = discMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }
    }
}
