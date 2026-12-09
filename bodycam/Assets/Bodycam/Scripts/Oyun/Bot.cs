using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Bot yapay zekâsı:
//  • görür (görüş hattı, sis, flaş körlüğü), duyar (silah sesi, koşan/yürüyen düşmanın ayak sesi, patlama), telsizden haber alır
//  • çatışmada siper arar: alçak siperde çömelip ayağa kalkarak, yüksek siperde yana çıkarak bakar; baskı altındayken saklanır
//  • şarjörü boşalınca (30 mermi) siper arkasında doldurur ve seslenir — oyuncuya fırsat
//  • iki ve daha fazla arkadaşı aynı düşmanla çatışırken biri yandan dolaşır (BotTakim)
//  • gözden kaybettiği, siper arkasındaki düşmana el bombası, ilerlerken flaş atar
//  • raunt kiplerinde maç yöneticisinin görevini yapar (git, tut, bomba kur/çöz, rehine) — çatışma her zaman önce gelir
[RequireComponent(typeof(Asker))]
public class Bot : MonoBehaviour
{
    public static readonly List<Bot> Hepsi = new List<Bot>();
    public static bool Aktif;                       // maç başlayınca true
    public static int Zorluk = 1;                   // 0 kolay, 1 normal, 2 zor (menü): tepki süresi, algı hızı, isabet
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void ZorlukYukle() { Zorluk = Mathf.Clamp(PlayerPrefs.GetInt("zorluk", 1), 0, 2); UnityEngine.SceneManagement.SceneManager.sceneLoaded += (_, __) => { if (!OyunMenu.MacSuruyor) Zorluk = Mathf.Clamp(PlayerPrefs.GetInt("zorluk", 1), 0, 2); }; }   // hikâye bölümleri: ayarlardaki zorluk (algı, tepki, isabet)
    public Vector3[] rota;
    public float tepki = 0.5f, hasar = 24f, atisAraligi = 0.105f, gorus = 45f;
    public AudioClip[] atisSesleri;
    public Material alevMalzeme;
    public GameObject kovanOrnegi;
    public bool cesur;                              // ayakta çatışır (diğerleri çömelir)
    public bool pusu;                               // hikâye: uyandırılana (ya da vurulana / yakınına gelinene) kadar bekler, görmez, duymaz
    public static float CanliBaslangic = -99f;      // raunt kiplerinde raundun başladığı an (ilk saniyeler koşarak ilerlenir)

    // raunt kipleri: maç yöneticisinin verdiği görev (çatışma her zaman önce gelir)
    public enum Gorev { Rota, Git, Tut, Kur, Coz, RehineAl, Goturme, BombaAl, Takip }
    public static bool Baskin;                      // polis baskını: polis botları tehdit etmeyene ateş etmez, bağırır; teslim olanı kelepçeler
    public int takipSira;                            // takip düzenindeki yeri (0 sol arka, 1 sağ arka, 2 en arka)
    float bagirT; Uyum kelepceHedef; float kelepceT;
    public Gorev gorev = Gorev.Rota;
    public Vector3 gorevNokta, bakisNokta;
    Vector3[] gorevYol; int yolI; float islemT;
    public bool Duruyor { get; private set; }        // görev noktasında bekliyor (takılma sayılmaz)
    float korT, kacT; Vector3 kacYon;

    // ---- taktik durum ----
    enum S { Yok, Gidiyor, Siperde, Sariyor }
    S siperDurum; Siper.Nokta siper; float siperAraT, bakT, siperdeT, ilerleT; bool bakiyor; Vector3 sarmaNokta; float sarmaT;
    int sarjor = 30; float doldurT;
    public float Baski { get; private set; }                       // baskı (yakından geçen mermi, isabet): 0..1
    float sonVurulma = -99f, sonGorme = -99f, bombaT, firlatmaT, duymaT, takviyeT, adimT;
    int elBombasi, flas; Firlatma.Tur firlatilacak; Vector3 firlatmaHedef; bool firlatiyor;
    bool temasBildirildi;
    public bool Alarmda => d != D.Ilerle || Baski > 0.2f;
    public float SonAtes { get; private set; } = -99f;
    public bool Catisiyor => d == D.Catis;
    public bool Sariyor => siperDurum == S.Sariyor;
    public Vector3 SonGorulen => sonGorulen;
    public Asker Asker => a;

    /// <summary>Flaşla kör: görüş yok, ateş yok, gözünü kapatıp sendeler.</summary>
    public void Kor(float sure) { korT = Mathf.Max(korT, sure); gorSure = 0; hedefT = null; d = D.Ara; araSure = sure + 2f; siperDurum = S.Yok; }

    /// <summary>Yakına düşman bombası düştü: el bombasından kaçar, bağırır.</summary>
    public void BombaDuydu(Vector3 p, Firlatma.Tur tur, int atanTakim)
    {
        if (a == null || a.Olu || atanTakim == a.takim || tur != Firlatma.Tur.ElBombasi) return;
        var y = transform.position - p; y.y = 0; if (y.sqrMagnitude < 0.01f) y = -transform.forward;
        kacYon = y.normalized; kacT = 2.2f; siperDurum = S.Yok;
        Telsiz.Konus(a, "el_bombasi");
    }

    /// <summary>Mermi yakından geçti ya da yakına isabet etti: baskı artar, ateşin geldiği yön duyulur.</summary>
    public void Bastir(Vector3 kaynak, float guc)
    {
        if (a == null || a.Olu) return;
        Baski = Mathf.Clamp01(Baski + guc);
        if (d != D.Catis) Duydu(kaynak, 60f);
        if (Baski > 0.7f && Random.value < 0.25f) Telsiz.Konus(a, "yardim");
    }

    /// <summary>Asker vurulunca (Asker.Vur çağırır).</summary>
    public void Vuruldu(Vector3 yon)
    {
        pusu = false;
        sonVurulma = Time.time; Baski = Mathf.Clamp01(Baski + 0.45f);
        if (d != D.Catis) { sonGorulen = transform.position - yon * 12f; d = D.Ara; araSure = 5f; }
        if (a.can < 50f) Telsiz.Konus(a, "vuruldum");
    }

    /// <summary>Takım koordinasyonu: yandan dolaşma görevi (BotTakim verir).</summary>
    public bool Sar(Vector3 hedef)
    {
        if (siperDurum == S.Sariyor || gorev == Gorev.Kur || gorev == Gorev.Coz || gorev == Gorev.Goturme) return false;
        if (!Siper.SarmaNoktasi(transform.position, hedef, out sarmaNokta)) return false;
        siperDurum = S.Sariyor; sarmaT = 14f; yolT = 0;
        Telsiz.Konus(a, "sariyorum", true);
        return true;
    }

