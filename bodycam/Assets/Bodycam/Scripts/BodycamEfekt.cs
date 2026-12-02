using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Bodycam efektleri (elle ilerletilir, editörde kare kare kayıt için):
// mermi isabeti (toz bulutu + beton/ahşap parçaları + kıvılcım ışığı), kan (sis + damla + duvar/zemin izi + kan gölü), namlu dumanı.
// Bulutlar alfa-kesmeli ışıklı dörtgenler: kesme eşiği zamanla yükselir → bulut dağılarak kaybolur (saydamlık gerekmez).
public class BodycamEfekt : MonoBehaviour
{
    public static BodycamEfekt Ornek;
    public Material toz, kanSis, kanIz, duman, parca, kanDamla, delik;
    public Material kivilcim, kiymik, toprak;   // malzemeye göre isabet: metal kıvılcımı, ahşap kıymığı, toprak
    readonly System.Collections.Generic.Queue<GameObject> delikler = new System.Collections.Generic.Queue<GameObject>();

    /// <summary>Kalıcı mermi deliği (en çok 180; en eskisi silinir). Hareketli nesnede onunla birlikte gider.</summary>
    public void Delik(RaycastHit h)
    {
        if (!delik) return;
        var q = Dortgen(delik, h.point + h.normal * 0.003f, Random.Range(0.028f, 0.04f));
        q.transform.rotation = Quaternion.LookRotation(-h.normal) * Quaternion.Euler(0, 0, Random.Range(0, 360f));
        q.transform.SetParent(h.collider.transform, true);
        delikler.Enqueue(q); while (delikler.Count > 180) { var e = delikler.Dequeue(); if (e) Destroy(e); }
    }

    class Bulut { public Transform t; public Material m; public Vector3 hiz; public float yas, omur, buyume, bas; public bool yerde; }
    class Gol { public Transform t; public float yas, son; }
    readonly List<Bulut> bulutlar = new List<Bulut>();
    readonly List<Gol> goller = new List<Gol>();
    readonly List<(Light l, float omur)> isiklar = new List<(Light, float)>();

    void OnEnable() { Ornek = this; }
    void Update() { if (Application.isPlaying) Adim(Time.deltaTime, Camera.main); }

