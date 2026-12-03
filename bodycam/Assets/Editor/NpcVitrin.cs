using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// NPC görsel testi (editör, oyun modu gerekmez): boş sahnede 8 NPC farklı ifade/animasyon/pozla yan yana; genel kare, yakın planlar,
// ifade katalogları (kadın/erkek, 18 ifade) ve gece görüşü (yeşil fosfor) karesi. Çıktı: Logs/npc_vitrin/*.png
// Animasyon PlayableGraph.Evaluate ile örneklenir; NpcBeden.Uygula ve Yuz.Adim kare kare elle çağrılır.
public static class NpcVitrin
{
    const string KL = "Logs/npc_vitrin";

    class Kur
    {
        public string avatar, ad; public Sivil.Rol rol; public Yuz.Ifade i1, i2; public float g2;
        public NpcBeden.Kol kol; public NpcBeden.Bacak bacak; public bool oturak;
        public int elStili = -1; public float tarama, kambur; public int ozel;      // ozel: 1 koruyan anne (+çocuk), 2 çay içen şüpheli (tüfek sırtta)
    }

    static readonly Kur[] DIZI =
    {
        new Kur { avatar = "Female_Adult_01", ad = "dehset_sarilma", rol = Sivil.Rol.Sin, i1 = Yuz.Ifade.Dehset, i2 = Yuz.Ifade.Panik, g2 = 0.5f, kol = NpcBeden.Kol.Kucakla },
        new Kur { avatar = "Male_Adult_02", ad = "bagirma_ofke", rol = Sivil.Rol.Ofke, i1 = Yuz.Ifade.Bagir, i2 = Yuz.Ifade.Ofke, g2 = 0.5f },
        new Kur { avatar = "Female_Adult_03", ad = "aglama_dizcok_ellerbasta", rol = Sivil.Rol.DizCok, i1 = Yuz.Ifade.Aglama, i2 = Yuz.Ifade.Korku, g2 = 0.4f, kol = NpcBeden.Kol.Basta, bacak = NpcBeden.Bacak.DizCok },
        new Kur { avatar = "Male_Adult_18", ad = "teslim_ellerhavada", rol = Sivil.Rol.ElKaldir, i1 = Yuz.Ifade.Korku, i2 = Yuz.Ifade.Yalvar, g2 = 0.8f, kol = NpcBeden.Kol.Havada },
        new Kur { avatar = "Female_Adult_11", ad = "teslim_kale_diregi", rol = Sivil.Rol.ElKaldir, i1 = Yuz.Ifade.Dehset, i2 = Yuz.Ifade.Yalvar, g2 = 0.6f, kol = NpcBeden.Kol.Havada, elStili = 1, tarama = 0.55f },
        new Kur { avatar = "Female_Adult_04", ad = "koruyan_anne", rol = Sivil.Rol.DizCok, i1 = Yuz.Ifade.Yalvar, i2 = Yuz.Ifade.Dehset, g2 = 0.7f, kol = NpcBeden.Kol.KorurDur, bacak = NpcBeden.Bacak.DizCok, kambur = 0.3f, ozel = 1 },
        new Kur { avatar = "Male_Adult_04", ad = "supheli_cay", rol = Sivil.Rol.Aktivite, i1 = Yuz.Ifade.Gulumseme, i2 = Yuz.Ifade.Kucumseme, g2 = 0.3f, kol = NpcBeden.Kol.Cay, ozel = 2 },
        new Kur { avatar = "Male_Adult_06", ad = "yarali_kivranma", rol = Sivil.Rol.Bekle, i1 = Yuz.Ifade.Aci, i2 = Yuz.Ifade.Aglama, g2 = 0.4f, kol = NpcBeden.Kol.KarinTut, bacak = NpcBeden.Bacak.Kivran },
        new Kur { avatar = "Business_Male_02", ad = "uyuklama_oturan", rol = Sivil.Rol.Uyu, i1 = Yuz.Ifade.Uyku, i2 = Yuz.Ifade.Notr, g2 = 0f, bacak = NpcBeden.Bacak.Uyu, oturak = true },
        new Kur { avatar = "Male_Adult_17", ad = "kelepceli_kucumseme", rol = Sivil.Rol.Kelepceli, i1 = Yuz.Ifade.Kucumseme, i2 = Yuz.Ifade.Supheli, g2 = 0.5f, kol = NpcBeden.Kol.Arkada, bacak = NpcBeden.Bacak.DizCok },
    };

    static readonly Dictionary<GameObject, PlayableGraph> graflar = new Dictionary<GameObject, PlayableGraph>();

