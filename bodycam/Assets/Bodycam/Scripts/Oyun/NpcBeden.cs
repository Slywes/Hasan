using UnityEngine;

// NPC prosedürel beden katmanı (animasyonun üstüne, kemik pozu): kliplerde olmayan teslim/korku pozları.
//  Kollar: eller havada (titreyen, stile göre: avuçlar yukarı / dirsek kırık / asimetrik), eller başta, eller arkada (kelepçe),
//          eller yüzde (flaş), kendine sarılma, savunma (kollar yüzün önünde), telefon, sigara, karnını tutma (yara).
//  Bacaklar: diz çökme (ağırlık aktarımı: önce bir diz, gövde öne eğilir, sonra öbürü; dik / topuklara oturma / tek diz),
//            yerde kıvranma (sırtüstü, yuvarlanma, dizler karına çekilir), uyuklama (baş düşer).
//  Anlık: ırkilme (omuzlar kalkar, gövde büzülür, kollar refleksle yukarı). Nefes: göğüs ve omuzlar (Yuz.Nefes ile eş zamanlı).
// Sivil ve SupheliDavranis yalnız alanları ayarlar; geçişler burada yumuşatılır.
[DefaultExecutionOrder(150)]
public class NpcBeden : MonoBehaviour
{
    public enum Kol { Yok, Havada, Basta, Arkada, Yuzde, Kucakla, Savun, Telefon, Sigara, KarinTut, Cay, Saril, KorurDur, Jest }
    public enum Bacak { Ayakta, DizCok, Kivran, Uyu }
    public Kol kol;
    public Bacak bacak;
    [Range(0, 1)] public float titreme;            // anlık titreme (sahibi strese göre verir)
    [Range(0, 1)] public float basEgme;            // başı öne eğme
    [Range(0, 1)] public float nefesOlcek = 1f;    // tüfek tutarken küçük
    public int elStili, dizStili;                  // NpcKisilik'ten
    [Range(0, 1)] public float kambur;             // öne eğik gövde (kambur kaçış, korurken)
    [Range(0, 1)] public float mikroHareket = 1f;  // ayakta ağırlık aktarma, gövde salınımı
    public Transform sarilHedef;                   // sarılınacak kişi (çocuk) ya da korunan nokta

    Animator an; Yuz yuz;
    Transform kalca, omurga, gogus, ustGogus, boyun, bas;
    Transform[] klav = new Transform[2], kolU = new Transform[2], kolA = new Transform[2], el = new Transform[2], uyluk = new Transform[2], baldir = new Transform[2], ayak = new Transform[2], parmak = new Transform[2];
    Kol oncekiKol; float kolGecis = 1f, kolAg; Kol sonKol;
    float dizFaz, yatAg, uykuAg, irkT = -1, irkGuc; int lider; float tohumZ; bool hazir;
    float sigaraT; float elTitreme; float jestAg;
    Transform[,] parmaklar = new Transform[2, 15];

    void Awake() => Hazirla();

    public void Hazirla()
    {
        if (hazir) return;
        an = GetComponent<Animator>(); yuz = GetComponent<Yuz>();
        if (!an || !an.isHuman) { enabled = false; return; }
        Transform B(HumanBodyBones b) => an.GetBoneTransform(b);
        kalca = B(HumanBodyBones.Hips); omurga = B(HumanBodyBones.Spine); gogus = B(HumanBodyBones.Chest); ustGogus = B(HumanBodyBones.UpperChest) ?? gogus;
        boyun = B(HumanBodyBones.Neck); bas = B(HumanBodyBones.Head);
        klav[0] = B(HumanBodyBones.LeftShoulder); klav[1] = B(HumanBodyBones.RightShoulder);
        kolU[0] = B(HumanBodyBones.LeftUpperArm); kolU[1] = B(HumanBodyBones.RightUpperArm); kolA[0] = B(HumanBodyBones.LeftLowerArm); kolA[1] = B(HumanBodyBones.RightLowerArm);
        el[0] = B(HumanBodyBones.LeftHand); el[1] = B(HumanBodyBones.RightHand);
        uyluk[0] = B(HumanBodyBones.LeftUpperLeg); uyluk[1] = B(HumanBodyBones.RightUpperLeg); baldir[0] = B(HumanBodyBones.LeftLowerLeg); baldir[1] = B(HumanBodyBones.RightLowerLeg);
        ayak[0] = B(HumanBodyBones.LeftFoot); ayak[1] = B(HumanBodyBones.RightFoot); parmak[0] = B(HumanBodyBones.LeftToes); parmak[1] = B(HumanBodyBones.RightToes);
        for (int i = 0; i < 15; i++) { parmaklar[0, i] = B(HumanBodyBones.LeftThumbProximal + i); parmaklar[1, i] = B(HumanBodyBones.RightThumbProximal + i); }
        var kis = GetComponent<NpcKisilik>(); if (kis) { elStili = kis.elStili; dizStili = kis.dizStili; }
        lider = (GetInstanceID() & 1); tohumZ = (GetInstanceID() % 1000) * 0.37f; sigaraT = Random.Range(2f, 6f);
        sonKol = kol; oncekiKol = kol; hazir = true;
    }

