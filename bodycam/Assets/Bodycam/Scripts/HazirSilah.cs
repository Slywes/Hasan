using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

// Hazır (CC BY) FPS tabanca paketi + bizim bodycam sistemlerimiz.
// Paketin animasyonları (bekleme, yürüme, ateş, şarjör: kolay/tam) Legacy Animation ile oynatılır;
// üstüne bizim katmanlar: tepme yayı, kamera sarsıntısı, namlu alevi + ışığı, kovan fırlatma, fare salınımı, gövde sallanması, vuruş izi.
public class HazirSilah : MonoBehaviour
{
    public BodycamKontrol govdeKontrol;
    public Animation anim;
    public Renderer[] silahParcalari;              // namlu ucu/kovan penceresi tahmini için
    public GameObject kovanOrnegi;
    public Material alevMalzeme, mermiIziMalzeme;
    public int sarjorKapasite = 15, mermi = 15;
    public float atisAraligi = 0.16f;
    public Vector3 temelKonum; public Quaternion temelDonus = Quaternion.identity;

    string cBekle, cYuru, cAtes, cKolay, cTam;
    float ates, kilitSure; bool degistiriyor;
    Vector3 tepme, tepmeHiz, tepmeAci, tepmeAciHiz, salinim, salinimHiz;
    Light namluIsik; Transform alev; Renderer alevR; float alevSure;

    public static string Klip(Animation a, string parca, string haric = ".00")
    {
        foreach (AnimationState s in a) if (s.name.Contains(parca) && !s.name.Contains(haric)) return s.name;
        return null;
    }

    void Start()
    {
        cBekle = Klip(anim, "FPS_Pistol_Idle"); cYuru = Klip(anim, "FPS_Pistol_Walk"); cAtes = Klip(anim, "FPS_Pistol_Fire");
        cKolay = Klip(anim, "Reload_easy"); cTam = Klip(anim, "Reload_full");
        foreach (var c in new[] { cBekle, cYuru }) if (c != null) { anim[c].wrapMode = WrapMode.Loop; anim[c].layer = 0; }
        foreach (var c in new[] { cAtes, cKolay, cTam }) if (c != null) { anim[c].wrapMode = WrapMode.Once; anim[c].layer = 1; }
        anim.Play(cBekle);
        namluIsik = new GameObject("NamluIsigi").AddComponent<Light>(); namluIsik.transform.SetParent(transform, false);
        namluIsik.gameObject.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>();
        namluIsik.type = LightType.Point; namluIsik.lightUnit = LightUnit.Lumen; namluIsik.color = new Color(1f, 0.7f, 0.38f); namluIsik.range = 9; namluIsik.enabled = false;
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(q.GetComponent<Collider>()); alev = q.transform; alev.SetParent(transform, false);
        alev.localScale = Vector3.one * 0.09f; alevR = q.GetComponent<Renderer>(); alevR.sharedMaterial = alevMalzeme; alevR.enabled = false;
        alevR.shadowCastingMode = ShadowCastingMode.Off;
    }

