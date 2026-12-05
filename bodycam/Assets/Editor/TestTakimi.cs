using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.AI;
using UnityEngine.Rendering.HighDefinition;

// Statik test takımı (iki harita): yol ağı, doğma noktaları, silah kurulumu, sesler, malzemeler, eksik betikler, ışık bütçesi.
// Sonuç Logs/test_statik.md (✓ geçti, ✗ kaldı, ! uyarı).
public static class TestTakimi
{
    static StringBuilder r; static int gecti, kaldi, uyari;
    static void Sonuc(bool ok, string ad, string ayrinti = "", bool sadeceUyari = false)
    {
        string isaret = ok ? "✓" : (sadeceUyari ? "!" : "✗");
        if (ok) gecti++; else if (sadeceUyari) uyari++; else kaldi++;
        r.AppendLine($"- {isaret} **{ad}**{(string.IsNullOrEmpty(ayrinti) ? "" : " — " + ayrinti)}");
        Debug.Log($"TEST {isaret} {ad} {ayrinti}");
    }

    public static void Calis()
    {
        r = new StringBuilder(); gecti = kaldi = uyari = 0;
        r.AppendLine("# Statik test raporu").AppendLine().AppendLine($"Tarih: {System.DateTime.Now:yyyy-MM-dd HH:mm}").AppendLine();
        foreach (var (h, yol, ad) in new[] { (0, "Assets/Bodycam/Scenes/Oyun.unity", "Metro İnşaatı"), (1, MetroKurucu.SAHNE2, "Metro İstasyonu") })
        {
            r.AppendLine($"## {ad}").AppendLine();
            if (!File.Exists(yol)) { Sonuc(false, "Sahne var", yol); continue; }
            EditorSceneManager.OpenScene(yol, OpenSceneMode.Single);
            HaritaTest(yol);
            r.AppendLine();
        }
        r.Insert(0, $"Özet: {gecti} geçti, {kaldi} kaldı, {uyari} uyarı\n\n");
        File.WriteAllText("Logs/test_statik.md", r.ToString());
        Debug.Log($"TAMAM test statik geçti={gecti} kaldı={kaldi} uyarı={uyari}");
    }