    static void Yok(Object o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

    GameObject Dortgen(Material m, Vector3 p, float boy)
    {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Yok(q.GetComponent<Collider>());
        q.transform.SetParent(transform, true); q.transform.position = p; q.transform.localScale = Vector3.one * boy;
        var r = q.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off;
        return q;
    }

    void BulutEkle(Material taban, Vector3 p, Vector3 hiz, float boy, float omur, float buyume, float basEsik = 0.35f)
    {
        var m = new Material(taban); m.SetFloat("_AlphaCutoff", basEsik);
        var q = Dortgen(m, p, boy);
        q.transform.rotation = Quaternion.Euler(0, 0, Random.Range(0, 360f));
        bulutlar.Add(new Bulut { t = q.transform, m = m, hiz = hiz, omur = omur, buyume = buyume, bas = basEsik });
    }

    void Parcalar(Material m, Vector3 p, Vector3 n, int adet, float boy, float hiz)
    {
        for (int i = 0; i < adet; i++)
        {
            var c = GameObject.CreatePrimitive(PrimitiveType.Cube); c.transform.SetParent(transform, true);
            c.transform.position = p + n * 0.02f; c.transform.rotation = Random.rotation;
            c.transform.localScale = new Vector3(Random.Range(0.5f, 1f), Random.Range(0.4f, 1f), Random.Range(0.5f, 1f)) * boy * Random.Range(0.5f, 1.3f);
            c.GetComponent<Renderer>().sharedMaterial = m;
            var rb = c.AddComponent<Rigidbody>(); rb.mass = 0.01f; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            rb.linearVelocity = (n + Random.insideUnitSphere * 0.8f).normalized * hiz * Random.Range(0.5f, 1.2f);
            rb.angularVelocity = Random.insideUnitSphere * 25f;
            if (Application.isPlaying) Destroy(c, Random.Range(2.5f, 4f));   // birikip FPS düşürmesin
        }
    }

    // kıvılcım: kısa ömürlü, parlak, yerçekimiyle düşen ince çubuklar
    class Kivilcim { public Transform t; public Vector3 hiz; public float omur; }
    readonly List<Kivilcim> kivilcimlar = new List<Kivilcim>();
    void Kivilcimlar(Vector3 p, Vector3 n, int adet)
    {
        if (!kivilcim) return;
        for (int i = 0; i < adet; i++)
        {
            var c = GameObject.CreatePrimitive(PrimitiveType.Cube); Yok(c.GetComponent<Collider>()); c.transform.SetParent(transform, true);
            c.transform.position = p + n * 0.01f; c.transform.localScale = new Vector3(0.0025f, 0.0025f, Random.Range(0.02f, 0.05f));
            var r = c.GetComponent<Renderer>(); r.sharedMaterial = kivilcim; r.shadowCastingMode = ShadowCastingMode.Off;
            var h = (Vector3.Reflect(-n, n) * 0.2f + n + Random.insideUnitSphere * 0.9f).normalized * Random.Range(3f, 7f);
            kivilcimlar.Add(new Kivilcim { t = c.transform, hiz = h, omur = Random.Range(0.12f, 0.3f) });
        }
    }

    /// <summary>Çarpılan yüzeyin türü (malzeme/nesne adından): 0 beton/tuğla/karo, 1 metal, 2 ahşap, 3 toprak.</summary>
    public static int Tur(Collider c)
    {
        if (!c) return 0;
        string ad = c.name.ToLower(); var r = c.GetComponent<Renderer>();
        if (r && r.sharedMaterial) ad += " " + r.sharedMaterial.name.ToLower();
        if (ad.Contains("metal") || ad.Contains("container") || ad.Contains("konteyner") || ad.Contains("ray_") || ad.Contains("iron") || ad.Contains("steel") || ad.Contains("rust")
            || ad.Contains("pas") || ad.Contains("sac") || ad.Contains("fan") || ad.Contains("barrel") || ad.Contains("varil") || ad.Contains("turnstile") || ad.Contains("vending") || ad.Contains("train") || ad.Contains("ext_") || ad.Contains("pole") || ad.Contains("izgara") || ad.Contains("grate") || ad.Contains("car") || ad.Contains("asset_0")) return 1;
        if (ad.Contains("wood") || ad.Contains("plank") || ad.Contains("pallet") || ad.Contains("palet") || ad.Contains("plywood") || ad.Contains("crate") || ad.Contains("sandik") || ad.Contains("spool")) return 2;
        if (ad.Contains("mud") || ad.Contains("toprak") || ad.Contains("dirt") || ad.Contains("camur") || ad.Contains("sand")) return 3;
        return 0;
    }

    /// <summary>Malzemeye göre isabet.</summary>
    public void Vurus(Vector3 p, Vector3 n, Collider c)
    {
        int tur = Tur(c);
        if (tur == 1)
        {   // metal: kıvılcım + kısa turuncu ışık, çok az toz
            Kivilcimlar(p, n, Random.Range(7, 12));
            BulutEkle(toz, p + n * 0.03f, n * 0.4f, 0.06f, 0.35f, 0.3f);
            Isik(p + n * 0.05f, 420f, new Color(1f, 0.62f, 0.3f), 3f, 0.05f);
        }
        else if (tur == 2)
        {   // ahşap: kıymık + açık kahve toz
            for (int i = 0; i < 2; i++) BulutEkle(toprak ? toprak : toz, p + n * (0.03f + i * 0.02f), n * Random.Range(0.3f, 0.8f), Random.Range(0.08f, 0.13f), Random.Range(0.5f, 0.9f), 0.35f);
            Parcalar(kiymik ? kiymik : parca, p, n, 9, 0.014f, 3f);
        }
        else if (tur == 3)
        {   // toprak: yukarı fışkıran koyu toz, parça yok
            for (int i = 0; i < 5; i++) BulutEkle(toprak ? toprak : toz, p + n * (0.02f + i * 0.03f), (n + Vector3.up) * Random.Range(0.4f, 1.2f) + Random.insideUnitSphere * 0.3f, Random.Range(0.10f, 0.2f), Random.Range(0.8f, 1.4f), Random.Range(0.3f, 0.55f));
        }
        else Vurus(p, n);
    }

    void Isik(Vector3 p, float lumen, Color renk, float menzil, float omur)
    {
        var l = new GameObject("EfektIsik").AddComponent<Light>(); l.transform.SetParent(transform, true); l.transform.position = p;
        l.gameObject.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>();
        l.type = LightType.Point; l.lightUnit = LightUnit.Lumen; l.intensity = lumen; l.color = renk; l.range = menzil; l.shadows = LightShadows.None;
        isiklar.Add((l, omur));
    }

    /// <summary>Mermi bir yüzeye çarptı: toz, parça, kıvılcım.</summary>
    public void Vurus(Vector3 p, Vector3 n)
    {
        for (int i = 0; i < 4; i++)
            BulutEkle(toz, p + n * (0.03f + i * 0.02f), (n * Random.Range(0.4f, 1.1f) + Random.insideUnitSphere * 0.3f), Random.Range(0.10f, 0.18f), Random.Range(0.7f, 1.3f), Random.Range(0.25f, 0.5f));
        Parcalar(parca, p, n, 7, 0.012f, 2.6f);
        Isik(p + n * 0.05f, 220f, new Color(1f, 0.8f, 0.55f), 2.5f, 0.03f);
    }

    /// <summary>Mermi şüpheliye isabet etti: kan sisi, damlalar, arkadaki yüzeye iz.</summary>
    public void Kan(Vector3 p, Vector3 yon)
    {
        for (int i = 0; i < 5; i++)
            BulutEkle(kanSis, p + yon * (0.04f + i * 0.03f), yon * Random.Range(0.8f, 2.0f) + Random.insideUnitSphere * 0.4f, Random.Range(0.08f, 0.16f), Random.Range(0.18f, 0.32f), Random.Range(0.6f, 1.0f), 0.3f);
        Parcalar(kanDamla, p, yon, 10, 0.008f, 3.2f);
        if (Physics.Raycast(p + yon * 0.35f, yon, out var h, 3.5f))
        {
            var iz = Dortgen(kanIz, h.point + h.normal * 0.003f, Random.Range(0.35f, 0.6f));
            iz.transform.rotation = Quaternion.LookRotation(-h.normal) * Quaternion.Euler(0, 0, Random.Range(0, 360f));
        }
    }

    /// <summary>Yerdeki vücudun altında yavaşça büyüyen kan gölü.</summary>
    public void KanGolu(Vector3 p, float son = 0.9f)
    {
        if (!Physics.Raycast(p + Vector3.up * 0.4f, Vector3.down, out var h, 2f)) return;
        var q = Dortgen(kanIz, h.point + Vector3.up * 0.004f, 0.05f);
        q.transform.rotation = Quaternion.LookRotation(Vector3.down) * Quaternion.Euler(0, 0, Random.Range(0, 360f));
        goller.Add(new Gol { t = q.transform, son = son });
    }

    public void Duman(Vector3 p, Vector3 ileri)
    {
        for (int i = 0; i < 3; i++)
            BulutEkle(duman, p + ileri * (0.02f + i * 0.03f), ileri * Random.Range(0.2f, 0.6f) + Vector3.up * Random.Range(0.1f, 0.25f), Random.Range(0.05f, 0.09f), Random.Range(0.9f, 1.5f), Random.Range(0.25f, 0.45f), 0.45f);
    }

    public void Adim(float dt, Camera kam)
    {
        for (int i = bulutlar.Count - 1; i >= 0; i--)
        {
            var b = bulutlar[i]; b.yas += dt;
            float u = b.yas / b.omur;
            if (u >= 1f) { Yok(b.m); Yok(b.t.gameObject); bulutlar.RemoveAt(i); continue; }
            b.hiz *= Mathf.Exp(-dt * 3.5f); b.hiz += Vector3.up * 0.15f * dt;
            b.t.position += b.hiz * dt;
            b.t.localScale *= 1f + b.buyume * dt * (1.5f - u);
            if (kam) b.t.rotation = Quaternion.LookRotation(b.t.position - kam.transform.position) * Quaternion.Euler(0, 0, b.t.eulerAngles.z);
            b.m.SetFloat("_AlphaCutoff", Mathf.Lerp(b.bas, 0.98f, u * u));
        }
        foreach (var g in goller)
        {
            g.yas += dt;
            float s = Mathf.Lerp(0.05f, g.son, 1f - Mathf.Exp(-g.yas / 3.5f));
            g.t.localScale = Vector3.one * s;
        }
        for (int i = kivilcimlar.Count - 1; i >= 0; i--)
        {
            var k = kivilcimlar[i]; k.omur -= dt;
            if (k.omur <= 0 || !k.t) { if (k.t) Yok(k.t.gameObject); kivilcimlar.RemoveAt(i); continue; }
            k.hiz += Vector3.down * 9.81f * dt; k.hiz *= Mathf.Exp(-dt * 1.5f);
            k.t.position += k.hiz * dt; if (k.hiz.sqrMagnitude > 0.01f) k.t.rotation = Quaternion.LookRotation(k.hiz);
        }
        for (int i = isiklar.Count - 1; i >= 0; i--)
        {
            var (l, o) = isiklar[i]; o -= dt;
            if (o <= 0) { Yok(l.gameObject); isiklar.RemoveAt(i); } else isiklar[i] = (l, o);
        }
    }
}
