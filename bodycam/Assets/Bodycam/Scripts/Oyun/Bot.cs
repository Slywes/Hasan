using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Bot yapay zekâsı: rota boyunca ilerler; düşmanı görünce (ya da silah sesi duyunca) durur/çömelir, tepki süresinden sonra seri atar.
// İsabet mesafe, hareket ve çömelmeye bağlı. Düşman kaybolursa son görülen yere gider.
[RequireComponent(typeof(Asker))]
public class Bot : MonoBehaviour
{
    public static readonly List<Bot> Hepsi = new List<Bot>();
    public static bool Aktif;                       // maç başlayınca true
    public static int Zorluk = 1;                   // 0 kolay, 1 normal, 2 zor (menü): tepki süresi, algı hızı, isabet
    public Vector3[] rota;
    public float tepki = 0.5f, hasar = 24f, atisAraligi = 0.105f, gorus = 45f;
    public AudioClip[] atisSesleri;
    public Material alevMalzeme;
    public GameObject kovanOrnegi;
    public bool cesur;                              // ayakta çatışır (diğerleri çömelir)
    public static float CanliBaslangic = -99f;      // raunt kiplerinde raundun başladığı an (ilk saniyeler koşarak ilerlenir)

    // raunt kipleri: maç yöneticisinin verdiği görev (çatışma her zaman önce gelir)
    public enum Gorev { Rota, Git, Tut, Kur, Coz, RehineAl, Goturme, BombaAl }
    public Gorev gorev = Gorev.Rota;
    public Vector3 gorevNokta, bakisNokta;
    Vector3[] gorevYol; int yolI; float islemT;
    public bool Duruyor { get; private set; }        // görev noktasında bekliyor (takılma sayılmaz)
    float korT, kacT; Vector3 kacYon;

    /// <summary>Flaşla kör: görüş yok, ateş yok, gözünü kapatıp sendeler.</summary>
    public void Kor(float sure) { korT = Mathf.Max(korT, sure); gorSure = 0; hedefT = null; d = D.Ara; araSure = sure + 2f; }

    /// <summary>Yakına düşman bombası düştü: el bombasından kaçar.</summary>
    public void BombaDuydu(Vector3 p, Firlatma.Tur tur, int atanTakim)
    {
        if (a == null || a.Olu || atanTakim == a.takim || tur != Firlatma.Tur.ElBombasi) return;
        var y = transform.position - p; y.y = 0; if (y.sqrMagnitude < 0.01f) y = -transform.forward;
        kacYon = y.normalized; kacT = 2.2f;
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
    }

