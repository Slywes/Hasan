using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations;
using UnityEngine.Playables;

// Sivil (polis baskını): her biri farklı kişilikte (NpcKisilik: klip varyantları, hız, tepki gecikmesi, titreme, stiller).
//   tip Donar: olduğu yerde siner (kendine sarılır / kollarıyla yüzünü korur), titrer, bir süre sonra ağlayabilir
//   tip Kacar: panikle koşar, bir köşede çömelip saklanır
//   tip Saklanir: siper alıp çömelir, sessizce bekler; polis yaklaşınca yalvarır
//   tip Uyumsuz: bağırır, söylenir, öfke/tiksinti/küçümseme; polis bağırdıkça yumuşar
//   tip Rehine: elleri arkada diz çökmüş başlar, kaçamaz; ağlar, polisi görünce yalvarır
//   tip KorurAnne: polise sırtını döner, kambur kısa adımlarla çocuğuna (ya da korunan noktaya) koşar, çömelip ona sarılır,
//                 sonra dönüp bir eliyle "dur" der, yalvarır ("Hayır, lütfen… çocuğum"). Çocuk (cocuk=true) annesi gelince ona sokulur.
// Teslim: eller havada (çoğu "kale direği": kollar yana açık, avuçlar öne), yavaş öne/geri adım, başını sağa sola çevirir
//         (kaçış arar), kollar titrer, omuzlar kalkık; ikinci emirde (ya da birkaç saniye sonra) diz çöker.
// Başlangıç etkinliği (kişiliğe göre): ayakta bekleme, konuşma, oturma (TV), uyuklama, telefon, sigara, volta.
// Bağırılınca: ırkilir → eller havada (stile göre) → diz çöker (ağırlık aktarımıyla) → eller başta. Kelepçe: diz çökmüş, eller arkada.
// Flaş: elleri yüzünde sersemler. Vurulursa: ağırsa yere düşüp kıvranır (yaralı, güvenceye alınabilir), ölürse ragdoll.
// Yüz (Yuz) duruma göre katmanlı ifade, ses (Telsiz.Bagir) çalarken dudaklar sesi izler.
[DefaultExecutionOrder(100)]
public class Sivil : MonoBehaviour, IVurulabilir
{
    public static readonly List<Sivil> Hepsi = new List<Sivil>();
    public enum Tip { Donar, Kacar, Saklanir, Uyumsuz, Rehine, KorurAnne }
    public enum Rol { Bekle, Konus, Yuru, Kos, Sin, ElKaldir, DizCok, Kelepceli, Saskin, Yalvar, Vurulma, Oturma, Saklan, Uyu, Ofke, Aglama, Yarali, EtrafaBak, OturKorku, Aktivite }
    public Tip tip;
    [System.Serializable] public class RolKlip { public Rol rol; public AnimationClip[] klipler; }
    public RolKlip[] animasyonlar = new RolKlip[0];
    public float can = 100f;
    public bool cocuk;                            // çocuk (küçük ölçek, ince ses); annesi (KorurAnne) onu korur
    public Transform korunan;                     // KorurAnne'nin koşacağı yer/kişi (boşsa en yakın çocuk)
    public string replikOnek;                     // kişiye özel replik (ör. "sivil_sedir_gulay"): ilk panik, "_teslim", "_bulundu"; yoksa genel anahtarlar
    public int Takim => -2;
    public bool Olu { get; private set; }

    Uyum uyum; Yuz yuz; NpcBeden beden; NpcKisilik kis; Animator an; NavMeshAgent ajan; Rigidbody[] govdeler;
    PlayableGraph graf; AnimationMixerPlayable mix; readonly List<AnimationClipPlayable> oyn = new List<AnimationClipPlayable>();
    readonly Dictionary<Rol, List<int>> rolIndeks = new Dictionary<Rol, List<int>>(); readonly Dictionary<Rol, int> secim = new Dictionary<Rol, int>();
    float[] ag = new float[0]; int aktif = -1; Rol aktifRol;
    enum D { Sakin, Panik, Saklaniyor, Sinmis, Itiraz, Teslim, Kelepceli, Yarali, Sersem, Olu, Koruma }
    D d = D.Sakin, sersemOnce; float durT, sesT, tepkiGecikme, perde, varyantT, sersemSure, ifadeT; Vector3 tehdit; System.Random rnd;
    bool ilkReplik, bulunduReplik, dizEmri; float adimT; int adimYon; Sivil korunanSivil;
    /// <summary>Annesi tarafından korunuyor (çocuk sokulur).</summary>
    public bool Korunuyor => Time.time - korunmaZamani < 0.4f;
    float korunmaZamani = -9f; float[] tabanHiz = new float[0];
    NpcKisilik.Etkinlik etkinlik; bool tepkiBekliyor; Transform bas; Ifade3 itirazYuz;
    enum Ifade3 { Ofke, Tiksinti, Kucumseme }

