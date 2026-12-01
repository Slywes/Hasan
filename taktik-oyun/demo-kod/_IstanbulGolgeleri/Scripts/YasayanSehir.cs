using System.Collections.Generic;
using UnityEngine;

namespace IstanbulGolgeleri
{
    /// <summary>
    /// v2.0 · Araç: yol noktaları boyunca sürer (tramvay, fayton, kayık, vapur). Ağ yerelde +x ileri bakar.
    /// kip "gidipgel": yolun ucunda geri döner (tramvay iki uçlu, yönünü çevirmez; fayton döner) · "dongu": kapalı yolda tur atar.
    /// </summary>
    public class Arac : MonoBehaviour
    {
        public List<Vector3> yol = new List<Vector3>();
        public float hiz = 2f;
        public bool dongu;
        [Range(0f, 1f)] public float t0;
        public float salinim;            // su üstünde inip kalkma (m)
        public bool ciftYon;             // tramvay: iki uçlu, geri giderken dönmez
        public float bekleme = 6f;       // uçta bekleme (durak)
        [Tooltip("Durağa varınca ve kalkarken çalan ses (tramvay: zil)")] public string zil;

        float s, total, wait;
        float[] cum;
        int dir = 1;

        void Start()
        {
            if (yol.Count < 2) { enabled = false; return; }
            cum = new float[yol.Count];
            for (int i = 1; i < yol.Count; i++) cum[i] = cum[i - 1] + Vector3.Distance(Flat(yol[i - 1]), Flat(yol[i]));
            total = cum[cum.Length - 1];
            s = t0 * total;
            Place(0f);
        }

        void Zil() { if (!string.IsNullOrEmpty(zil) && bekleme > 0f) AudioManager.Instance?.Play(zil, transform.position, 0.8f, 0.03f, 60f); }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        void Update()
        {
            if (total <= 0f) return;
            if (wait > 0f)
            {
                wait -= Time.deltaTime; Place(0f);
                if (wait <= 0f && !string.IsNullOrEmpty(zil)) AudioManager.Instance?.Play(zil, transform.position, 0.8f, 0.03f, 60f);   // kalkış
                return;
            }
            s += dir * hiz * Time.deltaTime;
            if (dongu) s = Mathf.Repeat(s, total);
            else if (s > total) { s = total; dir = -1; wait = bekleme; Zil(); }
            else if (s < 0f) { s = 0f; dir = 1; wait = bekleme; Zil(); }
            Place(Time.deltaTime);
        }

        void Place(float dt)
        {
            int i = 1;
            while (i < cum.Length - 1 && cum[i] < s) i++;
            float seg = cum[i] - cum[i - 1];
            float k = seg > 0f ? (s - cum[i - 1]) / seg : 0f;
            Vector3 p = Vector3.Lerp(yol[i - 1], yol[i], k);
            if (salinim > 0f) p.y += Mathf.Sin(Time.time * 1.1f + t0 * 7f) * salinim;
            transform.position = p;
            Vector3 d = Flat(yol[i] - yol[i - 1]);
            if (!ciftYon && dir < 0) d = -d;
            if (d.sqrMagnitude < 0.0001f) return;
            Quaternion target = Quaternion.LookRotation(d.normalized) * Quaternion.Euler(0f, -90f, 0f);   // yerel +x → gidiş yönü
            if (salinim > 0f) target *= Quaternion.Euler(Mathf.Sin(Time.time * 0.9f + t0 * 3f) * 3f, 0f, Mathf.Sin(Time.time * 0.7f) * 1.5f);
            transform.rotation = dt > 0f ? Quaternion.Slerp(transform.rotation, target, dt * 3f) : target;
        }
    }

    /// <summary>
    /// v2.0 · Martı sürüsü: rıhtımın üstünde süzülür, arada kanat çırpar. Kuşlar kodla kurulur (gövde + iki kanat), ek varlık gerekmez.
    /// Sonra: yaklaşan karakter ya da silah sesiyle havalanıp muhafızları uyarabilir.
    /// </summary>
    public class MartiSurusu : MonoBehaviour
    {
        public int sayi = 14;
        public float yaricap = 26f, yukseklik = 16f;
        readonly List<Transform> birds = new List<Transform>();
        readonly List<Transform[]> wings = new List<Transform[]>();
        readonly List<Vector4> prm = new List<Vector4>();   // açı, hız, yarıçap çarpanı, yükseklik farkı

