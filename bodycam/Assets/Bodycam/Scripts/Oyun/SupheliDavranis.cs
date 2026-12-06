using UnityEngine;

// Silahlı şüpheli (polis baskını): Asker + Bot + Uyum üstüne davranış katmanı.
// Arketipler: Saldirgan (bağırınca öfkelenir, saldırır), Korkak (kaçar/saklanır, kolay teslim), Sinsi (çömelip pusu kurar),
//             Profesyonel (siper alır, geri çekilir), Delirmis (polise koşar).
// Teslim: silahı bırakır (delil), eller havada (kişiye özel stil, titreme) → diz çöker (ağırlık aktarımı) → eller başta.
// Kelepçe: diz çökmüş, eller arkada. Kliplere (NpcKisilik setleri) varsa Rocketbox korku/öfke beklemeleri altta oynar.
// Sahte teslim: polis görmezse silahına davranır. İpucu: yüzünde küçümseme/şüphe kıpırtıları, gözleri bıraktığı silaha kayar.
// Yüz: arketipe göre çatışmada bağırma/dehşet/öfke, alarmda şüphe; vurulunca acı; flaşta sersem; yerde yaralıyken acı + yalvarma.
// Baskın öncesi (alarm yokken): kişiliğe göre oturup sohbet eder, çay içer, telefona bakar ya da ayakta konuşur; tüfek sırtta asılı.
// Alarm/çatışma başlayınca etkinlik biter, tüfek ele geçer.
// Moral: vurulunca, arkadaşı ölünce, flaşta, kapı kırılınca düşer; ateş ederken artar. Polise silah doğrultmak "tehdit" sayılır (ROE).
[DefaultExecutionOrder(100)]
public class SupheliDavranis : MonoBehaviour
{
    public enum Arketip { Saldirgan, Korkak, Sinsi, Profesyonel, Delirmis }
    public Arketip arketip;
    public string replikOnek;                     // kişiye özel replik (ör. "supheli_sedir_dumlu"): ilk tehdit, "_teslim"; yoksa genel anahtarlar
    Asker a; Bot b; Uyum u; Yuz yuz; Animator an; NpcBeden beden; NpcKisilik kis;
    Transform bas;
    float teslimT, sesT, kelepceT, sersemT, sersemSure, sonCan, bakisT, ifadeT; Transform birakilanSilah; float perde; bool basladi;
    int ifadeSec; bool ilkReplik;
    NpcKisilik.Etkinlik etkinlik; bool sakin = true; Transform ustGogus;

    void Awake()
    {
        a = GetComponent<Asker>(); b = GetComponent<Bot>(); u = GetComponent<Uyum>(); yuz = GetComponent<Yuz>(); an = GetComponent<Animator>(); kis = GetComponent<NpcKisilik>();
        beden = GetComponent<NpcBeden>(); if (!beden && an && an.isHuman) beden = gameObject.AddComponent<NpcBeden>();
        if (an) { bas = an.GetBoneTransform(HumanBodyBones.Head); ustGogus = an.GetBoneTransform(HumanBodyBones.UpperChest) ?? an.GetBoneTransform(HumanBodyBones.Chest); }
        perde = kis ? kis.perde : 0.88f + Random.value * 0.2f;
        if (u)
        {
            u.supheli = true; u.Silahli = true;
            u.TeslimOldu += _ => Teslim(); u.Kelepcelendi += _ => { kelepceT = 0; }; u.TeslimdenCikti += _ => TeslimdenCik(); u.Sersemledi += (_, g) => Sersemle(g);
        }
        if (a) a.oldu += (x, t) =>
        {
            if (u && !a.Yarali) u.Etkisiz();
            foreach (var d in FindObjectsByType<SupheliDavranis>(FindObjectsSortMode.None)) if (d != this && d.u && Vector3.Distance(d.transform.position, transform.position) < 12f) { d.u.MoralDus(0.2f, 0.25f); if (d.yuz) d.yuz.Tepki(Yuz.Ifade.Dehset, 0.8f, 1.2f); }
        };
    }

