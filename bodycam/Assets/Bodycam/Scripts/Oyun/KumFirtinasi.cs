using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// <summary>
/// Prolog kum fırtınası: tek bir şiddet değeri (0 sakin şafak → 1 tam fırtına) her şeyi birlikte sürer:
///  · görüş: HDRP sisi (ortalama serbest yol 140 m → 7 m), kum rengi, hacimsel sis
///  · rüzgâr: oyuncuyu iter, karşı rüzgârda yavaşlatır, darbelerle gövde/kamera sarsılır
///  · zemin: kumda ağır yürüyüş (yavaş ivme, kısa ve derin adım, hızlı yorulma) — fırtına olmasa da kum ağırdır
///  · parçacık: oyuncunun etrafında rüzgârla savrulan kum taneleri ve toz perdeleri
///  · ses: kum adımları, rüzgâr uğultusu (şiddetle yükselir), diğer seslerin boğulması (alçak geçiren), teçhizata çarpan kum
///  · ekran: kum rengi pus, kenarlardan kararma, göz kısma (fırtınada görüş daralır)
/// Şiddet zamanla (ilerleme) ya da tetikleyicilerle <see cref="Hedef"/> üzerinden değişir.
/// </summary>
public class KumFirtinasi : MonoBehaviour
{
    public static KumFirtinasi Ornek;
    public static float EkBogulma;   // 0..1: patlama sonrası sağırlık (sesler çok daha boğuk)
    /// <summary>Sahnede etkin fırtına var mı (dinleyici süzgecini o yönetir).</summary>
    public static bool Var => Ornek;
    [Range(0, 1)] public float siddet = 0.1f;
    public float hedef = 0.1f, degisimHizi = 0.05f;          // saniyede şiddet değişimi
    public Vector3 ruzgarYonu = new Vector3(-1, 0, 0.35f);    // dünya uzayında (fırtına batıdan doğuya değil: doğudan esiyor)
    public AudioClip[] kumAdim; public AudioClip firtinaDongu, hafifRuzgar, kumCarpma;
    public UnityEngine.VFX.VisualEffectAsset kumVFX;   // savrulan kum ve toz perdesi (VFX Graph: Smoke örneği kum rengine boyanır)
    UnityEngine.VFX.VisualEffect kumV;
    public Volume hacim; public Transform oyuncu;
    public Vector3[] bolgeMerkez = new Vector3[0]; public float[] bolgeSiddet = new float[0];   // doluysa hedef = oyuncuya göre bölgeler arası yumuşak geçiş

    Fog sis; ParticleSystem kum, perde; AudioSource kaynakFirtina, kaynakHafif, kaynakCarpma; AudioLowPassFilter alcak;
    float t, darbe; Texture2D beyaz;
    public float Hedef { get => hedef; set => hedef = Mathf.Clamp01(value); }

    void OnEnable() { Ornek = this; }
    void OnDisable()
    {
        if (Ornek == this) Ornek = null;
        BodycamKontrol.ZeminHiz = 1f; BodycamKontrol.ZeminIvme = 1f; BodycamKontrol.ZeminYorgunluk = 1f; BodycamKontrol.AdimAgirlik = 0f;
        BodycamKontrol.Ruzgar = Vector3.zero; BodycamKontrol.RuzgarSarsinti = 0f; OyunSes.OzelAdim = null;
    }

    void Start()
    {
        if (!oyuncu) { var k = FindFirstObjectByType<BodycamKontrol>(); if (k) oyuncu = k.transform; }
        if (hacim && hacim.profile) { if (!hacim.profile.TryGet(out sis)) sis = hacim.profile.Add<Fog>(true); sis.enabled.Override(true); sis.enableVolumetricFog.Override(true); }
        OyunSes.OzelAdim = kumAdim; OyunSes.OzelAdimSes = 1.1f;
        kaynakFirtina = Kaynak(firtinaDongu, true); kaynakHafif = Kaynak(hafifRuzgar, true); kaynakCarpma = Kaynak(kumCarpma, true);
        var dinleyici = FindFirstObjectByType<AudioListener>(); if (dinleyici) alcak = dinleyici.gameObject.GetComponent<AudioLowPassFilter>() ?? dinleyici.gameObject.AddComponent<AudioLowPassFilter>();
        kum = Parcacik("SavrulanKum", 1600, 0.015f, 0.04f, new Color(0.78f, 0.6f, 0.4f, 0.55f), 18f, 0.8f);
        perde = Parcacik("TozPerdesi", 60, 4f, 9f, new Color(0.72f, 0.55f, 0.38f, 0.12f), 30f, 3f);
        beyaz = Texture2D.whiteTexture;
    }

    AudioSource Kaynak(AudioClip c, bool dongu)
    {
        if (!c) return null; var a = gameObject.AddComponent<AudioSource>(); a.clip = c; a.loop = dongu; a.volume = 0; a.spatialBlend = 0; a.playOnAwake = false; a.Play(); a.bypassListenerEffects = true; return a;   // rüzgâr boğulmaz, diğer sesler boğulur
    }

