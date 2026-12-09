using System.Collections.Generic;
using UnityEngine;

namespace IstanbulGolgeleri
{
    /// <summary>
    /// v2.0 · Güvercin sürüsü: teras damlarda ve meydanlarda yem yer. Ayakta yaklaşan (3,5 m), çömelerek dibine giren (1,6 m)
    /// ya da yakınında ses çıkaran olursa kanat çırparak havalanır: bu bir ipucudur, yakındaki muhafızlar o yöne bakar.
    /// Yarım dakika sonra geri konar. Kuşlar kodla kurulur (gövde + iki kanat), ek varlık gerekmez.
    /// </summary>
    public class GuvercinSurusu : MonoBehaviour
    {
        public int sayi = 9;
        public float yaricap = 1.6f;
        public float urkmeAyakta = 3.5f, urkmeComelik = 1.6f;

        static readonly List<GuvercinSurusu> hepsi = new List<GuvercinSurusu>();
        readonly List<Transform> kuslar = new List<Transform>();
        readonly List<Transform[]> kanatlar = new List<Transform[]>();
        readonly List<Vector3> yer = new List<Vector3>();
        readonly List<Vector3> yon = new List<Vector3>();
        float uctu = -1f, kontrol;
        static Material govdeMat, kanatMat;

        void OnEnable() { hepsi.Add(this); }
        void OnDisable() { hepsi.Remove(this); }

