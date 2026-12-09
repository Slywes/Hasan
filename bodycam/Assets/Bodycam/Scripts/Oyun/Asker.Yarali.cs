using UnityEngine;
using UnityEngine.Playables;

// Yaralı / etkisiz-diri hal: ölümcül (ya da ağır kol/bacak) isabette bazen ölmek yerine yere yığılır.
//  • silahı düşer, yerde kıvranır, inler, darbe yönünden uzağa birkaç metre sürünür; ateş etmez, tehdit sayılmaz (Olu = true: savaş dışı)
//  • baskında (Uyum varsa) kelepçelenebilir → "yaralı gözaltı"; 90 sn içinde kelepçelenmezse kan kaybından ölür, kelepçelenince stabil
//  • takım maçı / raunt: yere yığılan öldürülmüş sayılır (skor, istatistik anında), ~20 sn sonra kan kaybından ölür
//  • yaralıya yeniden ateş: çoğunlukla öldürür; baskında ROE ihlalidir (GorevKarne.YaraliyaAtes)
public partial class Asker
{
    public bool Yarali { get; private set; }
    bool yaraliSayildi, stabil;
    float kanamaT, inlemeT, surunT, surunSure, surunMesafe, yaraliZaman, sesPerde = 1f, kivranmaFaz;
    string yaraliKlip; Vector3 surunYon;
    // yaralı davranışı (yalnız Uyum'suz düşmanda, yani savaşta): 0 sürünür · 1 silahını bırakmadan yerden ateş eder · 2 oyuncu yaklaşınca el sallayıp yalvarır
    int yaraliTur; float yerAtesT;

    /// <summary>Kalan kanama süresi (sn; kelepçeliyse durur).</summary>
    public float KanamaKalan => kanamaT;
    public bool Stabil => stabil;

    bool YaralanmaliMi(Uzuv uzuv, float onceki)
    {
        if (uzuv == Uzuv.Kafa || Yarali || !grafVar) return false;
        float p = 0f;
        if (can <= 0f)
        {
            p = uzuv == Uzuv.Bacak ? 0.7f : (uzuv == Uzuv.Kol ? 0.6f : 0.3f);
            if (can < -35f) p *= 0.35f;                         // çok ağır isabet (pompalı, patlama): genelde ölür
        }
        else if (can < 25f) p = uzuv == Uzuv.Govde ? 0.2f : 0.45f;   // ağır kol/bacak yarası: yere yığılabilir
        if (GetComponent<Uyum>()) p = Mathf.Min(1f, p * 1.3f);   // baskında şüpheliler daha sık sağ kalır
        return Random.value < p;
    }

    void Yaralan(Vector3 nokta, Vector3 yon, int vuranTakim)
    {
        Yarali = true; Olu = true; can = 15f; nisanAgirlik = 0; sendeleme = 0; kolSarkma = 0; bacakYarasi = 0;
        yaraliZaman = Time.time; sesPerde = Random.Range(0.88f, 1.1f); kivranmaFaz = Random.value * 10f;
        surunYon = Duz(yon); if (surunYon.sqrMagnitude < 0.01f) surunYon = -transform.forward;
        surunT = Random.Range(2.5f, 4f); inlemeT = Random.Range(0.25f, 0.7f);
        var ag = GetComponent<UnityEngine.AI.NavMeshAgent>(); if (ag) ag.enabled = false;
        float zar = Random.value; yaraliTur = GetComponent<Uyum>() || Silahsiz ? (zar < 0.5f ? 0 : 2) : (zar < 0.4f ? 0 : zar < 0.7f ? 1 : 2);
        yerAtesT = Random.Range(2.5f, 4f);
        if (yaraliTur != 1) SilahDusur(yon);
        var uy = GetComponent<Uyum>();
        if (uy) { uy.Yaralandi(); kanamaT = 90f; }
        else { kanamaT = Random.Range(16f, 22f); yaraliSayildi = true; Istatistik.Olum(ad, takim); }
        // yere yığılma animasyonu; son karesinde durur (YaraliGuncelle)
        yaraliKlip = Indeks("B_dying") >= 0 ? "B_dying" : (Indeks("B_crouch_death") >= 0 ? "B_crouch_death" : null);
        if (yaraliKlip != null)
        {
            int k = Indeks(yaraliKlip); for (int i = 0; i < hedefAg.Length; i++) hedefAg[i] = i == k ? 1 : 0;
            gecisHiz = 1f / 0.12f; oyn[k].SetTime(0); oyn[k].SetSpeed(1f); Durumu = yaraliKlip;
        }
        else RagdollaGec(nokta, yon * 0.3f);
        if (OyunSes.Ornek) OyunSes.Ornek.Cal3B(OyunSes.Ornek.dusme, transform.position, 0.8f);
        Invoke(nameof(YaraliKanGolu), 1.6f);
        if (yaraliSayildi) oldu?.Invoke(this, vuranTakim);
    }