    ParticleSystem Parcacik(string ad, int enCok, float boyMin, float boyMax, Color renk, float yaricap, float omur)
    {
        var g = new GameObject(ad); g.transform.SetParent(transform, false);
        var ps = g.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m = ps.main; m.maxParticles = enCok; m.startSize = new ParticleSystem.MinMaxCurve(boyMin, boyMax); m.startLifetime = omur; m.startSpeed = 0f;
        m.startColor = renk; m.simulationSpace = ParticleSystemSimulationSpace.World; m.loop = true; m.playOnAwake = true;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = yaricap;
        var em = ps.emission; em.rateOverTime = 0;
        var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World; vel.x = new ParticleSystem.MinMaxCurve(0f, 0f); vel.y = new ParticleSystem.MinMaxCurve(0f, 0f); vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        var noise = ps.noise; noise.enabled = true; noise.strength = boyMax > 1 ? 0.6f : 2.5f; noise.frequency = 0.6f;
        var col = ps.colorOverLifetime; col.enabled = true; var gr = new Gradient();
        gr.SetKeys(new[] { new GradientColorKey(renk, 0), new GradientColorKey(renk, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(renk.a, 0.2f), new GradientAlphaKey(renk.a, 0.7f), new GradientAlphaKey(0, 1) }); col.color = gr;
        var r = g.GetComponent<ParticleSystemRenderer>(); r.renderMode = boyMax > 1 ? ParticleSystemRenderMode.Billboard : ParticleSystemRenderMode.Stretch; r.velocityScale = 0.04f; r.lengthScale = 2f;
        var mat = new Material(Shader.Find("HDRP/Unlit")); mat.SetColor("_UnlitColor", renk); mat.SetFloat("_SurfaceType", 1); mat.SetFloat("_BlendMode", 0);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); mat.renderQueue = (int)RenderQueue.Transparent;
        UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(mat);   // HDRP geçişleri/anahtar kelimeleri kurulmadan siyah kare çiziliyordu
        r.sharedMaterial = mat;
        r.enabled = !PARCACIK_KAPALI;   // GEÇİCİ: yerleşik parçacıklar bu HDRP kurulumunda siyah kare/çizgi çiziyor → VFX Graph'a geçene kadar görünmez (sis ve ses fırtınayı taşır)
        ps.Play(); return ps;
    }

    const bool PARCACIK_KAPALI = true;