    /// <summary>Anlık ırkilme (patlama, kapı kırılması, silah sesi).</summary>
    public void Irkil(float guc = 1f) { irkT = 0; irkGuc = Mathf.Clamp01(guc); }
    /// <summary>Diz çökme tamamlandı mı (0..1).</summary>
    public float DizFaz => dizFaz;
    public float YatAgirlik => yatAg;

    void LateUpdate() { if (hazir) Uygula(Time.deltaTime); }

    /// <summary>Bir kare uygula (editör vitrini elle çağırır).</summary>
    public void Uygula(float dt)
    {
        if (!hazir) Hazirla(); if (!hazir || !kalca) return;
        float t = Time.time + tohumZ;
        // ---- geçiş ağırlıkları ----
        if (kol != sonKol) { oncekiKol = sonKol; sonKol = kol; kolGecis = 0f; }
        kolGecis = Mathf.MoveTowards(kolGecis, 1f, dt * 2.6f);
        dizFaz = Mathf.MoveTowards(dizFaz, bacak == Bacak.DizCok ? 1f : 0f, dt * (bacak == Bacak.DizCok ? 0.75f : 1.2f));
        yatAg = Mathf.MoveTowards(yatAg, bacak == Bacak.Kivran ? 1f : 0f, dt * 1.4f);
        uykuAg = Mathf.MoveTowards(uykuAg, bacak == Bacak.Uyu ? 1f : 0f, dt * 0.6f);
        elTitreme = Mathf.MoveTowards(elTitreme, titreme, dt * 2f);
        Vector3 R = transform.right, U = Vector3.up, F = transform.forward;
        float taban = transform.position.y;
        // animasyondaki ayak konumları (diz çökerken basan ayak yerinde kalsın)
        Vector3 ayak0 = ayak[0] ? ayak[0].position : Vector3.zero, ayak1 = ayak[1] ? ayak[1].position : Vector3.zero;

        // ---- kambur: kaçarken/korurken gövde öne eğik, baş aşağı ----
        if (kambur > 0.001f)
        {
            if (omurga) omurga.rotation = Quaternion.AngleAxis(16f * kambur, R) * omurga.rotation;
            if (gogus) gogus.rotation = Quaternion.AngleAxis(10f * kambur, R) * gogus.rotation;
            if (boyun) boyun.rotation = Quaternion.AngleAxis(-6f * kambur, R) * boyun.rotation;
        }
        // ---- ağırlık aktarma: ayakta dururken kalça yavaşça bir bacaktan öbürüne, gövde karşı yöne (donuk durmasın) ----
        if (mikroHareket > 0.001f && dizFaz < 0.01f && yatAg < 0.01f && bacak == Bacak.Ayakta)
        {
            float salin = (Mathf.Sin(t * 0.37f) + Mathf.Sin(t * 0.61f + 1.3f) * 0.5f) * mikroHareket;
            kalca.position += R * salin * 0.011f;
            kalca.rotation = Quaternion.AngleAxis(-salin * 1.6f, F) * kalca.rotation;
            if (omurga) omurga.rotation = Quaternion.AngleAxis(salin * 2.4f, F) * Quaternion.AngleAxis(Mathf.Sin(t * 0.23f) * 2f * mikroHareket, U) * omurga.rotation;
        }
        // ---- nefes: göğüs kalkar, omuzlar hafif yükselir ----
        float nefes = yuz ? yuz.Nefes : Mathf.Sin(t * 1.6f), derin = yuz ? yuz.NefesDerinlik : 0.3f;
        if (ustGogus) ustGogus.rotation = Quaternion.AngleAxis(-nefes * derin * 1.6f * nefesOlcek, R) * ustGogus.rotation;
        float omuzKalk = Mathf.Max(0, nefes) * derin * 0.006f * nefesOlcek;
        // ---- ırkilme: omuzlar kulaklara, gövde büzülür, baş içeri ----
        float irk = 0;
        if (irkT >= 0) { irkT += dt; irk = Mathf.Sin(Mathf.Clamp01(irkT / 0.55f) * Mathf.PI) * irkGuc; if (irkT > 0.55f) irkT = -1; }
        if (irk > 0 && gogus) gogus.rotation = Quaternion.AngleAxis(10f * irk, R) * gogus.rotation;
        for (int i = 0; i < 2; i++) if (klav[i] && kolU[i]) Yonelt(klav[i], kolU[i].position, kolU[i].position + U * (omuzKalk + 0.045f * irk + (kol == Kol.Havada ? 0.028f + 0.012f * elTitreme : 0f)), 1f);

        // ---- bacaklar: diz çökme ----
        if (dizFaz > 0.001f && uyluk[0] && baldir[0] && ayak[0] && uyluk[1] && baldir[1] && ayak[1])
        {
            float a = Vector3.Distance(uyluk[0].position, baldir[0].position), b = Vector3.Distance(baldir[0].position, ayak[0].position);
            float aci = dizStili == 1 ? 58f : (dizStili == 2 ? 14f : 8f);
            float dizY = taban + 0.07f;
            var kalcaXZ = new Vector3(kalca.position.x, 0, kalca.position.z);
            var hedefKalca = kalcaXZ + U * (dizY + a * Mathf.Cos(aci * Mathf.Deg2Rad));
            float s = Mathf.SmoothStep(0, 1, dizFaz);
            float w1 = Mathf.SmoothStep(0, 1, Mathf.Clamp01(s / 0.55f)), w2 = Mathf.SmoothStep(0, 1, Mathf.Clamp01((s - 0.45f) / 0.55f));
            if (dizStili == 2) w2 = 0f;                                      // tek diz: öbür ayak önde basar
            int ilk = lider, ikinci = 1 - lider;
            float kalcaW = dizStili == 2 ? w1 * 0.92f : (w1 + w2) * 0.5f;
            var delta = (hedefKalca - kalca.position) * kalcaW; delta.x *= 0.3f; delta.z *= 0.3f;
            kalca.position += delta;
            // geçişte gövde öne eğilir (ağırlık öne), sonunda dikleşir; topuk oturuşunda hafif öne kalır
            float egil = Mathf.Sin(s * Mathf.PI) * 16f + (dizStili == 1 ? 8f * s : 0f);
            if (omurga) omurga.rotation = Quaternion.AngleAxis(egil, R) * omurga.rotation;
            for (int k = 0; k < 2; k++)
            {
                int i = k == 0 ? ilk : ikinci; float w = k == 0 ? w1 : w2; float yan = i == 0 ? -1f : 1f;
                var kokXZ = new Vector3(kalca.position.x, 0, kalca.position.z);
                var diz = kokXZ + U * dizY + R * yan * 0.11f + F * (a * Mathf.Sin(aci * Mathf.Deg2Rad) - (dizStili == 1 ? a * 0.82f : 0f) + 0.02f);
                if (dizStili == 1) diz = kokXZ + U * dizY + R * yan * 0.12f + F * (a * Mathf.Sin(aci * Mathf.Deg2Rad) - 0.32f);
                var cokmusAyak = diz - F * b * 0.96f + U * 0.035f;
                var basan = (i == 0 ? ayak0 : ayak1);
                if (k == 1 || dizStili == 2) basan += F * (dizStili == 2 && k == 1 ? 0.38f : 0.22f * w1);   // öbür ayak öne adım alır
                if (dizStili == 2 && k == 1) basan = new Vector3(basan.x, taban + 0.09f, basan.z);
                var hedef = Vector3.Lerp(basan, cokmusAyak, w);
                IK(uyluk[i], baldir[i], ayak[i], hedef, F - U * 0.1f, 1f);
                if (parmak[i] && w > 0.01f) Yonelt(ayak[i], parmak[i].position, ayak[i].position + (-F - U * 0.25f).normalized * 0.1f, w);
            }
        }

        // ---- yerde kıvranma: sırtüstü, yuvarlanma, dizler çekilir ----
        Vector3 onBeden = F, yukBeden = U;
        if (yatAg > 0.001f)
        {
            float y = Mathf.SmoothStep(0, 1, yatAg);
            var donus = Quaternion.AngleAxis(-86f * y, R);
            var hedefKalca = transform.position + U * 0.12f + F * 0.3f;
            var eski = kalca.position;
            kalca.rotation = donus * kalca.rotation;
            kalca.position = Vector3.Lerp(eski, hedefKalca, y);
            onBeden = donus * F; yukBeden = donus * U;
            float yuvarlan = (Mathf.PerlinNoise(t * 0.55f, 1.7f) - 0.5f) * 38f * y;
            kalca.rotation = Quaternion.AngleAxis(yuvarlan, yukBeden) * kalca.rotation;
            float kivril = Mathf.Max(0, Mathf.Sin(t * 1.25f)) * 18f * y + 6f * y;           // acıyla öne kıvrılma
            if (omurga) omurga.rotation = Quaternion.AngleAxis(kivril, R) * omurga.rotation;
            if (gogus) gogus.rotation = Quaternion.AngleAxis(kivril * 0.6f, R) * gogus.rotation;
            for (int i = 0; i < 2 && uyluk[i] && baldir[i] && ayak[i]; i++)
            {
                float yan = i == 0 ? -1f : 1f, uzan = Mathf.Clamp01(Mathf.Sin(t * 0.8f + i * 2.2f) * 1.4f);   // bir bacak uzanır, öbürü çekili
                var kk = new Vector3(kalca.position.x, taban, kalca.position.z);
                var cekik = kk + F * 0.42f + R * yan * 0.14f + U * 0.09f;
                var uzun = kk + F * 0.82f + R * yan * 0.17f + U * 0.08f;
                IK(uyluk[i], baldir[i], ayak[i], Vector3.Lerp(cekik, uzun, uzan), U + F * 0.2f, y);
            }
        }

        // ---- uyuklama: baş göğsüne düşer, yana yatar ----
        if (uykuAg > 0.001f)
        {
            if (boyun) boyun.rotation = Quaternion.AngleAxis(24f * uykuAg, R) * boyun.rotation;
            if (bas) bas.rotation = Quaternion.AngleAxis(8f * uykuAg, R) * Quaternion.AngleAxis(9f * uykuAg * (lider == 0 ? 1 : -1), F) * bas.rotation;
        }

        // ---- konuşurken el kol jesti (kol serbestse, tüfek yoksa) ----
        bool konusuyor = yuz && yuz.konusma > 0.2f && sonKol == Kol.Yok && nefesOlcek > 0.5f && dizFaz < 0.01f && yatAg < 0.01f;
        jestAg = Mathf.MoveTowards(jestAg, konusuyor ? 1f : 0f, dt * 2f);
        if (jestAg > 0.001f && bas)
            for (int i = 0; i < 2; i++)
            {
                if (!kolU[i] || !kolA[i] || !el[i]) continue;
                ElHedef(Kol.Jest, i, R, U, F, F, U, t, out var hj, out var ipj, out var gj);
                IK(kolU[i], kolA[i], el[i], hj, ipj, gj * jestAg);
            }
        // ---- kollar ----
        float w0 = KolAg(oncekiKol), w1k = KolAg(sonKol);
        float toplam = Mathf.Lerp(w0, w1k, kolGecis);
        float irkKol = irk * 0.75f;                                               // ırkilmede refleks savunma
        if ((toplam > 0.001f || irkKol > 0.01f) && bas)
            for (int i = 0; i < 2; i++)
            {
                if (!kolU[i] || !kolA[i] || !el[i]) continue;
                ElHedef(oncekiKol, i, R, U, F, onBeden, yukBeden, t, out var h0, out var ip0, out var g0);
                ElHedef(sonKol, i, R, U, F, onBeden, yukBeden, t, out var h1, out var ip1, out var g1);
                var hedef = Vector3.Lerp(h0, h1, kolGecis); var ipucu = Vector3.Lerp(ip0, ip1, kolGecis);
                float w = Mathf.Lerp(g0, g1, kolGecis);
                if (irkKol > 0.01f) { ElHedef(Kol.Savun, i, R, U, F, onBeden, yukBeden, t, out var hs, out var ips, out _); float m = Mathf.Max(0, irkKol - w * 0.5f); hedef = Vector3.Lerp(hedef, hs, m / Mathf.Max(0.01f, w + m)); ipucu = Vector3.Lerp(ipucu, ips, m); w = Mathf.Max(w, irkKol); }
                if (w <= 0.001f) continue;
                // titreme: 7–11 Hz el titremesi (korku)
                float tit = elTitreme * 0.018f;
                if (tit > 0.0005f) hedef += new Vector3(Mathf.PerlinNoise(t * 9f, i * 3f) - 0.5f, Mathf.PerlinNoise(t * 10.5f, i * 3f + 1f) - 0.5f, Mathf.PerlinNoise(t * 8.3f, i * 3f + 2f) - 0.5f) * tit * 2f;
                IK(kolU[i], kolA[i], el[i], hedef, ipucu, w);
                // el: avuç öne açık, parmaklar dik ve aralık (teslim, dur işareti); diğerlerinde ön kolun devamı
                bool ac = sonKol == Kol.Havada || (sonKol == Kol.KorurDur && i == 1);
                if (ac) ElAc(i, w * kolGecis, R, U, F);
                else if (w > 0.3f && el[i].childCount > 0) { var c = el[i].GetChild(0); var yon = (el[i].position - kolA[i].position).normalized; Yonelt(el[i], c.position, el[i].position + yon * 0.08f, w * 0.6f); }
            }

        // ---- baş eğme (teslim, utanç) ----
        float egme = Mathf.Max(basEgme, irk * 0.6f);
        if (egme > 0.001f && boyun) boyun.rotation = Quaternion.AngleAxis(18f * egme, R) * boyun.rotation;
        if (sonKol == Kol.Telefon && bas) bas.rotation = Quaternion.AngleAxis(16f * kolGecis, R) * bas.rotation;
    }

