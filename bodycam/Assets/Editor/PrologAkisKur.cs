using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

/// <summary>
/// Prolog oynanış kurulumu (PrologKurucu.Kur çağırır): yol ağı, Marcus (takip eden SWAT operatörü), milis grupları (pusuda),
/// genç köylü, bodrumdaki 4 yardım görevlisi, pazar yerindeki terk edilmiş araç, konvoy, replikler → PrologAkisi.
/// Koordinatlar: Blender köyü (x, y) → Unity (x, z); yükseklik ışınla zeminden bulunur.
/// </summary>
public static class PrologAkisKur
{
    [System.Serializable] class SozSatir { public string id, kim, ses, dosya, tr; public float sure; }
    [System.Serializable] class SozListe { public SozSatir[] l; }

    const string REPLIK = "Assets/Vanta/Ses/Prolog/Replik/", SES = "Assets/Vanta/Ses/Prolog/";

    /// <summary>Kurulumda yol ağı denetimi: oyuncunun izleyeceği noktalar arası yol tam mı (30 dk'lık oto oynanışı beklemeden kopuk geçidi gör).
    /// Ayrıca kapı kanadı kutularının konum/boyutlarını yazar.</summary>
    static void YolDenetimi(Vector3 bas, PrologAkisi akis, UnityEngine.AI.NavMeshData nav)
    {
        var ek = UnityEngine.AI.NavMesh.AddNavMeshData(nav);   // düzenleyicide sorgu için geçici bağla
        var noktalar = new (string, Vector3)[] { ("baslangic", bas), ("kapi", akis.kapiNokta), ("pazar", akis.pazarBakis), ("sokak", akis.sokakNokta), ("avlu", akis.avluNokta),
                                                  ("merdiven", akis.merdivenNokta), ("rehine", akis.rehineNokta), ("konvoy", akis.konvoyNokta), ("heli", akis.heliNokta) };
        for (int i = 0; i + 1 < noktalar.Length; i++)
        {
            var (a, pa) = noktalar[i]; var (b, pb) = noktalar[i + 1];
            bool sa = UnityEngine.AI.NavMesh.SamplePosition(pa, out var ha, 6f, ~0), sb = UnityEngine.AI.NavMesh.SamplePosition(pb, out var hb, 6f, ~0);
            if (!sa || !sb) { Debug.Log($"PROLOGYOL {a}→{b} nokta yolda değil ({sa},{sb})"); continue; }
            var yol = new UnityEngine.AI.NavMeshPath(); UnityEngine.AI.NavMesh.CalculatePath(ha.position, hb.position, ~0, yol);
            float uz = 0; for (int k = 1; k < yol.corners.Length; k++) uz += Vector3.Distance(yol.corners[k - 1], yol.corners[k]);
            var son = yol.corners.Length > 0 ? yol.corners[yol.corners.Length - 1] : Vector3.zero;
            Debug.Log($"PROLOGYOL {a}→{b} {yol.status} uzunluk={uz:F0} m düz={Vector3.Distance(ha.position, hb.position):F0} m köşe={yol.corners.Length} son={son:F1}");
        }
        foreach (var bc in Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None))
            if (bc.name == "KapiKutu") { var b = bc.bounds; Debug.Log($"PROLOGKAPI {bc.transform.parent.name} merkez={b.center:F1} boyut={b.size:F1}"); }
        UnityEngine.AI.NavMesh.RemoveNavMeshData(ek);
    }

    static Vector3 Zemin(float x, float z, float ust = 90f)
    {
        Physics.SyncTransforms();
        if (Physics.Raycast(new Vector3(x, ust, z), Vector3.down, out var h, 400f, ~0, QueryTriggerInteraction.Ignore)) return h.point;
        Debug.LogWarning($"PROLOGAKIS zemin yok {x},{z}"); return new Vector3(x, 0, z);
    }
    static float avluY;
    /// <summary>Bodrum noktası: ışın bodrum zemininin 1,2 m üstünden (tavanın altından) atılır; avlu kotu merdiven boşluğunda bodruma düşebiliyordu.</summary>
    static Vector3 Bodrum(float x, float z)
    {
        var zemin = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(r => r.name.StartsWith("BodrumZemin"));
        float ust = zemin ? zemin.bounds.max.y + 1.2f : avluY - 0.9f;
        return Zemin(x, z, ust);
    }

    public static PrologAkisi Kur(GameObject oy)
    {
        var kok = new GameObject("PrologOynanis").transform;
        avluY = Zemin(72f, 22f).y;
        if (!oy.GetComponent<OyuncuHedef>()) oy.AddComponent<OyuncuHedef>();
        // ---- yol ağı (köy + bodrum + konvoy yolu)
        TakimKur.AnimHazirla();
        // menteşeli kapılar yol ağında geçit sayılsın (kapalı kanat duvar gibi kesiyordu: bodrum odaları kopuk); oyunda kapıyı açarak geçilir
        var kapiCarp = Object.FindObjectsByType<Kapi>(FindObjectsSortMode.None).SelectMany(k => k.GetComponentsInChildren<Collider>()).Where(c => c.enabled).ToArray();
        foreach (var c in kapiCarp) c.enabled = false;
        var nav = TakimKur.NavMeshPisir(oy, new Bounds(new Vector3(22f, 10f, 3f), new Vector3(180f, 120f, 150f)), 0.42f, 1.92f);   // boy: oyuncu 1,8 + deri payı (2,05 sur kapısı kemerini kapatıyordu; alçak kirişlerin altı yine yol sayılmaz)   // oyuncu kapsülü 0,30 + deri payı: daha dar aralıkları yol sayma (kapı+tabure arası takılma)
        foreach (var c in kapiCarp) c.enabled = true;
        var klipler = TakimKur.AskerKlipleri();
        var sesler = new[] { "tufek_seri_0", "tufek_seri_1", "tufek_0" }.Select(n => AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Bodycam/Ses/Gercek/{n}.wav")).Where(c => c).ToArray();
        var alev = AssetDatabase.LoadAssetAtPath<Material>("Assets/Bodycam/Malzemeler/M_NamluAlevi.mat");
        var kovan = GameObject.Find("KovanSablon");

        Asker Milis(string ad, float x, float z, float bx, float bz, bool bodrum = false, bool aktif = true)
        {
            var p = bodrum ? Bodrum(x, z) : Zemin(x, z);
            var bak = new Vector3(bx, p.y + 1.4f, bz);
            float yaw = Mathf.Atan2(bx - x, bz - z) * Mathf.Rad2Deg;
            var g = TakimKur.Olustur("FSB", p, yaw, 1, ad); g.transform.SetParent(kok, true);
            TakimKur.SilahGizle(g, "FSB"); Asker.RagdollKur(g);
            var a = g.AddComponent<Asker>(); a.takim = 1; a.klipler = klipler; a.ad = ad;
            var (tf, nb) = TakimKur.Tufek("AKM", 0.88f); tf.SetParent(g.transform, true); a.silah = tf; a.namluBoyu = nb;
            var ag = g.AddComponent<NavMeshAgent>(); ag.radius = 0.32f; ag.height = 1.8f; ag.speed = 2.1f; ag.angularSpeed = 300; ag.acceleration = 8; ag.stoppingDistance = 0.4f; ag.enabled = false;
            var b = g.AddComponent<Bot>(); b.rota = new[] { p }; b.atisSesleri = sesler; b.alevMalzeme = alev; b.kovanOrnegi = kovan;
            b.tepki = 0.6f; b.cesur = false; b.hasar = 14f; b.pusu = true;
            b.gorev = Bot.Gorev.Tut; b.gorevNokta = p; b.bakisNokta = bak;
            g.SetActive(aktif);
            return a;
        }

        // ---- P-2 pazar yeri: terk edilmiş araç + arkasında iki silahlı (sur kapısına bakar)
        var arac = Arac("Assets/Fab/Vanta/arac/koruma_suv/koruma_suv.glb", "TerkEdilmisArac", new Vector3(44f, 0, 12.5f), 78f, kok, new Color(0.2f, 0.18f, 0.16f));   // yanmış, tozlu sivil araç (beyaz parlamasın)
        var pazar = new[] { Milis("Milis_Pazar0", 43.2f, 14.9f, 40f, -16f), Milis("Milis_Pazar1", 46.1f, 14.4f, 41f, -16f), Milis("Milis_Pazar2", 40.6f, 16.6f, 40f, -16f), Milis("Milis_Pazar3", 48.6f, 16.2f, 42f, -16f) };   // oyun testi: çatışmalar boştu (2 → 4)
        // ---- P-3 ara sokak: köylü (silahsız) + camiye bakan iki milis
        var sokak = new[] { Milis("Milis_Sokak0", 63.5f, 29.5f, 52f, 18f), Milis("Milis_Sokak1", 66.5f, 31.2f, 55f, 20f), Milis("Milis_Sokak2", 64.6f, 27.6f, 53f, 19f) };
        Sivil koylu = null;
        var avatarlar = NpcKurucu.Avatarlar();
        if (avatarlar.Length > 0)
        {
            var erkek = avatarlar.Where(x => !NpcKurucu.Kadin(x)).ToArray();
            var sab = NpcKurucu.SivilSablonu(erkek.Length > 0 ? erkek[0] : avatarlar[0], Sivil.Tip.Donar, 7);
            if (sab)
            {
                var g = (GameObject)PrefabUtility.InstantiatePrefab(sab); g.name = "GencKoylu"; g.transform.SetParent(kok, true);
                g.transform.SetPositionAndRotation(Zemin(58.5f, 22.5f), Quaternion.Euler(0, 230f, 0)); koylu = g.GetComponent<Sivil>();
            }
        }
        // ---- köy hayatı: pazar ve sokaklarda köylüler (çatışma başlayınca donar, kaçar ya da saklanır)
        int sivilSay = 0;
        if (avatarlar.Length > 1)
        {
            var koyYerler = new (float x, float z, float yaw, Sivil.Tip tip)[] {
                (44f, 2f, 200f, Sivil.Tip.Kacar), (36f, 8f, 120f, Sivil.Tip.Saklanir), (47f, 9f, 250f, Sivil.Tip.Donar), (33f, -6f, 80f, Sivil.Tip.Kacar),
                (52f, 18f, 300f, Sivil.Tip.Saklanir), (62f, 27f, 180f, Sivil.Tip.Kacar), (45f, -12f, 30f, Sivil.Tip.Donar), (30f, 14f, 140f, Sivil.Tip.KorurAnne) };
            for (int ki = 0; ki < koyYerler.Length; ki++)
            {
                var (kx, kz, kyaw, ktip) = koyYerler[ki]; var kp = Zemin(kx, kz);
                if (kp.y > 1.2f || kp.y < -1.2f) continue;   // çatı/dam üstü değil, sokak
                var avSec = avatarlar[(ki * 7 + 3) % avatarlar.Length];
                var ksab = NpcKurucu.SivilSablonu(avSec, ktip, 40 + ki); if (!ksab) continue;
                var kg = (GameObject)PrefabUtility.InstantiatePrefab(ksab); kg.name = "Koylu_" + ki; kg.transform.SetParent(kok, true);
                kg.transform.SetPositionAndRotation(kp, Quaternion.Euler(0, kyaw, 0)); sivilSay++;
            }
        }
        Debug.Log($"PROLOGAKIS köylü {sivilSay}");
        // ---- P-4 cami avlusu + bodrum
        var avlu = new[] { Milis("Milis_Avlu0", 84.5f, 26f, 70f, 22f), Milis("Milis_Avlu1", 79f, 27.2f, 66f, 24f), Milis("Milis_Avlu2", 83f, 24f, 68f, 23f), Milis("Milis_Avlu3", 80.6f, 22.6f, 67f, 23f) };
        var bodrum = new[] { Milis("Milis_Bodrum0", 72.2f, 16.4f, 72f, 22f, true), Milis("Milis_Bodrum1", 77.8f, 17.2f, 72f, 16.5f, true), Milis("Milis_Bodrum2", 78.6f, 15.0f, 72f, 16f, true) };
        var ekip = new System.Collections.Generic.List<GameObject>();
        if (avatarlar.Length > 0)
        {
            string[] secim = { avatarlar.FirstOrDefault(x => x.Contains("Male_Adult_12")) ?? avatarlar[0], avatarlar.FirstOrDefault(NpcKurucu.Kadin) ?? avatarlar[0],
                               avatarlar.FirstOrDefault(x => x.Contains("Male_Adult_09")) ?? avatarlar[0], avatarlar.LastOrDefault(NpcKurucu.Kadin) ?? avatarlar[0] };
            string[] adlar = { "DrBianchi", "Hartmann", "Haddad", "Ruiz" };
            for (int i = 0; i < 4; i++)
            {
                var sab = NpcKurucu.SivilSablonu(secim[i], Sivil.Tip.Rehine, 20 + i); if (!sab) continue;
                var g = (GameObject)PrefabUtility.InstantiatePrefab(sab); g.name = "YardimEkibi_" + adlar[i]; g.transform.SetParent(kok, true);
                g.transform.SetPositionAndRotation(Bodrum(64.9f, 14.6f + i * 1.35f), Quaternion.Euler(0, 90f, 0)); ekip.Add(g);
            }
        }
        // ---- Marcus: SWAT operatörü, oyuncunun önünde-solunda yürür (Bot.Gorev.Takip)
        Transform marcus = null;
        var op = BaskinKurucu.SwatOperator("Siyah", kok);
        if (!op) { op = TakimKur.Olustur("SWAT", Vector3.zero, 0, 0, "Marcus"); TakimKur.SilahGizle(op, "SWAT"); }
        if (op)
        {
            op.name = "Marcus"; op.transform.SetParent(kok, true);
            var p = Zemin(78.6f, -50.5f); op.transform.SetPositionAndRotation(p, Quaternion.Euler(0, -30f, 0)); op.SetActive(true);
            Asker.RagdollKur(op);
            var a = op.AddComponent<Asker>(); a.takim = 0; a.klipler = klipler; a.ad = "Marcus"; a.can = 400f;   // hikâye: Marcus düşmez
            var (tf, nb) = TakimKur.Tufek("M4A1", 0.84f); tf.SetParent(op.transform, true); a.silah = tf; a.namluBoyu = nb;
            var ag = op.AddComponent<NavMeshAgent>(); ag.radius = 0.3f; ag.height = 1.8f; ag.speed = 2.6f; ag.angularSpeed = 300; ag.acceleration = 9; ag.stoppingDistance = 0.4f; ag.avoidancePriority = 30; ag.enabled = false;
            var b = op.AddComponent<Bot>(); b.rota = new[] { p }; b.atisSesleri = sesler; b.alevMalzeme = alev; b.kovanOrnegi = kovan; b.tepki = 0.3f; b.cesur = true; b.hasar = 34f;
            b.gorev = Bot.Gorev.Takip; b.takipSira = 0;
            marcus = op.transform;
        }
        // ---- P-5 konvoy (köyün batısı) + yol boyu milis takviyesi (P-5'te açılır)
        var konvoyYolu = new[] { (16f, 21f), (4f, 24f), (-8f, 29f), (-20f, 36f), (-30f, 43f), (-38f, 50f), (-44f, 58f) }.Select(q => Zemin(q.Item1, q.Item2)).ToArray();
        var lider = Arac("Assets/Fab/Baskin/arac/bearcat_g3/bearcat_g3.glb", "Konvoy_Zirhli", new Vector3(17.5f, 0, 20.6f), -76f, kok, null);
        var ikinci = Arac("Assets/Fab/Vanta/arac/koruma_suv/koruma_suv.glb", "Konvoy_SUV", new Vector3(27f, 0, 18.5f), -76f, kok, new Color(0.26f, 0.26f, 0.25f));   // koyu gri yardım konvoyu
        var takviye = new[] { Milis("Milis_Takviye0", 2f, 33f, 6f, 24f, false, false), Milis("Milis_Takviye1", -11f, 40f, -6f, 30f, false, false),
                              Milis("Milis_Takviye2", -19f, 45f, -16f, 37f, false, false), Milis("Milis_Takviye3", -27f, 53f, -26f, 44f, false, false), Milis("Milis_Takviye4", -13f, 26f, -8f, 30f, false, false),
                              Milis("Milis_Takviye5", -2f, 30f, 6f, 24f, false, false), Milis("Milis_Takviye6", -16f, 42f, -8f, 32f, false, false), Milis("Milis_Takviye7", -24f, 48f, -18f, 40f, false, false) };

        // ---- akış yöneticisi
        var akis = new GameObject("PrologAkisi").AddComponent<PrologAkisi>(); akis.transform.SetParent(kok, true);
        akis.replikler = Replikler();
        var av = new GameObject("Sinematik_Acilis_Sorgu").AddComponent<VantaVideoSinematik>(); av.transform.SetParent(kok, true);
        av.dosya = "Sinematik/acilis_sorgu.mp4"; akis.acilisVideo = av;   // Yeni Oyun → açılış → Prolog
        akis.sonrakiSahne = System.IO.Path.GetFileNameWithoutExtension(Pier9Blender.SAHNE_DIS);   // Prolog → "6 YIL SONRA" → Pier 9
        akis.rotor = AssetDatabase.LoadAssetAtPath<AudioClip>(SES + "heli_rotor_dongu.ogg");
        akis.telsizTik = AssetDatabase.LoadAssetAtPath<AudioClip>(SES + "telsiz_tik.ogg");
        akis.kapiAcilis = AssetDatabase.LoadAssetAtPath<AudioClip>(SES + "heli_kapi_acilis.ogg");
        akis.marcus = marcus; akis.milisPazar = pazar; akis.milisSokak = sokak; akis.milisAvlu = avlu; akis.milisBodrum = bodrum; akis.milisTakviye = takviye;
        akis.koylu = koylu; akis.yardimEkibi = ekip.ToArray();
        akis.konvoy = new[] { lider, ikinci }.Where(x => x).ToArray(); akis.konvoyYolu = konvoyYolu;
        akis.patlama = Object.FindFirstObjectByType<PrologPatlama>();
        // müzik: kullanıcının parçaları (Assets/Vanta/Muzik), bölüm aralıkları (sn) parçaların sakin/yoğun kısımlarına göre
        var mz = new GameObject("PrologMuzik").AddComponent<PrologMuzik>(); mz.transform.SetParent(kok, true);
        AudioClip M(string ad) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Vanta/Muzik/" + ad);
        mz.kesif = new PrologMuzik.Bolum { klip = M("OyunIci/Open_World_Shadows.mp3"), bas = 0f, son = 62f };
        mz.catisma = new PrologMuzik.Bolum { klip = M("OyunIci/Monumental_Rumble.mp3"), bas = 58f, son = 160f };
        mz.bodrum = new PrologMuzik.Bolum { klip = M("OyunIci/Underground_Blues.mp3"), bas = 0f, son = 70f };
        mz.konvoy = new PrologMuzik.Bolum { klip = M("OyunIci/Underground_Blues.mp3"), bas = 148f, son = 226f };
        mz.kapanis = new PrologMuzik.Bolum { klip = M("Shadow_Protocol.mp3"), bas = 0f, son = 175f };
        akis.muzik = mz;
        // savaş sözleri (kullanıcının kayıtları): Savas/savas_replik.json → kim/altyazı, dosya → ses
        var sz = new GameObject("PrologSozler").AddComponent<PrologSozler>(); sz.transform.SetParent(kok, true); sz.akis = akis;
        var js = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Vanta/Ses/Prolog/Savas/savas_replik.json");
        if (js)
        {
            var l = JsonUtility.FromJson<SozListe>("{\"l\":" + js.text + "}").l;
            sz.sozler = l.Select(r => new PrologSozler.Soz { id = r.id, kim = r.kim, tr = r.tr, ses = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Vanta/Ses/Prolog/Savas/" + r.dosya + ".ogg") }).Where(x => x.ses).ToArray();
        }
        // mekân yankısı (yalnız 3B savaş sözleri, ayak sesleri, silahlar; hikâye replikleri muaf): köy sokakları kerpiç duvar, bodrum taş oda
        var koyY = new GameObject("Yanki_Koy").AddComponent<AudioReverbZone>(); koyY.transform.SetParent(kok, true); koyY.transform.position = new Vector3(40f, 0f, 12f);
        koyY.reverbPreset = AudioReverbPreset.User; koyY.minDistance = 70f; koyY.maxDistance = 95f;
        koyY.room = -1400; koyY.roomHF = -900; koyY.decayTime = 0.75f; koyY.decayHFRatio = 0.5f; koyY.reflections = -900; koyY.reflectionsDelay = 0.018f; koyY.reverb = -1300; koyY.reverbDelay = 0.03f; koyY.diffusion = 60f; koyY.density = 50f;
        var bz = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(r => r.name.StartsWith("BodrumZemin"));
        if (bz)
        {
            var bY = new GameObject("Yanki_Bodrum").AddComponent<AudioReverbZone>(); bY.transform.SetParent(kok, true); bY.transform.position = bz.bounds.center + Vector3.up * 1.4f;
            float r = Mathf.Max(bz.bounds.extents.x, bz.bounds.extents.z);
            bY.reverbPreset = AudioReverbPreset.StoneCorridor; bY.minDistance = r; bY.maxDistance = r + 2.5f;
        }
        Debug.Log($"PROLOGSOZ {sz.sozler?.Length ?? 0} ses, bodrum yankı {(bz ? 1 : 0)}");
        akis.kapiNokta = Zemin(40f, -21f); akis.pazarBakis = Zemin(40f, 5f); akis.sokakNokta = Zemin(58f, 22f); akis.avluNokta = Zemin(76f, 23.5f);
        akis.merdivenNokta = Zemin(72f, 24.2f); akis.rehineNokta = Bodrum(66.5f, 16.6f); akis.konvoyNokta = Zemin(16f, 21f); akis.heliNokta = Zemin(-46f, 62f);
        if (akis.patlama) akis.patlama.hedef = akis.heliNokta;
        YolDenetimi(oy ? oy.transform.position : new Vector3(76f, 9f, -47f), akis, nav);
        Debug.Log($"PROLOGAKIS kuruldu: milis {pazar.Length + sokak.Length + avlu.Length + bodrum.Length + takviye.Length}, köylü {(koylu ? 1 : 0)}, ekip {ekip.Count}, marcus {(marcus ? 1 : 0)}, replik {akis.replikler.Length}, konvoy {akis.konvoy.Length}, nav {(nav ? 1 : 0)}");
        return akis;
    }

    /// <summary>glb aracı zemine oturtur (renderer sınırlarının altı = zemin); ton verilirse eski/tozlu boya.</summary>
    static Transform Arac(string yol, string ad, Vector3 xz, float yaw, Transform eb, Color? ton)
    {
        var kaynak = AssetDatabase.LoadAssetAtPath<GameObject>(yol); if (!kaynak) { Debug.LogWarning("PROLOGAKIS araç yok " + yol); return null; }
        var kok = new GameObject(ad).transform; kok.SetParent(eb, true);
        var g = (GameObject)PrefabUtility.InstantiatePrefab(kaynak); g.transform.SetParent(kok, false);
        var rs = g.GetComponentsInChildren<Renderer>();
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        // uzun eksen +Z (ileri) olsun
        if (b.size.x > b.size.z) g.transform.localRotation = Quaternion.Euler(0, 90f, 0) * g.transform.localRotation;
        b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        // gerçek boy: glb ölçeği yanlış (oyuncu testi: "köyün ortasındaki araba çok büyük") → uzunluk SUV 4,9 m, zırhlı 6,2 m
        float hedefBoy = yol.Contains("bearcat") ? 6.2f : 4.9f, uzun = Mathf.Max(b.size.x, b.size.z);
        if (uzun > 0.5f && Mathf.Abs(uzun - hedefBoy) > 0.3f)
        {
            g.transform.localScale *= hedefBoy / uzun;
            Debug.Log($"PROLOGAKIS araç ölçeği {ad}: {uzun:F1} m → {hedefBoy} m");
            b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        }
        g.transform.localPosition -= new Vector3(b.center.x, b.min.y, b.center.z);
        // zemin: yalnız arazi (tente, tezgâh, dam üstüne oturmasın — terk edilmiş SUV pazar tentesinin üstünde havada duruyordu)
        var p = Zemin(xz.x, xz.z);
        foreach (var h in Physics.RaycastAll(new Vector3(xz.x, 90f, xz.z), Vector3.down, 200f, ~0, QueryTriggerInteraction.Ignore))
            if (h.collider.name.StartsWith("Arazi")) { p = h.point; break; }
        kok.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0));
        // araçlar NavMesh pişirildikten sonra kuruluyor: yol hesabı (oyuncu botu, milisler, Marcus) araçları görsün diye oyulan engel
        { var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
          var en = kok.gameObject.AddComponent<UnityEngine.AI.NavMeshObstacle>(); en.carving = true; en.carveOnlyStationary = false;
          en.shape = UnityEngine.AI.NavMeshObstacleShape.Box; en.center = kok.InverseTransformPoint(bb.center); en.size = Quaternion.Inverse(kok.rotation) * bb.size; en.size = new Vector3(Mathf.Abs(en.size.x), Mathf.Abs(en.size.y), Mathf.Abs(en.size.z)) * 0.95f; }
        foreach (var r in rs)
        {
            r.shadowCastingMode = ShadowCastingMode.On;
            if (ton.HasValue) { var m = r.sharedMaterials.Select(x => { if (!x) return x; var k = new Material(x); foreach (var ad in new[] { "_BaseColor", "baseColorFactor", "_Color" }) if (k.HasProperty(ad)) k.SetColor(ad, k.GetColor(ad) * ton.Value); foreach (var ad in new[] { "_Smoothness", "roughnessFactor" }) if (k.HasProperty(ad)) k.SetFloat(ad, ad == "roughnessFactor" ? 0.85f : 0.15f); return k; }).ToArray(); r.sharedMaterials = m; }   // glTF (glTFast) malzemesi baseColorFactor kullanıyor; tozlu, mat
            var mf = r.GetComponent<MeshFilter>(); if (mf && mf.sharedMesh && !r.GetComponent<Collider>()) r.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
        }
        return kok;
    }

    [System.Serializable] class R { public string id, kim, en, tr; public float sure; }
    [System.Serializable] class RListe { public R[] l; }
    static PrologAkisi.Replik[] Replikler()
    {
        var json = File.ReadAllText(REPLIK + "prolog_replik.json");
        var liste = JsonUtility.FromJson<RListe>("{\"l\":" + json + "}").l;
        return liste.Select(r => new PrologAkisi.Replik { id = r.id, kim = r.kim, en = r.en, tr = r.tr, sure = r.sure, ses = AssetDatabase.LoadAssetAtPath<AudioClip>(REPLIK + r.id + ".ogg") }).ToArray();
    }
}