    Vector3 NamluUcu(out Vector3 ileri)
    {
        var kam = Camera.main.transform; ileri = kam.forward;
        float enIleri = float.MinValue; Vector3 uc = transform.position;
        foreach (var r in silahParcalari)
        {
            var b = r.bounds;
            for (int i = 0; i < 8; i++)
            {
                var p = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, ((i & 4) >> 1) - 1));
                float d = Vector3.Dot(p - kam.position, kam.forward);
                if (d > enIleri) { enIleri = d; uc = p; }
            }
        }
        // köşe yerine namlu eksenine yakın nokta: üst-orta
        var tum = silahParcalari[0].bounds; foreach (var r in silahParcalari) tum.Encapsulate(r.bounds);
        var merkez = tum.center + kam.up * tum.extents.y * 0.55f;
        return merkez + kam.forward * Vector3.Dot(uc - merkez, kam.forward);
    }

    void Update()
    {
        var m = Mouse.current; var k = Keyboard.current; float dt = Time.deltaTime;
        ates -= dt;
        bool ozelOynuyor = (cAtes != null && anim.IsPlaying(cAtes)) || (cKolay != null && anim.IsPlaying(cKolay)) || (cTam != null && anim.IsPlaying(cTam));
        if (degistiriyor && !ozelOynuyor) { degistiriyor = false; mermi = sarjorKapasite + (mermi > 0 ? 1 : 0); }
        if (!degistiriyor)
        {
            if (m != null && m.leftButton.wasPressedThisFrame && ates <= 0 && mermi > 0) Ates();
            if (k != null && k.rKey.wasPressedThisFrame && mermi <= sarjorKapasite) SarjorDegistir();
        }
        // taban katmanı: bekleme ↔ yürüme
        float hiz = govdeKontrol ? govdeKontrol.Hareket : 0;
        if (cYuru != null) { anim.Blend(cYuru, hiz, 0.25f); anim.Blend(cBekle, 1 - hiz, 0.25f); }
        // yaylar
        Vector2 d = m != null ? m.delta.ReadValue() : Vector2.zero;
        salinimHiz += (new Vector3(-d.x, -d.y, 0) * 0.02f - salinim * 140f - salinimHiz * 16f) * dt; salinim += salinimHiz * dt;
        tepmeHiz += (-tepme * 260f - tepmeHiz * 22f) * dt; tepme += tepmeHiz * dt;
        tepmeAciHiz += (-tepmeAci * 220f - tepmeAciHiz * 18f) * dt; tepmeAci += tepmeAciHiz * dt;
        Uygula();
        alevSure -= dt; if (alevSure <= 0) { alevR.enabled = false; namluIsik.enabled = false; }
    }

    public void Uygula()
    {
        float faz = govdeKontrol ? govdeKontrol.AdimFazi : 0, hz = govdeKontrol ? govdeKontrol.Hareket : 0;
        Vector3 bob = new Vector3(Mathf.Cos(faz * 0.5f) * 0.010f, -Mathf.Abs(Mathf.Sin(faz)) * 0.008f, 0) * hz;
        transform.localPosition = temelKonum + bob + salinim * 0.5f + new Vector3(0, tepme.y * 0.03f, tepme.z * 0.05f);
        transform.localRotation = temelDonus * Quaternion.Euler(tepmeAci.x * 0.06f + salinim.y * 200f, tepmeAci.y * 0.05f - salinim.x * 250f, tepmeAci.z * 0.05f);
    }

    public void Ates()
    {
        ates = atisAraligi; mermi--;
        anim.Stop(cAtes); anim.Play(cAtes);
        tepmeHiz += new Vector3(Random.Range(-0.1f, 0.1f), 0.3f, -1.4f);
        tepmeAciHiz += new Vector3(-85f, Random.Range(-20f, 20f), Random.Range(-25f, 25f));
        if (govdeKontrol) govdeKontrol.Sars(0.9f);
        var uc = NamluUcu(out var ileri);
        namluIsik.transform.position = uc; namluIsik.enabled = true; namluIsik.intensity = 14000;
        alev.position = uc + ileri * 0.03f; alev.rotation = Quaternion.LookRotation(-ileri) * Quaternion.Euler(0, 0, Random.Range(0, 360f)); alevR.enabled = true;
        alevSure = 0.035f;
        if (kovanOrnegi)
        {
            var kam = Camera.main.transform;
            var kv = Instantiate(kovanOrnegi, uc - ileri * 0.09f + kam.right * 0.012f, Random.rotation); kv.SetActive(true);
            var rb = kv.GetComponent<Rigidbody>() ?? kv.AddComponent<Rigidbody>(); rb.mass = 0.012f;
            rb.linearVelocity = kam.right * Random.Range(1.6f, 2.4f) + kam.up * Random.Range(1.0f, 1.6f) - kam.forward * 0.3f;
            rb.angularVelocity = Random.insideUnitSphere * 30f; Destroy(kv, 8f);
        }
        var c = Camera.main.transform;
        if (Physics.Raycast(c.position, c.forward, out var hit, 200f))
        {
            var iz = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(iz.GetComponent<Collider>());
            iz.transform.position = hit.point + hit.normal * 0.002f; iz.transform.rotation = Quaternion.LookRotation(-hit.normal);
            iz.transform.localScale = Vector3.one * 0.03f; iz.GetComponent<Renderer>().sharedMaterial = mermiIziMalzeme;
            hit.collider.SendMessageUpwards("Vurul", hit, SendMessageOptions.DontRequireReceiver);
        }
    }

    public void SarjorDegistir()
    {
        degistiriyor = true; var c = mermi == 0 ? cTam : cKolay;
        if (c != null) { anim.Stop(c); anim.Play(c); }
    }
}