    Asker a; NavMeshAgent ag;
    public string Teshis => ag ? $"{d}/{rotaI}/{ag.pathStatus}/{(ag.hasPath ? ag.remainingDistance : -1):F1}/{(ag.isOnNavMesh ? (ag.isStopped ? "dur" : "git") : "agyok")}/{(hedefT ? hedefT.name : "-")}" : "-";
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
    }
    void OnEnable() { Hepsi.Add(this); OyunSes.SilahSesi += Duydu; }
    void OnDisable() { Hepsi.Remove(this); OyunSes.SilahSesi -= Duydu; if (Bomba.Ornek && a && Bomba.Ornek.CozenBot == a) Bomba.Ornek.CozenBot = null; }
    void OnDestroy() { if (namluIsik) Destroy(namluIsik.gameObject); if (alev) Destroy(alev.gameObject); }

    void Duydu(Vector3 p)
    {
        if (!Aktif || a.Olu || d == D.Catis || Vector3.Distance(p, transform.position) > 35f) return;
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
        foreach (var b in Hepsi) if (b != this && !b.a.Olu && b.a.takim != a.takim && b.a.Gogus) Dene(b.a.Gogus, b.a, b.transform);
        var o = OyuncuHedef.Ornek;
        if (o && !o.Olu && o.takim != a.takim) Dene(o.NisanNoktasi, o, o.transform);
        if (en != hedefT) gorSure = 0;
        hedefT = en; hedefV = enV;
        return en != null;
    }

    void Update()
    {
        if (a.Olu) { enabled = false; namluIsik.enabled = false; alev.gameObject.SetActive(false); return; }
        float dt = Time.deltaTime;
        alevSure -= dt; if (alevSure <= 0) { namluIsik.enabled = false; alev.gameObject.SetActive(false); }
        if (!Aktif || OyunMenu.Acik) { if (ag && ag.isOnNavMesh) ag.isStopped = true; a.Durum("A_Rifle_Idle"); return; }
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
        if (taramaT <= 0) { taramaT = 0.2f; bool gor = Tara(); if (gor) d = D.Catis; else if (d == D.Catis) { d = D.Ara; araSure = 6f; } }

        if (d == D.Catis && hedefT)
        {
            IslemKes(); Duruyor = false;
            sonGorulen = hedefT.position; gorSure += dt;
            float m = Vector3.Distance(transform.position, hedefT.position);
            bool cok = !cesur && a.can < 70f || !cesur && m > 14f || a.bacakYarasi > 0;
            yolT -= dt;
            if (ag.isOnNavMesh) { ag.isStopped = m < 22f; if (!ag.isStopped && yolT <= 0) { yolT = 0.4f; ag.SetDestination(hedefT.position); } }   // her karede yeniden yol aramak ilerlemeyi durduruyordu
            var fark = hedefT.position - transform.position; fark.y = 0;
            if (fark.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(fark), 1f - Mathf.Exp(-dt * 7f));
            a.nisanNoktasi = hedefT.position; a.nisanAgirlik = Mathf.MoveTowards(a.nisanAgirlik, 1f, dt * 4f);
            bool hareket = ag.velocity.sqrMagnitude > 0.2f;
            a.Durum(hareket ? "B_walking_firing" : (cok ? "B_crouch_firing" : (seriKalan > 0 ? "B_standing_firing" : "A_Rifle_Aiming_Idle")), 0.2f);
            // seri atış: tepki süresinden sonra 3-6 mermi, sonra kısa ara
            // algı + tepki: zorluğa göre (kolay 1,6×, zor 0,7×); uzak ve hareketsiz hedef daha geç fark edilir
            float zt = Zorluk == 0 ? 1.6f : (Zorluk == 2 ? 0.7f : 1f);
            float algi = tepki * zt * (1f + Mathf.Clamp01((m - 10f) / 30f) * 0.8f);
            if (gorSure > algi)
            {
                seriBekle -= dt; atesT -= dt;
                if (seriKalan <= 0 && seriBekle <= 0) { seriKalan = Random.Range(3, 7); }
                if (seriKalan > 0 && atesT <= 0) { Ates(m, hareket, cok); atesT = atisAraligi; seriKalan--; if (seriKalan <= 0) seriBekle = Random.Range(0.35f, 0.9f); }
            }
            return;
        }
        a.nisanAgirlik = Mathf.MoveTowards(a.nisanAgirlik, 0f, dt * 2f);
        if (!ag.isOnNavMesh) return;
        ag.isStopped = false;
        if (d == D.Ara)
        {
            araSure -= dt; ag.speed = 2.2f; yolT -= dt; if (yolT <= 0) { yolT = 0.5f; ag.SetDestination(sonGorulen); }
            if (araSure <= 0 || (!ag.pathPending && ag.remainingDistance < 1f)) d = D.Ilerle;
        }
        else if (gorev != Gorev.Rota) { GorevAdim(dt); return; }
        else if (rota != null && rota.Length > 0)
        {
            ag.speed = (Time.timeSinceLevelLoad < 10f || Kosarak ? 3.6f : 2.0f) * (a.bacakYarasi > 0 ? 0.5f : 1f);
            yolT -= dt; if (yolT <= 0 || !ag.hasPath) { yolT = 0.6f; ag.SetDestination(rota[Mathf.Min(rotaI, rota.Length - 1)]); }
            if (!ag.pathPending && ag.hasPath && ag.remainingDistance < 1.2f && rotaI < rota.Length - 1) { rotaI++; yolT = 0; }
        }
        float v = ag.velocity.magnitude;
        a.Durum(v > 2.6f ? "A_Rifle_Run_1" : (v > 0.2f ? "A_Walk_With_Rifle" : "A_Rifle_Idle"), 0.3f);
        // ayak kaymasın: yürüme/koşu animasyonunun hızı gerçek hıza göre (klip ~1,45 / ~3,6 m/sn)
        a.Hiz("A_Walk_With_Rifle", Mathf.Clamp(v / 1.45f, 0.7f, 1.5f)); a.Hiz("A_Rifle_Run_1", Mathf.Clamp(v / 3.6f, 0.75f, 1.3f));
    }

    void IslemKes()
    {
        if (islemT > 0) islemT = 0;
        if (gorev == Gorev.Coz && Bomba.Ornek && Bomba.Ornek.CozenBot == a) Bomba.Ornek.CozenBot = null;
    }

    bool Kosarak => Time.time - CanliBaslangic < 14f;

    void GorevAdim(float dt)
    {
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
            ag.speed = hiz * (a.bacakYarasi > 0 ? 0.5f : 1f); ag.isStopped = hiz <= 0f;
            yolT -= dt; if (yolT <= 0 || !ag.hasPath) { yolT = 0.5f; ag.SetDestination(hedef); }
            a.nisanAgirlik = Mathf.MoveTowards(a.nisanAgirlik, 0f, dt * 2f);
            a.Durum(v > 2.6f ? "A_Rifle_Run_1" : (v > 0.2f ? "A_Walk_With_Rifle" : "A_Rifle_Idle"), 0.3f);
            a.Hiz("A_Walk_With_Rifle", Mathf.Clamp(v / 1.45f, 0.7f, 1.5f)); a.Hiz("A_Rifle_Run_1", Mathf.Clamp(v / 3.6f, 0.75f, 1.3f));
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
                islemT += dt;
                if (islemT >= b.kurmaSure + 0.3f) { b.Kur(transform.position + transform.forward * 0.45f, m ? Mathf.Max(0, m.BolgeBul(transform.position)) : 0, a.ad); gorev = Gorev.Tut; islemT = 0; }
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
                if (r && !r.Olu && r.hal == Rehine.Hal.Bekliyor) { r.Goturmeye(transform); gorev = Gorev.Goturme; Duruyor = false; }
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

    static int Kovanlar;
    void KovanAzalt() => Kovanlar--;

    void Ates(float mesafe, bool hareket, bool comel)
    {
        var uc = a.NamluUcu; var hedefP = hedefT.position + Random.insideUnitSphere * 0.05f;
        float sp = (1.2f + mesafe * 0.07f) * (hareket ? 1.8f : 1f) * (comel ? 0.7f : 1f) * (gorSure < tepki + 0.6f ? 1.6f : 1f) * (a.kolYarasi > 0 ? 2.2f : 1f) * (Zorluk == 0 ? 1.45f : (Zorluk == 2 ? 0.78f : 1f));
        var yon = Quaternion.Euler(Random.Range(-sp, sp), Random.Range(-sp, sp), 0) * (hedefP - uc).normalized;
        if (Rehine.Ornek && !Rehine.Ornek.Olu && Physics.Raycast(uc, (hedefP - uc).normalized, out var on, Vector3.Distance(uc, hedefP), ~0, QueryTriggerInteraction.Ignore) && on.collider.GetComponentInParent<Rehine>()) return;   // rehine arada: ateş etme
        a.AtesTepme();
        var vurulanlar = Physics.RaycastAll(uc, yon, 120f, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(vurulanlar, (x, y) => x.distance.CompareTo(y.distance));
        foreach (var h in vurulanlar)
        {
            if (h.collider.transform.IsChildOf(transform)) continue;
            var v = h.collider.GetComponentInParent<IVurulabilir>();
            if (v != null) { Istatistik.Atan = a.ad; v.Vur(hasar, h.point, yon, a.takim); }
            else if (BodycamEfekt.Ornek) { BodycamEfekt.Ornek.Vurus(h.point, h.normal, h.collider); BodycamEfekt.Ornek.Delik(h); }
            if (h.rigidbody && !h.rigidbody.isKinematic) h.rigidbody.AddForceAtPosition(yon * 9f, h.point, ForceMode.Impulse);
            break;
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
        if (OyunSes.Ornek && atisSesleri != null && atisSesleri.Length > 0) OyunSes.Ornek.Cal3B(atisSesleri[Random.Range(0, atisSesleri.Length)], uc, 0.9f);
        foreach (var b in Hepsi) if (b != this && b.a.takim != a.takim) b.Duydu(uc);
    }
}