    void Awake()
    {
        rnd = new System.Random(GetInstanceID() * 7919);
        uyum = GetComponent<Uyum>(); yuz = GetComponent<Yuz>(); an = GetComponent<Animator>(); ajan = GetComponent<NavMeshAgent>(); kis = GetComponent<NpcKisilik>();
        beden = GetComponent<NpcBeden>(); if (!beden && an && an.isHuman) beden = gameObject.AddComponent<NpcBeden>();
        govdeler = GetComponentsInChildren<Rigidbody>(); foreach (var r in govdeler) r.isKinematic = true;
        perde = kis ? kis.perde : 0.9f + R(0.22f);
        tepkiGecikme = kis ? kis.tepkiGecikmesi : 0.15f + R(0.5f);
        if (uyum)
        {
            uyum.supheli = false;
            uyum.TeslimOldu += _ => TeslimOl(); uyum.Kelepcelendi += _ => Kelepcelendi(); uyum.Sersemledi += (_, g) => Sersemle(g);
        }
        if (an) { bas = an.GetBoneTransform(HumanBodyBones.Head); GrafKur(); }
    }
    float R(float m) => (float)rnd.NextDouble() * m;

    void OnEnable() { Hepsi.Add(this); OyunSes.SilahSesi += SesDuydu; }
    void OnDisable() { Hepsi.Remove(this); OyunSes.SilahSesi -= SesDuydu; }
    void OnDestroy() { if (graf.IsValid()) graf.Destroy(); }

    void Start()
    {
        // tip ve kişilik Awake'ten sonra atanmış olabilir: tipe bağlı her şey burada
        // sivilin yol ajanı fiziği yok sayıp oyuncu kapsülüne giriyordu: kapsül her karede sivilin tepesine itiliyor (2–3 m sıçrama, çatıya çıkma)
        var oyCC = OyuncuHedef.Ornek ? OyuncuHedef.Ornek.GetComponent<CharacterController>() : FindFirstObjectByType<BodycamKontrol>()?.GetComponent<CharacterController>();
        if (oyCC) foreach (var c in GetComponentsInChildren<Collider>(true)) if (c) Physics.IgnoreCollision(c, oyCC, true);
        if (uyum) uyum.moral = tip == Tip.Uyumsuz ? 0.75f + R(0.2f) : (tip == Tip.Rehine ? 0.15f : 0.25f + R(0.35f) + (kis ? kis.cesaret * 0.15f : 0f));
        if (ajan && !ajan.enabled) { ajan.enabled = true; if (NavMesh.SamplePosition(transform.position, out var h, 2f, ~0)) ajan.Warp(h.position); }
        if (ajan && ajan.isOnNavMesh) { ajan.isStopped = true; ajan.speed = 1.3f; }
        if (yuz) yuz.bakisHedefi = Camera.main ? Camera.main.transform : null;
        etkinlik = kis ? kis.baslangic : NpcKisilik.Etkinlik.Rastgele;
        if (etkinlik == NpcKisilik.Etkinlik.Rastgele)
        {
            float z = R(1f);
            etkinlik = z < 0.22f ? NpcKisilik.Etkinlik.Bekle : z < 0.36f ? NpcKisilik.Etkinlik.Konus : z < 0.5f ? NpcKisilik.Etkinlik.Oturma : z < 0.64f ? NpcKisilik.Etkinlik.Uyu
                     : z < 0.8f ? NpcKisilik.Etkinlik.Telefon : z < 0.9f ? NpcKisilik.Etkinlik.Sigara : NpcKisilik.Etkinlik.Volta;
        }
        if ((etkinlik == NpcKisilik.Etkinlik.Oturma || etkinlik == NpcKisilik.Etkinlik.Uyu) && !OturakVar()) etkinlik = R(1f) < 0.5f ? NpcKisilik.Etkinlik.Telefon : NpcKisilik.Etkinlik.Bekle;
        if (tip == Tip.Rehine) { d = D.Teslim; durT = 10f; if (uyum) uyum.hal = Uyum.Hal.Teslim; if (beden) { beden.bacak = NpcBeden.Bacak.DizCok; beden.kol = NpcBeden.Kol.Arkada; } Oynat(Rol.DizCok); }
        else Oynat(SakinRol());
        if (kis && kis.telefon) kis.telefon.gameObject.SetActive(d == D.Sakin && etkinlik == NpcKisilik.Etkinlik.Telefon);
        if (kis && kis.sigara) kis.sigara.gameObject.SetActive(d == D.Sakin && etkinlik == NpcKisilik.Etkinlik.Sigara);
    }

    // oturma için arkada/altta oturak (sandalye, kanepe) var mı
    bool OturakVar()
    {
        var p = transform.position + Vector3.up * 0.9f - transform.forward * 0.1f;
        if (Physics.Raycast(p, Vector3.down, out var h, 0.8f, ~0, QueryTriggerInteraction.Ignore) && !h.collider.transform.IsChildOf(transform))
        { float y = h.point.y - transform.position.y; return y > 0.28f && y < 0.65f; }
        return false;
    }

    Rol SakinRol() => etkinlik switch
    {
        NpcKisilik.Etkinlik.Konus => Rol.Konus, NpcKisilik.Etkinlik.Oturma => Rol.Oturma, NpcKisilik.Etkinlik.Uyu => Rol.Uyu,
        NpcKisilik.Etkinlik.Telefon or NpcKisilik.Etkinlik.Sigara => Rol.Aktivite, NpcKisilik.Etkinlik.Volta => Rol.Yuru, _ => Rol.Bekle
    };