    void YaraliKanGolu() { var k = an ? an.GetBoneTransform(HumanBodyBones.Chest) : null; if (BodycamEfekt.Ornek && k && Yarali) BodycamEfekt.Ornek.KanGolu(k.position, stabil ? 0.6f : 1.0f); }

    void YaraliGuncelle()
    {
        float dt = Time.deltaTime;
        var uy = GetComponent<Uyum>();
        if (!stabil && uy && uy.hal == Uyum.Hal.Kelepceli) { stabil = true; inlemeT = Random.Range(3f, 6f); }
        if (!stabil)
        {
            kanamaT -= dt;
            if (kanamaT <= 0f) { Ol(transform.position + Vector3.up * 0.3f, Vector3.down * 0.1f, -1); return; }   // kan kaybı
        }
        // düşüş animasyonu son karesinde dursun (yerde kalır)
        if (grafVar && yaraliKlip != null) { int k = Indeks(yaraliKlip); if (k >= 0 && oyn[k].GetTime() >= klipler[k].length * 0.97f) oyn[k].SetSpeed(0); }
        // inleme: taze yarada sık ve gür, kanadıkça zayıf, kelepçelenince seyrek
        float guc = stabil ? 0.45f : Mathf.Clamp01(0.35f + kanamaT / (uy ? 90f : 20f) * 0.65f);
        inlemeT -= dt;
        if (inlemeT <= 0f)
        {
            inlemeT = stabil ? Random.Range(7f, 13f) : Random.Range(2.2f, 4.8f) * (1.6f - guc * 0.6f);
            var c = VurusSes.Rastgele("inleme"); var p = kafa ? kafa.position : transform.position + Vector3.up * 0.3f;
            if (c && OyunSes.Ornek) OyunSes.Ornek.Cal3B(c, p, Mathf.Lerp(0.3f, 0.85f, guc), sesPerde * Random.Range(0.95f, 1.05f), 1.5f, 22f);
        }
        if (!stabil && Time.time - yaraliZaman > 2f) YaraliDavran(dt);
        // sürünme: yere düştükten sonra ara sıra darbe yönünden uzağa (en çok ~3 m), önü kapalıysa durur
        if (yaraliTur != 0 || stabil || !grafVar || Time.time - yaraliZaman < 2.5f || surunMesafe > 3f) { surunSure = 0; return; }
        surunT -= dt;
        if (surunT <= 0f) { surunT = Random.Range(3.5f, 7f); surunSure = Random.Range(1.2f, 2.4f); if (IndeksHam("Crawling") >= 0) YaraliKlip("Crawling", 1f); }   // Mixamo sürünme
        if (surunSure <= 0f) return;
        surunSure -= dt;
        var bas = transform.position + Vector3.up * 0.3f;
        if (Physics.SphereCast(bas, 0.2f, surunYon, out var engel, 0.6f, ~0, QueryTriggerInteraction.Ignore) && !engel.collider.transform.IsChildOf(transform)) { surunSure = 0; surunMesafe = 99f; return; }
        var adim = surunYon * 0.16f * dt * (0.6f + 0.4f * Mathf.Abs(Mathf.Sin(Time.time * 4f)));
        var yeni = transform.position + adim;
        if (Physics.Raycast(yeni + Vector3.up * 0.6f, Vector3.down, out var zemin, 1.4f, ~0, QueryTriggerInteraction.Ignore) && !zemin.collider.transform.IsChildOf(transform)) yeni.y = zemin.point.y;
        else { surunSure = 0; return; }   // önü boşluk (merdiven/kenar)
        transform.position = yeni; surunMesafe += adim.magnitude;
    }