    float KolAg(Kol k) => k == Kol.Yok ? 0f : 1f;

    void ElHedef(Kol k, int i, Vector3 R, Vector3 U, Vector3 F, Vector3 onB, Vector3 yukB, float t, out Vector3 hedef, out Vector3 ipucu, out float w)
    {
        float yan = i == 0 ? -1f : 1f; var sag = R * yan; var omuz = kolU[i].position; w = 1f;
        hedef = el[i].position; ipucu = -U + sag * 0.3f;
        switch (k)
        {
            case Kol.Yok: w = 0f; break;
            case Kol.Havada:
                if (elStili == 0) { hedef = omuz + U * 0.5f + sag * 0.2f + F * 0.1f; ipucu = sag + U * 0.2f; }                  // avuçlar yukarıda, kollar açık
                else if (elStili == 1) { hedef = omuz + U * 0.31f + sag * 0.37f + F * 0.06f; ipucu = sag - U * 0.25f; }          // kale direği: üst kol yana yatay, ön kol dik, eller baş hizasında
                else { bool yuksek = (i == 1) == (lider == 0); hedef = omuz + U * (yuksek ? 0.52f : 0.26f) + sag * (yuksek ? 0.16f : 0.32f) + F * 0.15f; ipucu = sag - U * (yuksek ? 0f : 0.5f); }
                hedef += U * Mathf.Sin(t * 0.7f + i) * 0.015f;                                                                     // yorgunlukla iner kalkar
                break;
            case Kol.Basta: hedef = bas.position + U * 0.13f + sag * 0.05f - F * 0.03f; ipucu = sag + F * 0.35f; break;
            case Kol.Arkada: hedef = kalca.position - F * 0.17f + sag * 0.035f + U * 0.03f; ipucu = sag * 0.5f - F * 0.6f - U * 0.4f; break;
            case Kol.Yuzde: hedef = bas.position + F * 0.1f + sag * 0.035f - U * 0.02f; ipucu = -U + sag * 0.5f; break;
            case Kol.Kucakla: { var karsi = kolU[1 - i].position; hedef = karsi + F * 0.09f - U * 0.07f - sag * 0.02f; ipucu = -U + F * 0.3f; break; }
            case Kol.Savun: hedef = bas.position + F * 0.24f + sag * 0.12f - U * 0.08f; ipucu = -U + sag * 0.4f; break;
            case Kol.Telefon:
                if (i == 1) { hedef = (gogus ? gogus.position : omuz) + F * 0.3f + U * 0.1f + sag * 0.02f; ipucu = -U + sag * 0.3f; }
                else { hedef = (gogus ? gogus.position : omuz) + F * 0.27f + U * 0.06f + sag * 0.06f; ipucu = -U + sag * 0.3f; w = 0.55f; }
                break;
            case Kol.Sigara:
                if (i == 1)
                {   // 6–10 sn'de bir ağza götürür, 2 sn tutar
                    sigaraT -= Time.deltaTime * 0.5f; if (sigaraT < -4.5f) sigaraT = Random.Range(3f, 5f);
                    float ag = sigaraT < 0 ? Mathf.Clamp01(Mathf.Min(-sigaraT, 4.5f + sigaraT) / 0.7f) : 0f;
                    var agiz = bas.position + F * 0.1f - U * 0.07f + sag * 0.01f; var dinlen = omuz - U * 0.32f + F * 0.18f + sag * 0.08f;
                    hedef = Vector3.Lerp(dinlen, agiz, Mathf.SmoothStep(0, 1, ag)); ipucu = -U + sag * 0.6f;
                }
                else w = 0f;
                break;
            case Kol.Jest:
                {   // konuşurken: el göğüs önünde iner kalkar, yana açılır (sağ el baskın)
                    var g0 = gogus ? gogus.position : omuz;
                    float f1 = Mathf.Sin(t * 2.7f + i * 1.9f), f2 = Mathf.Sin(t * 1.9f + i);
                    hedef = g0 + F * (0.28f + 0.05f * f2) + sag * (0.16f + 0.06f * f1) - U * (0.12f - 0.07f * Mathf.Max(0, f1));
                    ipucu = -U + sag * 0.6f; w = i == 1 ? 0.75f : 0.4f; break;
                }
            case Kol.Cay:
                if (i == 1)
                {   // bardağı göğüs önünde tutar, 6–10 sn'de bir yudum
                    sigaraT -= Time.deltaTime * 0.5f; if (sigaraT < -4f) sigaraT = Random.Range(3f, 5f);
                    float ag = sigaraT < 0 ? Mathf.Clamp01(Mathf.Min(-sigaraT, 4f + sigaraT) / 0.8f) : 0f;
                    var agiz = bas.position + F * 0.11f - U * 0.08f; var tut = (gogus ? gogus.position : omuz) + F * 0.26f - U * 0.12f + sag * 0.06f;
                    hedef = Vector3.Lerp(tut, agiz, Mathf.SmoothStep(0, 1, ag)); ipucu = -U + sag * 0.5f;
                }
                else w = 0f;
                break;
            case Kol.Saril:
            case Kol.KorurDur:
                if (k == Kol.KorurDur && i == 1)
                {   // sağ el polise "dur": avuç öne, göğüs hizasında
                    hedef = omuz + F * 0.42f + U * 0.06f + sag * 0.08f; ipucu = -U + sag * 0.5f; break;
                }
                if (sarilHedef)
                {   // çocuğa/korunana sarılır: eller onun sırtında
                    var c = sarilHedef.position; var yon = c - (gogus ? gogus.position : omuz); yon.y = 0; yon = yon.sqrMagnitude > 1e-4f ? yon.normalized : F;
                    var yanY = Vector3.Cross(Vector3.up, yon) * -yan;
                    hedef = c + yon * 0.1f + yanY * 0.11f; ipucu = sag - U * 0.3f;
                }
                else { var karsi = kolU[1 - i].position; hedef = karsi + F * 0.09f - U * 0.07f - sag * 0.02f; ipucu = -U + F * 0.3f; }
                break;
            case Kol.KarinTut:
                {
                    var karin = Vector3.Lerp(kalca.position, gogus ? gogus.position : omuz, 0.35f) + onB * 0.13f;
                    if (i == 1) { hedef = karin + sag * 0.02f; ipucu = -yukB * 0.5f + sag; }
                    else { hedef = karin - sag * 0.04f + yukB * 0.06f + onB * 0.02f; ipucu = -yukB * 0.5f + sag; w = 0.8f; }
                    break;
                }
        }
    }

