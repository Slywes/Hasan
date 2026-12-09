using System.IO;
using UnityEngine;

/// <summary>
/// Oynatma testi (editör oyun modu, PlayerPrefs "prologtest"=1): HUD olaylarını sırayla tetikler, her birinde
/// kamera görüntüsü + VantaHUD çizimini Logs/prologtest/*.png olarak kaydeder, sonra editörü kapatır.
/// </summary>
public class PrologTest : MonoBehaviour
{
    public static bool Calisiyor;
    float t; int adim; string klasor = "Logs/prologtest";
    bool bakisModu = System.Environment.GetEnvironmentVariable("PROLOG_BAKIS") == "1";
    bool silahModu = System.Environment.GetEnvironmentVariable("PROLOG_BAKIS") == "2";   // yalnız silah: kalça + nişan kareleri (hızlı)
    bool parcaModu = System.Environment.GetEnvironmentVariable("PROLOG_PARCA") == "1";   // parçalanma gösterisi: kol, bacak, kafa (pompalı yakın) → Logs/parcala/*.png   // yalnız köy bakışları, sahne açılır açılmaz (lavapipe belleği zamanla şişiyor)
    OyuncuCan can; SilahYonetici yon;

    void Awake()
    {
        if (PlayerPrefs.GetInt("prologtest", 0) != 1) { enabled = false; return; }
        PlayerPrefs.DeleteKey("prologtest"); PlayerPrefs.Save(); Calisiyor = true;
        Directory.CreateDirectory(klasor); Time.maximumDeltaTime = 0.2f; Time.captureFramerate = 20;   // sabit adım: yavaş yazılımsal GPU’da süreli HUD öğeleri (altyazı, ipucu, kayıt) kare alınmadan bitmesin
        Debug.Log("PROLOGTEST basladi");
    }

    void Start() { can = FindFirstObjectByType<OyuncuCan>(); yon = FindFirstObjectByType<SilahYonetici>(); }

    void Update()
    {
        t += Time.deltaTime;   // oyun zamanı (sabit adım): HUD süreleriyle aynı saat
        (float zaman, System.Action is_)[] plan =
        {
            (2.0f, () => VantaGorev.Ekle("ekip", "Yardım ekibini bul", "Cami avlusu · Dr. Bianchi")),
            (3.0f, () => Cek("1_yeni_hedef")),
            (3.2f, () => SilahTani()),
            (5.0f, () => { var s = yon ? yon.Aktif : null; if (s) s.mermi = Mathf.Max(0, s.mermi - 4); }),
            (5.4f, () => Cek("2_mermi")),
            (7.0f, () => { if (can) { can.Hasar(50f, can.transform.position + can.transform.forward * 10f); can.Hasar(50f, can.transform.position + can.transform.forward * 10f); } }),
            (7.25f, () => Cek("3_hasar_plaka")),
            (9.0f, () => { if (yon) yon.Sec(1); }),
            (9.7f, () => Cek("4_silah_karti")),
            (10.4f, () => { VantaKayit.Kaydet("PROLOG", "Test", 1); VantaHUD.Ipucu("F", "Kapıyı yavaşça aç", 3f); VantaHUD.Altyazi("PİLOT", "Kal'at Sefid'e iki dakika. Rüzgâr sertleşiyor.", 3f, true); }),
            (11.3f, () => Cek("4b_kayit_ipucu_telsiz")),
            (12.0f, () => { if (can) can.can = 22f; }),
            (12.6f, () => Cek("5_dusuk_can")),
            (14.0f, () => { if (can) can.can = 90f; VantaGorev.Tamamla("ekip"); VantaGorev.Ekle("bodrum", "Bodrumu ara", "Avlunun altı"); VantaGorev.Kisi("Dr. Bianchi", VantaGorev.Durum.Kurtarildi); VantaGorev.Kisi("Milis lideri", VantaGorev.Durum.Tutuklandi); }),
            (14.8f, () => Cek("6_hedef_tamam")),
            (17.0f, () => { if (OyunMenu.Ornek) OyunMenu.Ornek.Duraklat(); }),
            (17.6f, () => Cek("7_durak_gorevler")),
            (18.2f, () => { if (OyunMenu.Ornek) OyunMenu.Ornek.SendMessage("Devam", SendMessageOptions.DontRequireReceiver); }),
            (18.6f, () => Bak("8_pazar_milis", 39f, -4f, 44f, 13.5f)),
            (19.2f, () => Bak("9_marcus", 72f, -40f, 78.6f, -50.5f)),
            (19.8f, () => Bak("10_bodrum_ekip", 68.6f, 18.6f, 64.9f, 16.2f, true)),
            (20.4f, () => Bak("11_konvoy", 30f, 12f, 17.5f, 20.6f)),
            (21.0f, () => Bak("12_sokak_koylu", 52f, 16f, 58.5f, 22.5f)),
            (21.6f, () => Bitir()),
        };
        if (parcaModu) { ParcaGosteri(); return; }
        if (silahModu) plan = new (float, System.Action)[] {
            (6.0f, () => Cek("20_kalca")),
            (6.5f, () => { var s = yon ? yon.Aktif : null; if (s) s.NisanAyarla(1f); Tuslar.TestNisan = true; }), (8.3f, () => Cek("21_nisan")), (9.2f, () => Bitir()) };
        else if (bakisModu) plan = new (float, System.Action)[] {
            (6.0f, () => Bak("13_meydan", 40f, -9f, 42f, 15f)), (7.0f, () => Bak("8_pazar_milis", 39f, -4f, 44f, 13.5f)),
            (8.0f, () => Bak("12_sokak_koylu", 52f, 16f, 58.5f, 22.5f)), (9.0f, () => Bak("14_avlu", 67f, 25.8f, 80f, 23.5f)),
            (10.0f, () => Bak("10_bodrum_ekip", 68.6f, 18.6f, 64.9f, 16.2f, true)), (11.0f, () => Bak("11_konvoy", 30f, 12f, 17.5f, 20.6f)),
            (12.0f, () => Bak("9_marcus", 72f, -40f, 78.6f, -50.5f)),
            (12.5f, () => { var s = yon ? yon.Aktif : null; if (s) s.NisanAyarla(1f); Tuslar.TestNisan = true; }), (13.5f, () => Cek("15_nisan_cami")), (14.5f, () => Bitir()) };   // nişan alırken holografik cam
        while (adim < plan.Length && t >= plan[adim].zaman) { var p = plan[adim]; adim++; try { p.is_(); } catch (System.Exception e) { Debug.LogError("PROLOGTEST HATA " + e); } }
    }