    void GrafKur()
    {
        // kişiliğin setleri + bileşenin kendi animasyonları (yedek şablonlar yalnız bunu doldurur)
        var tum = new List<RolKlip>(animasyonlar ?? new RolKlip[0]); if (kis && kis.setler != null) tum.AddRange(kis.setler);
        int n = 0; foreach (var rk in tum) if (rk.klipler != null) foreach (var c in rk.klipler) if (c) n++;
        if (n == 0) return;
        graf = PlayableGraph.Create("Sivil_" + name); graf.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
        var o = AnimationPlayableOutput.Create(graf, "c", an);
        mix = AnimationMixerPlayable.Create(graf, n); ag = new float[n]; tabanHiz = new float[n];
        float hiz = kis ? kis.hiz : 1f; int i = 0;
        var tekil = new Dictionary<AnimationClip, int>();
        foreach (var rk in tum)
        {
            if (rk.klipler == null) continue;
            if (!rolIndeks.TryGetValue(rk.rol, out var l)) rolIndeks[rk.rol] = l = new List<int>();
            foreach (var c in rk.klipler)
            {
                if (!c) continue;
                if (tekil.TryGetValue(c, out var var0)) { l.Add(var0); continue; }
                var p = AnimationClipPlayable.Create(graf, c); p.SetApplyFootIK(true);
                tabanHiz[i] = hiz * (0.92f + R(0.16f)); p.SetSpeed(tabanHiz[i]); p.SetTime(R(c.length));    // kişiye özgü hız ve faz
                graf.Connect(p, 0, mix, i); oyn.Add(p); tekil[c] = i; l.Add(i); i++;
            }
        }
        foreach (var kv in rolIndeks) if (kv.Value.Count > 0) secim[kv.Key] = kv.Value[(kis ? Mathf.Abs(kis.tohum * 31 + (int)kv.Key * 7) : rnd.Next(1000)) % kv.Value.Count];
        o.SetSourcePlayable(mix); graf.Play();
    }

    bool Var(Rol r) => secim.ContainsKey(r);
    Rol Yedek(Rol r) => r switch
    {
        Rol.Konus => Rol.Bekle, Rol.Yuru => Rol.Bekle, Rol.Kos => Rol.Yuru, Rol.Sin => Var(Rol.Saklan) ? Rol.Saklan : Rol.Bekle, Rol.Saklan => Var(Rol.Sin) ? Rol.Sin : Rol.Bekle,
        Rol.ElKaldir => Var(Rol.Sin) ? Rol.Sin : Rol.Bekle, Rol.DizCok => Var(Rol.Sin) ? Rol.Sin : Rol.Bekle, Rol.Kelepceli => Var(Rol.DizCok) ? Rol.DizCok : Rol.Sin,
        Rol.Saskin => Var(Rol.EtrafaBak) ? Rol.EtrafaBak : Rol.Bekle, Rol.Yalvar => Var(Rol.Sin) ? Rol.Sin : Rol.Bekle, Rol.Vurulma => Rol.Sin, Rol.Oturma => Rol.Bekle,
        Rol.Uyu => Var(Rol.Oturma) ? Rol.Oturma : Rol.Bekle, Rol.Ofke => Var(Rol.Konus) ? Rol.Konus : Rol.Bekle, Rol.Aglama => Var(Rol.Yalvar) ? Rol.Yalvar : Rol.Sin,
        Rol.Yarali => Rol.Yuru, Rol.EtrafaBak => Rol.Bekle, Rol.OturKorku => Var(Rol.Oturma) ? Rol.Oturma : Rol.Sin, Rol.Aktivite => Rol.Bekle, _ => Rol.Bekle
    };
    void Oynat(Rol r, bool bastan = false)
    {
        for (int k = 0; k < 4 && !Var(r); k++) r = Yedek(r);
        if (!Var(r)) return;
        int i = secim[r]; aktifRol = r; if (i == aktif && !bastan) return;
        aktif = i; varyantT = 6f + R(8f); if (i < oyn.Count) { oyn[i].SetSpeed(tabanHiz[i]); if (bastan) oyn[i].SetTime(0); }
    }
    // aynı rolde başka bir varyanta geç (korku bekleme çeşitleri)
    void VaryantDegistir()
    {
        if (!rolIndeks.TryGetValue(aktifRol, out var l) || l.Count < 2) return;
        int yeni = l[rnd.Next(l.Count)]; if (yeni == aktif) return;
        secim[aktifRol] = yeni; aktif = yeni;
    }

    void SesDuydu(Vector3 p)
    {
        if (Olu || d == D.Kelepceli || d == D.Teslim || d == D.Yarali) return;
        float m = Vector3.Distance(p, transform.position); if (m > 28f) return;
        tehdit = p; if (uyum) uyum.MoralDus(0.06f, 0.2f);
        if (beden && m < 18f) beden.Irkil(Mathf.Clamp01(1.2f - m / 18f));
        if (yuz) yuz.Tepki(Yuz.Ifade.Irkilme, Mathf.Clamp01(1.3f - m / 20f), 0.45f);
        if (d == D.Sakin && !tepkiBekliyor) { tepkiBekliyor = true; Invoke(nameof(Tepki), tepkiGecikme * (etkinlik == NpcKisilik.Etkinlik.Uyu ? 2.5f : 1f)); }
    }