    void Start()
    {
        // arketip Awake'ten sonra atanmış olabilir: arketipe bağlı ayarlar burada
        if (u)
        {
            u.supheli = true; u.Silahli = a && !a.Silahsiz; u.ad = a ? a.ad : name;
            float c = kis ? kis.cesaret * 0.1f : 0f;
            u.moral = arketip switch { Arketip.Korkak => Random.Range(0.45f, 0.65f), Arketip.Saldirgan => Random.Range(0.7f, 0.9f), Arketip.Delirmis => 0.95f, Arketip.Profesyonel => Random.Range(0.75f, 0.9f), _ => Random.Range(0.6f, 0.85f) } + c;
            u.sahteTeslimSansi = arketip == Arketip.Sinsi ? 0.3f : (arketip == Arketip.Saldirgan ? 0.15f : 0.06f);
        }
        if (b && arketip == Arketip.Delirmis) b.cesur = true;
        if (b && arketip == Arketip.Korkak) b.cesur = false;
        if (yuz)
        {
            yuz.bakisHedefi = Camera.main ? Camera.main.transform : null;
            if (!kis) yuz.dinlenmeGulus = arketip == Arketip.Saldirgan ? -0.6f : arketip == Arketip.Delirmis ? 0.3f : -0.2f;
        }
        sonCan = a ? a.can : 100f; basladi = true;
        // baskın öncesi etkinlik
        etkinlik = kis ? kis.baslangic : NpcKisilik.Etkinlik.Rastgele;
        if (etkinlik == NpcKisilik.Etkinlik.Rastgele)
        {
            float z = Random.value;
            etkinlik = z < 0.3f ? NpcKisilik.Etkinlik.Konus : z < 0.5f ? NpcKisilik.Etkinlik.Telefon : z < 0.7f ? NpcKisilik.Etkinlik.Cay : z < 0.85f ? NpcKisilik.Etkinlik.Oturma : NpcKisilik.Etkinlik.Sigara;
        }
        if (etkinlik == NpcKisilik.Etkinlik.Oturma && !OturakVar()) etkinlik = NpcKisilik.Etkinlik.Konus;
        Donanim();
    }

    bool OturakVar()
    {
        var p = transform.position + Vector3.up * 0.9f - transform.forward * 0.1f;
        if (Physics.Raycast(p, Vector3.down, out var h, 0.8f, ~0, QueryTriggerInteraction.Ignore) && !h.collider.transform.IsChildOf(transform))
        { float y = h.point.y - transform.position.y; return y > 0.28f && y < 0.65f; }
        return false;
    }

    // el donanımları yalnız sakin etkinlikte görünür
    void Donanim()
    {
        if (!kis) return;
        if (kis.telefon) kis.telefon.gameObject.SetActive(sakin && etkinlik == NpcKisilik.Etkinlik.Telefon);
        if (kis.sigara) kis.sigara.gameObject.SetActive(sakin && etkinlik == NpcKisilik.Etkinlik.Sigara);
        if (kis.cay) kis.cay.gameObject.SetActive(sakin && etkinlik == NpcKisilik.Etkinlik.Cay);
    }

    void SakinlikBitti() { if (!sakin) return; sakin = false; Donanim(); if (beden) beden.Irkil(0.8f); if (yuz) yuz.Tepki(Yuz.Ifade.Irkilme, 0.8f, 0.4f); }

    void Teslim()
    {
        SakinlikBitti();
        teslimT = 0;
        if (b) b.enabled = false;
        var ag = GetComponent<UnityEngine.AI.NavMeshAgent>(); if (ag && ag.isOnNavMesh) ag.isStopped = true;
        birakilanSilah = a ? a.SilahiBirak(transform.forward * 0.6f) : null;
        if (birakilanSilah && !birakilanSilah.GetComponent<Delil>()) birakilanSilah.gameObject.AddComponent<Delil>().ad = "Şüpheli silahı";
        if (u) u.Silahli = false;
        if (beden) beden.Irkil(0.6f);
        Soyle(Rep("_teslim", Random.value < 0.5f ? "supheli_tamam" : "supheli_ates_etme"), true);
    }

    void TeslimdenCik()
    {
        if (beden) { beden.kol = NpcBeden.Kol.Yok; beden.bacak = NpcBeden.Bacak.Ayakta; }
        // yerdeki silahı yakınsa geri al, değilse kaçar (Bot silahsız modda)
        if (birakilanSilah && Vector3.Distance(birakilanSilah.position, transform.position) < 2.5f && a) { a.SilahiAl(birakilanSilah); var dl = birakilanSilah.GetComponent<Delil>(); if (dl) Destroy(dl); if (u) u.Silahli = true; }
        if (b) b.enabled = true;
        if (yuz) yuz.Tepki(Yuz.Ifade.Ofke, 1f, 1f);
        Soyle("supheli_defol");
    }

    void Sersemle(float g) { sersemT = 0; sersemSure = 2.5f + g * 3.5f; if (yuz) yuz.Tepki(Yuz.Ifade.Aci, 1f, 0.8f); if (beden) beden.Irkil(1f); }