    /// <summary>Görünüm modeli teşhisi: aktif silah kameraya göre nerede, hangi katmanda, çizicileri açık mı, kamera görüyor mu.</summary>
    void SilahTani()
    {
        var k = Camera.main; var s = yon ? yon.Aktif : FindFirstObjectByType<HazirSilah>();
        if (!k || !s) { Debug.Log($"PROLOGTEST silah tanı: kamera={(k ? k.name : "yok")} silah={(s ? s.name : "yok")}"); return; }
        var yerel = k.transform.InverseTransformPoint(s.transform.position);
        var rs = s.GetComponentsInChildren<Renderer>(true);
        int acik = 0; foreach (var r in rs) if (r.enabled && r.gameObject.activeInHierarchy) acik++;
        var b = rs.Length > 0 ? rs[0].bounds : new Bounds(); foreach (var r in rs) b.Encapsulate(r.bounds);
        var vp = k.WorldToViewportPoint(b.center);
        Debug.Log($"PROLOGTEST silah tanı: {s.name} aktif={s.gameObject.activeInHierarchy} yerel={yerel:F3} katman={s.gameObject.layer} kameraMaske={k.cullingMask} gorus={vp:F2} sinir={b.size:F2} cizici={acik}/{rs.Length} nisan={s.nisan:F2} yakin={k.nearClipPlane} ust={s.transform.parent?.name}");
    }