    /// <summary>El açık: parmaklar yukarı, avuç öne (başparmak içe), parmaklar düz ve aralık.</summary>
    void ElAc(int i, float w, Vector3 R, Vector3 U, Vector3 F)
    {
        if (w <= 0.01f) return;
        var h = el[i]; var orta = parmaklar[i, 6]; var bas0 = parmaklar[i, 0];
        if (!h || !orta) return;
        float yan = i == 0 ? -1f : 1f; var sag = R * yan;
        var istenen = (U * 0.95f + sag * 0.12f + F * 0.05f).normalized;
        Yonelt(h, orta.position, h.position + istenen * 0.09f, w);
        if (bas0)
        {   // bilek ekseni etrafında çevir: başparmak gövdeye doğru → avuç öne bakar
            var eksen = (orta.position - h.position).normalized;
            var simdi = Vector3.ProjectOnPlane(bas0.position - h.position, eksen); var hedefB = Vector3.ProjectOnPlane(-sag, eksen);
            if (simdi.sqrMagnitude > 1e-6f && hedefB.sqrMagnitude > 1e-6f) h.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(simdi, hedefB), w) * h.rotation;
        }
        // parmaklar: düzleş, yelpaze gibi aralan (işaret içe, serçe dışa)
        var ana = (orta.position - h.position).normalized; var avuc = Vector3.Cross(ana, -sag).normalized;
        for (int f = 1; f < 5; f++)
        {
            var p0 = parmaklar[i, f * 3]; var p1 = parmaklar[i, f * 3 + 1]; var p2 = parmaklar[i, f * 3 + 2]; if (!p0 || !p1) continue;
            float acil = (2 - f) * 9f;
            var yon = Quaternion.AngleAxis(acil, avuc) * ana;
            Yonelt(p0, p1.position, p0.position + yon * 0.05f, w * 0.9f);
            if (p2) Yonelt(p1, p2.position, p1.position + yon * 0.03f, w * 0.9f);
        }
    }

    /// <summary>Kemiği, çocuğunun konumu hedefe gidecek şekilde döndür.</summary>
    static void Yonelt(Transform kemik, Vector3 cocukKonum, Vector3 hedef, float w)
    {
        var a = cocukKonum - kemik.position; var b = hedef - kemik.position;
        if (a.sqrMagnitude < 1e-8f || b.sqrMagnitude < 1e-8f) return;
        kemik.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(a, b), w) * kemik.rotation;
    }

    /// <summary>İki kemikli IK (kol/bacak), ipucu: dirsek/diz yönü; w ağırlığıyla animasyona karışır.</summary>
    static void IK(Transform ust, Transform alt, Transform uc, Vector3 hedef, Vector3 ipucu, float w)
    {
        if (w <= 0.001f || !ust || !alt || !uc) return;
        var su = ust.localRotation; var sa = alt.localRotation;
        float a = Vector3.Distance(ust.position, alt.position), b = Vector3.Distance(alt.position, uc.position);
        var h = hedef - ust.position; float c = Mathf.Clamp(h.magnitude, Mathf.Abs(a - b) + 0.01f, a + b - 0.005f);
        var d = h.normalized; var ip = Vector3.ProjectOnPlane(ipucu, d); if (ip.sqrMagnitude < 1e-5f) ip = Vector3.ProjectOnPlane(Vector3.up, d); ip.Normalize();
        float cosA = Mathf.Clamp((a * a + c * c - b * b) / (2f * a * c), -1f, 1f), sinA = Mathf.Sqrt(1f - cosA * cosA);
        var dirsek = ust.position + (d * cosA + ip * sinA) * a;
        ust.rotation = Quaternion.FromToRotation(alt.position - ust.position, dirsek - ust.position) * ust.rotation;
        alt.rotation = Quaternion.FromToRotation(uc.position - alt.position, ust.position + d * c - alt.position) * alt.rotation;
        if (w < 0.999f) { var ut = ust.localRotation; var at = alt.localRotation; ust.localRotation = Quaternion.Slerp(su, ut, w); alt.localRotation = Quaternion.Slerp(sa, at, w); }
    }
}