    void KumVFX(float s)
    {
        if (!kumVFX || !oyuncu) return;
        if (!kumV)
        {
            var g = new GameObject("KumPerdesiVFX"); kumV = g.AddComponent<UnityEngine.VFX.VisualEffect>(); kumV.visualEffectAsset = kumVFX;
            var gr = new Gradient(); var r = new Color(0.72f, 0.56f, 0.38f);
            gr.SetKeys(new[] { new GradientColorKey(r, 0), new GradientColorKey(r * 0.9f, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(0.55f, 0.25f), new GradientAlphaKey(0.4f, 0.7f), new GradientAlphaKey(0, 1) });
            if (kumV.HasGradient("Color Over Life")) kumV.SetGradient("Color Over Life", gr);
            g.transform.localScale = Vector3.one * 6f;
        }
        var w = BodycamKontrol.Ruzgar;
        kumV.transform.position = oyuncu.position - w.normalized * 10f + Vector3.up * 1.5f;
        if (kumV.HasFloat("Spawn Rate")) kumV.SetFloat("Spawn Rate", Mathf.Lerp(0f, 160f, s * s));
        if (kumV.HasVector3("Global Force")) kumV.SetVector3("Global Force", w * 0.6f);
        if (kumV.HasVector3("Initial Velocity")) kumV.SetVector3("Initial Velocity", w * 0.5f);
    }

    void Update()
    {
        float dt = Time.deltaTime; t += dt;
        if (oyuncu && bolgeMerkez.Length > 1 && bolgeSiddet.Length == bolgeMerkez.Length)
        {   // ağırlıklı ters uzaklık: yaklaştıkça o bölgenin şiddeti baskın
            float top = 0, ag = 0; var p = oyuncu.position; p.y = 0;
            for (int i = 0; i < bolgeMerkez.Length; i++) { var q = bolgeMerkez[i]; q.y = 0; float w = 1f / Mathf.Pow(Mathf.Max(1f, Vector3.Distance(p, q)), 3f); top += w * bolgeSiddet[i]; ag += w; }
            hedef = top / ag;
        }
        siddet = Mathf.MoveTowards(siddet, hedef, degisimHizi * dt);
        KumVFX(siddet);
        float s = siddet, s2 = s * s;
        // rüzgâr: taban + darbeler (Perlin), fırtınada güçlü
        darbe = Mathf.PerlinNoise(t * (0.25f + s * 0.6f), 0.37f);
        float guc = Mathf.Lerp(1.2f, 11f, s) * (0.65f + darbe * 0.7f);
        var yon = Quaternion.Euler(0, (Mathf.PerlinNoise(0.2f, t * 0.05f) - 0.5f) * 30f, 0) * ruzgarYonu.normalized;
        BodycamKontrol.Ruzgar = yon * guc;
        BodycamKontrol.RuzgarSarsinti = Mathf.Clamp01(s2 * 0.9f + Mathf.Max(0, darbe - 0.6f) * s * 1.2f);
        // kum zemin: her zaman ağır; fırtınada daha da
        BodycamKontrol.ZeminHiz = Mathf.Lerp(0.86f, 0.68f, s);
        BodycamKontrol.ZeminIvme = Mathf.Lerp(0.5f, 0.35f, s);
        BodycamKontrol.ZeminYorgunluk = Mathf.Lerp(1.5f, 2.3f, s);
        BodycamKontrol.AdimAgirlik = Mathf.Lerp(0.55f, 0.85f, s);
        // görüş: sis
        if (sis != null)
        {
            // sakin: açık, az turuncu pus (gerçekçi sabah); fırtına yaklaştıkça koyu kum rengi duvar
            sis.meanFreePath.Override(Mathf.Lerp(260f, 7f, Mathf.Pow(s, 0.6f)));
            sis.albedo.Override(Color.Lerp(new Color(0.8f, 0.72f, 0.62f), new Color(0.62f, 0.45f, 0.3f), Mathf.Pow(s, 0.8f)));
            sis.baseHeight.Override(0f); sis.maximumHeight.Override(Mathf.Lerp(30f, 120f, s));
            sis.anisotropy.Override(0.6f);
        }
        // parçacıklar oyuncuyu izler, rüzgârla savrulur
        if (oyuncu)
        {
            foreach (var ps in new[] { kum, perde })
            {
                if (!ps) continue;
                ps.transform.position = oyuncu.position + Vector3.up * (ps == kum ? 1.2f : 3f) - BodycamKontrol.Ruzgar.normalized * (ps == kum ? 6f : 12f);
                var em = ps.emission; em.rateOverTime = ps == kum ? Mathf.Lerp(30f, 1500f, s2) : Mathf.Lerp(0f, 22f, s);
                var vel = ps.velocityOverLifetime; var v = BodycamKontrol.Ruzgar * (ps == kum ? 2.2f : 1.1f);
                vel.x = new ParticleSystem.MinMaxCurve(v.x * 0.85f, v.x * 1.15f); vel.y = new ParticleSystem.MinMaxCurve(-0.3f, 0.6f); vel.z = new ParticleSystem.MinMaxCurve(v.z * 0.85f, v.z * 1.15f);   // üçü de iki-sabit kipinde (karışık kip hata verir)
            }
        }
        // ses: rüzgâr katmanları + boğulma
        if (kaynakHafif) kaynakHafif.volume = Mathf.Lerp(0.35f, 0.1f, s);
        if (kaynakFirtina) { kaynakFirtina.volume = Mathf.Lerp(0f, 0.95f, Mathf.Pow(s, 0.8f)) * (0.75f + darbe * 0.35f); kaynakFirtina.pitch = 0.9f + darbe * 0.2f; }
        if (kaynakCarpma) kaynakCarpma.volume = Mathf.Clamp01((s - 0.35f) * 1.4f) * (0.5f + darbe * 0.6f);
        if (alcak) alcak.cutoffFrequency = Mathf.Min(Mathf.Min(Mathf.Lerp(22000f, 1400f, Mathf.Pow(s, 1.3f)), Mathf.Lerp(22000f, 280f, EkBogulma)), DusukCanSes.Kesim);
    }

    /// <summary>Editör önizlemesi (oyun çalışmıyorken): verilen şiddette kurar, parçacıkları birkaç saniye ileri sarar (savrulan kum görünsün).</summary>
    public void Onizle(float s, Vector3 kamera)
    {
        if (!kum) Start();
        siddet = hedef = s; bolgeMerkez = new Vector3[0];
        if (!oyuncu) { var g = new GameObject("OnizleOyuncu"); oyuncu = g.transform; }
        oyuncu.position = kamera - Vector3.up * 1.6f;
        Update();
        foreach (var ps in new[] { kum, perde }) if (ps) ps.Simulate(6f, true, true);
    }

    void OnGUI()
    {
        if (siddet < 0.02f || Event.current.type != EventType.Repaint) return;
        float s = siddet;
        // kum rengi pus (ekran) + kenarlarda kararma (göz kısma): fırtınada görüş daralır
        GUI.color = new Color(0.66f, 0.5f, 0.34f, 0.18f * s * (0.8f + darbe * 0.4f)); GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), beyaz);
        float kenar = Screen.height * 0.22f * s;
        GUI.color = new Color(0.12f, 0.08f, 0.05f, 0.35f * s);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, kenar), beyaz); GUI.DrawTexture(new Rect(0, Screen.height - kenar, Screen.width, kenar), beyaz);
        GUI.color = Color.white;
    }
}