    public static void Calistir()
    {
        ShaderUtil.allowAsyncCompilation = false;
        NpcKurucu.Hazirla();
        if (Directory.Exists(KL)) Directory.Delete(KL, true);
        Directory.CreateDirectory(KL);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        // ---- ortam: zemin, arka duvar, gün ışığı + gökyüzü, sabit pozlama ----
        var zemin = GameObject.CreatePrimitive(PrimitiveType.Plane); zemin.transform.localScale = Vector3.one * 3;
        var duvar = GameObject.CreatePrimitive(PrimitiveType.Cube); duvar.transform.position = new Vector3(0, 1.5f, 2.2f); duvar.transform.localScale = new Vector3(20, 3, 0.2f);
        var gri = new Material(Shader.Find("HDRP/Lit")); gri.SetColor("_BaseColor", new Color(0.42f, 0.42f, 0.4f)); gri.SetFloat("_Smoothness", 0.1f);
        zemin.GetComponent<Renderer>().sharedMaterial = gri; duvar.GetComponent<Renderer>().sharedMaterial = gri;
        var gunes = new GameObject("Gunes").AddComponent<Light>(); gunes.type = LightType.Directional; gunes.gameObject.AddComponent<HDAdditionalLightData>();
        gunes.transform.rotation = Quaternion.Euler(28, 160, 0); gunes.intensity = 30000f; gunes.shadows = LightShadows.Soft;
        var hacim = new GameObject("Hacim").AddComponent<Volume>(); hacim.isGlobal = true;
        var profil = ScriptableObject.CreateInstance<VolumeProfile>(); hacim.sharedProfile = profil;
        var poz = profil.Add<Exposure>(true); poz.mode.Override(ExposureMode.Fixed); poz.fixedExposure.Override(12.2f);
        var gok = profil.Add<VisualEnvironment>(true); gok.skyType.Override((int)SkyType.PhysicallyBased);
        profil.Add<PhysicallyBasedSky>(true);
        var tm = profil.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.ACES);
        var kam = new GameObject("Kamera").AddComponent<Camera>(); kam.gameObject.AddComponent<HDAdditionalCameraData>(); kam.fieldOfView = 40; kam.nearClipPlane = 0.05f;
        kam.gameObject.tag = "MainCamera";