    /// <summary>Polis bağırdı (oyuncu ya da takım): uyum zarı. Dışarıdan çağrılır (Bagirma).</summary>
    public void Bagirildi(Vector3 kaynak, int bakan)
    {
        if (Olu || !uyum) return;
        tehdit = kaynak;
        if (d == D.Teslim && durT > 0.8f) dizEmri = true;   // ikinci emir: diz çök
        if (beden) beden.Irkil(0.5f);
        if (d == D.Sakin) Tepki();
        bool teslim = uyum.Bagirildi(kaynak, bakan, tip == Tip.Uyumsuz ? 0.09f : 0.2f);
        if (yuz) yuz.Tepki(tip == Tip.Uyumsuz ? Yuz.Ifade.Ofke : Yuz.Ifade.Saskin, 0.8f, 0.6f);
        if (!teslim) Soyle(tip == Tip.Uyumsuz ? "sivil_defol" : "sivil_ne_oluyor");
    }

    void Tepki()
    {
        tepkiBekliyor = false;
        if (Olu || d != D.Sakin) return;
        Oynat(Rol.Saskin, true); durT = 0f;
        if (kis && kis.telefon) kis.telefon.gameObject.SetActive(false);
        if (kis && kis.sigara) kis.sigara.gameObject.SetActive(false);
        if (beden) { beden.Irkil(1f); beden.bacak = NpcBeden.Bacak.Ayakta; beden.kol = NpcBeden.Kol.Yok; }
        if (yuz) { yuz.Tepki(Yuz.Ifade.Irkilme, 1f, 0.5f); yuz.Goster(Yuz.Ifade.Saskin, 1f); }
        switch (tip)
        {
            case Tip.Donar: d = D.Sinmis; break;
            case Tip.Uyumsuz: d = D.Itiraz; IlkReplik("sivil_defol"); break;
            case Tip.Saklanir: d = D.Panik; KacisNoktasi(); break;
            case Tip.KorurAnne: d = D.Panik; IlkReplik("sivil_yardim"); KorumaNoktasi(); break;
            default: d = D.Panik; IlkReplik("sivil_yardim"); KacisNoktasi(); break;
        }
    }

    Vector3 kacis;
    void KacisNoktasi()
    {
        var uzak = transform.position - tehdit; uzak.y = 0; if (uzak.sqrMagnitude < 0.01f) uzak = -transform.forward;
        kacis = transform.position;
        for (int i = 0; i < 8; i++)
        {
            var p = transform.position + Quaternion.Euler(0, Random.Range(-70f, 70f), 0) * uzak.normalized * Random.Range(6f, 14f);
            if (NavMesh.SamplePosition(p, out var h, 3f, ~0)) { kacis = h.position; break; }
        }
        if (tip == Tip.Saklanir && Siper.Ara(transform.position, tehdit + Vector3.up * 1.3f, 9f, out var s)) kacis = s.gizlen;
    }

    // KorurAnne: çocuğa/korunana koş; yoksa tehditten uzak yakın bir siper/köşe
    void KorumaNoktasi()
    {
        korunanSivil = null; Transform h = korunan;
        if (!h) { float en = 15f; foreach (var s in Hepsi) if (s && s != this && s.cocuk && !s.Olu) { float m = Vector3.Distance(s.transform.position, transform.position); if (m < en) { en = m; korunanSivil = s; h = s.transform; } } }
        else korunanSivil = h.GetComponent<Sivil>();
        if (h)
        {   // korunanın tehdide göre arkasına değil, önüne (polis ile çocuk arasına) diz çökecek nokta
            var y = tehdit - h.position; y.y = 0; y = y.sqrMagnitude > 0.01f ? y.normalized : -h.forward;
            kacis = h.position + y * 0.55f;
            if (NavMesh.SamplePosition(kacis, out var nh, 1f, ~0)) kacis = nh.position;
            var cg = korunanSivil && korunanSivil.an ? korunanSivil.an.GetBoneTransform(HumanBodyBones.Chest) : null;
            if (beden) beden.sarilHedef = cg ? cg : h;
        }
        else { KacisNoktasi(); var u2 = kacis - transform.position; if (u2.magnitude > 4f) kacis = transform.position + u2.normalized * 4f; }
    }

    void TeslimOl()
    {
        CancelInvoke(nameof(Tepki)); tepkiBekliyor = false;
        if (d == D.Yarali || Olu) return;
        d = D.Teslim; durT = 0; dizEmri = false; adimT = 0.6f; adimYon = 0; if (ajan && ajan.isOnNavMesh) ajan.isStopped = true;
        if (kis && kis.telefon) kis.telefon.gameObject.SetActive(false);
        if (kis && kis.sigara) kis.sigara.gameObject.SetActive(false);
        Oynat(Rol.ElKaldir, true); Soyle(Rep("_teslim", R(1f) < 0.5f ? "rehine_tamam" : "rehine_yardim"), true);
    }

    void Kelepcelendi() { if (d == D.Yarali) return; d = D.Kelepceli; durT = 0; }

    void Sersemle(float guc)
    {
        if (Olu || d == D.Yarali || d == D.Kelepceli) return;
        if (d != D.Sersem) sersemOnce = d == D.Sakin ? D.Sinmis : d;
        d = D.Sersem; durT = 0; sersemSure = 2.5f + guc * 3f;
        if (beden) beden.Irkil(1f);
        if (yuz) yuz.Tepki(Yuz.Ifade.Aci, 1f, 0.8f);
    }