    /// <summary>Görev ver: nokta ve bakılacak yer; yol verilirse (koridor rotası) hedefe en yakın rota noktasına kadar o koridordan gider.</summary>
    public void GorevVer(Gorev g, Vector3 nokta, Vector3 bakis, Vector3[] yol = null)
    {
        if (gorev == Gorev.Coz && g != Gorev.Coz && Bomba.Ornek && Bomba.Ornek.CozenBot == a) Bomba.Ornek.CozenBot = null;
        gorev = g; gorevNokta = nokta; bakisNokta = bakis; islemT = 0; yolI = 0; Duruyor = false; yolT = 0;
        gorevYol = null;
        if (yol != null && yol.Length > 1)
        {   // koridor: hedefe en yakın noktaya kadar (doğma noktası ilk noktaya yakın; ilk noktayı atla)
            int en = 0; float enD = float.MaxValue;
            for (int i = 0; i < yol.Length; i++) { float dd = (yol[i] - nokta).sqrMagnitude; if (dd < enD) { enD = dd; en = i; } }
            if (en >= 2) { gorevYol = new Vector3[en - 1]; System.Array.Copy(yol, 1, gorevYol, 0, en - 1); }
        }
        if (g == Gorev.Kur || g == Gorev.Coz) { Telsiz.Konus(a, g == Gorev.Kur ? (TakimMaci.Ornek && TakimMaci.Ornek.BolgeBul(nokta) == 1 ? "b_bolge" : "a_bolge") : "cozuyorum"); }
        if (g == Gorev.Goturme) Telsiz.Konus(a, "rehine_bizde", true);
    }

    Asker a; NavMeshAgent ag;
    public string Teshis => ag ? $"{d}/{siperDurum}/{gorev}/{ag.pathStatus}/{(ag.hasPath ? ag.remainingDistance : -1):F1}/{(ag.isOnNavMesh ? (ag.isStopped ? "dur" : "git") : "agyok")}/{(hedefT ? hedefT.name : "-")}" : "-";
    enum D { Ilerle, Catis, Ara }
    D d = D.Ilerle;
    float yolT;
    int rotaI; float taramaT, gorSure, seriKalan, seriBekle, atesT, araSure, alevSure; Vector3 sonGorulen;
    Transform hedefT; IVurulabilir hedefV; Light namluIsik; Transform alev;

    void Awake()
    {
        a = GetComponent<Asker>(); ag = GetComponent<NavMeshAgent>();
        namluIsik = new GameObject("BotNamlu").AddComponent<Light>(); namluIsik.gameObject.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>();
        namluIsik.type = LightType.Point; namluIsik.lightUnit = UnityEngine.Rendering.LightUnit.Lumen; namluIsik.intensity = 240; namluIsik.range = 5; namluIsik.color = new Color(1f, 0.72f, 0.4f); namluIsik.enabled = false; namluIsik.shadows = LightShadows.None;
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(q.GetComponent<Collider>()); alev = q.transform; alev.localScale = Vector3.one * 0.25f;
        var r = q.GetComponent<Renderer>(); r.sharedMaterial = alevMalzeme; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; q.SetActive(false);
    }
    void Start()
    {
        if (ag && !ag.enabled) { ag.enabled = true; if (UnityEngine.AI.NavMesh.SamplePosition(transform.position, out var h, 2f, ~0)) ag.Warp(h.position); }
        elBombasi = Random.value < 0.5f ? 1 : 0; flas = Random.value < 0.4f ? 1 : 0;   // her doğuşta
        adimT = Random.value;
    }
    void OnEnable() { Hepsi.Add(this); OyunSes.SilahSesi += SilahDuydu; }
    void OnDisable() { Hepsi.Remove(this); OyunSes.SilahSesi -= SilahDuydu; if (Bomba.Ornek && a && Bomba.Ornek.CozenBot == a) Bomba.Ornek.CozenBot = null; }
    void OnDestroy() { if (namluIsik) Destroy(namluIsik.gameObject); if (alev) Destroy(alev.gameObject); }

    void SilahDuydu(Vector3 p) => Duydu(p, 35f);
    /// <summary>Gürültü (düşen/fırlatılan eşya): menzildeyse sese yönelir (dikkat dağıtma).</summary>
    public void SesDuydu(Vector3 p, float menzil) => Duydu(p, menzil);

    void Duydu(Vector3 p, float menzil)
    {
        if (!Aktif || pusu || a.Olu || d == D.Catis || Vector3.Distance(p, transform.position) > menzil) return;
        if (d == D.Ilerle && Time.time - duymaT > 8f) { duymaT = Time.time; if (Random.value < 0.4f) Telsiz.Konus(a, "ses_duydum"); }
        sonGorulen = p; d = D.Ara; araSure = 7f;
    }

    // görülebilir en yakın düşman (botlar + oyuncu)
    bool Tara()
    {
        Transform en = null; IVurulabilir enV = null; float enD = gorus;
        var goz = a.Kafa ? a.Kafa.position : transform.position + Vector3.up * 1.6f;
        void Dene(Transform t, IVurulabilir v, Transform kok)
        {
            var fark = t.position - goz; float m = fark.magnitude; if (m > enD) return;
            if (m > 7f && Vector3.Angle(transform.forward, fark) > 85f && hedefT != t) return;
            if (Physics.Linecast(goz, t.position, out var h, ~0, QueryTriggerInteraction.Ignore) && !h.collider.transform.IsChildOf(kok) && !h.collider.transform.IsChildOf(transform)) return;
            if (SisAlani.Engelliyor(goz, t.position)) return;                                   // sis bombası
            en = t; enV = v; enD = m;
        }
        foreach (var b in Hepsi)
        {
            if (b == this || b.a.Olu || b.a.takim == a.takim || !b.a.Gogus) continue;
            if (Baskin) { var u = b.GetComponent<Uyum>(); if (u && u.hal != Uyum.Hal.Serbest) continue; }
            Dene(b.a.Gogus, b.a, b.transform);
        }
        var o = OyuncuHedef.Ornek;
        if (o && !o.Olu && o.takim != a.takim) Dene(o.NisanNoktasi, o, o.transform);
        if (en != hedefT) gorSure = 0;
        hedefT = en; hedefV = enV;
        if (en) sonGorme = Time.time;
        return en != null;
    }

