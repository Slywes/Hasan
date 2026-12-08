using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// <summary>
/// Prolog savaş alanı dekoru (Kal'at Sefid): köy yalnız "boş" değil, çatışma görmüş bir yer.
///  • Patlama çukurları: yanık izi (decal) + kerpiç molozu, bazılarında hâlâ tüten duman
///  • Kum torbası mevzileri: milis noktalarında, oyuncunun geleceği yöne bakan yarım ay (2 sıra; siper — NavMesh'te engel)
///  • Duvarlarda mermi delikleri ve pencere üstlerinde is izleri, yerde kurumuş kan, mevzi dibinde boş kovanlar
///  • Devrilmiş, yanmış araç enkazı; uzakta 3 duman sütunu (köyün dışındaki yangınlar)
/// Hepsi "SavasAlani" kökü altında; NavMesh pişirilmeden önce kurulur (torbalar engel olsun).
/// </summary>
public static class PrologSavasKur
{
    const string D = "Assets/Vanta/Prolog/Savas/";
    static readonly System.Random R = new System.Random(1212);
    static float Rf(float a, float b) => a + (float)R.NextDouble() * (b - a);

    static Vector3? Zemin(float x, float z)
    {
        Physics.SyncTransforms();
        return Physics.Raycast(new Vector3(x, 90f, z), Vector3.down, out var h, 400f, ~0, QueryTriggerInteraction.Ignore) ? h.point : (Vector3?)null;
    }

    static Texture2D Doku(string ad, bool alfa = true)
    {
        string y = D + ad; AssetDatabase.ImportAsset(y);
        var imp = AssetImporter.GetAtPath(y) as TextureImporter;
        if (imp != null && alfa && !imp.alphaIsTransparency) { imp.alphaIsTransparency = true; imp.wrapMode = TextureWrapMode.Clamp; imp.SaveAndReimport(); }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(y);
    }

    static Texture2D NormalDoku(string ad)
    {
        string y = D + ad; AssetDatabase.ImportAsset(y);
        var imp = AssetImporter.GetAtPath(y) as TextureImporter;
        if (imp != null && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(y);
    }

    static Material Decal(string ad, string doku, float puruz = 0.1f, string normal = null)
    {
        string yol = D + "M_" + ad + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (!m) { m = new Material(Shader.Find("HDRP/Decal")); AssetDatabase.CreateAsset(m, yol); }
        m.SetTexture("_BaseColorMap", Doku(doku)); m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_AffectAlbedo", 1f); m.SetFloat("_AffectNormal", 0f); m.SetFloat("_AffectSmoothness", 1f); m.SetFloat("_AffectMetal", 0f); m.SetFloat("_AffectAO", 0f);
        m.SetFloat("_SmoothnessRemapMax", puruz); m.SetFloat("_DecalBlend", 1f);
        if (normal != null) { m.SetTexture("_NormalMap", NormalDoku(normal)); m.SetFloat("_AffectNormal", 1f); m.SetFloat("_NormalBlendSrc", 0f); }
        HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); return m;
    }