    // yerde kıvranma: omurga yana kıvrılır, göğüs hızlı nefesle kalkar, baş döner, kollar yaraya gider, dizler çekilir
    void YaraliPoz()
    {
        if (!grafVar || !an) return;
        float t = Time.time - yaraliZaman + kivranmaFaz, giris = Mathf.Clamp01((Time.time - yaraliZaman - 0.6f) / 1.0f);
        float guc = (stabil ? 0.3f : Mathf.Clamp01(0.3f + kanamaT / 60f)) * giris;
        float n1 = Mathf.PerlinNoise(t * 0.9f, 0.3f) - 0.5f, n2 = Mathf.PerlinNoise(1.7f, t * 1.1f) - 0.5f, n3 = Mathf.PerlinNoise(t * 1.4f, 4.2f) - 0.5f;
        float surun = surunSure > 0 ? Mathf.Sin(t * 5f) : 0f;
        if (omurga) omurga.rotation = Quaternion.AngleAxis(n1 * 30f * guc, transform.forward) * Quaternion.AngleAxis(n2 * 14f * guc, transform.up) * omurga.rotation;
        if (gogus) gogus.rotation = Quaternion.AngleAxis(Mathf.Sin(t * (stabil ? 2f : 3.4f)) * 4f * Mathf.Max(guc, 0.25f), transform.right) * gogus.rotation;
        if (kafa) kafa.rotation = Quaternion.AngleAxis(n3 * 40f * guc, transform.up) * Quaternion.AngleAxis(n1 * 15f * guc, transform.right) * kafa.rotation;
        foreach (int taraf in new[] { -1, 1 })
        {
            var ust = an.GetBoneTransform(taraf < 0 ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
            var alt = an.GetBoneTransform(taraf < 0 ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
            float k = (taraf < 0 ? n2 : n3) * 50f * guc + surun * 25f * taraf;
            if (ust) ust.rotation = Quaternion.AngleAxis(k, transform.right) * ust.rotation;
            if (alt) alt.rotation = Quaternion.AngleAxis(Mathf.Abs(k) * 0.8f + 15f * guc, transform.right) * alt.rotation;
            var bacak = an.GetBoneTransform(taraf < 0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
            var diz = an.GetBoneTransform(taraf < 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
            float b = Mathf.Max(0f, (taraf < 0 ? n1 : -n1) + 0.15f) * 55f * guc - surun * 20f * taraf;
            if (bacak) bacak.rotation = Quaternion.AngleAxis(-b, transform.right) * bacak.rotation;
            if (diz) diz.rotation = Quaternion.AngleAxis(b * 1.4f, transform.right) * diz.rotation;
        }
    }

    void YaraliKlip(string ad, float hiz)
    {
        if (!grafVar) return; int k = Indeks(ad); if (k < 0) return;
        for (int i = 0; i < hedefAg.Length; i++) hedefAg[i] = i == k ? 1 : 0;
        gecisHiz = 1f / 0.35f; if (Durumu != ad || oyn[k].GetTime() >= klipler[k].length * 0.95f) oyn[k].SetTime(0); oyn[k].SetSpeed(hiz); Durumu = ad; yaraliKlip = ad;
    }

    /// <summary>Yerden ateş (silahı elinde kaldıysa, oyuncu görüşte ve 25 m içindeyse 2-4 sn'de bir, düşük isabet) ya da yalvarma (oyuncu 9 m içinde: el sallar, "yardım" ister).</summary>
    void YaraliDavran(float dt)
    {
        var o = OyuncuHedef.Ornek; if (!o || o.Olu) return;
        var bas = (kafa ? kafa.position : transform.position + Vector3.up * 0.4f); var hedef = o.NisanNoktasi.position; var fark = hedef - bas; float m = fark.magnitude;
        if (yaraliTur == 1 && silah && m < 25f)
        {
            yerAtesT -= dt; if (yerAtesT > 0f) return; yerAtesT = Random.Range(2f, 4f);
            if (Physics.Raycast(bas, fark / m, out var h, m, ~0, QueryTriggerInteraction.Ignore) && !h.collider.transform.IsChildOf(o.transform) && !h.collider.transform.IsChildOf(transform)) return;   // görmüyor
            var b = GetComponent<Bot>(); var ses = b && b.atisSesleri != null && b.atisSesleri.Length > 0 ? b.atisSesleri[Random.Range(0, b.atisSesleri.Length)] : (OyunSes.Ornek && OyunSes.Ornek.atis != null && OyunSes.Ornek.atis.Length > 0 ? OyunSes.Ornek.atis[0] : null);
            if (ses && OyunSes.Ornek) OyunSes.Ornek.Cal3B(ses, silah.position, 0.9f);
            for (int i = 0; i < 3; i++) if (Random.value < Mathf.Lerp(0.35f, 0.08f, m / 25f)) o.Vur(Balistik.DusmanHasari(16f, m, true), hedef + Random.insideUnitSphere * 0.3f, fark / m, takim);   // yerden, titrek: kısa seri, az isabet
        }
        else if (yaraliTur == 2 && m < 9f && IndeksHam("Injured Wave Idle") >= 0 && Durumu != "Injured Wave Idle") YaraliKlip("Injured Wave Idle", 1f);
    }

    /// <summary>Yaralıya isabet: kafa ya da gövde çoğunlukla öldürür; kanama hızlanır.</summary>
    void YaraliVur(float hasar, Vector3 nokta, Vector3 yon, int vuranTakim)
    {
        var (uzuv, _) = UzuvBul(nokta); SonUzuv = uzuv;
        float onceki = can;
        can -= uzuv == Uzuv.Kafa ? 999f : hasar * (uzuv == Uzuv.Bacak ? 0.7f : (uzuv == Uzuv.Kol ? 0.6f : 1f));
        Istatistik.Hasar(ad, onceki - Mathf.Max(0, can));
        if (BodycamEfekt.Ornek) BodycamEfekt.Ornek.Kan(nokta, yon);
        EtSesi(nokta, uzuv == Uzuv.Kafa);
        if (can <= 0f) { Istatistik.KafaVurusu = uzuv == Uzuv.Kafa; Ol(nokta, yon, vuranTakim); }
        else kanamaT = Mathf.Max(1f, kanamaT - 20f);
    }

    /// <summary>Cesede isabet: kan, et sesi ve ragdoll itmesi (vuruş hissi ölüden sonra da sürer).</summary>
    void CesetVur(Vector3 nokta, Vector3 yon)
    {
        if (BodycamEfekt.Ornek && Random.value < 0.6f) BodycamEfekt.Ornek.Kan(nokta, yon * 0.6f);
        EtSesi(nokta, false, 0.6f);
        if (olumAnim || govdeler == null) return;
        Rigidbody en = null; float d = float.MaxValue;
        foreach (var r in govdeler) { if (!r || r.isKinematic) continue; float e = (r.worldCenterOfMass - nokta).sqrMagnitude; if (e < d) { d = e; en = r; } }
        if (en) en.AddForceAtPosition(yon * 18f, nokta, ForceMode.Impulse);
    }

    /// <summary>Etten isabet sesi (3B): tok "thwack"; kafada ayrı, daha sert ses.</summary>
    void EtSesi(Vector3 nokta, bool kafaVurusu, float ses = 1f)
    {
        var c = VurusSes.Rastgele(kafaVurusu ? "kafa" : "et");
        VurusSes.Havuz3B(c, nokta, (kafaVurusu ? 1f : 0.85f) * ses, Random.Range(0.9f, 1.08f), 2f, 38f);
    }
}