    /// <summary>Ayak sesi: koşan düşman 15 m, yürüyen 7,5 m'den duyulur (çömelen sessiz).</summary>
    void AyakSesiDinle()
    {
        if (d == D.Catis) return;
        var o = OyuncuHedef.Ornek;
        if (o && !o.Olu && o.takim != a.takim)
        {
            var k = o.GetComponent<BodycamKontrol>(); float r = k ? (k.Kosuyor ? 15f : (k.Hareket > 0.4f ? 7.5f : 0f)) : 0f;
            if (r > 0 && (o.transform.position - transform.position).sqrMagnitude < r * r) { var p = o.transform.position + new Vector3(Random.Range(-1.5f, 1.5f), 0, Random.Range(-1.5f, 1.5f)); Duydu(p, r + 1f); return; }
        }
        foreach (var b in Hepsi)
        {
            if (b == this || b.a.Olu || b.a.takim == a.takim || !b.ag || !b.ag.enabled) continue;
            float v = b.ag.velocity.magnitude; float r = v > 2.8f ? 12f : (v > 1f ? 6f : 0f);
            if (r > 0 && (b.transform.position - transform.position).sqrMagnitude < r * r) { Duydu(b.transform.position, r + 1f); return; }
        }
    }

    void Update()
    {
        if (a.Olu) { enabled = false; namluIsik.enabled = false; alev.gameObject.SetActive(false); return; }
        float dt = Time.deltaTime;
        alevSure -= dt; if (alevSure <= 0) { namluIsik.enabled = false; alev.gameObject.SetActive(false); }
        Baski = Mathf.MoveTowards(Baski, 0f, dt * 0.3f);
        AyakSesleri(dt);
        if (!Aktif || pusu || OyunMenu.Acik) { if (ag && ag.isOnNavMesh) ag.isStopped = true; a.Durum("A_Rifle_Idle"); return; }
        BotTakim.Guncelle(a.takim);
        // bomba atma animasyonu sürüyor
        if (firlatiyor) { firlatmaT -= dt; if (ag && ag.isOnNavMesh) ag.isStopped = true; if (firlatmaT <= 0) firlatiyor = false; return; }
        // vurulma tepkisi: sendelerken durur, ateş etmez; silahı düştüyse kendi tarafına kaçar
        if (a.Sendeliyor) { if (ag && ag.isOnNavMesh) ag.isStopped = true; gorSure = Mathf.Min(gorSure, 0f); IslemKes(); return; }
        if (korT > 0)
        {   // kör: olduğu yerde, yüzünü çevirip bekler
            korT -= dt; if (ag && ag.isOnNavMesh) ag.isStopped = true; a.nisanAgirlik = 0; IslemKes();
            a.Durum("A_Rifle_Idle", 0.15f); hedefT = null; gorSure = 0; return;
        }
        if (kacT > 0 && ag && ag.isOnNavMesh)
        {   // el bombasından kaç
            kacT -= dt; ag.isStopped = false; ag.speed = 4.2f;
            if (NavMesh.SamplePosition(transform.position + kacYon * 5f, out var kh, 3f, ~0)) ag.SetDestination(kh.position);
            a.Durum("A_Rifle_Run_1", 0.15f); return;
        }
        if (a.Silahsiz)
        {
            a.nisanAgirlik = 0; if (!ag.isOnNavMesh) return;
            ag.isStopped = false; ag.speed = 3.4f;
            if (rota != null && rota.Length > 0) ag.SetDestination(rota[0]);
            a.Durum(ag.velocity.magnitude > 2.6f ? "A_Rifle_Run_1" : "A_Walk_With_Rifle", 0.2f);
            return;
        }
        taramaT -= dt;
        if (taramaT <= 0)
        {
            taramaT = 0.2f; bool gor = Tara();
            if (gor) { if (d != D.Catis) { temasBildirildi = false; } d = D.Catis; if (siperDurum == S.Sariyor && Vector3.Distance(transform.position, hedefT.position) < 14f) siperDurum = S.Yok; }
            else if (d == D.Catis)
            {
                bool bekle = siperDurum == S.Siperde && Time.time - sonGorme < 6f || siperDurum == S.Gidiyor;
                if (!bekle) { d = D.Ara; araSure = 6f; siperDurum = S.Yok; if (Random.value < 0.3f) Telsiz.Konus(a, "kaybettim"); }
            }
            else AyakSesiDinle();
            TakviyeDinle();
        }
        if (doldurT > 0) { doldurT -= dt; if (doldurT <= 0) sarjor = 30; }
        BombaKarari();
        if (firlatiyor) return;

        if (siperDurum == S.Sariyor && d != D.Catis) { SarmaAdim(dt); return; }
        if (d == D.Catis && (hedefT || siperDurum != S.Yok)) { CatisAdim(dt); return; }
        a.nisanAgirlik = Mathf.MoveTowards(a.nisanAgirlik, 0f, dt * 2f);
        if (!ag.isOnNavMesh) return;
        ag.isStopped = false;
        if (d == D.Ara)
        {
            araSure -= dt; ag.speed = 2.2f; yolT -= dt; if (yolT <= 0) { yolT = 0.5f; ag.SetDestination(sonGorulen); }
            if (araSure <= 0 || (!ag.pathPending && ag.remainingDistance < 1f)) { d = D.Ilerle; if (Random.value < 0.3f) Telsiz.Konus(a, "temiz"); }
        }
        else if (gorev != Gorev.Rota) { GorevAdim(dt); return; }
        else if (rota != null && rota.Length > 0)
        {
            ag.speed = (Time.timeSinceLevelLoad < 10f || Kosarak ? 3.6f : 2.0f) * (a.bacakYarasi > 0 ? 0.5f : 1f);
            yolT -= dt; if (yolT <= 0 || !ag.hasPath) { yolT = 0.6f; ag.SetDestination(rota[Mathf.Min(rotaI, rota.Length - 1)]); }
            if (!ag.pathPending && ag.hasPath && ag.remainingDistance < 1.2f && rotaI < rota.Length - 1) { rotaI++; yolT = 0; }
        }
        YurumeAnim();
    }

    void YurumeAnim()
    {
        float v = ag.velocity.magnitude;
        a.Durum(v > 2.6f ? "A_Rifle_Run_1" : (v > 0.2f ? "A_Walk_With_Rifle" : "A_Rifle_Idle"), 0.3f);
        // ayak kaymasın: yürüme/koşu animasyonunun hızı gerçek hıza göre (klip ~1,45 / ~3,6 m/sn)
        a.Hiz("A_Walk_With_Rifle", Mathf.Clamp(v / 1.45f, 0.7f, 1.5f)); a.Hiz("A_Rifle_Run_1", Mathf.Clamp(v / 3.6f, 0.75f, 1.3f));
    }