        // ---- NPC'ler ----
        var npcler = new List<(GameObject g, Kur k)>(); GameObject cocuk = null;
        for (int i = 0; i < DIZI.Length; i++)
        {
            var k = DIZI[i];
            var p = k.ozel == 2 ? NpcKurucu.SupheliSablonu(k.avatar, SupheliDavranis.Arketip.Saldirgan, 300 + i) : NpcKurucu.SivilSablonu(k.avatar, k.ozel == 1 ? Sivil.Tip.KorurAnne : Sivil.Tip.Donar, 300 + i); if (!p) continue;
            var g = (GameObject)PrefabUtility.InstantiatePrefab(p);
            g.transform.position = new Vector3(-(DIZI.Length - 1) * 0.75f + i * 1.5f, 0, 0); g.transform.rotation = Quaternion.Euler(0, 180, 0);
            var bd0 = g.GetComponent<NpcBeden>(); var kis0 = g.GetComponent<NpcKisilik>();
            if (k.elStili >= 0) { kis0.elStili = k.elStili; bd0.elStili = k.elStili; }
            bd0.kambur = k.kambur; bd0.titreme = 0.6f;
            if (k.ozel == 2 && kis0.cay) kis0.cay.gameObject.SetActive(true);
            if (k.ozel == 1)
            {   // çocuk: annenin yanında çömelmiş, ona sokulmuş
                var cp = NpcKurucu.CocukSablonu("Male_Adult_01", 77);
                var c = (GameObject)PrefabUtility.InstantiatePrefab(cp);
                c.transform.position = g.transform.position + g.transform.right * 0.42f + g.transform.forward * 0.18f; c.transform.rotation = Quaternion.Euler(0, 200, 0);
                cocuk = c; bd0.sarilHedef = c.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Chest);
            }
            if (k.oturak)
            {   // sandalye yerine kutu
                var s = GameObject.CreatePrimitive(PrimitiveType.Cube); s.transform.position = g.transform.position + new Vector3(0, 0.22f, 0.12f); s.transform.localScale = new Vector3(0.5f, 0.44f, 0.5f);
                s.GetComponent<Renderer>().sharedMaterial = gri;
            }
            npcler.Add((g, k));
        }
        var hedef = kam.transform;
        // ---- poz + ifade oturt (2,5 sn simülasyon) ----
        void Oturt(GameObject g, Sivil.Rol rol, Yuz.Ifade i1, Yuz.Ifade i2, float g2, NpcBeden.Kol kol, NpcBeden.Bacak bacak, float sure, float tarama = 0f)
        {
            var an = g.GetComponent<Animator>(); var kis = g.GetComponent<NpcKisilik>();
            var c = kis ? kis.Klip(rol) : null;
            var yuz = g.GetComponent<Yuz>(); var bd = g.GetComponent<NpcBeden>();
            yuz.Hazirla(); bd.Hazirla();
            yuz.bakisHedefi = hedef; yuz.Karisim(i1, 1f, i2, g2); yuz.Stres = 0.3f; yuz.KirpmaErtele(99f);
            yuz.basTarama = tarama;
            bd.kol = kol; bd.bacak = bacak; bd.titreme = 0f;
            PlayableGraph gr = default; AnimationClipPlayable cp = default;
            if (c)
            {
                if (graflar.TryGetValue(g, out var eski) && eski.IsValid()) eski.Destroy();
                gr = PlayableGraph.Create("Vitrin_" + g.name); gr.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var o = AnimationPlayableOutput.Create(gr, "c", an); cp = AnimationClipPlayable.Create(gr, c); o.SetSourcePlayable(cp); graflar[g] = gr;
            }
            const float dt = 1f / 30f; int n = Mathf.CeilToInt(sure / dt);
            if (n == 0 && gr.IsValid()) { cp.SetTime(c.length * 0.35f); gr.Evaluate(0f); bd.Uygula(dt); yuz.Adim(dt); }
            for (int f = 0; f < n; f++)
            {
                if (gr.IsValid()) { cp.SetTime(c.length * 0.35f + f * dt * 0.2f); gr.Evaluate(0f); }
                bd.Uygula(dt); yuz.Adim(dt);
            }
        }
        foreach (var (g, k) in npcler) Oturt(g, k.rol, k.i1, k.i2, k.g2, k.kol, k.bacak, 2.6f, k.tarama);
        if (cocuk) CocukOturt();
        void CocukOturt()
        {
            Oturt(cocuk, Sivil.Rol.Saklan, Yuz.Ifade.Aglama, Yuz.Ifade.Korku, 0.7f, NpcBeden.Kol.Kucakla, NpcBeden.Bacak.Ayakta, 2f);
        }
        // sırtta tüfek (şüpheli sakin etkinlikte; SupheliDavranis.LateUpdate'in aynısı)
        foreach (var (g, k) in npcler) if (k.ozel == 2) { var a = g.GetComponent<Asker>(); var ug = g.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.UpperChest) ?? g.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Chest); if (a && a.silah && ug) { var namlu = (Vector3.down * 0.75f + g.transform.right * 0.55f).normalized; a.silah.rotation = Quaternion.LookRotation(namlu, -g.transform.forward); a.silah.position = ug.position - g.transform.forward * 0.2f - namlu * 0.25f; } }

        // ---- genel kare ----
        kam.transform.position = new Vector3(0, 1.3f, -9.4f); kam.transform.LookAt(new Vector3(0, 0.95f, 0));
        Yaz(Cek(kam, 1920, 820), "00_genel.png");
        // ---- yakın planlar ----
        int sira = 1;
        foreach (var (g, k) in npcler)
        {
            var bas = g.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Head);
            var yuzOn = (bas.position + Vector3.up * 0.06f);
            var bakis = k.bacak == NpcBeden.Bacak.Kivran ? Vector3.up : g.transform.forward;
            kam.fieldOfView = 26;
            kam.transform.position = yuzOn + bakis * 0.95f + Vector3.up * (k.bacak == NpcBeden.Bacak.Kivran ? 0.1f : 0.04f) + g.transform.right * 0.15f;
            if (k.bacak == NpcBeden.Bacak.Kivran) kam.transform.position = yuzOn + Vector3.up * 0.85f + g.transform.forward * 0.35f;
            kam.transform.LookAt(yuzOn);
            // yakın planda gözler kameraya
            foreach (var (g2, k2) in npcler) Oturt(g2, k2.rol, k2.i1, k2.i2, k2.g2, k2.kol, k2.bacak, g2 == g ? 0.4f : 0f, k2.tarama);
            Yaz(Cek(kam, 900, 900), $"{sira++:00}_yakin_{k.ad}.png");
            // tam boy
            kam.fieldOfView = 40;
            kam.transform.position = g.transform.position + g.transform.forward * 3.2f + Vector3.up * 1.2f; kam.transform.LookAt(g.transform.position + Vector3.up * 0.85f);
            Yaz(Cek(kam, 640, 900), $"{sira - 1:00}_boy_{k.ad}.png");
        }
        // ---- ifade katalogları: 18 ifade, bir kadın bir erkek yüz ----
        foreach (var (g, k) in npcler) g.SetActive(false);
        if (cocuk) cocuk.SetActive(false);
        foreach (var avatar in new[] { "Female_Adult_04", "Male_Adult_09" })
        {
            var p = NpcKurucu.SivilSablonu(avatar, Sivil.Tip.Donar, 400 + avatar.Length);
            var g = (GameObject)PrefabUtility.InstantiatePrefab(p); g.transform.position = Vector3.zero; g.transform.rotation = Quaternion.Euler(0, 180, 0);
            var bas = g.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Head);
            var degerler = (Yuz.Ifade[])System.Enum.GetValues(typeof(Yuz.Ifade));
            int hucre = 300, sutun = 6, satir = Mathf.CeilToInt(degerler.Length / (float)sutun);
            var tuval = new Texture2D(hucre * sutun, hucre * satir, TextureFormat.RGB24, false);
            for (int i = 0; i < degerler.Length; i++)
            {
                var yuz = g.GetComponent<Yuz>(); yuz.Hazirla();
                // önce nötre dön, sonra ifadeye gir
                Oturt(g, Sivil.Rol.Bekle, Yuz.Ifade.Notr, Yuz.Ifade.Notr, 0f, NpcBeden.Kol.Yok, NpcBeden.Bacak.Ayakta, 1.2f);
                if (degerler[i] == Yuz.Ifade.Irkilme) { yuz.Tepki(Yuz.Ifade.Irkilme, 1f, 2f); Oturt(g, Sivil.Rol.Bekle, Yuz.Ifade.Notr, Yuz.Ifade.Notr, 0f, NpcBeden.Kol.Yok, NpcBeden.Bacak.Ayakta, 0.15f); }
                else Oturt(g, Sivil.Rol.Bekle, degerler[i], Yuz.Ifade.Notr, 0f, NpcBeden.Kol.Yok, NpcBeden.Bacak.Ayakta, 2.2f);
                var yuzOn = bas.position + Vector3.up * 0.05f;
                kam.fieldOfView = 24; kam.transform.position = yuzOn + g.transform.forward * 0.8f; kam.transform.LookAt(yuzOn);
                var t = Cek(kam, hucre, hucre);
                tuval.SetPixels(i % sutun * hucre, (satir - 1 - i / sutun) * hucre, hucre, hucre, t.GetPixels()); Object.DestroyImmediate(t);
                Debug.Log("VITRIN ifade " + degerler[i]);
            }
            tuval.Apply(); Yaz(tuval, $"ifadeler_{(avatar.Contains("Female") ? "kadin" : "erkek")}.png");
            Object.DestroyImmediate(g);
        }
        foreach (var (g, k) in npcler) g.SetActive(true);
        if (cocuk) cocuk.SetActive(true);
        foreach (var (g, k) in npcler) Oturt(g, k.rol, k.i1, k.i2, k.g2, k.kol, k.bacak, 0.3f);

        // ---- gece görüşü: güneş yok, kameradan kızılötesi aydınlatıcı, yeşil fosfor ----
        gunes.enabled = false;
        gok.skyType.Override(0);
        poz.fixedExposure.Override(4.5f);
        var ir = new GameObject("IR").AddComponent<Light>(); ir.gameObject.AddComponent<HDAdditionalLightData>(); ir.transform.SetParent(kam.transform, false);
        ir.type = LightType.Spot; ir.lightUnit = LightUnit.Lumen; ir.intensity = 2500; ir.spotAngle = 80; ir.range = 25; ir.shadows = LightShadows.None;
        var bs = profil.Add<BodycamSikistirma>(true);
        bs.yogunluk.Override(1f); bs.gece.Override(1f); bs.geceBeyaz.Override(0f); bs.lens.Override(0f); bs.bloklanma.Override(0f); bs.renkKaymasi.Override(0f); bs.keskinlik.Override(0.3f); bs.parazit.Override(0.3f);
        kam.fieldOfView = 55; kam.transform.position = new Vector3(-2.2f, 1.6f, -3.4f); kam.transform.LookAt(new Vector3(-2.6f, 1.0f, 0));
        Yaz(Cek(kam, 1280, 720), "gece_genel.png");
        var b3 = npcler[3].g.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Head).position;
        kam.fieldOfView = 40; kam.transform.position = b3 + Vector3.back * 1.6f + Vector3.up * 0.1f; kam.transform.LookAt(b3 + Vector3.down * 0.15f);
        Yaz(Cek(kam, 1280, 720), "gece_yakin.png");
        foreach (var gr in graflar.Values) if (gr.IsValid()) gr.Destroy();
        graflar.Clear();
        Debug.Log("TAMAM npc vitrin " + Path.GetFullPath(KL));
    }

    static Texture2D Cek(Camera kam, int w, int h, int tekrar = 12)
    {
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        kam.targetTexture = rt;
        for (int i = 0; i < tekrar; i++) kam.Render();
        RenderTexture.active = rt;
        var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
        kam.targetTexture = null; RenderTexture.active = null; Object.DestroyImmediate(rt);
        return t;
    }

    static void Yaz(Texture2D t, string ad) { File.WriteAllBytes(Path.Combine(KL, ad), t.EncodeToPNG()); Object.DestroyImmediate(t); Debug.Log("VITRIN " + ad); }
}