    string Rep(string ek, string genel)
    {
        if (!string.IsNullOrEmpty(replikOnek) && Telsiz.Ornek && Telsiz.Ornek.Var(replikOnek + ek)) return replikOnek + ek;
        return genel;
    }

    void Soyle(string k, bool zorla = false)
    {
        if (!zorla && Time.time - sesT < 3f) return; sesT = Time.time;
        Telsiz.Bagir(bas ? bas.position : transform.position + Vector3.up * 1.6f, k, 0.95f, perde);
        if (yuz) yuz.SesBagla(null, 1.4f);
    }

    // sakin etkinlikte tüfek sırtta asılı (Asker ele yerleştirdikten sonra üstüne yazar)
    void LateUpdate()
    {
        if (!sakin || !a || !a.silah || !ustGogus || a.Olu) return;
        var s = a.silah; var f = transform.forward; var r = transform.right;
        var namlu = (Vector3.down * 0.75f + r * 0.55f).normalized;
        s.rotation = Quaternion.LookRotation(namlu, -f);
        s.position = ustGogus.position - f * 0.2f - namlu * 0.25f;
    }

    // klip: kişiliğin setinden (Asker.klipler'de varsa), yoksa eski tüfek klibi
    void Klip(Sivil.Rol rol, string yedek, float gecis)
    {
        string ad = kis ? kis.KlipAdi(rol) : null;
        if (ad != null && a.klipler != null && System.Array.Exists(a.klipler, c => c && c.name == ad)) a.Durum(ad, gecis);
        else a.Durum(yedek, gecis);
    }