    // kişiye özel replik anahtarı (Telsiz'de varsa), yoksa genel
    string Rep(string ek, string genel)
    {
        if (!string.IsNullOrEmpty(replikOnek) && Telsiz.Ornek && Telsiz.Ornek.Var(replikOnek + ek)) return replikOnek + ek;
        return genel;
    }
    void IlkReplik(string genel) { if (!ilkReplik) { ilkReplik = true; Soyle(Rep("", genel), true); } else Soyle(genel); }
    void Bulundu() { if (bulunduReplik) return; bulunduReplik = true; Soyle(Rep("_bulundu", "rehine_yardim"), true); }

    void Soyle(string anahtar, bool zorla = false)
    {
        if (!zorla && Time.time - sesT < 3.5f) return; sesT = Time.time;
        Telsiz.Bagir(bas ? bas.position : transform.position + Vector3.up * 1.6f, anahtar, 0.9f, perde);
        if (yuz) yuz.SesBagla(null, 1.6f);
    }

    void Update()
    {
        if (Olu) return;
        float dt = Time.deltaTime; durT += dt;
        for (int i = 0; i < ag.Length; i++) { ag[i] = Mathf.MoveTowards(ag[i], i == aktif ? 1f : 0f, dt * 3.5f); if (mix.IsValid()) mix.SetInputWeight(i, ag[i]); }
        varyantT -= dt; if (varyantT <= 0) { varyantT = 7f + R(9f); if (d == D.Sinmis || d == D.Saklaniyor || d == D.Itiraz || d == D.Sakin && etkinlik == NpcKisilik.Etkinlik.Bekle) VaryantDegistir(); }
        float v = ajan && ajan.enabled ? ajan.velocity.magnitude : 0f;
        float stres = uyum ? uyum.stres : 0f;
        float titreme = kis ? kis.titreme : 0.5f;
        if (yuz) yuz.Stres = Mathf.Max(stres, d == D.Sakin ? 0f : 0.45f);
        if (beden) { beden.titreme = 0f; beden.basEgme = 0f; beden.kambur = 0f; }
        if (yuz) { yuz.basTakip = 0.45f; yuz.basTarama = 0f; }
        switch (d)
        {
            case D.Sakin:
                if (beden) { beden.kol = etkinlik == NpcKisilik.Etkinlik.Telefon ? NpcBeden.Kol.Telefon : etkinlik == NpcKisilik.Etkinlik.Sigara ? NpcBeden.Kol.Sigara : NpcBeden.Kol.Yok; beden.bacak = etkinlik == NpcKisilik.Etkinlik.Uyu ? NpcBeden.Bacak.Uyu : NpcBeden.Bacak.Ayakta; }
                if (yuz)
                {
                    if (etkinlik == NpcKisilik.Etkinlik.Uyu) yuz.Goster(Yuz.Ifade.Uyku, 1f);
                    else if (etkinlik == NpcKisilik.Etkinlik.Oturma || etkinlik == NpcKisilik.Etkinlik.Telefon) yuz.Goster(Yuz.Ifade.Gulumseme, 0.35f + Mathf.PerlinNoise(Time.time * 0.2f, 1f) * 0.4f);
                    else yuz.Goster(Yuz.Ifade.Notr, 0f);
                    yuz.basTakip = etkinlik == NpcKisilik.Etkinlik.Uyu || etkinlik == NpcKisilik.Etkinlik.Telefon ? 0f : 0.25f;
                    if (etkinlik == NpcKisilik.Etkinlik.Konus) yuz.konusma = Mathf.PerlinNoise(Time.time * 0.5f, 7f) > 0.45f ? 0.7f : 0f;
                }
                if (etkinlik == NpcKisilik.Etkinlik.Volta && ajan && ajan.isOnNavMesh) Volta();
                Oynat(etkinlik == NpcKisilik.Etkinlik.Volta && v < 0.2f ? Rol.Bekle : SakinRol());
                if (etkinlik != NpcKisilik.Etkinlik.Uyu && PolisYakin(9f)) Tepki();
                else if (PolisYakin(3.5f)) Tepki();
                break;
            case D.Panik:
                if (beden) { beden.kol = NpcBeden.Kol.Yok; beden.bacak = NpcBeden.Bacak.Ayakta; beden.kambur = tip == Tip.KorurAnne ? 1f : 0.35f; }
                if (yuz) { if (Time.time - sesT < 1.8f) yuz.Karisim(Yuz.Ifade.Bagir, 0.8f, Yuz.Ifade.Dehset, 0.8f); else yuz.Karisim(Yuz.Ifade.Dehset, 0.85f, Yuz.Ifade.Panik, 0.7f); yuz.basTarama = 0.5f; }
                if (tip == Tip.KorurAnne && durT > 0.25f && ajan && ajan.isOnNavMesh)
                {   // kısa, hızlı adımlarla (yürüme klibi hızlı oynar), sırtı polise dönük
                    ajan.isStopped = false; ajan.speed = 2.3f; ajan.SetDestination(kacis);
                    Oynat(Rol.Kos); if (aktif >= 0 && aktif < oyn.Count) oyn[aktif].SetSpeed(tabanHiz[aktif] * 1.15f);
                    if (!ajan.pathPending && ajan.remainingDistance < 0.45f) { d = D.Koruma; durT = 0; ajan.isStopped = true; Bulundu(); }
                    break;
                }
                if (durT < 0.6f + tepkiGecikme * 0.5f) break;   // şaşırma, etrafa bakma
                if (ajan && ajan.isOnNavMesh)
                {
                    ajan.isStopped = false; ajan.speed = (tip == Tip.Saklanir ? 2.6f : 3.6f) + R(0.8f); ajan.SetDestination(kacis);
                    Oynat(v > 2.2f ? Rol.Kos : Rol.Yuru);
                    if (!ajan.pathPending && ajan.remainingDistance < 0.8f) { d = D.Saklaniyor; durT = 0; ajan.isStopped = true; }
                }
                else { d = D.Saklaniyor; durT = 0; }
                if (tip == Tip.Kacar && durT > 1.5f && R(1f) < dt * 0.4f) Soyle("sivil_yardim");
                break;
            case D.Saklaniyor:
                if (ajan && ajan.isOnNavMesh) ajan.isStopped = true;
                Oynat(Rol.Saklan); Bak(tehdit);
                if (beden) { beden.kol = (kis ? kis.tohum : 0) % 2 == 0 || Korunuyor ? NpcBeden.Kol.Kucakla : NpcBeden.Kol.Yok; beden.titreme = titreme * 0.6f; beden.kambur = Korunuyor ? 0.5f : 0f; }
                if (Korunuyor && yuz) { yuz.Karisim(Yuz.Ifade.Aglama, 0.9f, Yuz.Ifade.Korku, 0.7f); yuz.basTakip = 0.15f; break; }
                if (PolisYakin(4.5f))
                {   // yakalandı: yalvarır
                    Bulundu(); Oynat(Rol.Yalvar); if (beden) beden.kol = NpcBeden.Kol.Savun;
                    if (yuz) yuz.Karisim(Yuz.Ifade.Yalvar, 1f, Yuz.Ifade.Korku, 0.6f, Yuz.Ifade.Aglama, kis ? kis.aglamaEgilimi : 0.3f);
                    if (R(1f) < dt * 0.4f) Soyle("rehine_yardim");
                }
                else if (yuz) { yuz.Karisim(Yuz.Ifade.Korku, 0.9f, Yuz.Ifade.Panik, 0.5f); yuz.basTakip = 0.2f; }
                break;
            case D.Sinmis:
                if (ajan && ajan.isOnNavMesh) ajan.isStopped = true;
                {
                    bool comel = kis ? kis.cesaret < 0.35f : false;
                    Oynat(comel ? Rol.Saklan : Rol.Sin); Bak(tehdit);
                    bool agla = kis && durT > 5f && kis.aglamaEgilimi > 0.45f;
                    bool yakin = PolisYakin(5f); if (yakin) Bulundu();
                    if (beden) { beden.kol = yakin ? NpcBeden.Kol.Savun : NpcBeden.Kol.Kucakla; beden.titreme = titreme; beden.basEgme = agla ? 0.4f : 0f; }
                    if (yuz)
                    {
                        if (agla) { yuz.Karisim(Yuz.Ifade.Aglama, 0.9f, Yuz.Ifade.Korku, 0.5f); yuz.basTakip = 0.15f; }
                        else yuz.Karisim(durT < 3f ? Yuz.Ifade.Dehset : Yuz.Ifade.Korku, 1f, Yuz.Ifade.Yalvar, 0.35f);
                    }
                    if (durT > 4f && R(1f) < dt * 0.15f) Soyle("sivil_yardim");
                }
                break;
            case D.Itiraz:
                {   // söylenir, polise döner; öfke → tiksinti → küçümseme; moral düştükçe korkuya kayar
                    Bak(tehdit); if (beden) { beden.kol = NpcBeden.Kol.Yok; beden.bacak = NpcBeden.Bacak.Ayakta; }
                    Oynat(Rol.Ofke);
                    ifadeT -= dt; if (ifadeT <= 0) { ifadeT = 2.5f + R(3f); itirazYuz = (Ifade3)rnd.Next(3); }
                    float korkuK = uyum ? Mathf.Clamp01(1f - uyum.moral * 1.4f) : 0f;
                    if (yuz)
                    {
                        var e = itirazYuz == Ifade3.Ofke ? Yuz.Ifade.Ofke : itirazYuz == Ifade3.Tiksinti ? Yuz.Ifade.Tiksinti : Yuz.Ifade.Kucumseme;
                        if (Time.time - sesT < 1.6f) e = Yuz.Ifade.Bagir;
                        yuz.Karisim(e, 1f - korkuK * 0.6f, Yuz.Ifade.Korku, korkuK);
                    }
                    if (durT > 2.5f && R(1f) < dt * 0.35f) Soyle("sivil_defol");
                }
                break;
            case D.Teslim:
                {
                    if (ajan && ajan.isOnNavMesh) ajan.isStopped = true;
                    // ayakta eller havada: ikinci emre (ya da 5–9 sn) kadar; yavaş öne/geri adımlar, kaçış arayan bakışlar
                    float elSure = tip == Tip.Rehine ? 0f : (dizEmri ? Mathf.Min(durT, 1.2f) : 5f + (kis ? (1f - kis.cesaret) * 4f : 2f));
                    if (durT < elSure)
                    {
                        if (beden) { beden.kol = NpcBeden.Kol.Havada; beden.bacak = NpcBeden.Bacak.Ayakta; }
                        if (yuz) yuz.basTarama = 0.55f;
                        adimT -= dt;
                        if (adimT <= 0) { adimYon = adimYon != 0 ? 0 : (R(1f) < (kis ? 0.3f + kis.cesaret * 0.5f : 0.5f) ? 1 : -1); adimT = adimYon == 0 ? 1.2f + R(1.5f) : 0.9f + R(0.8f); }
                        if (adimYon != 0 && tip != Tip.KorurAnne && ajan && ajan.isOnNavMesh)
                        {
                            var yon = tehdit - transform.position; yon.y = 0; yon = yon.sqrMagnitude > 0.01f ? yon.normalized : transform.forward;
                            if (adimYon > 0 && Vector3.Distance(tehdit, transform.position) < 2.2f) adimYon = 0;
                            if (adimYon > 0) { ajan.Move(yon * 0.3f * dt); Oynat(Rol.Yuru); if (aktif >= 0 && aktif < oyn.Count) oyn[aktif].SetSpeed(tabanHiz[aktif] * 0.42f); }
                            else { ajan.Move(-yon * 0.14f * dt); Oynat(Rol.ElKaldir); }      // geri geri sürünerek çekilir
                        }
                        else Oynat(Rol.ElKaldir);
                    }
                    else
                    {
                        Oynat(Rol.DizCok);
                        if (beden) { beden.bacak = NpcBeden.Bacak.DizCok; beden.kol = tip == Tip.Rehine ? NpcBeden.Kol.Arkada : (beden.DizFaz < 0.85f ? NpcBeden.Kol.Havada : NpcBeden.Kol.Basta); }
                    }
                    if (tip != Tip.Rehine) Bak(tehdit);
                    if (beden) { beden.titreme = titreme * 0.8f; beden.basEgme = kis ? kis.basEgme * 0.7f : 0.3f; }
                    bool agla = kis && kis.aglamaEgilimi > 0.55f && durT > 2f;
                    if (yuz)
                    {
                        if (tip == Tip.Rehine && PolisYakin(6f)) { Bulundu(); yuz.Karisim(Yuz.Ifade.Yalvar, 0.9f, Yuz.Ifade.Rahatlama, 0.4f, Yuz.Ifade.Aglama, 0.5f); }
                        else if (agla) yuz.Karisim(Yuz.Ifade.Aglama, 0.8f, Yuz.Ifade.Korku, 0.5f);
                        else if (durT < elSure) yuz.Karisim(Yuz.Ifade.Dehset, 0.75f, Yuz.Ifade.Yalvar, 0.6f);   // gözler kocaman, kaşlar yukarı-içe, ağız açık
                        else yuz.Karisim(Yuz.Ifade.Korku, 0.8f, Yuz.Ifade.Yalvar, 0.75f);
                        yuz.basTakip = 0.3f;
                    }
                    if (tip == Tip.Rehine && R(1f) < dt * 0.08f) Soyle("rehine_yardim");
                }
                break;
            case D.Kelepceli:
                if (ajan && ajan.isOnNavMesh) ajan.isStopped = true;
                Oynat(Rol.Kelepceli);
                if (beden) { beden.kol = NpcBeden.Kol.Arkada; beden.bacak = NpcBeden.Bacak.DizCok; beden.basEgme = kis ? kis.basEgme * 0.5f : 0.2f; beden.titreme = titreme * 0.3f; }
                if (yuz)
                {
                    float rah = Mathf.Clamp01((durT - 3f) / 6f);    // güvende olduğunu anladıkça rahatlar
                    if (kis && kis.aglamaEgilimi > 0.6f) yuz.Karisim(Yuz.Ifade.Aglama, 0.6f * (1f - rah * 0.5f), Yuz.Ifade.Rahatlama, rah * 0.6f);
                    else yuz.Karisim(Yuz.Ifade.Korku, 0.4f * (1f - rah), Yuz.Ifade.Rahatlama, rah * 0.7f, Yuz.Ifade.Yalvar, 0.25f);
                    if (yuz) yuz.Stres = Mathf.Lerp(0.5f, 0.1f, rah);
                }
                break;
            case D.Yarali:
                if (ajan && ajan.isOnNavMesh) ajan.isStopped = true;
                Oynat(Rol.Bekle);
                if (beden) { beden.bacak = NpcBeden.Bacak.Kivran; beden.kol = NpcBeden.Kol.KarinTut; beden.titreme = 0.5f; }
                if (yuz) { yuz.Karisim(Yuz.Ifade.Aci, 1f, Yuz.Ifade.Aglama, 0.5f); yuz.Stres = 0.9f; yuz.basTakip = 0.3f; }
                if (R(1f) < dt * 0.12f) Soyle("rehine_yardim");
                break;
            case D.Koruma:
                {   // çömelip çocuğuna sarılır; polis yaklaşınca (ya da 2,5 sn sonra) dönüp "dur" der, yalvarır
                    if (ajan && ajan.isOnNavMesh) ajan.isStopped = true;
                    if (korunanSivil) korunanSivil.korunmaZamani = Time.time;
                    bool donuk = durT > 2.5f || PolisYakin(4.5f);
                    var hedefKonum = korunanSivil ? korunanSivil.transform.position : (beden && beden.sarilHedef ? beden.sarilHedef.position : transform.position + transform.forward);
                    if (!donuk) Bak(hedefKonum); else Bak(tehdit);
                    Oynat(donuk ? Rol.DizCok : Rol.Saklan);
                    if (beden) { beden.bacak = donuk ? NpcBeden.Bacak.DizCok : NpcBeden.Bacak.Ayakta; beden.kol = donuk ? NpcBeden.Kol.KorurDur : NpcBeden.Kol.Saril; beden.kambur = donuk ? 0.3f : 0.8f; beden.titreme = titreme; }
                    if (yuz)
                    {
                        if (Time.time - sesT < 1.8f) yuz.Karisim(Yuz.Ifade.Yalvar, 0.9f, Yuz.Ifade.Bagir, 0.6f, Yuz.Ifade.Aglama, 0.4f);
                        else yuz.Karisim(Yuz.Ifade.Dehset, 0.7f, Yuz.Ifade.Yalvar, donuk ? 0.9f : 0.3f, Yuz.Ifade.Aglama, kis ? kis.aglamaEgilimi : 0.4f);
                        yuz.basTakip = donuk ? 0.6f : 0.1f;
                    }
                    if (donuk && R(1f) < dt * 0.3f) Soyle(Rep("_yalvar", "rehine_yardim"));
                }
                break;
            case D.Sersem:
                if (ajan && ajan.isOnNavMesh) ajan.isStopped = true;
                Oynat(Rol.EtrafaBak);
                if (beden) { beden.kol = durT < sersemSure * 0.7f ? NpcBeden.Kol.Yuzde : NpcBeden.Kol.Yok; beden.titreme = 0.3f; beden.basEgme = 0.4f; }
                if (yuz) { yuz.Karisim(Yuz.Ifade.Sersem, 1f, Yuz.Ifade.Aci, Mathf.Clamp01(1f - durT / sersemSure)); yuz.basTakip = 0f; }
                if (durT > sersemSure) { d = uyum && uyum.hal == Uyum.Hal.Teslim ? D.Teslim : sersemOnce; durT = d == D.Teslim ? 0 : 1f; }
                break;
        }
    }