    // ---------- çatışma: siper, bakma, doldurma ----------
    void CatisAdim(float dt)
    {
        IslemKes(); Duruyor = false;
        bool goruyor = hedefT;
        if (goruyor) { sonGorulen = hedefT.position; gorSure += dt; BotTakim.Bildir(a.takim, sonGorulen, this); }
        if (goruyor && !temasBildirildi) { temasBildirildi = true; Telsiz.Konus(a, Random.value < 0.5f ? "temas" : "dusman_goruldu"); }
        float m = Vector3.Distance(transform.position, sonGorulen);
        // siper kararı: baskı, isabet, uzak mesafe ya da yaralıyken (cesurlar daha geç)
        siperAraT -= dt;
        if (siperDurum == S.Yok && siperAraT <= 0 && ag.isOnNavMesh)
        {
            siperAraT = 2.2f;
            bool ister = ilerleT <= 0 && (Baski > (cesur ? 0.6f : 0.2f) || Time.time - sonVurulma < 2.5f || (!cesur && m > 11f && m < 30f) || (!cesur && a.can < 85f) || doldurT > 0);
            // uzaktaysa siperi düşmana doğru 6 m ileride ara (siperden sipere ilerleme)
            var merkez = m > 16f ? transform.position + (sonGorulen - transform.position).normalized * 6f : transform.position;
            if (ister && NavMesh.SamplePosition(merkez, out var mh, 3f, ~0) && Siper.Ara(mh.position, sonGorulen + Vector3.up * 1.3f, cesur ? 6f : 8f, out siper, BotTakim.DoluSiperler(this)))
            { siperDurum = S.Gidiyor; yolT = 0; siperdeT = 0; if (Random.value < 0.5f) Telsiz.Konus(a, "siper"); }
        }
        var fark = sonGorulen - transform.position; fark.y = 0;
        if (fark.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(fark), 1f - Mathf.Exp(-dt * 7f));
        a.nisanNoktasi = goruyor ? hedefT.position : sonGorulen + Vector3.up * 1.3f; a.nisanAgirlik = Mathf.MoveTowards(a.nisanAgirlik, 1f, dt * 4f);
        bool hareket = ag.velocity.sqrMagnitude > 0.2f;
        bool comel = !cesur && (a.can < 70f || m > 14f) || a.bacakYarasi > 0;
        bool atesSerbest = goruyor && doldurT <= 0;

        if (siperDurum == S.Gidiyor)
        {
            ag.isStopped = false; ag.speed = 3.8f; yolT -= dt;
            if (yolT <= 0) { yolT = 0.4f; ag.SetDestination(siper.gizlen); }
            if (Vector3.Distance(transform.position, siper.gizlen) < 0.7f) { siperDurum = S.Siperde; bakiyor = false; bakT = Random.Range(0.8f, 1.6f); siperdeT = 0; }
            if (Vector3.Distance(transform.position, siper.gizlen) > 14f) siperDurum = S.Yok;   // ulaşılamayan siper
            a.Durum(hareket ? (atesSerbest ? "B_walking_firing" : "A_Rifle_Run_1") : "B_crouch_firing", 0.2f);
            if (atesSerbest) AtesDongusu(dt, m, true, false);
            return;
        }
        if (siperDurum == S.Siperde)
        {
            // saklan ↔ bak döngüsü: baskı yüksekken daha uzun saklanır; şarjör doldururken bakmaz
            bakT -= dt;
            if (bakT <= 0) { bakiyor = !bakiyor && doldurT <= 0; bakT = bakiyor ? Random.Range(1.4f, 2.6f) : Random.Range(0.9f, 1.8f) * (1f + Baski * 1.5f); }
            if (doldurT > 0) bakiyor = false;
            var hedefNokta = bakiyor && !siper.alcak ? siper.bak : siper.gizlen;
            if (ag.isOnNavMesh) { ag.isStopped = false; ag.speed = 2.6f; if (Vector3.Distance(ag.destination, hedefNokta) > 0.2f) ag.SetDestination(hedefNokta); }
            string anim = siper.alcak ? (bakiyor ? (seriKalan > 0 ? "B_standing_firing" : "A_Rifle_Aiming_Idle") : "B_crouch_firing") : (bakiyor ? "B_standing_firing" : "A_Rifle_Aiming_Idle");
            a.Durum(anim, 0.2f);
            if (!bakiyor) a.nisanAgirlik = Mathf.MoveTowards(a.nisanAgirlik, 0.3f, dt * 4f);
            if (atesSerbest && bakiyor) AtesDongusu(dt, m, false, siper.alcak && !bakiyor);
            // düşman yanımıza geldi ya da siper artık işe yaramıyor: bırak
            if (goruyor && m < 4.5f || Time.time - sonGorme > 8f) siperDurum = S.Yok;
            // uzun süre siperde, düşman hâlâ uzakta ve baskı yok: ileri atıl (daha yakın siper ya da açıkta birkaç saniye ilerle)
            siperdeT += dt;
            if (siperdeT > (cesur ? 6f : 9f) && m > 12f && Baski < 0.35f && doldurT <= 0) { siperDurum = S.Yok; ilerleT = 4f; siperAraT = 0; if (Random.value < 0.4f) Telsiz.Konus(a, "ilerle"); }
            return;
        }
        // yandan dolaşan: düşman 14 m'ye gelene kadar dolaşmaya devam
        if (siperDurum == S.Sariyor) { if (m < 14f) siperDurum = S.Yok; else { SarmaAdim(dt); if (atesSerbest && m < 25f) AtesDongusu(dt, m, true, false); return; } }
        // açıkta: yaklaş (uzaksa ya da ileri atılıyorsa) ya da dur ve ateş et
        if (!goruyor) { siperDurum = S.Yok; d = D.Ara; araSure = 6f; return; }
        yolT -= dt; ilerleT -= dt;
        if (ag.isOnNavMesh) { ag.isStopped = m < (ilerleT > 0 ? 9f : 20f); ag.speed = ilerleT > 0 ? 3.2f : 2.4f; if (!ag.isStopped && yolT <= 0) { yolT = 0.4f; ag.SetDestination(hedefT.position); } }   // her karede yeniden yol aramak ilerlemeyi durduruyordu
        a.Durum(doldurT > 0 ? "A_Rifle_Idle" : (hareket ? "B_walking_firing" : (comel ? "B_crouch_firing" : (seriKalan > 0 ? "B_standing_firing" : "A_Rifle_Aiming_Idle"))), 0.2f);
        if (atesSerbest) AtesDongusu(dt, m, hareket, comel);
    }

    void AtesDongusu(float dt, float m, bool hareket, bool comel)
    {
        if (Baskin && a.takim == 0 && hedefT)
        {
            var u = hedefT.GetComponentInParent<Uyum>();
            if (u && u.supheli && Time.time - u.SonTehdit > 1.2f)
            {   // tehdit yok: ateş etme, bağır
                bagirT -= dt; if (bagirT <= 0) { bagirT = Random.Range(1.4f, 2.2f); Bagirma.Bot(this); }
                return;
            }
        }
        // algı + tepki: zorluğa göre (kolay 1,6×, zor 0,7×); uzak ve hareketsiz hedef daha geç fark edilir
        float zt = (Zorluk == 0 ? 1.6f : (Zorluk == 2 ? 0.7f : 1f)) * (Balistik.HikayeModu ? 1.35f : 1f);   // hikâyede düşman biraz geç tepki verir
        float algi = tepki * zt * (1f + Mathf.Clamp01((m - 10f) / 30f) * 0.8f);
        if (gorSure <= algi) return;
        seriBekle -= dt; atesT -= dt;
        if (seriKalan <= 0 && seriBekle <= 0) { seriKalan = Random.Range(3, 7); }
        if (seriKalan > 0 && atesT <= 0) { Ates(m, hareket, comel); atesT = atisAraligi; seriKalan--; if (seriKalan <= 0) seriBekle = Random.Range(0.35f, 0.9f) * (1f + Baski); }
    }