        void Start()
        {
            if (govdeMat == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                govdeMat = new Material(sh); var c = new Color(0.42f, 0.44f, 0.5f); govdeMat.SetColor("_BaseColor", c); govdeMat.color = c;
                kanatMat = new Material(sh); var k = new Color(0.55f, 0.57f, 0.62f); kanatMat.SetColor("_BaseColor", k); kanatMat.color = k;
            }
            var rnd = new System.Random(GetInstanceID());
            Mesh body = Govde(), wing = Kanat();
            for (int i = 0; i < sayi; i++)
            {
                var b = new GameObject("Guvercin_" + i).transform; b.SetParent(transform, false);
                var bm = new GameObject("Govde"); bm.transform.SetParent(b, false); bm.AddComponent<MeshFilter>().sharedMesh = body; bm.AddComponent<MeshRenderer>().sharedMaterial = govdeMat;
                var ws = new Transform[2];
                for (int k = 0; k < 2; k++)
                {
                    var w = new GameObject(k == 0 ? "Sol" : "Sag"); w.transform.SetParent(b, false); w.transform.localPosition = new Vector3(0f, 0.09f, 0f);
                    w.transform.localScale = new Vector3(k == 0 ? 1f : -1f, 1f, 1f);
                    w.AddComponent<MeshFilter>().sharedMesh = wing; w.AddComponent<MeshRenderer>().sharedMaterial = kanatMat;
                    ws[k] = w.transform;
                }
                float a = (float)rnd.NextDouble() * 6.28f, r = (float)rnd.NextDouble() * yaricap;
                var p = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                b.localPosition = p; b.localRotation = Quaternion.Euler(0f, (float)rnd.NextDouble() * 360f, 0f);
                kuslar.Add(b); kanatlar.Add(ws); yer.Add(p);
                yon.Add(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)));
            }
        }

        /// <summary>Ses olayı (Noise.Emit): yakındaki sürüler ürker. Göz ucu sesi (taş, para) ürkütmez.</summary>
        public static void Ses(Vector3 pos, float radius, NoiseKind kind)
        {
            if (kind == NoiseKind.Glance) return;
            for (int i = 0; i < hepsi.Count; i++)
            {
                var s = hepsi[i];
                if (s == null || s.uctu >= 0f) continue;
                Vector3 d = s.transform.position - pos; d.y = 0f;
                if (d.magnitude <= Mathf.Max(radius, 4f) + 2f) s.Urk(false);
            }
        }

        void Urk(bool oyuncu)
        {
            if (uctu >= 0f) return;
            uctu = Time.time;
            AudioManager.Instance?.Play("kanat", transform.position, 0.9f, 0.1f, 30f);
            // havalanan sürü göze çarpar: yakındaki muhafızlar dönüp bakar (yalnız baş çevirme)
            if (oyuncu) Noise.Emit(transform.position, 9f, NoiseKind.Glance, true);
        }

        void Update()
        {
            float t = Time.time;
            if (uctu < 0f)
            {
                kontrol -= Time.deltaTime;
                if (kontrol <= 0f)
                {
                    kontrol = 0.15f;
                    var gm = GameManager.Instance;
                    if (gm != null)
                        foreach (var p in gm.Players)
                        {
                            if (p == null || p.IsDead) continue;
                            Vector3 d = p.transform.position - transform.position;
                            if (Mathf.Abs(d.y) > 2.5f) continue;
                            d.y = 0f;
                            if (d.magnitude < (p.Crouched ? urkmeComelik : urkmeAyakta)) { Urk(true); break; }
                        }
                }
                // yerde: gagalar, arada birkaç adım sekip döner
                for (int i = 0; i < kuslar.Count; i++)
                {
                    var b = kuslar[i];
                    float ph = t * 2.2f + i * 1.7f;
                    float peck = Mathf.Max(0f, Mathf.Sin(ph * 3f)) * 35f;
                    b.localPosition = Vector3.Lerp(b.localPosition, yer[i], Time.deltaTime * 3f);
                    b.localRotation = Quaternion.Euler(peck, b.localEulerAngles.y + Mathf.Sin(ph * 0.3f) * 20f * Time.deltaTime, 0f);
                    kanatlar[i][0].localRotation = kanatlar[i][1].localRotation = Quaternion.identity;
                }
                return;
            }
            float u = t - uctu;
            if (u > 32f) { uctu = -1f; for (int i = 0; i < kuslar.Count; i++) kuslar[i].localPosition = yer[i] + Vector3.up * 0.01f; return; }
            // havada: dışa ve yukarı sarmal, 25 sn sonra geri iniş
            float donus = Mathf.Clamp01((u - 24f) / 6f);
            for (int i = 0; i < kuslar.Count; i++)
            {
                var b = kuslar[i];
                float k = Mathf.Min(u, 6f);
                float ang = u * (0.8f + i * 0.05f) + i;
                Vector3 hedef = yon[i] * (2f + k * 2.2f) + new Vector3(Mathf.Cos(ang) * 3f, 2.5f + k * 2.4f + Mathf.Sin(ang * 0.7f), Mathf.Sin(ang) * 3f);
                hedef = Vector3.Lerp(hedef, yer[i], donus * donus);
                Vector3 old = b.localPosition;
                b.localPosition = Vector3.Lerp(old, hedef, Time.deltaTime * 2.5f);
                Vector3 v = b.localPosition - old; v.y = 0f;
                if (v.sqrMagnitude > 1e-6f) b.localRotation = Quaternion.Slerp(b.localRotation, Quaternion.LookRotation(v.normalized), Time.deltaTime * 6f);
                float flap = Mathf.Sin(t * 22f + i) * 55f;
                kanatlar[i][0].localRotation = Quaternion.Euler(0f, 0f, flap);
                kanatlar[i][1].localRotation = Quaternion.Euler(0f, 0f, flap);
            }
        }

        static Mesh Govde()
        {
            // küçük sivri gövde (baş öne, +z) ve kuyruk
            var m = new Mesh();
            m.vertices = new[] { new Vector3(0, 0.05f, 0.16f), new Vector3(-0.06f, 0.1f, 0f), new Vector3(0.06f, 0.1f, 0f), new Vector3(0, 0.18f, 0.02f), new Vector3(0, 0.04f, -0.02f), new Vector3(0, 0.1f, -0.16f), new Vector3(0, 0.2f, 0.13f) };
            m.triangles = new[] { 0, 1, 3, 0, 3, 2, 0, 2, 4, 0, 4, 1, 1, 5, 3, 3, 5, 2, 2, 5, 4, 4, 5, 1, 0, 3, 6, 6, 3, 0 };
            m.RecalculateNormals(); return m;
        }

        static Mesh Kanat()
        {
            var m = new Mesh();
            m.vertices = new[] { new Vector3(0.02f, 0, 0.06f), new Vector3(0.02f, 0, -0.06f), new Vector3(0.26f, 0.01f, -0.02f) };
            m.triangles = new[] { 0, 2, 1, 1, 2, 0 };
            m.RecalculateNormals(); return m;
        }
    }
}