    static void HaritaTest(string sahneYolu)
    {
        // 1) pişmiş ışık verisi
        string ld = Path.Combine(Path.GetDirectoryName(sahneYolu), Path.GetFileNameWithoutExtension(sahneYolu), "LightingData.asset");
        Sonuc(File.Exists(ld), "Pişmiş dolaylı ışık (APV) verisi", File.Exists(ld) ? "" : "yok — derlemeden önce KurVePisir çalıştırılmalı");

        // 2) yol ağı: bütün bot rotaları uçtan uca
        var y = Object.FindFirstObjectByType<NavMeshYukle>();
        if (!y || !y.veri) Sonuc(false, "Yol ağı (NavMesh) verisi");
        else
        {
            NavMesh.RemoveAllNavMeshData(); NavMesh.AddNavMeshData(y.veri);
            int rota = 0, eksik = 0; var eksikler = new List<string>();
            foreach (var bot in Object.FindObjectsByType<Bot>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (bot.rota == null || bot.rota.Length == 0) continue; rota++;
                NavMesh.SamplePosition(bot.transform.position, out var hb, 3f, ~0); var onceki = hb.position; var p = new NavMeshPath();
                foreach (var w in bot.rota)
                {
                    bool ok = NavMesh.SamplePosition(w, out var hw, 2f, ~0);
                    NavMesh.CalculatePath(onceki, ok ? hw.position : w, ~0, p);
                    if (!ok || p.status != NavMeshPathStatus.PathComplete) { eksik++; eksikler.Add($"{bot.name}→{w:F0}"); }
                    else onceki = hw.position;
                }
            }
            Sonuc(eksik == 0, "Bot rotaları uçtan uca yürünebilir", $"{rota} rota" + (eksik > 0 ? $", eksik: {string.Join(", ", eksikler.Take(6))}" : ""));
        }

        // 3) doğma noktaları boş mu (eşyanın içinde doğma yok)
        var mac = Object.FindFirstObjectByType<TakimMaci>();
        if (!mac) Sonuc(false, "Maç yöneticisi");
        else
        {
            var dolu = new List<string>();
            foreach (var (dizi, t) in new[] { (mac.dogma0, 0), (mac.dogma1, 1) })
                foreach (var p in dizi ?? new Vector3[0])
                {
                    var c = Physics.OverlapCapsule(p + Vector3.up * 0.4f, p + Vector3.up * 1.5f, 0.3f, ~0, QueryTriggerInteraction.Ignore)
                        .Where(x => !x.GetComponentInParent<Asker>() && !x.GetComponentInParent<OyuncuHedef>() && !x.GetComponentInParent<CharacterController>()).ToArray();
                    if (c.Length > 0) dolu.Add($"T{t} {p:F1} ({c[0].name})");
                    if (!NavMesh.SamplePosition(p, out _, 1f, ~0)) dolu.Add($"T{t} {p:F1} (yol ağı dışında)");
                }
            Sonuc(dolu.Count == 0, "Doğma noktaları boş ve yol ağında", dolu.Count > 0 ? string.Join("; ", dolu) : $"{(mac.dogma0?.Length ?? 0) + (mac.dogma1?.Length ?? 0)} nokta");
        }

        // 3b) raunt kipleri: bomba bölgeleri, rehine noktaları, kurtarma bölgesi iki doğmadan da yürünebilir; şablonlar kurulu
        if (mac && y && y.veri)
        {
            var sorun = new List<string>();
            if (mac.bombaBolge == null || mac.bombaBolge.Length < 2) sorun.Add("bomba bölgesi < 2");
            if (mac.rehineNokta == null || mac.rehineNokta.Length == 0) sorun.Add("rehine noktası yok");
            if (!mac.bomba) sorun.Add("bomba nesnesi yok");
            if (!mac.rehineSablon || !mac.rehineSablon.GetComponent<Rehine>()) sorun.Add("rehine şablonu yok");
            var p = new NavMeshPath();
            bool Yol(Vector3 a, Vector3 b)
            {
                if (!NavMesh.SamplePosition(a, out var ha, 2f, ~0) || !NavMesh.SamplePosition(b, out var hb, 2f, ~0)) return false;
                return NavMesh.CalculatePath(ha.position, hb.position, ~0, p) && p.status == NavMeshPathStatus.PathComplete;
            }
            var hedefler = new List<(string ad, Vector3 p)>();
            for (int i = 0; i < (mac.bombaBolge?.Length ?? 0); i++) hedefler.Add(($"bölge {(i == 0 ? "A" : "B")}", mac.bombaBolge[i]));
            for (int i = 0; i < (mac.rehineNokta?.Length ?? 0); i++) hedefler.Add(($"rehine {i}", mac.rehineNokta[i]));
            hedefler.Add(("kurtarma", mac.kurtarmaMerkez));
            float uzun0 = 0, uzun1 = 0;
            foreach (var (ad, hp) in hedefler)
            {
                if (!NavMesh.SamplePosition(hp, out _, 1.2f, ~0)) { sorun.Add($"{ad} {hp:F1} yol ağı dışında"); continue; }
                foreach (var (t, d) in new[] { (0, mac.dogma0[0]), (1, mac.dogma1[0]) })
                    if (!Yol(d, hp)) sorun.Add($"{ad}: T{t} doğmadan yol yok");
                    else { float L = 0; for (int k = 1; k < p.corners.Length; k++) L += Vector3.Distance(p.corners[k - 1], p.corners[k]); if (ad.StartsWith("bölge")) { if (t == 0) uzun0 += L; else uzun1 += L; } }
            }
            Sonuc(sorun.Count == 0, "Raunt hedefleri (bölgeler, rehine, kurtarma) yürünebilir", sorun.Count > 0 ? string.Join("; ", sorun.Take(6)) : $"bölgelere ortalama yol: savunan ÖH {uzun0 / 2:F0} m, saldıran SG {uzun1 / 2:F0} m");
            var kapilar = Object.FindObjectsByType<Kapi>(FindObjectsSortMode.None);
            Sonuc(kapilar.All(k => k.kanat), "Kapılar kurulu", $"{kapilar.Length} kapı", true);
            var fl = Object.FindFirstObjectByType<Firlatma>();
            Sonuc(fl && fl.sablonlar != null && fl.sablonlar.Length == 3 && fl.sablonlar.All(x => x), "Fırlatılabilir modelleri (flaş, sis, el bombası)");
            var es = Object.FindFirstObjectByType<OyunSes>();
            var eksikTaktik = new List<string>();
            if (es) { if (!es.patlama) eksikTaktik.Add("patlama"); if (!es.flas) eksikTaktik.Add("flaş"); if (!es.sisTislama) eksikTaktik.Add("sis"); if (!es.bombaBip) eksikTaktik.Add("bomba bip"); if (es.kapiTekme == null || es.kapiTekme.Length == 0) eksikTaktik.Add("kapı tekmesi"); if (!es.isabetTik) eksikTaktik.Add("isabet tıkı"); }
            Sonuc(es && eksikTaktik.Count == 0, "Taktik sesler atanmış", eksikTaktik.Count > 0 ? "eksik: " + string.Join(", ", eksikTaktik) : "");
            var tz = Object.FindFirstObjectByType<Telsiz>();
            Sonuc(tz && tz.sesler != null && tz.sesler.Length >= 40, "Telsiz seslenmeleri", tz && tz.sesler != null ? $"{tz.sesler.Length} kayıt" : "yok");
            var gv = Object.FindObjectsByType<PolisGovde>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Sonuc(gv.Length == 2 && gv.All(g => g.golge && g.bekleme && g.yuru), "Oyuncu gövdesi (iki takım + gölge)", $"{gv.Length} gövde");
            Sonuc(Object.FindFirstObjectByType<IsabetGostergesi>(), "İsabet göstergesi");
        }

        // 4) silahlar
        var yon = Object.FindFirstObjectByType<SilahYonetici>();
        if (!yon || yon.silahlar == null) Sonuc(false, "Silah yöneticisi");
        else
        {
            Sonuc(yon.silahlar.Length == 5 && yon.silahlar.All(x => x), "Beş silah kurulu", string.Join(", ", yon.silahlar.Where(x => x).Select(x => x.ad)));
            foreach (var s in yon.silahlar.Where(x => x))
            {
                var sorun = new List<string>();
                if (!s.anim || HazirSilah.Klip(s.anim, s.kBekle) == null) sorun.Add("bekleme klibi yok");
                if (!s.yakin && (s.atisSesleri == null || s.atisSesleri.Length == 0)) sorun.Add("atış sesi yok");
                if (!s.yakin && !s.tekTekDoldur && (!s.sesCikar || !s.sesTak)) sorun.Add("şarjör sesleri yok");
                if (!s.yakin && HazirSilah.Klip(s.anim, s.kAtes) == null) sorun.Add("ateş klibi yok");
                if (s.yakin && (s.yakinKlipleri == null || s.yakinKlipleri.Length == 0)) sorun.Add("savurma klipleri yok");
                if (s.ad == "Tufek" && !s.GetComponentsInChildren<Transform>(true).Any(t => t.name == "NisangahIsareti")) sorun.Add("nişangâh işareti yok");
                Sonuc(sorun.Count == 0, $"Silah: {s.ad}", sorun.Count > 0 ? string.Join(", ", sorun) : $"şarjör {s.sarjorKapasite}, aralık {s.atisAraligi:F2} sn");
            }
        }

        // 5) sesler
        var ses = Object.FindFirstObjectByType<OyunSes>();
        if (!ses) Sonuc(false, "Ses yöneticisi");
        else
        {
            var eksik = new List<string>();
            if (ses.adimBeton == null || ses.adimBeton.Length == 0) eksik.Add("beton adım");
            if (!ses.ortam) eksik.Add("ortam");
            if (!ses.nefes) eksik.Add("nefes");
            if (!ses.kovan) eksik.Add("kovan");
            if (ses.kuyruk == null || ses.kuyruk.Length == 0) eksik.Add("atış kuyruğu");
            Sonuc(eksik.Count == 0, "Sesler atanmış", eksik.Count > 0 ? "eksik: " + string.Join(", ", eksik) : "");
        }

        // 6) malzemeler: HDRP'de çalışmayan (pembe) yok
        var pembe = new HashSet<string>();
        foreach (var rd in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            foreach (var m in rd.sharedMaterials)
                if (m && (!m.shader || !m.shader.isSupported || m.shader.name.Contains("InternalErrorShader") || m.shader.name.StartsWith("Standard") || m.shader.name.StartsWith("Universal") || m.shader.name.StartsWith("MM_")))
                    pembe.Add(m.name + " (" + (m.shader ? m.shader.name : "yok") + ")");
        Sonuc(pembe.Count == 0, "Bütün malzemeler HDRP'de çalışıyor", pembe.Count > 0 ? string.Join(", ", pembe.Take(6)) : "");

        // 7) eksik betikler
        int eksikBetik = 0; foreach (var g in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None)) eksikBetik += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(g);
        Sonuc(eksikBetik == 0, "Eksik betik yok", eksikBetik > 0 ? eksikBetik + " eksik" : "");

        // 8) ışık bütçesi (Mac performansı): gölgeli nokta ışığı yok, gölgeli spot ≤ 22
        var isiklar = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        int golgeliNokta = isiklar.Count(l => l.type == LightType.Point && l.shadows != LightShadows.None);
        int golgeliSpot = isiklar.Count(l => l.type == LightType.Spot && l.shadows != LightShadows.None && l.enabled);
        Sonuc(golgeliNokta == 0, "Gölgeli nokta ışığı yok (her biri 6 gölge haritası)", $"{golgeliNokta}");
        Sonuc(golgeliSpot <= 22, "Gölgeli spot ışık bütçesi (≤22)", $"{golgeliSpot} / toplam ışık {isiklar.Length}", golgeliSpot <= 30);
        int prob = Object.FindObjectsByType<HDAdditionalReflectionData>(FindObjectsSortMode.None).Length;
        Sonuc(prob <= 4, "Yansıma probu sayısı (≤4)", prob.ToString(), true);

        // 9) arayüz bileşenleri
        Sonuc(Object.FindFirstObjectByType<OyunMenu>(), "Oyun menüsü");
        Sonuc(Object.FindFirstObjectByType<OtoTest>(), "Otomatik test bileşeni");
        int tris = 0; foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)) if (mf.sharedMesh) for (int k = 0; k < mf.sharedMesh.subMeshCount; k++) tris += (int)(mf.sharedMesh.GetIndexCount(k) / 3);
        Sonuc(tris < 6_000_000, "Sahne üçgen sayısı (<6 M)", $"{tris / 1000} bin", true);
    }
}