    // ---------- yandan dolaşma ----------
    void SarmaAdim(float dt)
    {
        sarmaT -= dt;
        if (!ag.isOnNavMesh || sarmaT <= 0) { siperDurum = S.Yok; return; }
        ag.isStopped = false; ag.speed = 3.3f; yolT -= dt;
        if (yolT <= 0) { yolT = 0.5f; ag.SetDestination(sarmaNokta); }
        a.nisanAgirlik = Mathf.MoveTowards(a.nisanAgirlik, 0.4f, dt * 2f); a.nisanNoktasi = sonGorulen + Vector3.up * 1.3f;
        if (Vector3.Distance(transform.position, sarmaNokta) < 1.2f) { siperDurum = S.Yok; d = D.Ara; araSure = 8f; }   // vardı: yandan yaklaş
        YurumeAnim();
    }

    // ---------- takviye: arkadaşın bildirdiği temasa yakınsa gider ----------
    void TakviyeDinle()
    {
        if (d != D.Ilerle || Time.time - takviyeT < 1.5f) return;
        takviyeT = Time.time;
        if (gorev == Gorev.Kur || gorev == Gorev.Coz || gorev == Gorev.Goturme || gorev == Gorev.RehineAl) return;
        if (!BotTakim.TazeTemas(a.takim, 3f, out var p)) return;
        float m = Vector3.Distance(p, transform.position);
        float menzil = gorev == Gorev.Tut ? 14f : 30f;   // mevzi tutanlar yalnız yakınsa
        if (m < menzil && Random.value < 0.55f) { sonGorulen = p; d = D.Ara; araSure = 8f; }
    }

    // ---------- bomba atma ----------
    void BombaKarari()
    {
        bombaT -= Time.deltaTime; if (bombaT > 0 || (elBombasi + flas) == 0 || hedefT) return;
        bombaT = 0.6f;
        float kayip = Time.time - sonGorme, m = Vector3.Distance(transform.position, sonGorulen);
        // el bombası: düşmanı az önce gördü, şimdi siper arkasında; 6–22 m; arkadaş yakın değil
        if (elBombasi > 0 && kayip > 1.5f && kayip < 6f && m > 6f && m < 22f && (d == D.Catis || d == D.Ara) && !ArkadasYakin(sonGorulen, 5f) && Random.value < 0.35f)
        { Firlat(Firlatma.Tur.ElBombasi, sonGorulen); elBombasi--; return; }
        // flaş: aradığı yere 8–16 m kala, köşeyi dönmeden önce
        if (flas > 0 && d == D.Ara && m > 8f && m < 16f && kayip < 10f && !ArkadasYakin(sonGorulen, 6f) && Random.value < 0.3f)
        { Firlat(Firlatma.Tur.Flas, sonGorulen); flas--; }
    }

    bool ArkadasYakin(Vector3 p, float r)
    {
        foreach (var b in Hepsi) if (b != this && !b.a.Olu && b.a.takim == a.takim && (b.transform.position - p).sqrMagnitude < r * r) return true;
        var o = OyuncuHedef.Ornek; return o && !o.Olu && o.takim == a.takim && (o.transform.position - p).sqrMagnitude < r * r;
    }

