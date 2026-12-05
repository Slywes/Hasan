using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Baskın havası ve saati (brifingde seçilir): yağmur (parçacık + çatıda/zeminde sıçrama + ıslak yüzey + ses + şimşek)
// ve gece/gündüz (gündüzde güneş, gündüz gökyüzü, pozlama sınırı). Ayarlar PlayerPrefs'te: baskin_hava (0 açık, 1 yağmur), baskin_saat (0 gece, 1 gündüz).
public class HavaDurumu : MonoBehaviour
{
    public static HavaDurumu Ornek;
    public static bool Yagmurlu { get => PlayerPrefs.GetInt("baskin_hava", 0) == 1; set => PlayerPrefs.SetInt("baskin_hava", value ? 1 : 0); }
    public static bool Gunduz { get => PlayerPrefs.GetInt("baskin_saat", 0) == 1; set => PlayerPrefs.SetInt("baskin_saat", value ? 1 : 0); }

    public Material damlaMalzeme;
    public Cubemap gunduzGok;
    public Light ay;
    public Volume hacim;

    ParticleSystem yagmur; AudioSource disSes, icSes; Transform kam;
    float simsekT, simsekGeri = -1f, ayTepe; int simsekAdim;
    AudioClip[] gok;
    bool uygulandi;

    void Awake() { Ornek = this; }

    void Start() { if (!BaskinGorevi.Ornek) Uygula(); }   // baskında brifing seçiminden sonra Basla çağırır

    /// <summary>Seçimleri uygular (Basla'dan da çağrılır; bir kez).</summary>
    public void Uygula()
    {
        if (uygulandi) return; uygulandi = true;
        if (ay) ayTepe = ay.intensity;
        if (Gunduz) GunduzYap();
        if (Yagmurlu) YagmurKur();
    }

    void GunduzYap()
    {
        if (ay)
        {
            ay.intensity = ayTepe = 18000f; ay.useColorTemperature = true; ay.colorTemperature = Yagmurlu ? 7200f : 5400f;
            ay.transform.rotation = Quaternion.Euler(Yagmurlu ? 55f : 32f, 150f, 0);
            if (Yagmurlu) ay.intensity = ayTepe = 4500f;   // bulutlu
        }
        if (hacim)
        {
            var p = hacim.profile;   // örnek kopya: asset değişmez
            if (p.TryGet<HDRISky>(out var sky) && gunduzGok) { sky.hdriSky.Override(gunduzGok); sky.exposure.Override(Yagmurlu ? -1.2f : 0f); }
            if (p.TryGet<Exposure>(out var poz)) { poz.limitMax.Override(15f); poz.limitMin.Override(4f); poz.compensation.Override(0f); }
            if (p.TryGet<Fog>(out var sis)) { sis.meanFreePath.Override(Yagmurlu ? 60f : 160f); sis.albedo.Override(Yagmurlu ? new Color(0.75f, 0.78f, 0.8f) : new Color(0.85f, 0.88f, 0.95f)); }
        }
        GeceGorus.Takili = false;   // gündüz NVG kaskta kalkık değil, takılı değil
    }

