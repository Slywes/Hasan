using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace IstanbulGolgeleri
{
    /// <summary>
    /// v2.0 · Duvar arkasını gösteren kamera: kamerayla ekip üyeleri arasına giren bina saydamlaşır, aradan çıkınca yavaşça geri gelir.
    /// Dar sokakta beş katlı bir Levanten evi karakterleri saklamasın diye. Yalnız adı "Bina_" ile başlayan ağlar (harita üreticisinin
    /// binaları, kanat kanat ayrı) etkilenir; zemin, sokak, ağaç, eşya etkilenmez.
    /// Saydam hali, binanın URP Lit malzemesinin "Transparent" kopyasıdır (malzeme başına bir kez kurulur);
    /// saydamlık derecesi bina başına MaterialPropertyBlock ile verilir, böylece aynı malzemeyi paylaşan öteki binalar etkilenmez.
    /// </summary>
    public class KameraSaydam : MonoBehaviour
    {
        public Camera cam;
        public string onEk = "Bina_";
        [Range(0.05f, 1f)] public float saydamlik = 0.25f;
        [Tooltip("Görüş hattının kalınlığı (m): karakterin çevresi de açık kalsın")] public float yaricap = 0.8f;
        [Tooltip("Bundan büyük birleşik ağlar saydamlaşmaz (arka plan blokları)")] public float maxBoyut = 40f;
        [Tooltip("Saydamlaşma hızı (saniyede alfa)")] public float gecis = 5f;
        [Tooltip("Fare imlecinin altındaki noktaya giden hattı da aç (plan yaparken)")] public bool imlec = true;

        class Durum { public Renderer r; public Material[] asil, kopya; public Color[] renk; public float a = 1f; public bool hedef, takili; }
        readonly Dictionary<Renderer, Durum> durumlar = new Dictionary<Renderer, Durum>();
        readonly HashSet<Renderer> buTarama = new HashSet<Renderer>();
        readonly List<Renderer> silinecek = new List<Renderer>();
        readonly RaycastHit[] hits = new RaycastHit[32];
        static readonly Dictionary<Material, Material> saydamKopya = new Dictionary<Material, Material>();
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");
        MaterialPropertyBlock mpb;
        float timer;

        void OnDisable()
        {
            foreach (var d in durumlar.Values) Geri(d);
            durumlar.Clear();
        }

        void LateUpdate()
        {
            if (cam == null) cam = Camera.main;
            var gm = GameManager.Instance;
            if (cam == null || gm == null) return;
            if (mpb == null) mpb = new MaterialPropertyBlock();
            timer -= Time.unscaledDeltaTime;
            if (timer <= 0f) { timer = 0.08f; Tara(gm); }

            float dt = Time.unscaledDeltaTime;
            silinecek.Clear();
            foreach (var kv in durumlar)
            {
                var d = kv.Value;
                if (d.r == null) { silinecek.Add(kv.Key); continue; }
                float target = d.hedef ? saydamlik : 1f;
                float prev = d.a;
                d.a = Mathf.MoveTowards(d.a, target, gecis * dt);
                if (!d.hedef && d.a >= 0.999f) { Geri(d); silinecek.Add(kv.Key); continue; }
                if (d.takili && Mathf.Approximately(prev, d.a)) continue;     // hedefte duruyor: yeniden yazmaya gerek yok
                Uygula(d);
            }
            foreach (var r in silinecek) durumlar.Remove(r);
        }

        void Tara(GameManager gm)
        {
            buTarama.Clear();
            Vector3 cp = cam.transform.position;
            foreach (var p in gm.Players)
                if (p != null && !p.IsDead) Hat(cp, p.transform.position + Vector3.up * 1.1f);
            if (imlec && gm.PlanMode)
            {
                var ray = cam.ScreenPointToRay(GameInput.MousePosition);
                if (Physics.Raycast(ray, out var hit, 400f, Vision.ObstacleMask, QueryTriggerInteraction.Ignore) && !Ad(hit.collider)) Hat(cp, hit.point + Vector3.up * 0.5f);
            }
            foreach (var d in durumlar.Values) d.hedef = d.r != null && buTarama.Contains(d.r);
            foreach (var r in buTarama)
                if (!durumlar.ContainsKey(r)) { var d = Yeni(r); if (d != null) { d.hedef = true; durumlar[r] = d; } }
        }

        bool Ad(Collider c) => c != null && c.name.StartsWith(onEk);

        void Hat(Vector3 from, Vector3 to)
        {
            Vector3 dir = to - from; float len = dir.magnitude;
            if (len < 2f) return;
            dir /= len;
            int n = Physics.SphereCastNonAlloc(from, yaricap, dir, hits, len - 1.0f, Vision.ObstacleMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = hits[i].collider;
                if (!Ad(c)) continue;
                var r = c.GetComponent<Renderer>();
                if (r == null) continue;
                var b = r.bounds.size;
                if (b.x > maxBoyut || b.z > maxBoyut) continue;
                // karakter binanın içindeyse (avlu kanadı, iç mekân) o bina yerinde kalsın: çatı kesme RoofCutaway'in işi
                if (r.bounds.Contains(to) && to.y < r.bounds.min.y + 2.5f) continue;
                buTarama.Add(r);
            }
        }

        Durum Yeni(Renderer r)
        {
            var src = r.sharedMaterials;
            var d = new Durum { r = r, asil = src, kopya = new Material[src.Length], renk = new Color[src.Length] };
            for (int i = 0; i < src.Length; i++)
            {
                d.kopya[i] = Saydam(src[i]);
                d.renk[i] = src[i] == null ? Color.white : src[i].HasProperty(BaseColor) ? src[i].GetColor(BaseColor) : src[i].HasProperty(ColorId) ? src[i].color : Color.white;
            }
            return d;
        }

        /// <summary>URP Lit malzemesinin saydam (alfa karışımlı) kopyası; malzeme başına bir kez.</summary>
        static Material Saydam(Material m)
        {
            if (m == null) return null;
            if (saydamKopya.TryGetValue(m, out var t) && t != null) return t;
            t = new Material(m) { name = m.name + "_Saydam" };
            t.SetFloat("_Surface", 1f); t.SetFloat("_Blend", 0f);
            t.SetOverrideTag("RenderType", "Transparent");
            t.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); t.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            t.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); t.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            t.SetFloat("_ZWrite", 1f); t.SetFloat("_AlphaClip", 0f);     // derinlik yazılır: binanın iç yüzleri (çatı altı, pencere kasaları) üst üste binmez, tek kat cam gibi okunur
            t.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            t.DisableKeyword("_ALPHATEST_ON"); t.DisableKeyword("_ALPHAPREMULTIPLY_ON"); t.DisableKeyword("_ALPHAMODULATE_ON");
            t.renderQueue = (int)RenderQueue.Transparent;
            saydamKopya[m] = t;
            return t;
        }

        void Uygula(Durum d)
        {
            if (!d.takili) { d.r.sharedMaterials = d.kopya; d.takili = true; }
            for (int i = 0; i < d.kopya.Length; i++)
            {
                if (d.kopya[i] == null) continue;
                Color c = d.renk[i]; c.a *= d.a;
                mpb.Clear(); mpb.SetColor(BaseColor, c); mpb.SetColor(ColorId, c);
                d.r.SetPropertyBlock(mpb, i);
            }
            // tam saydamken gölgesi kalsın (sokakta gölge düzeni bozulmasın), ama kendi üstüne gölge almasın: daha temiz okunur
            d.r.receiveShadows = d.a > 0.9f;
        }

        void Geri(Durum d)
        {
            if (d.r == null) return;
            if (d.takili) d.r.sharedMaterials = d.asil;
            d.takili = false;
            if (mpb == null) mpb = new MaterialPropertyBlock();
            mpb.Clear();
            for (int i = 0; i < d.asil.Length; i++) d.r.SetPropertyBlock(mpb, i);
            d.r.receiveShadows = true;
        }
    }
}