    void Cek(string ad)
    {
        var k = Camera.main; if (!k) { Debug.LogError("PROLOGTEST HATA kamera yok"); return; }
        int w = 1280, h = 720;
        var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
        var eski = k.targetTexture; k.targetTexture = rt; k.Render(); k.targetTexture = eski;
        var on = RenderTexture.active; RenderTexture.active = rt;
        if (VantaHUD.Ornek) { GL.PushMatrix(); GL.LoadPixelMatrix(0, w, h, 0); VantaHUD.Ornek.Ciz(w, h); GL.PopMatrix(); }
        var tx = new Texture2D(w, h, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, w, h), 0, 0); tx.Apply();
        RenderTexture.active = on; RenderTexture.ReleaseTemporary(rt);
        File.WriteAllBytes(Path.Combine(klasor, ad + ".png"), tx.EncodeToPNG()); Destroy(tx);
        Debug.Log("PROLOGTEST kare " + ad);
        if (ad.Contains("nisan")) NisanTani(k);
    }

    /// <summary>Nişan karesinde ekranın ortasını kaplayan çiziciler + nişangâh gövdesi gizleme durumu (teşhis).</summary>
    void NisanTani(Camera k)
    {
        var s = yon ? yon.Aktif : null;
        if (s) { var gm = s.govdeR ? s.govdeR.sharedMaterials : null; Debug.Log($"PROLOGTANI silah={s.name} nisan={s.NisanOran:F2} govdeAlt={s.govdeAlt} govdeR={(s.govdeR ? s.govdeR.name : "-")} gizliMat={(s.gizliMat ? s.gizliMat.name : "-")} altMat={(gm != null && s.govdeAlt >= 0 && s.govdeAlt < gm.Length && gm[s.govdeAlt] ? gm[s.govdeAlt].name : "-")} malzemeSay={(gm != null ? gm.Length : 0)}"); }
        foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
            var b = r.bounds; if ((b.center - k.transform.position).magnitude > 1.5f) continue;   // yalnız göze yakın (görüş modeli)
            bool orta = false; var c = b.center; var e = b.extents;
            float x0 = 2, x1 = -1, y0 = 2, y1 = -1; bool onde = false;
            for (int i = 0; i < 8; i++)
            {
                var p = c + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z);
                var v = k.WorldToViewportPoint(p); if (v.z > 0) onde = true;
                x0 = Mathf.Min(x0, v.x); x1 = Mathf.Max(x1, v.x); y0 = Mathf.Min(y0, v.y); y1 = Mathf.Max(y1, v.y);
            }
            orta = onde && x0 < 0.5f && x1 > 0.5f && y0 < 0.5f && y1 > 0.5f;
            var mats = string.Join(",", System.Array.ConvertAll(r.sharedMaterials, m => m ? m.name : "null"));
            Debug.Log($"PROLOGTANI çizici {r.name} ({r.GetType().Name}) orta={orta} katman={r.gameObject.layer} ust={(r.transform.parent ? r.transform.parent.name : "-")} malzeme=[{mats}]");
        }
    }

    /// <summary>Sahne denetimi: verilen noktadan hedefe bakan geçici kamerayla kare (HUD yok).</summary>
    void Bak(string ad, float x, float z, float hx, float hz, bool bodrum = false)
    {
        float Y(float px, float pz, float ust) => Physics.Raycast(new Vector3(px, ust, pz), Vector3.down, out var h, 400f, ~0, QueryTriggerInteraction.Ignore) ? h.point.y : 0f;
        // kamera ayağı: çatıya değil araziye bassın (avlu karesi çatıdan çekiliyordu)
        float YerY(float px, float pz, float ust)
        {
            if (bodrum) return Y(px, pz, ust);
            foreach (var hh in Physics.RaycastAll(new Vector3(px, ust, pz), Vector3.down, 400f, ~0, QueryTriggerInteraction.Ignore)) if (hh.collider.name.Contains("Arazi")) return hh.point.y;
            return Y(px, pz, ust);
        }
        float ust = 90f;
        if (bodrum) { var bz = System.Array.Find(FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None), r => r.name.StartsWith("BodrumZemin")); ust = bz ? bz.bounds.max.y + 1.2f : -2f; }
        // ana kamerayı geçici olarak taşı (ikinci HDRP kamerası lavapipe'ta ayrı geçmiş tamponları istiyor: bellek yetmeyince siyah çiziyordu)
        var k = Camera.main; if (!k) { Debug.LogError("PROLOGTEST HATA kamera yok"); return; }
        var t0 = k.transform; var ebeveyn = t0.parent; var yerelP = t0.localPosition; var yerelR = t0.localRotation; float fov = k.fieldOfView;
        var p = new Vector3(x, YerY(x, z, ust) + 1.7f, z); var hdf = new Vector3(hx, Y(hx, hz, ust) + 1.1f, hz);
        var elde = System.Array.FindAll(t0.GetComponentsInChildren<Renderer>(), r => r.enabled); foreach (var r in elde) r.enabled = false;   // bakış karesinde eldeki silah görünmesin
        t0.SetParent(null, true); t0.SetPositionAndRotation(p, Quaternion.LookRotation(hdf - p)); k.fieldOfView = 55f;
        int w = 1280, h2 = 720; var rt = RenderTexture.GetTemporary(w, h2, 24, RenderTextureFormat.ARGB32);
        var eski = k.targetTexture; k.targetTexture = rt; for (int i = 0; i < 16; i++) k.Render(); k.targetTexture = eski;   // pozlama ve geçici birikim otursun
        var on = RenderTexture.active; RenderTexture.active = rt;
        var tx = new Texture2D(w, h2, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, w, h2), 0, 0); tx.Apply();
        RenderTexture.active = on; RenderTexture.ReleaseTemporary(rt);
        t0.SetParent(ebeveyn, false); t0.localPosition = yerelP; t0.localRotation = yerelR; k.fieldOfView = fov; foreach (var r in elde) if (r) r.enabled = true;
        File.WriteAllBytes(Path.Combine(klasor, ad + ".png"), tx.EncodeToPNG()); Destroy(tx);
        Debug.Log("PROLOGTEST bakis " + ad);
    }

    // ---- parçalanma gösterisi: açık alanda bir milis, oyuncu kamerası 3,5 m önünde; 1,5 sn'de sol kol, 3 sn'de sağ bacak, 4,5 sn'de kafa (pompalı, 2 m)
    Asker gAsker; int gKare; float gT; bool gHazir;
    void ParcaGosteri()
    {
        var k = Camera.main; if (!k) return;
        if (!gHazir)
        {
            if (t < 5f) return;   // sahne ve gölgelendiriciler otursun
            gHazir = true; Directory.CreateDirectory("Logs/parcala");
            foreach (var a in FindObjectsByType<Asker>(FindObjectsSortMode.None)) if (a.takim != 0 && !a.Olu) { gAsker = a; break; }
            if (!gAsker) { Debug.LogError("PROLOGTEST HATA gösteri için milis yok"); Bitir(); return; }
            var b = gAsker.GetComponent<Bot>(); if (b) b.enabled = false; var ag = gAsker.GetComponent<UnityEngine.AI.NavMeshAgent>(); if (ag) ag.enabled = false;
            // oyuncuyu açık alana koy, milisi 2,5 m önüne (FPS bakışı, oyundaki gibi); yanına güçlü ışık
            var oyuncu = FindFirstObjectByType<BodycamKontrol>();
            var merkez = new Vector3(36f, 0f, 0f); if (Physics.Raycast(merkez + Vector3.up * 50f, Vector3.down, out var h, 100f)) merkez = h.point;
            if (oyuncu)
            {
                var cc = oyuncu.GetComponent<CharacterController>(); if (cc) cc.enabled = false;
                oyuncu.transform.SetPositionAndRotation(merkez, Quaternion.identity);
                oyuncu.enabled = false;
            }
            var ileri = Vector3.forward; var hedefP = merkez + ileri * 2.5f; if (Physics.Raycast(hedefP + Vector3.up * 50f, Vector3.down, out var h2y, 100f)) hedefP = h2y.point;
            gAsker.transform.SetPositionAndRotation(hedefP, Quaternion.LookRotation(-ileri));
            k.transform.rotation = Quaternion.LookRotation((hedefP + Vector3.up * 1.0f) - k.transform.position);
            var isik = new GameObject("GosteriIsigi").AddComponent<Light>(); isik.gameObject.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>();
            isik.type = LightType.Point; isik.lightUnit = UnityEngine.Rendering.LightUnit.Lumen; isik.intensity = 9000f; isik.range = 12f; isik.color = new Color(1f, 0.92f, 0.82f);
            isik.transform.position = hedefP + new Vector3(-1.2f, 2.2f, -1.6f);
            Debug.Log("PROLOGTEST parca basladi " + gAsker.name);
        }
        gT += Time.deltaTime;
        var an = gAsker.GetComponentInChildren<Animator>();
        Vector3 yon = (gAsker.transform.position - k.transform.position).normalized;
        void Vur(HumanBodyBones kb, string ad)
        {
            var kemik = an ? an.GetBoneTransform(kb) : null; if (!kemik) { Debug.Log("PROLOGTEST parca kemik yok " + ad); return; }
            Balistik.SonTip = Balistik.Tip.Pompali; Balistik.SonMesafe = 2f;
            gAsker.Vur(40f, kemik.position, yon, 0); Debug.Log("PROLOGTEST parca vurus " + ad + " olu=" + gAsker.Olu);
        }
        if (gT >= 1.5f && gT - Time.deltaTime < 1.5f) Vur(HumanBodyBones.LeftLowerArm, "sol_kol");
        if (gT >= 3.0f && gT - Time.deltaTime < 3.0f) Vur(HumanBodyBones.RightUpperLeg, "sag_bacak");
        if (gT >= 4.5f && gT - Time.deltaTime < 4.5f) Vur(HumanBodyBones.Head, "kafa");
        // kare kaydı (oyuncu kamerası, HUD yok)
        int w = 640, h2 = 360; var rt = RenderTexture.GetTemporary(w, h2, 24, RenderTextureFormat.ARGB32);
        var eski = k.targetTexture; k.targetTexture = rt; k.Render(); k.targetTexture = eski;
        var on = RenderTexture.active; RenderTexture.active = rt;
        var tx = new Texture2D(w, h2, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, w, h2), 0, 0); tx.Apply();
        RenderTexture.active = on; RenderTexture.ReleaseTemporary(rt);
        File.WriteAllBytes($"Logs/parcala/k{gKare++:0000}.png", tx.EncodeToPNG()); Destroy(tx);
        if (gT > 7.5f) { Debug.Log("PROLOGTEST parca bitti kare=" + gKare); Bitir(); }
    }

    void Bitir()
    {
        Debug.Log("TAMAM PROLOGTEST");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.Exit(0);
#else
        Application.Quit();
#endif
    }
}