        void Start()
        {
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            mat.SetColor("_BaseColor", new Color(0.93f, 0.93f, 0.9f)); mat.color = new Color(0.93f, 0.93f, 0.9f);
            var wingTip = new Material(mat); wingTip.SetColor("_BaseColor", new Color(0.35f, 0.36f, 0.4f)); wingTip.color = new Color(0.35f, 0.36f, 0.4f);
            Mesh body = Quad(0.5f, 0.12f), wing = Wing();
            var rnd = new System.Random(7);
            for (int i = 0; i < sayi; i++)
            {
                var b = new GameObject("Marti_" + i).transform; b.SetParent(transform, false);
                var bm = new GameObject("Govde"); bm.transform.SetParent(b, false); bm.AddComponent<MeshFilter>().sharedMesh = body; bm.AddComponent<MeshRenderer>().sharedMaterial = mat;
                var ws = new Transform[2];
                for (int k = 0; k < 2; k++)
                {
                    var w = new GameObject(k == 0 ? "SolKanat" : "SagKanat"); w.transform.SetParent(b, false);
                    w.transform.localScale = new Vector3(1f, 1f, k == 0 ? 1f : -1f);
                    w.AddComponent<MeshFilter>().sharedMesh = wing; var r = w.AddComponent<MeshRenderer>(); r.sharedMaterials = new[] { mat, wingTip };
                    ws[k] = w.transform;
                }
                birds.Add(b); wings.Add(ws);
                prm.Add(new Vector4((float)rnd.NextDouble() * 6.28f, 0.25f + (float)rnd.NextDouble() * 0.2f, 0.5f + (float)rnd.NextDouble() * 0.7f, (float)rnd.NextDouble() * 8f));
            }
        }

        static Mesh Quad(float l, float w)
        {
            var m = new Mesh();
            m.vertices = new[] { new Vector3(-l / 2, 0, -w / 2), new Vector3(-l / 2, 0, w / 2), new Vector3(l / 2, 0.02f, w / 4), new Vector3(l / 2, 0.02f, -w / 4) };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3, 2, 1, 0, 3, 2, 0 };
            m.RecalculateNormals(); return m;
        }

        static Mesh Wing()
        {
            var m = new Mesh { subMeshCount = 2 };
            m.vertices = new[] { new Vector3(0.12f, 0, 0.04f), new Vector3(-0.1f, 0, 0.04f), new Vector3(-0.05f, 0, 0.5f), new Vector3(0.08f, 0, 0.45f), new Vector3(-0.12f, 0, 0.75f) };
            m.SetTriangles(new[] { 0, 1, 2, 0, 2, 3, 2, 1, 0, 3, 2, 0 }, 0);
            m.SetTriangles(new[] { 3, 2, 4, 4, 2, 3 }, 1);
            m.RecalculateNormals(); return m;
        }

        void Update()
        {
            float t = Time.time;
            for (int i = 0; i < birds.Count; i++)
            {
                var p = prm[i];
                float a = p.x + t * p.y * (i % 2 == 0 ? 1f : -1f);
                float r = yaricap * p.z;
                Vector3 c = transform.position;
                Vector3 pos = c + new Vector3(Mathf.Cos(a) * r, yukseklik + p.w + Mathf.Sin(t * 0.3f + i) * 1.5f, Mathf.Sin(a) * r * 0.6f);
                Vector3 vel = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a) * 0.6f) * (i % 2 == 0 ? 1f : -1f);
                birds[i].position = pos;
                birds[i].rotation = Quaternion.LookRotation(vel.normalized) * Quaternion.Euler(0f, -90f, (i % 2 == 0 ? -1f : 1f) * 18f);
                // süzülme ve çırpma dönemleri
                float phase = Mathf.Repeat(t * 0.15f + i * 0.37f, 1f);
                float flap = phase < 0.35f ? Mathf.Sin(t * 11f + i) * 38f : Mathf.Sin(t * 1.5f + i) * 6f + 4f;
                wings[i][0].localRotation = Quaternion.Euler(flap, 0f, 0f);
                wings[i][1].localRotation = Quaternion.Euler(-flap, 0f, 0f);
            }
        }
    }
}
