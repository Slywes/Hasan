using System.Collections.Generic;
using UnityEngine;

// Yüz mimikleri (Rocketbox yüz kemikleri: çene, dudaklar, ağız köşeleri, kaşlar, göz kapakları, gözler, yanaklar).
// Kemiklerin yerel eksenlerine bağlı kalmamak için bütün ofsetler BAŞIN dünya çerçevesinde (yukarı/ön/sağ) uygulanır.
// İfadeler ağırlıklarla karışır: korku, şaşkınlık, bağırma, öfke, yalvarma, acı, konuşma (çene titreşimi).
// Kendiliğinden: göz kırpma (2–6 sn, stres arttıkça sıklaşır), göz bakışı (hedefe; yoksa rastgele küçük kaymalar),
// nefes (hafif ağız aralığı). Her yüz farklı: kaş ve ağız ölçekleri, kırpma hızı kişiye göre rastgele.
public class Yuz : MonoBehaviour
{
    public enum Ifade { Notr, Korku, Saskin, Bagir, Ofke, Yalvar, Aci }
    public Transform bakisHedefi;                 // genellikle oyuncunun kamerası
    public float konusma;                         // 0..1: çene titreşimi (seslendirme çalarken)

    Transform bas, cene, altDudak, ustDudak, solKose, sagKose, solIcKas, sagIcKas, solDisKas, sagDisKas, ortaKas, solUstKapak, sagUstKapak, solAltKapak, sagAltKapak, solGoz, sagGoz, solYanak, sagYanak;
    readonly Dictionary<Transform, (Vector3 p, Quaternion r)> dinlenme = new Dictionary<Transform, (Vector3, Quaternion)>();
    Vector3 yerelOn, yerelYukari;                 // başın yerel uzayında yüzün önü ve yukarısı
    readonly float[] ag = new float[7], hedef = new float[7];
    float kirpT, kirp, kirpHiz, olcekKas, olcekAgiz, gozKaymaT; Vector2 gozKayma;
    float ceneAci;
    bool hazir;