    void Update()
    {
        if (!a || !u || !basladi) return;
        float dt = Time.deltaTime;
        if (a.Olu && !a.Yarali) return;
        // vuruldu mu: acı tepkisi
        if (a.can < sonCan - 0.5f && yuz) { yuz.Tepki(Yuz.Ifade.Aci, 1f, 0.9f); }
        sonCan = a.can;
        if (yuz) { yuz.Stres = u.stres; yuz.basTakip = 0.45f; yuz.bakisHedefi = Camera.main ? Camera.main.transform : yuz.bakisHedefi; }
        if (beden) { beden.titreme = 0; beden.basEgme = 0; beden.nefesOlcek = a.silah ? 0.25f : 1f; }
        sersemT += dt; bool sersem = sersemT < sersemSure;

        // ---- yerde yaralı (Asker.Yarali pozu kendi uygular) ----
        if (a.Yarali || u.hal == Uyum.Hal.Yarali)
        {
            if (beden) { beden.kol = NpcBeden.Kol.Yok; beden.bacak = NpcBeden.Bacak.Ayakta; }
            if (yuz) { yuz.Karisim(Yuz.Ifade.Aci, 1f, arketip == Arketip.Saldirgan ? Yuz.Ifade.Ofke : Yuz.Ifade.Yalvar, 0.5f, Yuz.Ifade.Aglama, arketip == Arketip.Korkak ? 0.5f : 0.15f); yuz.Stres = 1f; }
            return;
        }
        // tehdit: polis gördüğü ve nişan aldığı sürece (ROE)
        if (b && b.enabled && b.Catisiyor && Time.time - b.SonAtes < 1.5f) u.SonTehdit = Time.time;
        if (b && b.enabled && b.Catisiyor) u.MoralArt(dt * 0.01f);

        // baskın öncesi etkinlik: alarm/çatışma/bağırma/vurulma gelene kadar
        if (sakin && (u.hal != Uyum.Hal.Serbest || (b && (b.Alarmda || b.Catisiyor)) || u.stres > 0.25f || sersem || !a.silah)) SakinlikBitti();
        if (sakin)
        {
            var rol = etkinlik switch { NpcKisilik.Etkinlik.Oturma => Sivil.Rol.Oturma, NpcKisilik.Etkinlik.Konus => Sivil.Rol.Konus, NpcKisilik.Etkinlik.Telefon or NpcKisilik.Etkinlik.Cay or NpcKisilik.Etkinlik.Sigara => Sivil.Rol.Aktivite, _ => Sivil.Rol.Bekle };
            Klip(rol, "A_Rifle_Idle", 0.5f);
            if (beden) { beden.kol = etkinlik == NpcKisilik.Etkinlik.Telefon ? NpcBeden.Kol.Telefon : etkinlik == NpcKisilik.Etkinlik.Cay ? NpcBeden.Kol.Cay : etkinlik == NpcKisilik.Etkinlik.Sigara ? NpcBeden.Kol.Sigara : NpcBeden.Kol.Yok; beden.bacak = NpcBeden.Bacak.Ayakta; beden.nefesOlcek = 1f; }
            if (yuz)
            {
                bool konus = etkinlik == NpcKisilik.Etkinlik.Konus || etkinlik == NpcKisilik.Etkinlik.Oturma || etkinlik == NpcKisilik.Etkinlik.Cay;
                yuz.konusma = konus && Mathf.PerlinNoise(Time.time * 0.45f, transform.position.x) > 0.5f ? 0.8f : 0f;
                ifadeT -= dt; if (ifadeT <= 0) { ifadeT = 2.5f + Random.value * 4f; ifadeSec = Random.Range(0, 5); }
                var e = ifadeSec == 0 ? Yuz.Ifade.Gulumseme : ifadeSec == 1 ? Yuz.Ifade.Kucumseme : ifadeSec == 2 && arketip == Arketip.Saldirgan ? Yuz.Ifade.Ofke : Yuz.Ifade.Notr;
                yuz.Goster(e, e == Yuz.Ifade.Notr ? 0f : 0.45f); yuz.basTakip = etkinlik == NpcKisilik.Etkinlik.Telefon ? 0f : 0.15f; yuz.Stres = 0f;
            }
            return;
        }
        if (u.hal == Uyum.Hal.Serbest)
        {
            if (!ilkReplik && b && (b.Catisiyor || b.Alarmda)) { ilkReplik = true; Soyle(Rep("", arketip == Arketip.Korkak ? "supheli_yaklasma" : "supheli_defol"), true); }
            if (beden) { beden.kol = NpcBeden.Kol.Yok; beden.bacak = NpcBeden.Bacak.Ayakta; if (!a.silah && b && b.Alarmda) beden.titreme = 0.5f; }
            if (yuz)
            {
                if (sersem) { yuz.Karisim(Yuz.Ifade.Sersem, 1f, Yuz.Ifade.Aci, Mathf.Clamp01(1f - sersemT / sersemSure)); yuz.basTakip = 0f; }
                else if (b && b.Catisiyor)
                {
                    bool ates = Time.time - b.SonAtes < 0.6f;
                    switch (arketip)
                    {
                        case Arketip.Korkak: yuz.Karisim(Yuz.Ifade.Dehset, 0.9f, Yuz.Ifade.Panik, 0.7f); break;
                        case Arketip.Sinsi: yuz.Karisim(Yuz.Ifade.Ofke, 0.7f, Yuz.Ifade.Supheli, 0.6f); break;
                        case Arketip.Profesyonel: yuz.Karisim(Yuz.Ifade.Ofke, 0.45f, Yuz.Ifade.Supheli, 0.5f); break;
                        case Arketip.Delirmis: yuz.Karisim(Yuz.Ifade.Bagir, 1f, Yuz.Ifade.Kucumseme, 0.3f); break;
                        default: yuz.Karisim(ates ? Yuz.Ifade.Bagir : Yuz.Ifade.Ofke, 1f, Yuz.Ifade.Tiksinti, 0.3f); break;
                    }
                    if (ates && arketip != Arketip.Profesyonel) yuz.konusma = Mathf.Max(yuz.konusma, 0.5f);
                }
                else if (b && b.Alarmda)
                {
                    switch (arketip)
                    {
                        case Arketip.Korkak: yuz.Karisim(Yuz.Ifade.Korku, 0.8f, Yuz.Ifade.Panik, 0.4f); break;
                        case Arketip.Sinsi: case Arketip.Profesyonel: yuz.Goster(Yuz.Ifade.Supheli, 0.8f); break;
                        case Arketip.Delirmis: yuz.Karisim(Yuz.Ifade.Ofke, 0.6f, Yuz.Ifade.Kucumseme, 0.5f); break;
                        default: yuz.Karisim(Yuz.Ifade.Ofke, 0.7f, Yuz.Ifade.Supheli, 0.3f); break;
                    }
                }
                else
                {   // sakin: dinlenme yüzü, ara sıra küçümseme/şüphe
                    ifadeT -= dt; if (ifadeT <= 0) { ifadeT = 3f + Random.value * 5f; ifadeSec = Random.Range(0, 4); }
                    var e = ifadeSec == 0 ? (arketip == Arketip.Korkak ? Yuz.Ifade.Korku : Yuz.Ifade.Kucumseme) : ifadeSec == 1 ? Yuz.Ifade.Supheli : Yuz.Ifade.Notr;
                    yuz.Goster(e, e == Yuz.Ifade.Notr ? 0f : 0.35f); yuz.basTakip = 0.2f;
                }
            }
            if (b && b.Catisiyor && Random.value < dt * 0.08f) Soyle(arketip == Arketip.Korkak ? "supheli_yaklasma" : "supheli_defol");
        }
        else if (u.hal == Uyum.Hal.Teslim)
        {
            teslimT += dt;
            float elSure = 1.1f + (kis ? (1f - kis.cesaret) * 0.6f + kis.tepkiGecikmesi : 0.3f);
            if (teslimT < elSure) { Klip(Sivil.Rol.ElKaldir, "A_Rifle_Idle", 0.35f); if (beden) { beden.kol = NpcBeden.Kol.Havada; beden.bacak = NpcBeden.Bacak.Ayakta; } }
            else { Klip(Sivil.Rol.DizCok, "A_Rifle_Idle", 0.4f); if (beden) { beden.bacak = NpcBeden.Bacak.DizCok; beden.kol = beden.DizFaz < 0.85f ? NpcBeden.Kol.Havada : NpcBeden.Kol.Basta; } }
            if (beden) { beden.titreme = (kis ? kis.titreme : 0.3f) * (arketip == Arketip.Korkak ? 1f : 0.5f); beden.basEgme = kis ? kis.basEgme * 0.5f : 0.2f; }
            if (yuz)
            {
                if (sersem) yuz.Karisim(Yuz.Ifade.Sersem, 1f, Yuz.Ifade.Korku, 0.5f);
                else if (u.SahteTeslim)
                {   // sahte teslim ipucu: korku maskesinin altında şüphe/küçümseme, gözler silaha kayar
                    yuz.Karisim(Yuz.Ifade.Korku, 0.45f, Yuz.Ifade.Supheli, 0.55f);
                    bakisT -= dt;
                    if (bakisT <= 0) bakisT = 2.5f + Random.value * 3f;
                    if (bakisT < 0.9f && birakilanSilah) { yuz.bakisHedefi = birakilanSilah; yuz.basTakip = 0.2f; }
                }
                else switch (arketip)
                {
                    case Arketip.Korkak: yuz.Karisim(Yuz.Ifade.Korku, 0.8f, Yuz.Ifade.Yalvar, 0.8f, Yuz.Ifade.Aglama, kis ? kis.aglamaEgilimi : 0.3f); break;
                    case Arketip.Saldirgan: yuz.Karisim(Yuz.Ifade.Ofke, 0.55f, Yuz.Ifade.Korku, 0.5f); break;
                    case Arketip.Delirmis: yuz.Karisim(Yuz.Ifade.Kucumseme, 0.6f, Yuz.Ifade.Ofke, 0.4f); break;
                    default: yuz.Karisim(Yuz.Ifade.Korku, 0.6f, Yuz.Ifade.Yalvar, 0.4f); break;
                }
            }
        }
        else if (u.hal == Uyum.Hal.Kelepceli)
        {
            kelepceT += dt;
            Klip(Sivil.Rol.Kelepceli, "A_Rifle_Idle", 0.3f);
            if (beden) { beden.kol = NpcBeden.Kol.Arkada; beden.bacak = NpcBeden.Bacak.DizCok; beden.basEgme = arketip == Arketip.Korkak ? 0.6f : 0.15f; }
            if (yuz)
            {
                yuz.Stres = Mathf.Lerp(0.6f, 0.2f, Mathf.Clamp01(kelepceT / 10f));
                switch (arketip)
                {
                    case Arketip.Saldirgan: yuz.Karisim(Yuz.Ifade.Tiksinti, 0.7f, Yuz.Ifade.Ofke, 0.6f); break;
                    case Arketip.Korkak: yuz.Karisim(Yuz.Ifade.Aglama, 0.6f, Yuz.Ifade.Korku, 0.4f); yuz.basTakip = 0.1f; break;
                    case Arketip.Sinsi: yuz.Karisim(Yuz.Ifade.Kucumseme, 0.6f, Yuz.Ifade.Supheli, 0.4f); break;
                    case Arketip.Delirmis: yuz.Karisim(Time.time - sesT < 1.5f ? Yuz.Ifade.Bagir : Yuz.Ifade.Ofke, 0.8f, Yuz.Ifade.Kucumseme, 0.3f); if (Random.value < dt * 0.15f) Soyle("supheli_defol"); break;
                    default: yuz.Karisim(Yuz.Ifade.Supheli, 0.4f, Yuz.Ifade.Sersem, 0.3f); break;
                }
            }
        }
    }
}