    float voltaT; Vector3 voltaMerkez; bool voltaVar;
    void Volta()
    {
        if (!voltaVar) { voltaMerkez = transform.position; voltaVar = true; }
        ajan.speed = 1.1f; voltaT -= Time.deltaTime;
        if (voltaT <= 0 || (!ajan.pathPending && ajan.remainingDistance < 0.3f))
        {
            voltaT = 4f + R(4f);
            var p = voltaMerkez + Quaternion.Euler(0, R(360f), 0) * Vector3.forward * (1f + R(2f));
            if (NavMesh.SamplePosition(p, out var h, 1.5f, ~0)) { ajan.isStopped = false; ajan.SetDestination(h.position); }
        }
        Oynat(ajan.velocity.magnitude > 0.2f ? Rol.Yuru : Rol.Bekle);
    }

    bool PolisYakin(float r)
    {
        var o = OyuncuHedef.Ornek; if (o && !o.Olu && o.takim == 0 && (o.transform.position - transform.position).sqrMagnitude < r * r) { tehdit = o.transform.position; return true; }
        foreach (var b in Bot.Hepsi) if (b && b.Asker && !b.Asker.Olu && b.Asker.takim == 0 && (b.transform.position - transform.position).sqrMagnitude < r * r) { tehdit = b.transform.position; return true; }
        return false;
    }