    void Firlat(Firlatma.Tur tur, Vector3 hedef)
    {
        firlatiyor = true; firlatmaT = 0.9f; firlatilacak = tur; firlatmaHedef = hedef + new Vector3(Random.Range(-1.2f, 1.2f), 0, Random.Range(-1.2f, 1.2f));
        a.Durum("B_throwing_nade", 0.12f, true);
        var f = hedef - transform.position; f.y = 0; if (f.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(f);
        Telsiz.Konus(a, tur == Firlatma.Tur.Flas ? "flas" : "el_bombasi", true);
        if (OyunSes.Ornek) OyunSes.Ornek.Cal3B(OyunSes.Ornek.pimCek, transform.position + Vector3.up * 1.3f, 0.5f, 1f, 1.5f, 12f);
        Invoke(nameof(BirakBomba), 0.5f);
    }

    void BirakBomba()
    {
        if (a.Olu) return;
        var el = a.Kafa ? a.Kafa.position + transform.forward * 0.3f + transform.right * 0.2f : transform.position + Vector3.up * 1.7f;
        var hiz = Siper.AtisHizi(el, firlatmaHedef, 35f);
        var f = Firlatma.Olustur(firlatilacak, el, hiz, firlatilacak == Firlatma.Tur.ElBombasi ? 1.0f : 0f, a.takim, a.ad);
        foreach (var c in GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(f.GetComponent<Collider>(), c);
    }

    // ---------- görevler (raunt kipleri) ----------
    void IslemKes()
    {
        if (islemT > 0) islemT = 0;
        if (gorev == Gorev.Coz && Bomba.Ornek && Bomba.Ornek.CozenBot == a) Bomba.Ornek.CozenBot = null;
    }

    bool Kosarak => Time.time - CanliBaslangic < 14f;

    void GorevAdim(float dt)
    {
        if (gorev == Gorev.Takip) { TakipAdim(dt); return; }
        // hareketli hedefler: rehine, yerdeki bomba, kurulu bomba
        if (gorev == Gorev.RehineAl && Rehine.Ornek) gorevNokta = Rehine.Ornek.transform.position;
        if ((gorev == Gorev.BombaAl || gorev == Gorev.Coz) && Bomba.Ornek) gorevNokta = Bomba.Ornek.transform.position;
        Vector3 hedef = gorevNokta;
        if (gorevYol != null && yolI < gorevYol.Length)
        {
            hedef = gorevYol[yolI];
            var f = hedef - transform.position; f.y *= 0.3f;
            if (f.magnitude < 1.6f) { yolI++; yolT = 0; }
        }
        var fark = gorevNokta - transform.position; float yatay = new Vector2(fark.x, fark.z).magnitude;
        float varis = gorev == Gorev.Coz || gorev == Gorev.BombaAl ? 0.9f : (gorev == Gorev.RehineAl ? 1.3f : 0.9f);
        bool vardi = (gorevYol == null || yolI >= gorevYol.Length) && yatay < varis && Mathf.Abs(fark.y) < 1.8f;
        float v = ag.velocity.magnitude;
        if (!vardi)
        {
            Duruyor = false;
            float hiz = Kosarak ? 3.6f : (gorev == Gorev.Coz || gorev == Gorev.BombaAl ? 3.4f : 2.4f);
            if (gorev == Gorev.Goturme)
            {   // rehineyi bekle: çok gerideyse dur
                var r = Rehine.Ornek; hiz = 2.3f;
                if (r && r.hal == Rehine.Hal.Takip && Vector3.Distance(r.transform.position, transform.position) > 5f) hiz = 0f;
            }
            // bölgeye girmeden flaş (saldırırken, bölgede düşman bildirildiyse)
            if ((gorev == Gorev.Git || gorev == Gorev.Kur) && flas > 0 && yatay < 15f && yatay > 7f && BotTakim.TazeTemas(a.takim, 8f, out var tp) && Vector3.Distance(tp, gorevNokta) < 12f && Random.value < 0.01f)
            { Firlat(Firlatma.Tur.Flas, gorevNokta); flas--; return; }
            ag.speed = hiz * (a.bacakYarasi > 0 ? 0.5f : 1f); ag.isStopped = hiz <= 0f;
            yolT -= dt; if (yolT <= 0 || !ag.hasPath) { yolT = 0.5f; ag.SetDestination(hedef); }
            a.nisanAgirlik = Mathf.MoveTowards(a.nisanAgirlik, 0f, dt * 2f);
            YurumeAnim();
            return;
        }
        // varış: dur, bakılacak yere dön
        ag.isStopped = true; Duruyor = true;
        var bak = bakisNokta - transform.position; bak.y = 0;
        if (bak.sqrMagnitude > 0.1f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(bak), 1f - Mathf.Exp(-dt * 4f));
        a.nisanNoktasi = bakisNokta + Vector3.up * 1.3f; a.nisanAgirlik = Mathf.MoveTowards(a.nisanAgirlik, 0.6f, dt * 2f);
        switch (gorev)
        {
            case Gorev.Git: gorev = Gorev.Tut; break;
            case Gorev.Tut: a.Durum(cesur ? "A_Rifle_Aiming_Idle" : "A_Rifle_Idle", 0.3f); break;
            case Gorev.Kur:
            {
                var m = TakimMaci.Ornek; var b = Bomba.Ornek;
                if (!b || b.hal != Bomba.Hal.Tasiniyor || b.TasiyanBot != a) { gorev = Gorev.Tut; break; }
                a.Durum("B_crouch_firing", 0.3f); a.nisanAgirlik = 0;
                if (islemT <= 0 && OyunSes.Ornek) OyunSes.Ornek.Cal3B(OyunSes.Ornek.bombaTus, transform.position, 0.6f, 1f, 1.5f, 14f);
                islemT += dt;
                if (islemT >= b.kurmaSure + 0.3f) { b.Kur(transform.position + transform.forward * 0.45f, m ? Mathf.Max(0, m.BolgeBul(transform.position)) : 0, a.ad); gorev = Gorev.Tut; islemT = 0; Telsiz.Konus(a, "bomba_kuruldu", true); }
                break;
            }
            case Gorev.Coz:
            {
                var b = Bomba.Ornek;
                if (!b || b.hal != Bomba.Hal.Kuruldu) { gorev = Gorev.Tut; break; }
                if (b.CozenBot && b.CozenBot != a) { gorev = Gorev.Tut; break; }
                b.CozenBot = a; a.Durum("B_crouch_firing", 0.3f); a.nisanAgirlik = 0;
                islemT += dt;
                if (Mathf.Repeat(islemT, 1f) < dt && OyunSes.Ornek) OyunSes.Ornek.Cal3B(OyunSes.Ornek.telKes, b.transform.position, 0.35f, 1f, 1.5f, 15f);
                if (islemT >= b.cozmeSure) { b.Coz(); b.CozenBot = null; gorev = Gorev.Tut; islemT = 0; }
                break;
            }
            case Gorev.RehineAl:
            {
                var r = Rehine.Ornek;
                if (r && !r.Olu && r.hal == Rehine.Hal.Bekliyor) { r.Goturmeye(transform); gorev = Gorev.Goturme; Duruyor = false; Telsiz.Konus(a, "rehine_bizde", true); }
                else gorev = Gorev.Tut;
                break;
            }
            case Gorev.BombaAl:
            {
                var b = Bomba.Ornek;
                if (b && b.hal == Bomba.Hal.Yerde) b.BotaVer(a);
                gorev = Gorev.Tut;
                break;
            }
            case Gorev.Goturme: a.Durum("A_Rifle_Aiming_Idle", 0.3f); break;
        }
    }

    // ---------- ayak sesleri (3B, duvar arkasında boğuk): oyuncu düşmanı duyabilsin ----------
    void AyakSesleri(float dt)
    {
        if (!ag || !ag.enabled) return;
        float v = ag.velocity.magnitude; if (v < 0.4f) return;
        adimT -= dt * v / 0.78f;
        if (adimT > 0) return;
        adimT = 1f;
        var s = OyunSes.Ornek; if (!s || s.adimBeton == null || s.adimBeton.Length == 0) return;
        var kam = Camera.main; if (kam && (kam.transform.position - transform.position).sqrMagnitude > 30f * 30f) return;
        s.Cal3B(s.adimBeton[Random.Range(0, s.adimBeton.Length)], transform.position + Vector3.up * 0.1f, Mathf.Lerp(0.25f, 0.6f, v / 3.6f), Random.Range(0.92f, 1.06f), 1.5f, 24f);
    }

    // ---------- polis takımı: oyuncuyu izle, teslim olanı kelepçele ----------
    void TakipAdim(float dt)
    {
        var o = OyuncuHedef.Ornek; if (!o || !ag.isOnNavMesh) return;
        // teslim olmuş, kelepçesiz biri yakınsa önce onu kelepçele
        if (!kelepceHedef || (kelepceHedef.hal != Uyum.Hal.Teslim && kelepceHedef.hal != Uyum.Hal.Yarali))
        {
            kelepceHedef = null;
            foreach (var u in Uyum.Hepsi) if (u && (u.hal == Uyum.Hal.Teslim || u.hal == Uyum.Hal.Yarali) && (u.transform.position - transform.position).sqrMagnitude < 9f * 9f && !BaskasiKelepceliyor(u)) { kelepceHedef = u; kelepceT = 0; break; }
        }
        if (kelepceHedef)
        {
            float km = Vector3.Distance(transform.position, kelepceHedef.transform.position);
            if (km > 1.3f) { ag.isStopped = false; ag.speed = 2.6f; yolT -= dt; if (yolT <= 0) { yolT = 0.4f; ag.SetDestination(kelepceHedef.transform.position); } YurumeAnim(); return; }
            ag.isStopped = true; Bak(kelepceHedef.transform.position); a.Durum("B_crouch_firing", 0.3f); a.nisanAgirlik = 0;
            kelepceT += dt; if (kelepceT > 1.4f) { kelepceHedef.Kelepcele(a.ad); kelepceHedef = null; }
            return;
        }
        // izleme düzeni: oyuncunun arkasında, sıraya göre sol/sağ/arka
        var k = o.transform;
        Vector3 ofset = takipSira == 0 ? new Vector3(-0.9f, 0, -1.8f) : (takipSira == 1 ? new Vector3(0.9f, 0, -1.8f) : new Vector3(0f, 0, -3.2f));
        var hedef = k.position + k.rotation * ofset;
        if (NavMesh.SamplePosition(hedef, out var nh, 1.5f, ~0)) hedef = nh.position;
        float mm = Vector3.Distance(transform.position, hedef);
        if (mm > 0.8f)
        {
            Duruyor = false; ag.isStopped = false; ag.speed = mm > 6f ? 3.6f : (mm > 2.5f ? 2.6f : 1.6f);
            yolT -= dt; if (yolT <= 0) { yolT = 0.3f; ag.SetDestination(hedef); }
            // yürürken silah kalkık (yakın mesafe): kendi sektörüne bakar
            a.nisanAgirlik = Mathf.MoveTowards(a.nisanAgirlik, 0.8f, dt * 2f); a.nisanNoktasi = SektorBakis(k, dt) + Vector3.up * 1.3f;
            YurumeAnim();
        }
        else
        {
            Duruyor = true; ag.isStopped = true;
            var bakis = SektorBakis(k, dt); Bak(bakis);
            a.nisanNoktasi = bakis + Vector3.up * 1.3f; a.nisanAgirlik = Mathf.MoveTowards(a.nisanAgirlik, 0.85f, dt * 2f);
            a.Durum(o.GetComponent<BodycamKontrol>() && o.GetComponent<BodycamKontrol>().ComelOran > 0.5f ? "B_crouch_firing" : "A_Rifle_Aiming_Idle", 0.3f);
        }
    }

    // ekip sektörü: 0 sol (-55°), 1 sağ (+55°), 2 arka (180°); yavaş tarama; yakında açık/aralık kapı varsa ona doğrultur
    float taramaFaz = -1f; Kapi izlenenKapi; float kapiT;
    Vector3 SektorBakis(Transform k, float dt)
    {
        if (taramaFaz < 0) taramaFaz = Random.value * 6.28f;
        taramaFaz += dt * 0.6f;
        kapiT -= dt;
        if (kapiT <= 0)
        {
            kapiT = 0.7f; izlenenKapi = null; float en = 7f * 7f;
            foreach (var kp in Kapi.Hepsi)
            {
                if (!kp) continue; var d = kp.transform.position - transform.position; d.y = 0; float m = d.sqrMagnitude; if (m > en || m < 0.8f) continue;
                float aci = Vector3.SignedAngle(k.forward, d, Vector3.up);
                bool sektorde = takipSira == 0 ? (aci < 20f && aci > -150f) : (takipSira == 1 ? (aci > -20f && aci < 150f) : Mathf.Abs(aci) > 100f);
                if (sektorde && !Physics.Linecast(transform.position + Vector3.up * 1.5f, kp.transform.position + Vector3.up * 1.2f + kp.transform.right * (kp.genislik * 0.5f), ~0, QueryTriggerInteraction.Ignore)) { en = m; izlenenKapi = kp; }
            }
        }
        if (izlenenKapi) return izlenenKapi.transform.position + izlenenKapi.transform.right * (izlenenKapi.genislik * 0.5f);
        float taban = takipSira == 0 ? -55f : (takipSira == 1 ? 55f : 180f);
        float yon = taban + Mathf.Sin(taramaFaz) * (takipSira == 2 ? 35f : 28f);
        return transform.position + Quaternion.Euler(0, yon, 0) * k.forward * 7f;
    }

    bool BaskasiKelepceliyor(Uyum u) { foreach (var b in Hepsi) if (b != this && b.kelepceHedef == u) return true; return false; }
    void Bak(Vector3 p) { var f = p - transform.position; f.y = 0; if (f.sqrMagnitude > 0.05f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(f), 1f - Mathf.Exp(-Time.deltaTime * 6f)); }

    static int Kovanlar;
    void KovanAzalt() => Kovanlar--;

    void Ates(float mesafe, bool hareket, bool comel)
    {
        var uc = a.NamluUcu; var hedefP = hedefT.position + Random.insideUnitSphere * 0.05f;
        float sp = (1.2f + mesafe * 0.07f) * (hareket ? 1.8f : 1f) * (comel ? 0.7f : 1f) * (gorSure < tepki + 0.6f ? 1.6f : 1f) * (a.kolYarasi > 0 ? 2.2f : 1f) * (Zorluk == 0 ? 1.45f : (Zorluk == 2 ? 0.78f : 1f)) * (1f + Baski * 0.9f) * (Balistik.HikayeModu ? 1.5f : 1f);   // hikâyede düşman isabeti düşük
        var yon = Quaternion.Euler(Random.Range(-sp, sp), Random.Range(-sp, sp), 0) * (hedefP - uc).normalized;
        if (Rehine.Ornek && !Rehine.Ornek.Olu && Physics.Raycast(uc, (hedefP - uc).normalized, out var on, Vector3.Distance(uc, hedefP), ~0, QueryTriggerInteraction.Ignore) && on.collider.GetComponentInParent<Rehine>()) return;   // rehine arada: ateş etme
        a.AtesTepme(); SonAtes = Time.time;
        if (Baskin) { var uy = GetComponent<Uyum>(); if (uy) { uy.SonTehdit = Time.time; uy.MoralArt(0.04f); } }
        sarjor--; if (sarjor <= 0) { doldurT = 2.4f; seriKalan = 0; Telsiz.Konus(a, "sarjor"); if (siperDurum == S.Yok) siperAraT = 0; }
        var vurulanlar = Physics.RaycastAll(uc, yon, 120f, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(vurulanlar, (x, y) => x.distance.CompareTo(y.distance));
        float menzil = 120f;
        { float ilk = 120f; foreach (var h0 in vurulanlar) if (!h0.collider.transform.IsChildOf(transform)) { ilk = h0.distance; break; } Bastirma.MermiGecti(uc, yon, ilk); }   // yakından geçen mermi: bastırma (ilk engele kadar)
        foreach (var h in vurulanlar)
        {
            if (h.collider.transform.IsChildOf(transform)) continue;
            menzil = h.distance;
            var v = h.collider.GetComponentInParent<IVurulabilir>();
            if (v != null)
            {
                Istatistik.Atan = a.ad;
                // dost botlar (Marcus, ekip) düşmana yarı hasar: çatışmayı oyuncudan önce bitirip sahneyi boşaltıyorlardı (hikâye bölümleri)
                float dostK = PrologAkisi.Ornek && OyuncuHedef.Ornek && a.takim == OyuncuHedef.Ornek.takim && !(v is OyuncuHedef) ? 0.45f : 1f;
                v.Vur(Balistik.DusmanHasari(hasar, h.distance, v is OyuncuHedef) * dostK, h.point, yon, a.takim);   // mesafe düşüşü + zorluk
                if (v.Takim != a.takim && (v is Asker ka && ka.Olu || v is OyuncuHedef ko && ko.Olu)) Telsiz.Konus(a, "indirdim");
            }
            else { Yuzey.Isabet(h, yon, 9f, false); break; }   // yüzey sesi/parçacık/delik, itme, kırılabilir eşya
            if (h.rigidbody && !h.rigidbody.isKinematic) h.rigidbody.AddForceAtPosition(yon * 9f, h.point, ForceMode.Impulse);
            break;
        }
        // mermi oyuncunun yanından geçti: vızıltı + baskı
        var o = OyuncuHedef.Ornek; var kamera = Camera.main;
        if (o && kamera && !o.Olu && o.takim != a.takim)
        {
            var kp = kamera.transform.position; float t = Vector3.Dot(kp - uc, yon);
            if (t > 2f && t < menzil + 0.5f) { var en = uc + yon * t; float u = Vector3.Distance(en, kp); if (u < 1.6f && u > 0.25f) IsabetGostergesi.Vizilti(en, u); }
        }
        // hedefin yanından geçen mermi düşman botu da baskılar
        foreach (var b in Hepsi)
        {
            if (b == this || b.a.Olu || b.a.takim == a.takim || !b.a.Gogus) continue;
            var gp = b.a.Gogus.position; float t = Vector3.Dot(gp - uc, yon); if (t < 1f || t > menzil + 1f) continue;
            if (Vector3.Distance(uc + yon * t, gp) < 1.4f) b.Bastir(uc, 0.18f);
        }
        namluIsik.transform.position = uc; namluIsik.enabled = true;
        var kam = Camera.main ? Camera.main.transform : null;
        alev.position = uc + yon * 0.05f; alev.rotation = kam ? Quaternion.LookRotation(alev.position - kam.position) * Quaternion.Euler(0, 0, Random.Range(0, 360f)) : Quaternion.identity;
        alev.gameObject.SetActive(true); alevSure = 0.04f;
        if (BodycamEfekt.Ornek && Random.value < 0.3f) BodycamEfekt.Ornek.Duman(uc, yon);
        if (kovanOrnegi && Kovanlar < 60)
        {   // boş kovan: silahın sağından fırlar, yere düşüp seker
            var sag = a.silah ? a.silah.right : transform.right;
            var kv = Instantiate(kovanOrnegi, uc - yon * 0.45f + sag * 0.04f, Random.rotation); kv.SetActive(true);
            var rb = kv.GetComponent<Rigidbody>() ?? kv.AddComponent<Rigidbody>(); rb.mass = 0.012f; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.linearVelocity = sag * Random.Range(1.8f, 2.6f) + Vector3.up * Random.Range(1f, 1.6f); rb.angularVelocity = Random.insideUnitSphere * 25f;
            Kovanlar++; Destroy(kv, 7f); Invoke(nameof(KovanAzalt), 7f);
        }
        // baskında polis takımı susturuculu: tok, kısa ses; yalnız yakından duyulur
        bool sus = Baskin && a.takim == 0; var ac = sus ? VurusSes.Rastgele("sus_tufek") : null;
        if (!ac && atisSesleri != null && atisSesleri.Length > 0) ac = atisSesleri[Random.Range(0, atisSesleri.Length)];
        if (OyunSes.Ornek && ac) OyunSes.Ornek.Cal3B(ac, uc, sus ? 0.75f : 0.9f);
        foreach (var b in Hepsi) if (b != this && b.a.takim != a.takim) b.Duydu(uc, sus ? 12f : 35f);
    }
}

// Takım koordinasyonu: son temas bilgisi (telsiz), dolu siper noktaları, yandan dolaşma ataması.
public static class BotTakim
{
    static readonly Vector3[] temas = new Vector3[2]; static readonly float[] temasT = { -99f, -99f };
    static readonly float[] sonGuncelleme = { 0f, 0f }, sonSarma = { -99f, -99f };
    static readonly Dictionary<Bot, Vector3> catisan = new Dictionary<Bot, Vector3>();
    static readonly List<Vector3> dolu = new List<Vector3>();

    public static void Bildir(int t, Vector3 p, Bot kim) { t = Mathf.Clamp(t, 0, 1); temas[t] = p; temasT[t] = Time.time; catisan[kim] = p; }
    public static bool TazeTemas(int t, float sure, out Vector3 p) { t = Mathf.Clamp(t, 0, 1); p = temas[t]; return Time.time - temasT[t] < sure; }

    public static List<Vector3> DoluSiperler(Bot ben)
    {
        dolu.Clear();
        foreach (var b in Bot.Hepsi) if (b && b != ben && b.Asker && !b.Asker.Olu && b.Asker.takim == ben.Asker.takim) dolu.Add(b.transform.position);
        return dolu;
    }

    /// <summary>Saniyede bir: aynı düşmanla iki ve daha fazla bot çatışıyorsa en uygun olanı yandan dolaştır (takım başına 12 sn'de bir).</summary>
    public static void Guncelle(int t)
    {
        t = Mathf.Clamp(t, 0, 1);
        if (Time.time - sonGuncelleme[t] < 1f) return; sonGuncelleme[t] = Time.time;
        var liste = new List<Bot>();
        foreach (var b in Bot.Hepsi) if (b && b.Asker && !b.Asker.Olu && b.Asker.takim == t && b.Catisiyor) liste.Add(b);
        foreach (var b in Bot.Hepsi) if (b && b.Asker && b.Asker.takim == t && b.Sariyor) return;   // zaten dolaşan var
        if (liste.Count < 2 || Time.time - sonSarma[t] < 12f) return;
        var hedef = liste[0].SonGorulen; int ayni = 0;
        foreach (var b in liste) if ((b.SonGorulen - hedef).sqrMagnitude < 8f * 8f) ayni++;
        if (ayni < 2) return;
        // hedefe en uzak, cesur olmayan bot dolaşır
        Bot sec = null; float enUzak = -1;
        foreach (var b in liste) { if (b.cesur && liste.Count > 2) continue; float m = (b.transform.position - hedef).sqrMagnitude; if (m > enUzak) { enUzak = m; sec = b; } }
        if (sec && sec.Sar(hedef)) sonSarma[t] = Time.time;
    }
}