    static Material Lit(string ad, Texture2D tx, Color renk, float puruz = 0.15f, Vector2? doseme = null)
    {
        string yol = D + "M_" + ad + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (!m) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, yol); }
        m.SetTexture("_BaseColorMap", tx); m.SetColor("_BaseColor", renk); m.SetFloat("_Smoothness", puruz); m.SetFloat("_Metallic", 0f);
        if (doseme.HasValue) m.SetTextureScale("_BaseColorMap", doseme.Value);
        HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); return m;
    }

    static DecalProjector Iz(Transform eb, string ad, Vector3 nokta, Vector3 normal, float boy, Material m, float derinlik = 0.6f, float aci = -1f)
    {
        var g = new GameObject(ad); g.transform.SetParent(eb, true);
        var yukari = Mathf.Abs(Vector3.Dot(normal, Vector3.up)) > 0.9f ? Vector3.forward : Vector3.up;
        g.transform.SetPositionAndRotation(nokta + normal * (derinlik * 0.5f), Quaternion.LookRotation(-normal, yukari) * Quaternion.Euler(0, 0, aci < 0 ? Rf(0, 360) : aci));
        var d = g.AddComponent<DecalProjector>(); d.material = m; d.size = new Vector3(boy, boy, derinlik); d.pivot = Vector3.zero; d.fadeFactor = 1f; d.drawDistance = 90f;
        return d;
    }

    public static void Kur(Transform kok, Vector3 kapi)
    {
        var s = new GameObject("SavasAlani").transform; s.SetParent(kok, true);
        var mYanik = Decal("Yanik", "yanik.png", 0.08f, "yanik_n.png"); var mDelik = Decal("Delikler", "delikler.png", 0.1f, "delikler_n.png");
        var mKan = Decal("Kan", "kan.png", 0.5f, "kan_n.png"); var mIs = Decal("Is", "is.png");
        var mCuval = Lit("Cuval", Doku("cuval.png", false), new Color(0.95f, 0.9f, 0.8f), 0.08f, new Vector2(3f, 2f));
        mCuval.SetTexture("_NormalMap", NormalDoku("cuval_n.png")); mCuval.SetTextureScale("_NormalMap", new Vector2(3f, 2f)); mCuval.EnableKeyword("_NORMALMAP"); mCuval.SetFloat("_NormalScale", 0.8f);
        var torbaMesh = TorbaMesh();
        var mMoloz = Malzemeler.Al("clay_block_wall", 0.5f, true, new Color(0.78f, 0.66f, 0.52f));
        var mKovan = Lit("Kovan", null, new Color(0.72f, 0.55f, 0.24f), 0.55f); mKovan.SetFloat("_Metallic", 1f);

        // ---- patlama çukurları (pazar, sokak, kapı önü, avlu, batı sokakları, konvoy yolu)
        var cukur = new (float x, float z, float r, bool duman)[] { (36f, -2f, 3.2f, false), (49f, 7f, 2.6f, true), (55f, 17f, 2.2f, false), (31f, 14f, 3.0f, false),
                                                                   (79f, 31f, 2.4f, true), (13f, 25f, 3.4f, false), (-8f, 38f, 2.8f, true), (41f, -16f, 2.0f, false), (62f, 26f, 1.8f, false) };
        int nm = 0;
        foreach (var c in cukur)
        {
            var p = Zemin(c.x, c.z); if (!p.HasValue) continue;
            Iz(s, "Cukur_Yanik", p.Value, Vector3.up, c.r * 2.2f, mYanik, 1.2f);
            for (int i = 0, n = R.Next(7, 14); i < n; i++)
            {   // kerpiç molozu: savrulmuş tuğla parçaları (çarpışmasız; NavMesh'i bozmasın)
                float a = Rf(0, Mathf.PI * 2), d = Rf(c.r * 0.5f, c.r * 1.5f);
                var q = Zemin(c.x + Mathf.Cos(a) * d, c.z + Mathf.Sin(a) * d); if (!q.HasValue) continue;
                var m = GameObject.CreatePrimitive(PrimitiveType.Cube); m.name = "Moloz"; Object.DestroyImmediate(m.GetComponent<Collider>()); m.transform.SetParent(s, true);
                var b = new Vector3(Rf(0.12f, 0.38f), Rf(0.07f, 0.18f), Rf(0.1f, 0.3f));
                m.transform.SetPositionAndRotation(q.Value + Vector3.up * b.y * 0.35f, Quaternion.Euler(Rf(-25, 25), Rf(0, 360), Rf(-25, 25))); m.transform.localScale = b;
                m.GetComponent<Renderer>().sharedMaterial = mMoloz; nm++;
            }
            if (c.duman) Duman(s, p.Value + Vector3.up * 0.2f, 0.6f, 7f, false);
        }

        // ---- kum torbası mevzileri: milis noktalarında, oyuncunun yaklaşacağı yöne (önceki durak) bakan yarım ay
        var mevzi = new (Vector3 p, Vector3 bak)[] {
            (new Vector3(44.6f, 0, 13.4f), kapi), (new Vector3(65f, 0, 28.6f), new Vector3(58f, 0, 22f)),
            (new Vector3(82f, 0, 25.2f), new Vector3(72f, 0, 22f)), (new Vector3(-12f, 0, 30f), new Vector3(16f, 0, 21f)) };
        int nt = 0;
        foreach (var (mp, bak) in mevzi)
        {
            var z = Zemin(mp.x, mp.z); if (!z.HasValue) continue;
            var yon = bak - mp; yon.y = 0; yon.Normalize(); float temel = Mathf.Atan2(yon.x, yon.z);
            for (int kat = 0; kat < 3; kat++)
                for (int i = -3; i <= 3; i++)
                {
                    float a = temel + i * 0.42f + (kat % 2 == 1 ? 0.21f : 0f); if (kat % 2 == 1 && i == 3) continue;   // sıralar yarım torba kaydırılmış (tuğla dizisi)
                    var bp = Zemin(mp.x + Mathf.Sin(a) * 1.4f, mp.z + Mathf.Cos(a) * 1.4f); if (!bp.HasValue) continue;
                    var t = new GameObject("KumTorbasi"); t.transform.SetParent(s, true);
                    t.AddComponent<MeshFilter>().sharedMesh = torbaMesh; t.AddComponent<MeshRenderer>().sharedMaterial = mCuval;
                    t.transform.position = bp.Value + Vector3.up * (0.07f + kat * 0.145f);
                    t.transform.rotation = Quaternion.Euler(Rf(-4, 4), a * Mathf.Rad2Deg + 90f + Rf(-6, 6), Rf(-5, 5));   // uzun eksen yarım aya teğet
                    t.transform.localScale = Vector3.one * Rf(0.94f, 1.06f);
                    var bc = t.AddComponent<BoxCollider>(); bc.size = new Vector3(0.58f, 0.16f, 0.34f);
                    GameObjectUtility.SetStaticEditorFlags(t, StaticEditorFlags.NavigationStatic | StaticEditorFlags.BatchingStatic); nt++;
                }
            // mevzi dibinde boş kovanlar
            for (int i = 0; i < 22; i++)
            {
                var kp = Zemin(mp.x - yon.x * Rf(0.3f, 1.4f) + Rf(-0.9f, 0.9f), mp.z - yon.z * Rf(0.3f, 1.4f) + Rf(-0.9f, 0.9f)); if (!kp.HasValue) continue;
                var k = GameObject.CreatePrimitive(PrimitiveType.Cylinder); k.name = "BosKovan"; Object.DestroyImmediate(k.GetComponent<Collider>()); k.transform.SetParent(s, true);
                k.transform.SetPositionAndRotation(kp.Value + Vector3.up * 0.005f, Quaternion.Euler(90f, Rf(0, 360), 0)); k.transform.localScale = new Vector3(0.011f, 0.0195f, 0.011f);
                k.GetComponent<Renderer>().sharedMaterial = mKovan; k.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        // ---- duvarlarda mermi delikleri, pencere üstlerinde is; yerde kurumuş kan
        int nd = 0, ni = 0, nk = 0;
        for (int i = 0; i < 260 && nd < 70; i++)
        {
            var o = new Vector3(Rf(-20f, 92f), 0, Rf(-14f, 46f)); var zz = Zemin(o.x, o.z); if (!zz.HasValue) continue;
            var bas = zz.Value + Vector3.up * Rf(0.9f, 2.2f); float a = Rf(0, Mathf.PI * 2); var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            if (!Physics.Raycast(bas, dir, out var h, 9f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(h.normal.y) > 0.3f) continue;
            if (h.collider.GetComponentInParent<Rigidbody>()) continue;
            Iz(s, "MermiDelikleri", h.point, h.normal, Rf(0.5f, 1.1f), mDelik, 0.25f); nd++;
            if (R.NextDouble() < 0.22) { Iz(s, "IsIzi", h.point + Vector3.up * Rf(0.4f, 1.0f), h.normal, Rf(1.4f, 2.4f), mIs, 0.3f, 0f); ni++; }
        }
        foreach (var (x, zk) in new[] { (42.5f, 10.5f), (60.5f, 24f), (77.5f, 28.8f), (69f, 17.6f), (38f, -12f), (20f, 22.5f) })
        { var p = Zemin(x, zk); if (p.HasValue) { Iz(s, "KuruKan", p.Value, Vector3.up, Rf(0.9f, 1.6f), mKan, 0.5f); nk++; } }

        // ---- devrilmiş yanık araç enkazı (batı sokağı) + uzak duman sütunları
        var suv = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Fab/Vanta/arac/koruma_suv/koruma_suv.glb");
        var ep = Zemin(4f, 30f);
        if (suv && ep.HasValue)
        {
            var e = (GameObject)PrefabUtility.InstantiatePrefab(suv); e.name = "Enkaz_DevrikArac"; e.transform.SetParent(s, true);
            e.transform.SetPositionAndRotation(ep.Value + Vector3.up * 0.9f, Quaternion.Euler(0, 35f, 92f));
            foreach (var r in e.GetComponentsInChildren<Renderer>())
                r.sharedMaterials = r.sharedMaterials.Select(x => { if (!x) return x; var k = new Material(x); foreach (var ad in new[] { "_BaseColor", "baseColorFactor", "_Color" }) if (k.HasProperty(ad)) k.SetColor(ad, k.GetColor(ad) * new Color(0.12f, 0.11f, 0.1f)); if (k.HasProperty("_Smoothness")) k.SetFloat("_Smoothness", 0.1f); if (k.HasProperty("roughnessFactor")) k.SetFloat("roughnessFactor", 0.9f); return k; }).ToArray();
            foreach (var mf in e.GetComponentsInChildren<MeshFilter>()) if (mf.sharedMesh) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            Iz(s, "Enkaz_Yanik", ep.Value, Vector3.up, 6f, mYanik, 1.4f);
            Duman(s, ep.Value + Vector3.up * 1.2f, 0.8f, 9f, true);
        }
        foreach (var (x, zk) in new[] { (-60f, 10f), (110f, 60f), (30f, 95f) })
        { var p = Zemin(x, zk); Duman(s, (p ?? new Vector3(x, 0, zk)) + Vector3.up, 3.5f, 45f, true); }

        Debug.Log($"PROLOG savaş alanı: çukur {cukur.Length}, moloz {nm}, kum torbası {nt}, mermi delikleri {nd}, is {ni}, kan {nk}");
    }

    /// <summary>Tüten duman (yerel) ya da uzak yangın sütunu: koyu gri billboard parçacıklar, rüzgârla doğuya eğilir; ateşliyse dipte turuncu ışık titrer.</summary>
    static void Duman(Transform eb, Vector3 p, float boy, float yukseklik, bool ates)
    {
        var g = new GameObject(ates ? "YanginDumani" : "TutenDuman"); g.transform.SetParent(eb, true); g.transform.position = p;
        // GEÇİCİ: yerleşik ParticleSystem bu HDRP kurulumunda dokunun alfasını kullanmıyor (siyah kareler) → duman kapalı, yalnız ateş ışığı.
        // Yapılacak: VFX Graph ile duman (görev listesinde).
        if (DUMAN_KAPALI)
        {   // VFX Graph (Unity örnekleri: Smoke / Flames — HDRP'de doğru saydamlık ve ışıklandırma; yerleşik parçacık siyah kare çiziyordu)
            var dumanV = AssetDatabase.LoadAssetAtPath<UnityEngine.VFX.VisualEffectAsset>("Assets/Vanta/VFX/Ornek/VFX/Smoke.vfx");
            if (dumanV) { var d = new GameObject("DumanVFX"); d.transform.SetParent(g.transform, false); d.transform.localScale = Vector3.one * Mathf.Max(0.6f, boy * (yukseklik > 20f ? 2.2f : 0.9f)); d.AddComponent<UnityEngine.VFX.VisualEffect>().visualEffectAsset = dumanV; }
            if (ates)
            {
                var alevV = AssetDatabase.LoadAssetAtPath<UnityEngine.VFX.VisualEffectAsset>("Assets/Vanta/VFX/Ornek/VFX/Flames.vfx");
                if (alevV && yukseklik < 20f) { var f = new GameObject("AlevVFX"); f.transform.SetParent(g.transform, false); f.transform.localScale = Vector3.one * Mathf.Max(0.5f, boy * 0.6f); f.AddComponent<UnityEngine.VFX.VisualEffect>().visualEffectAsset = alevV; }
                AtesIsigi(g, boy);
            }
            return;
        }
        var ps = g.AddComponent<ParticleSystem>(); var ana = ps.main;
        ana.loop = true; ana.prewarm = true; ana.startLifetime = new ParticleSystem.MinMaxCurve(yukseklik / 1.6f, yukseklik / 1.1f);
        ana.startSpeed = new ParticleSystem.MinMaxCurve(1.0f, 1.8f); ana.startSize = new ParticleSystem.MinMaxCurve(boy * 0.8f, boy * 1.4f);
        ana.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2); ana.maxParticles = 120; ana.simulationSpace = ParticleSystemSimulationSpace.World;
        ana.startColor = new ParticleSystem.MinMaxGradient(new Color(0.16f, 0.15f, 0.14f, 0.55f), new Color(0.3f, 0.28f, 0.26f, 0.4f));
        var em = ps.emission; em.rateOverTime = ates ? 6f : 3f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 8f; sh.radius = boy * 0.3f; sh.rotation = new Vector3(-90, 0, 0);
        var buy = ps.sizeOverLifetime; buy.enabled = true; buy.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 3.2f));
        var renk = ps.colorOverLifetime; renk.enabled = true;
        var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(new Color(0.8f, 0.78f, 0.75f), 1) },
                                            new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.12f), new GradientAlphaKey(0.7f, 0.6f), new GradientAlphaKey(0, 1) });
        renk.color = gr;
        var kuv = ps.forceOverLifetime; kuv.enabled = true; kuv.space = ParticleSystemSimulationSpace.World; kuv.x = new ParticleSystem.MinMaxCurve(0.35f); kuv.z = new ParticleSystem.MinMaxCurve(0.1f);
        var don = ps.rotationOverLifetime; don.enabled = true; don.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
        var r = g.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Billboard; r.sortMode = ParticleSystemSortMode.Distance;
        r.sharedMaterial = DumanMalzeme(); r.shadowCastingMode = ShadowCastingMode.Off;
        if (ates) AtesIsigi(g, boy);
    }

    const bool DUMAN_KAPALI = true;
    static void AtesIsigi(GameObject g, float boy)
    {
        {
            var l = new GameObject("AtesIsigi").AddComponent<Light>(); l.gameObject.AddComponent<HDAdditionalLightData>(); l.transform.SetParent(g.transform, false); l.transform.localPosition = Vector3.up * 0.3f;
            l.type = LightType.Point; l.lightUnit = LightUnit.Lumen; l.intensity = boy > 2f ? 20000f : 1800f; l.color = new Color(1f, 0.5f, 0.2f); l.range = boy > 2f ? 40f : 9f;
        }
    }

    /// <summary>Kum torbası: yassı, dolgun gövde; iki ucu bağlanıp büzülmüş (küreden şekillendirilir), 0,58×0,16×0,34 m.</summary>
    static Mesh TorbaMesh()
    {
        string yol = D + "KumTorbasi.asset"; var var_ = AssetDatabase.LoadAssetAtPath<Mesh>(yol); if (var_) return var_;
        var kaynak = Resources.GetBuiltinResource<Mesh>("New-Sphere.fbx");
        var v = kaynak.vertices; var yeni = new Vector3[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            var p = v[i] * 2f;                                       // -1..1
            float ax = Mathf.Abs(p.x);
            float x = Mathf.Sign(p.x) * Mathf.Pow(ax, 0.55f);        // uzun eksen: kutumsu
            float z = Mathf.Sign(p.z) * Mathf.Pow(Mathf.Abs(p.z), 0.7f);
            float y = p.y;
            float buzgu = Mathf.Lerp(1f, 0.35f, Mathf.SmoothStep(0.72f, 1f, ax));   // uçlar bağlı: büzülür
            y *= buzgu * (1f - 0.12f * z * z); z *= Mathf.Lerp(1f, 0.55f, Mathf.SmoothStep(0.72f, 1f, ax));
            y -= 0.18f * Mathf.Max(0, -p.y) * (1 - ax * 0.5f);       // altı yere oturur (düzleşir)
            yeni[i] = new Vector3(x * 0.29f, y * 0.08f, z * 0.17f);
        }
        var m = new Mesh { name = "KumTorbasi", vertices = yeni, triangles = kaynak.triangles, uv = kaynak.uv };
        m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, yol); return m;
    }

    static Material dumanM;
    static Material DumanMalzeme()
    {
        if (dumanM) return dumanM;
        // HDRP yerleşik parçacıkta saydam karışım güvenilir değil (siyah kareler): alfa kesmeli Lit — güneşi alan, kenarı dokudan kesilen bulut
        string yol = D + "M_Duman2.mat"; dumanM = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (!dumanM) { dumanM = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(dumanM, yol); }
        dumanM.SetTexture("_BaseColorMap", Doku("duman.png")); dumanM.SetColor("_BaseColor", new Color(0.3f, 0.28f, 0.26f, 1f));
        dumanM.SetFloat("_AlphaCutoffEnable", 1f); dumanM.SetFloat("_AlphaCutoff", 0.38f); dumanM.SetFloat("_Smoothness", 0f); dumanM.SetFloat("_Metallic", 0f);
        dumanM.SetFloat("_DoubleSidedEnable", 1f); dumanM.EnableKeyword("_ALPHATEST_ON");
        HDMaterial.ValidateMaterial(dumanM); EditorUtility.SetDirty(dumanM); return dumanM;
    }
}