    void Bak(Vector3 p) { var f = p - transform.position; f.y = 0; if (f.sqrMagnitude > 0.05f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(f), 1f - Mathf.Exp(-Time.deltaTime * 3f)); }

    public void Vur(float hasar, Vector3 nokta, Vector3 yon, int vuranTakim)
    {
        if (Olu) return;
        if (bas && Vector3.Distance(nokta, bas.position) < 0.15f) hasar = 999f;
        can -= hasar;
        if (BodycamEfekt.Ornek) BodycamEfekt.Ornek.Kan(nokta, yon);
        if (uyum) GorevKarne.Isabet(uyum, can <= 0 && vuranTakim == 0);
        if (can <= 0) { Ol(nokta, yon); return; }
        if (beden) beden.Irkil(1f);
        if (yuz) yuz.Tepki(Yuz.Ifade.Aci, 1f, 1f);
        if (can < 60f && d != D.Yarali)
        {   // ağır yara: yere düşer, kıvranır; güvenceye alınabilir
            CancelInvoke(nameof(Tepki)); d = D.Yarali; durT = 0;
            if (kis && kis.telefon) kis.telefon.gameObject.SetActive(false);
            if (kis && kis.sigara) kis.sigara.gameObject.SetActive(false);
            if (uyum && uyum.hal == Uyum.Hal.Serbest) uyum.Teslim();
            Soyle(Rep("_bulundu", "rehine_yardim"), true); return;
        }
        Oynat(Rol.Vurulma, true); durT = 0;
        if (d == D.Sakin) { tehdit = nokta - yon * 5f; Tepki(); }
    }

    void Ol(Vector3 nokta, Vector3 yon)
    {
        Olu = true; d = D.Olu; if (uyum) uyum.Etkisiz(); if (yuz) yuz.Olum(); if (beden) beden.enabled = false;
        if (kis && kis.telefon) { kis.telefon.SetParent(null, true); kis.telefon.gameObject.AddComponent<Rigidbody>().mass = 0.2f; kis.telefon.gameObject.AddComponent<BoxCollider>(); }
        if (graf.IsValid()) graf.Destroy(); if (an) an.enabled = false; if (ajan) ajan.enabled = false;
        foreach (var r in govdeler) { r.isKinematic = false; r.linearVelocity = yon * 1.2f; }
        if (OyunSes.Ornek) OyunSes.Ornek.Cal3B(OyunSes.Ornek.dusme, transform.position, 0.9f);
    }
}