    void YagmurKur()
    {
        kam = Camera.main ? Camera.main.transform : null;
        var g = new GameObject("Yagmur"); g.transform.SetParent(transform, false);
        yagmur = g.AddComponent<ParticleSystem>();
        yagmur.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var ana = yagmur.main; ana.loop = true; ana.duration = 5f; ana.startLifetime = 1.6f; ana.startSpeed = new ParticleSystem.MinMaxCurve(10f, 13f);
        ana.startSize3D = true; ana.startSizeX = new ParticleSystem.MinMaxCurve(0.008f, 0.014f); ana.startSizeY = new ParticleSystem.MinMaxCurve(0.35f, 0.6f); ana.startSizeZ = 1f;
        ana.simulationSpace = ParticleSystemSimulationSpace.World; ana.maxParticles = GrafikAyar.OnAyar > 0 ? 7000 : 3500; ana.gravityModifier = 0.4f; ana.startColor = new Color(1, 1, 1, 0.5f);
        var em = yagmur.emission; em.rateOverTime = GrafikAyar.OnAyar > 0 ? 4000f : 1800f;   // düşük ön ayarda yarısı (Mac performansı)
        var sh = yagmur.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(26f, 26f, 0.5f);   // yerel XY yatay düzlem (döndürülmüş)
        g.transform.rotation = Quaternion.Euler(90f, 0, 0);   // kutu yukarıda, damlalar aşağı (+Z yerel = dünya aşağı)
        sh.rotation = Vector3.zero;
        var vel = yagmur.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World; vel.x = new ParticleSystem.MinMaxCurve(0.8f, 1.4f); vel.y = new ParticleSystem.MinMaxCurve(0f, 0f); vel.z = new ParticleSystem.MinMaxCurve(0.2f, 0.5f);
        var col = yagmur.collision; col.enabled = true; col.type = ParticleSystemCollisionType.World; col.mode = ParticleSystemCollisionMode.Collision3D;
        col.quality = ParticleSystemCollisionQuality.Low; col.lifetimeLoss = 1f; col.bounce = 0f; col.radiusScale = 0.1f; col.collidesWith = ~0;
        var r = g.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.035f; r.lengthScale = 1.2f;
        r.sharedMaterial = damlaMalzeme; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;

        // sıçrama: çarpışmada alt yayıcı
        var sg = new GameObject("Sicrama"); sg.transform.SetParent(g.transform, false);
        var sp = sg.AddComponent<ParticleSystem>(); sp.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var sa = sp.main; sa.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.22f); sa.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.4f); sa.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
        sa.gravityModifier = 1.2f; sa.maxParticles = 4000; sa.simulationSpace = ParticleSystemSimulationSpace.World; sa.startColor = new Color(1, 1, 1, 0.6f);
        var se = sp.emission; se.rateOverTime = 0; var ssh = sp.shape; ssh.shapeType = ParticleSystemShapeType.Hemisphere; ssh.radius = 0.02f;
        var sr = sg.GetComponent<ParticleSystemRenderer>(); sr.sharedMaterial = damlaMalzeme; sr.shadowCastingMode = ShadowCastingMode.Off;
        var sub = yagmur.subEmitters; sub.enabled = true; sub.AddSubEmitter(sp, ParticleSystemSubEmitterType.Collision, ParticleSystemSubEmitterProperties.InheritNothing, 0.35f);
        yagmur.Play();

        // ses: dışarıda yüksek hışırtı, içeride boğuk çatı uğultusu
        // gerçek kayıtlar (Ortam2, CC0) varsa onlar; yoksa sentez
        AudioClip R(string a, string b) { var c = Resources.Load<AudioClip>("Ortam2/" + a); return c ? c : Resources.Load<AudioClip>("Yagmur/" + b); }
        disSes = Kaynak(R("yagmur_dis", "yagmur_dongu"), 0.42f);
        icSes = Kaynak(R("yagmur_ic", "yagmur_ic"), 0f);
        gok = new[] { R("gok_1", "gok_1"), R("gok_2", "gok_2"), R("gok_3", "gok_1") };
        simsekT = Random.Range(8f, 20f);
        Islat();
    }

    AudioSource Kaynak(AudioClip c, float v)
    {
        var a = gameObject.AddComponent<AudioSource>(); a.clip = c; a.loop = true; a.spatialBlend = 0; a.volume = v; if (c) a.Play(); return a;
    }

    // açıkta (üstü boş) yüzeylerin malzemesini ıslak yap: daha koyu, daha parlak (kopya malzeme, asset değişmez)
    void Islat()
    {
        var kopya = new Dictionary<Material, Material>();
        foreach (var rd in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if (!rd.enabled) continue;
            var b = rd.bounds; var ust = new Vector3(b.center.x, b.max.y + 0.05f, b.center.z);
            if (Physics.Raycast(ust, Vector3.up, 40f, ~0, QueryTriggerInteraction.Ignore)) continue;   // çatı altında
            var ms = rd.sharedMaterials; bool degisti = false;
            for (int i = 0; i < ms.Length; i++)
            {
                var m = ms[i]; if (!m || !m.HasProperty("_Smoothness") || !m.HasProperty("_BaseColor")) continue;
                if (!kopya.TryGetValue(m, out var k))
                {
                    k = new Material(m) { name = m.name + "_islak" };
                    k.SetColor("_BaseColor", m.GetColor("_BaseColor") * new Color(0.72f, 0.72f, 0.74f, 1f));
                    k.SetFloat("_Smoothness", Mathf.Max(m.GetFloat("_Smoothness"), 0.82f));
                    if (k.HasProperty("_SmoothnessRemapMin")) { k.SetFloat("_SmoothnessRemapMin", 0.55f); k.SetFloat("_SmoothnessRemapMax", 0.95f); }
                    kopya[m] = k;
                }
                ms[i] = k; degisti = true;
            }
            if (degisti) rd.sharedMaterials = ms;
        }
    }

    void Update()
    {
        if (!yagmur) return;
        if (!kam && Camera.main) kam = Camera.main.transform;
        if (kam)
        {
            var hiz = kam.root.GetComponent<CharacterController>(); var ileri = hiz ? hiz.velocity * 0.5f : Vector3.zero;
            yagmur.transform.position = kam.position + Vector3.up * 13f + new Vector3(ileri.x, 0, ileri.z);
            bool ic = Physics.Raycast(kam.position, Vector3.up, 30f, ~0, QueryTriggerInteraction.Ignore);
            disSes.volume = Mathf.MoveTowards(disSes.volume, ic ? 0.1f : 0.42f, Time.deltaTime * 0.6f);
            icSes.volume = Mathf.MoveTowards(icSes.volume, ic ? 0.32f : 0.05f, Time.deltaTime * 0.6f);
        }
        // şimşek: iki-üç kısa parlama, 1–4 sn sonra gök gürültüsü
        simsekT -= Time.deltaTime;
        if (simsekT <= 0 && simsekAdim == 0) { simsekAdim = Random.Range(2, 4); simsekT = 0; }
        if (simsekAdim > 0 && simsekT <= 0)
        {
            if (ay) ay.intensity = ayTepe * (Gunduz ? 3f : 120f) + (Gunduz ? 0 : 40f);
            simsekGeri = Random.Range(0.05f, 0.11f); simsekAdim--;
            simsekT = simsekAdim > 0 ? Random.Range(0.08f, 0.25f) : Random.Range(14f, 35f);
            if (simsekAdim == 0 && gok != null) StartCoroutine(Gurle(Random.Range(0.8f, 4f)));
        }
        if (simsekGeri >= 0) { simsekGeri -= Time.deltaTime; if (simsekGeri < 0 && ay) ay.intensity = ayTepe; }
    }

    System.Collections.IEnumerator Gurle(float gecikme)
    {
        yield return new WaitForSeconds(gecikme);
        var c = gok[Random.Range(0, gok.Length)]; if (!c) yield break;
        var a = gameObject.AddComponent<AudioSource>(); a.clip = c; a.spatialBlend = 0; a.volume = Mathf.Lerp(0.9f, 0.45f, gecikme / 4f); a.pitch = Random.Range(0.85f, 1.05f); a.Play();
        Destroy(a, c.length + 0.5f);
    }
}