    void Awake()
    {
        Transform B(string ad) { foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == ad) return t; return null; }
        var an = GetComponent<Animator>();
        bas = an ? an.GetBoneTransform(HumanBodyBones.Head) : B("Bip01 Head");
        cene = B("Bip01 MJaw"); altDudak = B("Bip01 MBottomLip"); ustDudak = B("Bip01 MUpperLip");
        solKose = B("Bip01 LMouthCorner"); sagKose = B("Bip01 RMouthCorner");
        solIcKas = B("Bip01 LInnerEyebrow"); sagIcKas = B("Bip01 RInnerEyebrow"); solDisKas = B("Bip01 LOuterEyebrow"); sagDisKas = B("Bip01 ROuterEyebrow"); ortaKas = B("Bip01 MMiddleEyebrow");
        solUstKapak = B("Bip01 LEyeBlinkTop"); sagUstKapak = B("Bip01 REyeBlinkTop"); solAltKapak = B("Bip01 LEyeBlinkBottom"); sagAltKapak = B("Bip01 REyeBlinkBottom");
        solGoz = B("Bip01 LEye"); sagGoz = B("Bip01 REye"); solYanak = B("Bip01 LCheek"); sagYanak = B("Bip01 RCheek");
        if (!bas || !cene) { enabled = false; return; }
        foreach (var t in new[] { cene, altDudak, ustDudak, solKose, sagKose, solIcKas, sagIcKas, solDisKas, sagDisKas, ortaKas, solUstKapak, sagUstKapak, solAltKapak, sagAltKapak, solGoz, sagGoz, solYanak, sagYanak })
            if (t) dinlenme[t] = (t.localPosition, t.localRotation);
        yerelOn = Quaternion.Inverse(bas.rotation) * transform.forward; yerelYukari = Quaternion.Inverse(bas.rotation) * transform.up;
        var r = new System.Random(GetInstanceID());
        olcekKas = 0.8f + (float)r.NextDouble() * 0.5f; olcekAgiz = 0.8f + (float)r.NextDouble() * 0.5f; kirpHiz = 0.8f + (float)r.NextDouble() * 0.5f;
        kirpT = 1f + (float)r.NextDouble() * 3f; hazir = true;
    }

    /// <summary>Bir ifadeyi verilen güçte iste (diğerleri söner). guc 0..1.</summary>
    public void Goster(Ifade i, float guc = 1f) { for (int k = 0; k < hedef.Length; k++) hedef[k] = k == (int)i ? Mathf.Clamp01(guc) : 0f; }
    /// <summary>İki ifadeyi karıştır (ör. korku + yalvarma).</summary>
    public void Karisim(Ifade a, float ga, Ifade b, float gb) { for (int k = 0; k < hedef.Length; k++) hedef[k] = 0; hedef[(int)a] = ga; hedef[(int)b] = Mathf.Max(hedef[(int)b], gb); }
    public float Stres;                               // 0..1: göz kırpma sıklığı, titreme

    void LateUpdate()
    {
        if (!hazir) return;
        float dt = Time.deltaTime;
        for (int k = 0; k < ag.Length; k++) ag[k] = Mathf.MoveTowards(ag[k], hedef[k], dt * (hedef[k] > ag[k] ? 6f : 2.5f));   // ifadeye hızlı gir, yavaş çık
        // dinlenme pozuna dön (animasyon yüz kemiklerine dokunmaz)
        foreach (var kv in dinlenme) { kv.Key.localPosition = kv.Value.p; kv.Key.localRotation = kv.Value.r; }
        var on = bas.rotation * yerelOn; var yuk = bas.rotation * yerelYukari; var sag = Vector3.Cross(yuk, on).normalized;
        float korku = ag[1], saskin = ag[2], bagir = ag[3], ofke = ag[4], yalvar = ag[5], aci = ag[6];
        const float MM = 0.001f;
        // ---- kaşlar: korku/şaşkınlık/yalvarma yukarı (iç kaş daha çok), öfke/acı aşağı ve içe ----
        float icYukari = (korku * 6f + saskin * 7f + yalvar * 7f - ofke * 4f - aci * 2f + bagir * 1.5f) * olcekKas;
        float disYukari = (korku * 3f + saskin * 6f + yalvar * 1f - ofke * 2f - aci * 1f) * olcekKas;
        float iceDogru = (ofke * 2.5f + aci * 2f + korku * 1.2f) * olcekKas;
        Kay(solIcKas, yuk * icYukari * MM + sag * iceDogru * MM); Kay(sagIcKas, yuk * icYukari * MM - sag * iceDogru * MM);
        Kay(solDisKas, yuk * disYukari * MM); Kay(sagDisKas, yuk * disYukari * MM);
        Kay(ortaKas, yuk * (icYukari * 0.6f) * MM - on * (ofke * 1.5f) * MM);
        // ---- çene: bağırma geniş, şaşkınlık orta, korku hafif aralık, konuşma titreşimi, nefes ----
        float nefes = (Mathf.Sin(Time.time * 1.3f + GetInstanceID()) * 0.5f + 0.5f) * 1.2f;
        float konus = konusma > 0 ? konusma * (Mathf.PerlinNoise(Time.time * 9f, GetInstanceID() * 0.1f) * 14f) : 0f;
        float hedefAci = (bagir * 22f + saskin * 12f + korku * 7f + yalvar * 6f + aci * 5f + nefes + konus) * olcekAgiz;
        ceneAci = Mathf.Lerp(ceneAci, hedefAci, 1f - Mathf.Exp(-dt * 18f));
        if (cene)
        {   // çene ucu aşağı-geri: başın sağ ekseni etrafında, işaret dudak yönünden
            var uc = altDudak ? altDudak.position - cene.position : -yuk;
            float isaret = Vector3.Dot(Vector3.Cross(sag, uc), -yuk) >= 0 ? 1f : -1f;
            cene.rotation = Quaternion.AngleAxis(ceneAci * isaret, sag) * cene.rotation;
        }
        // ---- ağız köşeleri: korku/acı geriye ve aşağı (gerilme), bağırma/öfke yana, yalvarma aşağı ----
        float asagi = (korku * 2.5f + yalvar * 3f + aci * 2f + ofke * 1f) * olcekAgiz;
        float yana = (korku * 2.5f + bagir * 3f + aci * 2.5f + ofke * 1.5f) * olcekAgiz;
        Kay(solKose, -yuk * asagi * MM + sag * yana * MM - on * yana * 0.5f * MM); Kay(sagKose, -yuk * asagi * MM - sag * yana * MM - on * yana * 0.5f * MM);
        Kay(ustDudak, yuk * (bagir * 2f + ofke * 1.5f + aci * 1.5f) * MM);                 // üst dudak kalkar (dişler görünür)
        Kay(solYanak, yuk * (aci * 2f + ofke * 1f + bagir * 1f) * MM); Kay(sagYanak, yuk * (aci * 2f + ofke * 1f + bagir * 1f) * MM);
        // ---- göz kapakları: kırpma + korku/şaşkınlıkta açık, öfke/acıda kısık ----
        kirpT -= dt * (1f + Stres * 2f);
        if (kirpT <= 0) { kirp = 1f; kirpT = Random.Range(2f, 6f) / kirpHiz; }
        kirp = Mathf.MoveTowards(kirp, 0f, dt * 7f);
        float kapan = Mathf.Clamp01(Mathf.Sin(kirp * Mathf.PI)) * 6f + (ofke * 2f + aci * 3f) - (korku * 2.5f + saskin * 3f);
        Kay(solUstKapak, -yuk * kapan * MM); Kay(sagUstKapak, -yuk * kapan * MM);
        float altKalk = Mathf.Clamp01(Mathf.Sin(kirp * Mathf.PI)) * 1.5f + aci * 1.5f;
        Kay(solAltKapak, yuk * altKalk * MM); Kay(sagAltKapak, yuk * altKalk * MM);
        // ---- gözler: hedefe bak (en çok 30°), yoksa küçük rastgele kaymalar; korkuda hızlı kaçamak bakışlar ----
        gozKaymaT -= dt * (1f + Stres * 3f);
        if (gozKaymaT <= 0) { gozKaymaT = Random.Range(0.6f, 2.5f); gozKayma = Random.insideUnitCircle * (6f + Stres * 10f); }
        foreach (var goz in new[] { solGoz, sagGoz })
        {
            if (!goz) continue;
            Vector3 yon = on;
            if (bakisHedefi) { var d = (bakisHedefi.position - goz.position).normalized; if (Vector3.Angle(on, d) < 35f) yon = d; }
            yon = Quaternion.AngleAxis(gozKayma.x, yuk) * Quaternion.AngleAxis(gozKayma.y, sag) * yon;
            goz.rotation = Quaternion.FromToRotation(on, yon) * goz.rotation;
        }
    }

    static void Kay(Transform t, Vector3 dunya) { if (t) t.position += dunya; }
}
