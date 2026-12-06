using System.Collections.Generic;
using UnityEngine;

// Yüz mimikleri. Öncelik: Rocketbox _facial modellerindeki ARKit blendshape'leri (jawOpen, browInnerUp, eyeWide, mouthStretch…);
// blendshape yoksa eski kemik yoluna düşer (Bip01 MJaw, kaşlar, ağız köşeleri, göz kapakları).
// Katmanlar: temel duygu (Goster/Karisim, yumuşak geçiş) + anlık tepki (Tepki: ırkilme, acı) + mikro ifadeler (kısa, zayıf kaçamak duygular)
//          + konuşma (ses genliğinden çene + viseme; ses yoksa gürültü) + nefes (strese bağlı hız, panikte ağızdan) + göz kırpma + bakış sakkadları.
// Gece görüşünde de okunur olsun diye ifadeler abartılı: geniş ağız, göz açıklığı, kaş.
// Her yüz farklı: yoğunluk, sol/sağ asimetri, dinlenme yüzü (hafif somurtma/gülümseme), kırpma sıklığı, titreme (NpcKisilik verirse oradan).
[DefaultExecutionOrder(200)]
public class Yuz : MonoBehaviour
{
    public enum Ifade { Notr, Korku, Saskin, Bagir, Ofke, Yalvar, Aci, Dehset, Irkilme, Tiksinti, Aglama, Sersem, Rahatlama, Supheli, Kucumseme, Panik, Uyku, Gulumseme }
    public static float IfadeGucu = 1.7f;           // tüm ifadelere genel çarpan (göz açıklığı, çene, kaş belirgin)
    public Transform bakisHedefi;                 // genellikle oyuncunun kamerası
    public float konusma;                         // 0..1: konuşuyor (ses kaynağı yoksa çene gürültüyle oynar)
    public float Stres;                           // 0..1: göz kırpma sıklığı, sakkad hızı, nefes, titreme
    [Range(0.5f, 1.5f)] public float yogunluk = 1f;    // kişiye özel ifade gücü
    [Range(-0.4f, 0.4f)] public float asimetri;        // + sol taraf güçlü, − sağ
    [Range(0f, 1f)] public float basTakip = 0.45f;     // başın hedefe dönme oranı
    [Range(0f, 1f)] public float basTarama;            // kaçış arar gibi başı sağa sola çevirme (teslimde, panikte)
    public float dinlenmeGulus;                        // −1 somurtkan … +1 güler yüzlü (nötr yüzün kendisi)

    // ---- ARKit kanalları (göz bakışları hariç; gözler kemikle döner) ----
    public enum K
    {
        browInnerUp, browDownL, browDownR, browOuterUpL, browOuterUpR, eyeWideL, eyeWideR, eyeSquintL, eyeSquintR, eyeBlinkL, eyeBlinkR,
        cheekSquintL, cheekSquintR, cheekPuff, noseSneerL, noseSneerR, jawOpen, jawForward, jawLeft, jawRight, mouthClose, mouthFunnel, mouthPucker,
        mouthLeft, mouthRight, mouthSmileL, mouthSmileR, mouthFrownL, mouthFrownR, mouthDimpleL, mouthDimpleR, mouthStretchL, mouthStretchR,
        mouthRollLower, mouthRollUpper, mouthShrugLower, mouthShrugUpper, mouthPressL, mouthPressR, mouthLowerDownL, mouthLowerDownR, mouthUpperUpL, mouthUpperUpR, tongueOut
    }
    const int NK = 44, NI = 18, NV = 15;
    static readonly string[] AK_AD = {
        "BrowInnerUp", "BrowDownLeft", "BrowDownRight", "BrowOuterUpLeft", "BrowOuterUpRight", "EyeWideLeft", "EyeWideRight", "EyeSquintLeft", "EyeSquintRight", "EyeBlinkLeft", "EyeBlinkRight",
        "CheekSquintLeft", "CheekSquintRight", "CheekPuff", "NoseSneerLeft", "NoseSneerRight", "JawOpen", "JawForward", "JawLeft", "JawRight", "MouthClose", "MouthFunnel", "MouthPucker",
        "MouthLeft", "MouthRight", "MouthSmileLeft", "MouthSmileRight", "MouthFrownLeft", "MouthFrownRight", "MouthDimpleLeft", "MouthDimpleRight", "MouthStretchLeft", "MouthStretchRight",
        "MouthRollLower", "MouthRollUpper", "MouthShrugLower", "MouthShrugUpper", "MouthPressLeft", "MouthPressRight", "MouthLowerDownLeft", "MouthLowerDownRight", "MouthUpperUpLeft", "MouthUpperUpRight", "TongueOut" };
    static readonly string[] VIS_AD = { "Sil", "PP", "FF", "TH", "DD", "KK", "CH", "SS", "nn", "RR", "aa", "E", "I", "O", "U" };

    // ---- ifade kütüphanesi: her ifade ARKit kanallarının ağırlığı (sol/sağ çiftleri simetrik yazılır, asimetri çalışma anında) ----
    static float[][] KUTUPHANE;
    static readonly float[] GIRIS = { 4f, 7f, 9f, 8f, 5f, 3.5f, 9f, 9f, 18f, 4f, 2f, 1.2f, 1.5f, 3f, 4f, 7f, 1.5f, 2.5f };   // ifadeye giriş hızı (1/sn)
    static readonly float[] CIKIS = { 3f, 1.6f, 2.2f, 2.5f, 1.5f, 1.4f, 2.5f, 1.4f, 5f, 1.5f, 0.8f, 0.5f, 1.2f, 2f, 2f, 1.2f, 2f, 1.5f };   // çıkış hızı (yavaş çıkar)

    static void Tanimla()
    {
        if (KUTUPHANE != null) return;
        TarafHazirla();
        KUTUPHANE = new float[NI][];
        float[] Y(params (K k, float w)[] l) { var a = new float[NK]; foreach (var (k, w) in l) { a[(int)k] = w; int e = Es((int)k); if (e >= 0) a[e] = w; } return a; }
        KUTUPHANE[(int)Ifade.Notr] = Y();
        KUTUPHANE[(int)Ifade.Korku] = Y((K.browInnerUp, 0.95f), (K.browOuterUpL, 0.35f), (K.eyeWideL, 0.75f), (K.mouthStretchL, 0.6f), (K.jawOpen, 0.22f), (K.mouthLowerDownL, 0.35f), (K.mouthFrownL, 0.25f), (K.mouthUpperUpL, 0.12f), (K.browDownL, 0.15f));
        KUTUPHANE[(int)Ifade.Saskin] = Y((K.browInnerUp, 0.85f), (K.browOuterUpL, 1f), (K.eyeWideL, 0.95f), (K.jawOpen, 0.5f), (K.mouthFunnel, 0.25f), (K.mouthLowerDownL, 0.15f));
        KUTUPHANE[(int)Ifade.Bagir] = Y((K.jawOpen, 0.95f), (K.mouthFunnel, 0.12f), (K.mouthStretchL, 0.45f), (K.mouthUpperUpL, 0.6f), (K.mouthLowerDownL, 0.65f), (K.browDownL, 0.65f), (K.browInnerUp, 0.25f), (K.eyeSquintL, 0.3f), (K.noseSneerL, 0.45f), (K.cheekSquintL, 0.35f));
        KUTUPHANE[(int)Ifade.Ofke] = Y((K.browDownL, 1f), (K.eyeSquintL, 0.45f), (K.eyeWideL, 0.3f), (K.noseSneerL, 0.55f), (K.mouthPressL, 0.55f), (K.mouthUpperUpL, 0.25f), (K.jawForward, 0.2f), (K.mouthRollLower, 0.15f), (K.mouthFrownL, 0.35f), (K.mouthShrugLower, 0.2f));
        KUTUPHANE[(int)Ifade.Yalvar] = Y((K.browInnerUp, 1f), (K.mouthFrownL, 0.75f), (K.mouthShrugLower, 0.45f), (K.mouthStretchL, 0.25f), (K.jawOpen, 0.25f), (K.eyeWideL, 0.2f), (K.mouthLowerDownL, 0.25f), (K.browOuterUpL, 0.1f));
        KUTUPHANE[(int)Ifade.Aci] = Y((K.browDownL, 0.8f), (K.browInnerUp, 0.5f), (K.eyeSquintL, 0.9f), (K.eyeBlinkL, 0.5f), (K.cheekSquintL, 0.85f), (K.noseSneerL, 0.75f), (K.mouthUpperUpL, 0.6f), (K.mouthStretchL, 0.75f), (K.jawOpen, 0.28f), (K.mouthLowerDownL, 0.3f));
        KUTUPHANE[(int)Ifade.Dehset] = Y((K.browInnerUp, 1f), (K.browOuterUpL, 0.85f), (K.eyeWideL, 1f), (K.jawOpen, 0.62f), (K.mouthStretchL, 0.95f), (K.mouthLowerDownL, 0.7f), (K.mouthUpperUpL, 0.35f), (K.noseSneerL, 0.15f), (K.mouthFrownL, 0.3f));
        KUTUPHANE[(int)Ifade.Irkilme] = Y((K.eyeSquintL, 0.85f), (K.eyeBlinkL, 0.55f), (K.mouthStretchL, 0.95f), (K.browDownL, 0.45f), (K.browInnerUp, 0.55f), (K.noseSneerL, 0.35f), (K.mouthUpperUpL, 0.45f), (K.jawOpen, 0.18f), (K.cheekSquintL, 0.4f));
        KUTUPHANE[(int)Ifade.Tiksinti] = Y((K.noseSneerL, 1f), (K.mouthUpperUpL, 0.8f), (K.browDownL, 0.55f), (K.cheekSquintL, 0.6f), (K.eyeSquintL, 0.5f), (K.mouthFrownL, 0.45f), (K.mouthShrugLower, 0.35f), (K.mouthLeft, 0.15f));
        KUTUPHANE[(int)Ifade.Aglama] = Y((K.browInnerUp, 1f), (K.browDownL, 0.35f), (K.eyeSquintL, 0.7f), (K.eyeBlinkL, 0.35f), (K.cheekSquintL, 0.6f), (K.mouthFrownL, 1f), (K.mouthStretchL, 0.5f), (K.mouthShrugLower, 0.6f), (K.jawOpen, 0.28f), (K.mouthUpperUpL, 0.3f), (K.mouthLowerDownL, 0.3f));
        KUTUPHANE[(int)Ifade.Sersem] = Y((K.eyeBlinkL, 0.45f), (K.eyeSquintL, 0.35f), (K.browInnerUp, 0.35f), (K.jawOpen, 0.22f), (K.mouthFrownL, 0.15f), (K.mouthRollLower, 0.1f), (K.browDownL, 0.2f));
        KUTUPHANE[(int)Ifade.Rahatlama] = Y((K.browInnerUp, 0.4f), (K.eyeBlinkL, 0.22f), (K.mouthSmileL, 0.25f), (K.jawOpen, 0.12f), (K.cheekPuff, 0.12f), (K.mouthFunnel, 0.1f));
        KUTUPHANE[(int)Ifade.Supheli] = Y((K.eyeSquintL, 0.6f), (K.browDownL, 0.6f), (K.browOuterUpR, 0.45f), (K.mouthPressL, 0.35f), (K.mouthLeft, 0.2f), (K.cheekSquintL, 0.2f));
        KUTUPHANE[(int)Ifade.Kucumseme] = Y((K.mouthSmileL, 0.55f), (K.mouthDimpleL, 0.45f), (K.eyeSquintL, 0.25f), (K.browDownL, 0.2f), (K.noseSneerL, 0.2f), (K.mouthLeft, 0.2f), (K.mouthPressR, 0.25f));
        KUTUPHANE[(int)Ifade.Panik] = Y((K.browInnerUp, 0.85f), (K.eyeWideL, 0.85f), (K.jawOpen, 0.35f), (K.mouthStretchL, 0.45f), (K.noseSneerL, 0.3f), (K.mouthLowerDownL, 0.3f), (K.browOuterUpL, 0.3f));
        KUTUPHANE[(int)Ifade.Uyku] = Y((K.eyeBlinkL, 1f), (K.jawOpen, 0.1f), (K.mouthRollLower, 0.05f));
        KUTUPHANE[(int)Ifade.Gulumseme] = Y((K.mouthSmileL, 0.6f), (K.cheekSquintL, 0.4f), (K.eyeSquintL, 0.2f), (K.mouthDimpleL, 0.2f), (K.browOuterUpL, 0.1f));
        // tek taraflı ifadeler: sol/sağ kopyayı kaldır
        var s = KUTUPHANE[(int)Ifade.Kucumseme]; s[(int)K.mouthSmileR] = 0.08f; s[(int)K.mouthDimpleR] = 0f; s[(int)K.noseSneerR] = 0f; s[(int)K.mouthPressL] = 0f;
        var p = KUTUPHANE[(int)Ifade.Supheli]; p[(int)K.browDownR] = 0.15f; p[(int)K.browOuterUpL] = 0f; p[(int)K.eyeSquintR] = 0.35f;
        KUTUPHANE[(int)Ifade.Tiksinti][(int)K.noseSneerR] = 0.7f; KUTUPHANE[(int)Ifade.Tiksinti][(int)K.mouthUpperUpR] = 0.55f;
    }
    // sol/sağ eşi (−1 yoksa)
    static int Es(int k) => (K)k switch
    {
        K.browDownL => (int)K.browDownR, K.browOuterUpL => (int)K.browOuterUpR, K.eyeWideL => (int)K.eyeWideR, K.eyeSquintL => (int)K.eyeSquintR, K.eyeBlinkL => (int)K.eyeBlinkR,
        K.cheekSquintL => (int)K.cheekSquintR, K.noseSneerL => (int)K.noseSneerR, K.mouthSmileL => (int)K.mouthSmileR, K.mouthFrownL => (int)K.mouthFrownR, K.mouthDimpleL => (int)K.mouthDimpleR,
        K.mouthStretchL => (int)K.mouthStretchR, K.mouthPressL => (int)K.mouthPressR, K.mouthLowerDownL => (int)K.mouthLowerDownR, K.mouthUpperUpL => (int)K.mouthUpperUpR, _ => -1
    };
    static bool[] SOL, SAG;
    static bool Sol(int k) => SOL[k];
    static bool IsSag(int k) => SAG[k];
    static void TarafHazirla()
    {
        SOL = new bool[NK]; SAG = new bool[NK];
        for (int i = 0; i < NK; i++) { int e = Es(i); if (e >= 0) { SOL[i] = true; SAG[e] = true; } }
        SOL[(int)K.mouthLeft] = true; SAG[(int)K.mouthRight] = true;
    }

    // ---- durum ----
    SkinnedMeshRenderer[] yuzler = new SkinnedMeshRenderer[0];
    int[][] indeks;                               // [renderer][kanal] → blendshape indeksi (−1 yok)
    int[][] visIndeks; float[] olcek;             // blendshape tam değeri (genelde 100)
    readonly float[] ag = new float[NI], hedef = new float[NI];
    readonly float[] kanal = new float[NK], onceki = new float[NK], vis = new float[NV];
    Ifade tepki; float tepkiT = -1, tepkiSure, tepkiGuc;
    Ifade mikro; float mikroT = -1, mikroSure, mikroGuc, mikroBekle = 3f;
    float kirpT, kirp, kirpHiz = 1f; bool ciftKirp;
    float sakkadT; Vector2 sakkad, sakkadHedef; float nefesFaz, hickirikT, titremeTohum;
    float sesGenlik, sesZcr; AudioSource ses; float[] tampon = new float[256]; int visSec; float visT;
    bool hazir, blendVar;
    float olumAg = -1;
    Transform bas, boyun, solGoz, sagGoz; Quaternion solGozD, sagGozD;
    Vector3 yerelOn, yerelYukari;

    /// <summary>Nefes evresi −1..1 (NpcBeden göğüs/omuz için okur).</summary>
    public float Nefes { get; private set; }
    public float NefesDerinlik { get; private set; } = 0.3f;
    public bool BlendshapeVar => blendVar;
    public float Agirlik(Ifade i) => ag[(int)i];

    // kemik yolu (blendshape yoksa)
    Transform cene, altDudak, ustDudak, solKose, sagKose, solIcKas, sagIcKas, solDisKas, sagDisKas, ortaKas, solUstKapak, sagUstKapak, solAltKapak, sagAltKapak, solYanak, sagYanak;
    readonly Dictionary<Transform, (Vector3 p, Quaternion r)> dinlenme = new Dictionary<Transform, (Vector3, Quaternion)>();
    float ceneAci;

    void Awake() => Hazirla();

    /// <summary>Kurulum (Awake'te; editör vitrini elle çağırabilir). Tekrar çağrılırsa bir şey yapmaz.</summary>
    public void Hazirla()
    {
        if (hazir) return;
        Tanimla();
        Transform B(string ad) { foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == ad) return t; return null; }
        var an = GetComponent<Animator>();
        bas = an && an.isHuman ? an.GetBoneTransform(HumanBodyBones.Head) : B("Bip01 Head");
        boyun = an && an.isHuman ? an.GetBoneTransform(HumanBodyBones.Neck) : B("Bip01 Neck");
        if (!bas) { enabled = false; return; }
        solGoz = B("Bip01 LEye"); sagGoz = B("Bip01 REye");
        if (solGoz) solGozD = solGoz.localRotation; if (sagGoz) sagGozD = sagGoz.localRotation;
        yerelOn = Quaternion.Inverse(bas.rotation) * transform.forward; yerelYukari = Quaternion.Inverse(bas.rotation) * transform.up;
        // blendshape eşleme: "blendShape1.AK_25_JawOpen" → JawOpen
        var liste = new List<SkinnedMeshRenderer>(); var il = new List<int[]>(); var vl = new List<int[]>(); var ol = new List<float>();
        foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var m = r.sharedMesh; if (!m || m.blendShapeCount < 10) continue;
            var ix = new int[NK]; var vx = new int[NV]; for (int i = 0; i < NK; i++) ix[i] = -1; for (int i = 0; i < NV; i++) vx[i] = -1;
            int bulunan = 0;
            for (int s = 0; s < m.blendShapeCount; s++)
            {
                string ad = m.GetBlendShapeName(s); int nokta = ad.LastIndexOf('.'); if (nokta >= 0) ad = ad.Substring(nokta + 1);
                if (ad.StartsWith("AK_") && ad.Length > 6) { string a = ad.Substring(6); for (int i = 0; i < NK; i++) if (AK_AD[i] == a) { ix[i] = s; bulunan++; } }
                else if (ad.StartsWith("AA_VI_") && ad.Length > 9) { string a = ad.Substring(9); for (int i = 0; i < NV; i++) if (VIS_AD[i] == a) vx[i] = s; }
                else { for (int i = 0; i < NK; i++) if (string.Equals(AK_AD[i], ad, System.StringComparison.OrdinalIgnoreCase)) { ix[i] = s; bulunan++; } }
            }
            if (bulunan < 10) continue;
            liste.Add(r); il.Add(ix); vl.Add(vx);
            ol.Add(m.GetBlendShapeFrameCount(ix[(int)K.jawOpen] >= 0 ? ix[(int)K.jawOpen] : 0) > 0 ? m.GetBlendShapeFrameWeight(ix[(int)K.jawOpen] >= 0 ? ix[(int)K.jawOpen] : 0, 0) : 100f);
        }
        yuzler = liste.ToArray(); indeks = il.ToArray(); visIndeks = vl.ToArray(); olcek = ol.ToArray();
        blendVar = yuzler.Length > 0;
        if (!blendVar)
        {
            cene = B("Bip01 MJaw"); altDudak = B("Bip01 MBottomLip"); ustDudak = B("Bip01 MUpperLip");
            solKose = B("Bip01 LMouthCorner"); sagKose = B("Bip01 RMouthCorner");
            solIcKas = B("Bip01 LInnerEyebrow"); sagIcKas = B("Bip01 RInnerEyebrow"); solDisKas = B("Bip01 LOuterEyebrow"); sagDisKas = B("Bip01 ROuterEyebrow"); ortaKas = B("Bip01 MMiddleEyebrow");
            solUstKapak = B("Bip01 LEyeBlinkTop"); sagUstKapak = B("Bip01 REyeBlinkTop"); solAltKapak = B("Bip01 LEyeBlinkBottom"); sagAltKapak = B("Bip01 REyeBlinkBottom");
            solYanak = B("Bip01 LCheek"); sagYanak = B("Bip01 RCheek");
            foreach (var t in new[] { cene, altDudak, ustDudak, solKose, sagKose, solIcKas, sagIcKas, solDisKas, sagDisKas, ortaKas, solUstKapak, sagUstKapak, solAltKapak, sagAltKapak, solYanak, sagYanak })
                if (t) dinlenme[t] = (t.localPosition, t.localRotation);
        }
        // kişiye özel varsayılanlar (NpcKisilik varsa o ezer)
        var r2 = new System.Random(GetInstanceID());
        float R() => (float)r2.NextDouble();
        var kis = GetComponent<NpcKisilik>();
        if (kis) { yogunluk = kis.ifadeYogunlugu; asimetri = kis.asimetri; kirpHiz = kis.kirpmaHizi; dinlenmeGulus = kis.dinlenmeYuzu; }
        else { kirpHiz = 0.75f + R() * 0.6f; asimetri = (R() - 0.5f) * 0.4f; }
        titremeTohum = R() * 100f; kirpT = 0.5f + R() * 3f; nefesFaz = R() * 6f; mikroBekle = 2f + R() * 4f;
        hazir = true;
    }

    // ================= genel API =================
    /// <summary>Temel duyguyu verilen güçte iste (diğerleri söner). Irkilme anlık tepkidir (Tepki'ye gider). guc 0..1.</summary>
    public void Goster(Ifade i, float guc = 1f)
    {
        if (i == Ifade.Irkilme) { Tepki(i, guc, 0.45f); return; }
        for (int k = 0; k < NI; k++) hedef[k] = k == (int)i ? Mathf.Clamp01(guc) : 0f;
    }
    /// <summary>İki ifadeyi karıştır (ör. korku + yalvarma).</summary>
    public void Karisim(Ifade a, float ga, Ifade b, float gb)
    {
        for (int k = 0; k < NI; k++) hedef[k] = 0;
        hedef[(int)a] = Mathf.Clamp01(ga); hedef[(int)b] = Mathf.Max(hedef[(int)b], Mathf.Clamp01(gb));
    }
    /// <summary>Üç ifade karışımı.</summary>
    public void Karisim(Ifade a, float ga, Ifade b, float gb, Ifade c, float gc) { Karisim(a, ga, b, gb); hedef[(int)c] = Mathf.Max(hedef[(int)c], Mathf.Clamp01(gc)); }
    /// <summary>Anlık tepki: temel duygunun üstüne kısa süreli (ırkilme, acı, şaşkınlık).</summary>
    public void Tepki(Ifade i, float guc = 1f, float sure = 0.5f) { tepki = i; tepkiT = 0; tepkiSure = Mathf.Max(0.1f, sure); tepkiGuc = Mathf.Clamp01(guc); if (i == Ifade.Irkilme) { kirp = 1f; } }
    /// <summary>Bu konuşmanın ses kaynağını bağla (çene ve dudaklar sesin genliğini izler). null: yakındaki çalan sesi ara.</summary>
    public void SesBagla(AudioSource a = null, float sure = 1.6f)
    {
        if (!a && bas)
        {
            float en = 0.5f;
            foreach (var s in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            {
                float d = Vector3.Distance(s.transform.position, bas.position);
                if (d < en && s.clip && !s.loop) { en = d; a = s; }
            }
        }
        ses = a; konusma = 1f; CancelInvoke(nameof(Sus)); Invoke(nameof(Sus), a && a.clip ? a.clip.length / Mathf.Max(0.1f, a.pitch) + 0.3f : sure);
    }
    void Sus() { konusma = 0f; ses = null; }
    /// <summary>Göz kırpmayı ertele (vitrin/sinematik kareler).</summary>
    public void KirpmaErtele(float sn) { kirpT = sn; kirp = 0f; mikroBekle = sn; mikroT = -1; }

    // ================= güncelleme =================
    void LateUpdate()
    {
        if (!hazir) return;
        // uzaktaysa ve görünmüyorsa seyrek güncelle
        if (blendVar && !yuzler[0].isVisible && Time.frameCount % 6 != (GetInstanceID() & 5)) return;
        Adim(Time.deltaTime);
    }

    /// <summary>Bir kare ilerlet (editör vitrini elle çağırır).</summary>
    public void Adim(float dt)
    {
        if (!hazir) Hazirla(); if (!hazir) return;
        float t = Time.time + titremeTohum;
        // ---- temel duygu ağırlıkları: ifadeye özgü giriş/çıkış hızı ----
        for (int k = 0; k < NI; k++) ag[k] = Mathf.MoveTowards(ag[k], hedef[k], dt * (hedef[k] > ag[k] ? GIRIS[k] : CIKIS[k]));
        float stres = Mathf.Clamp01(Stres);
        // ---- mikro ifadeler: kısa (0,15–0,5 sn), zayıf; duygudan kaçan anlık yüz ----
        mikroBekle -= dt * (0.5f + stres);
        if (mikroBekle <= 0 && mikroT < 0)
        {
            mikroBekle = Random.Range(2.5f, 7f); mikroT = 0; mikroSure = Random.Range(0.15f, 0.5f); mikroGuc = Random.Range(0.25f, 0.5f);
            mikro = MikroSec();
        }
        if (mikroT >= 0) { mikroT += dt; if (mikroT > mikroSure) mikroT = -1; }
        if (tepkiT >= 0) { tepkiT += dt; if (tepkiT > tepkiSure) tepkiT = -1; }

        // ---- kanal karışımı ----
        System.Array.Clear(kanal, 0, NK);
        float top = 0; for (int k = 1; k < NI; k++) top += ag[k];
        float norm = top > 1f ? 1f / Mathf.Sqrt(top) : 1f;                // çok ifade üst üste binince taşmasın
        for (int k = 1; k < NI; k++) if (ag[k] > 0.001f) Ekle(KUTUPHANE[k], ag[k] * norm);
        if (mikroT >= 0) Ekle(KUTUPHANE[(int)mikro], mikroGuc * Mathf.Sin(mikroT / mikroSure * Mathf.PI));
        if (tepkiT >= 0) { float zarf = tepkiT < 0.06f ? tepkiT / 0.06f : 1f - Mathf.SmoothStep(0, 1, (tepkiT - 0.06f) / (tepkiSure - 0.06f)); Ekle(KUTUPHANE[(int)tepki], tepkiGuc * zarf, true); }
        // dinlenme yüzü (nötrde görünür)
        float notrluk = Mathf.Clamp01(1f - top);
        if (dinlenmeGulus > 0) { kanal[(int)K.mouthSmileL] += dinlenmeGulus * 0.18f * notrluk; kanal[(int)K.mouthSmileR] += dinlenmeGulus * 0.15f * notrluk; }
        else { kanal[(int)K.mouthFrownL] -= dinlenmeGulus * 0.2f * notrluk; kanal[(int)K.mouthFrownR] -= dinlenmeGulus * 0.2f * notrluk; kanal[(int)K.browDownL] -= dinlenmeGulus * 0.1f * notrluk; kanal[(int)K.browDownR] -= dinlenmeGulus * 0.1f * notrluk; }

        // ---- yoğunluk + asimetri ----
        for (int k = 0; k < NK; k++)
        {
            float v = kanal[k] * yogunluk;
            if (Sol(k)) v *= 1f + asimetri; else if (IsSag(k)) v *= 1f - asimetri;
            kanal[k] = v;
        }

        // ---- ritmik duygular: ağlarken hıçkırık, panikte hızlı ağız nefesi, korkuda dudak titremesi ----
        float aglama = ag[(int)Ifade.Aglama], panik = Mathf.Max(ag[(int)Ifade.Panik], ag[(int)Ifade.Dehset] * 0.7f), korku = Mathf.Max(ag[(int)Ifade.Korku], ag[(int)Ifade.Dehset]);
        // nefes: sakin 0,25 Hz, stres/panik 0,8 Hz; ağlarken düzensiz
        float nefesHiz = Mathf.Lerp(0.23f, 0.85f, Mathf.Max(stres, panik)) * (1f - ag[(int)Ifade.Uyku] * 0.3f);
        nefesFaz += dt * nefesHiz * Mathf.PI * 2f * (aglama > 0.3f ? 0.8f + Mathf.PerlinNoise(t * 0.7f, 3f) * 0.8f : 1f);
        Nefes = Mathf.Sin(nefesFaz); NefesDerinlik = 0.25f + stres * 0.5f + panik * 0.5f + ag[(int)Ifade.Uyku] * 0.3f;
        float nefesAl = Mathf.Max(0, Nefes);
        kanal[(int)K.jawOpen] += nefesAl * (0.02f + panik * 0.28f + aglama * 0.1f);
        kanal[(int)K.noseSneerL] += nefesAl * panik * 0.25f; kanal[(int)K.noseSneerR] += nefesAl * panik * 0.25f;
        if (aglama > 0.05f)
        {
            hickirikT -= dt; if (hickirikT <= 0) hickirikT = Random.Range(0.35f, 1.4f);
            float h = Mathf.Max(0, Mathf.Sin(hickirikT * 9f)) * aglama;
            kanal[(int)K.jawOpen] += h * 0.15f; kanal[(int)K.mouthStretchL] += h * 0.2f; kanal[(int)K.mouthStretchR] += h * 0.2f; kanal[(int)K.browInnerUp] += h * 0.1f;
        }
        if (korku > 0.3f || stres > 0.6f)
        {   // dudak ve çene titremesi
            float tit = (Mathf.PerlinNoise(t * 11f, 1.3f) - 0.5f) * 0.12f * Mathf.Max(korku, stres);
            kanal[(int)K.jawOpen] += Mathf.Abs(tit); kanal[(int)K.mouthLowerDownL] += tit; kanal[(int)K.mouthLowerDownR] -= tit;
        }

        // ---- konuşma: ses genliği → çene, sıfır geçiş oranı → viseme (sürtünmeli/ünlü) ----
        System.Array.Clear(vis, 0, NV);
        if (konusma > 0.01f)
        {
            float genlik;
            if (ses && ses.isPlaying)
            {
                ses.GetOutputData(tampon, 0); double s2 = 0; int zc = 0;
                for (int i = 0; i < tampon.Length; i++) { s2 += tampon[i] * tampon[i]; if (i > 0 && (tampon[i] >= 0) != (tampon[i - 1] >= 0)) zc++; }
                float rms = Mathf.Sqrt((float)(s2 / tampon.Length)) / Mathf.Max(0.05f, ses.volume);
                sesGenlik = Mathf.Lerp(sesGenlik, Mathf.Clamp01(rms * 5f), 1f - Mathf.Exp(-dt * 25f)); sesZcr = Mathf.Lerp(sesZcr, zc / (float)tampon.Length, 1f - Mathf.Exp(-dt * 15f));
                genlik = sesGenlik;
            }
            else genlik = Mathf.Clamp01(Mathf.PerlinNoise(t * 7f, 5.1f) * 1.6f - 0.25f) * konusma;   // ses yoksa hece benzeri gürültü
            visT -= dt;
            if (visT <= 0)
            {   // her 70–140 ms yeni hece şekli
                visT = Random.Range(0.07f, 0.14f);
                if (sesZcr > 0.25f) visSec = new[] { 7, 6, 2, 3 }[Random.Range(0, 4)];
                else if (genlik > 0.55f) visSec = new[] { 10, 13, 11 }[Random.Range(0, 3)];
                else visSec = new[] { 11, 12, 14, 8, 4, 1 }[Random.Range(0, 6)];
            }
            float bagir = Mathf.Max(ag[(int)Ifade.Bagir], ag[(int)Ifade.Dehset] * 0.5f);
            vis[visSec] = genlik * (1f - bagir * 0.6f);
            kanal[(int)K.jawOpen] += genlik * (0.35f + bagir * 0.5f) * konusma;
            kanal[(int)K.mouthLowerDownL] += genlik * 0.2f; kanal[(int)K.mouthLowerDownR] += genlik * 0.2f;
        }

        // çığlık: konuşurken bağırma/dehşet → çene sonuna kadar, dudaklar gerilir (boyun kasları)
        {
            float c = Mathf.Max(ag[(int)Ifade.Bagir], ag[(int)Ifade.Dehset]) * konusma;
            if (c > 0.01f) { kanal[(int)K.jawOpen] += c * 0.25f; kanal[(int)K.mouthStretchL] += c * 0.3f; kanal[(int)K.mouthStretchR] += c * 0.3f; kanal[(int)K.jawForward] += c * 0.15f; kanal[(int)K.mouthUpperUpL] += c * 0.15f; kanal[(int)K.mouthUpperUpR] += c * 0.15f; }
        }
        // ---- göz kırpma: dakikada ~12 (sakin) … ~35 (stres); ara sıra çift kırpma; ırkilmede refleks ----
        kirpT -= dt * (1f + stres * 2.2f);
        if (kirpT <= 0)
        {
            kirp = 1f; ciftKirp = Random.value < 0.15f + stres * 0.2f;
            kirpT = Random.Range(2.2f, 6.5f) / kirpHiz;
            if (ciftKirp) kirpT = 0.28f;
        }
        float kirpHizlik = ag[(int)Ifade.Sersem] > 0.3f ? 3.5f : 8f;          // sersemken ağır kırpar
        kirp = Mathf.MoveTowards(kirp, 0f, dt * kirpHizlik);
        float kapak = Mathf.Sin(kirp * Mathf.PI);
        float acik = Mathf.Clamp01(kanal[(int)K.eyeWideL] * 0.5f);
        kanal[(int)K.eyeBlinkL] = Mathf.Clamp01(kanal[(int)K.eyeBlinkL] + kapak * (1f - acik * 0.2f));
        kanal[(int)K.eyeBlinkR] = Mathf.Clamp01(kanal[(int)K.eyeBlinkR] + kapak * (1f - acik * 0.2f));
        if (ag[(int)Ifade.Sersem] > 0.05f) { float ag2 = (Mathf.PerlinNoise(t * 0.6f, 8f) * 0.5f) * ag[(int)Ifade.Sersem]; kanal[(int)K.eyeBlinkL] += ag2; kanal[(int)K.eyeBlinkR] += ag2 * 0.8f; }

        // ---- uygula ----
        if (olumAg >= 0) { for (int k = 0; k < NK; k++) kanal[k] = 0; kanal[(int)K.eyeBlinkL] = 0.62f; kanal[(int)K.eyeBlinkR] = 0.55f; kanal[(int)K.jawOpen] = 0.25f; System.Array.Clear(vis, 0, NV); }
        if (blendVar) BlendUygula(); else KemikUygula(dt);
        if (olumAg < 0) { Bakis(dt, t, stres); }
    }

    void Ekle(float[] ifade, float w, bool ustune = false)
    {
        for (int k = 0; k < NK; k++) { float v = ifade[k] * w; if (v > 0) kanal[k] = ustune ? Mathf.Max(kanal[k], v) + v * 0.2f : kanal[k] + v; }
    }

    Ifade MikroSec()
    {
        // baskın duyguya göre kaçamak ifade
        int bas2 = 0; float m = 0; for (int k = 1; k < NI; k++) if (hedef[k] > m) { m = hedef[k]; bas2 = k; }
        var d = (Ifade)bas2;
        switch (d)
        {
            case Ifade.Korku: case Ifade.Dehset: case Ifade.Panik: return Random.value < 0.5f ? Ifade.Aglama : Ifade.Irkilme;
            case Ifade.Ofke: case Ifade.Bagir: return Random.value < 0.6f ? Ifade.Tiksinti : Ifade.Kucumseme;
            case Ifade.Yalvar: case Ifade.Aglama: return Random.value < 0.5f ? Ifade.Korku : Ifade.Aci;
            case Ifade.Supheli: return Ifade.Kucumseme;
            case Ifade.Kucumseme: return Ifade.Supheli;
            case Ifade.Sersem: return Ifade.Aci;
            case Ifade.Uyku: return Ifade.Notr;
            default: return Random.value < 0.5f ? Ifade.Supheli : (dinlenmeGulus > 0 ? Ifade.Gulumseme : Ifade.Tiksinti);
        }
    }

    void BlendUygula()
    {
        for (int r = 0; r < yuzler.Length; r++)
        {
            var smr = yuzler[r]; if (!smr) continue; float o = olcek[r];
            var ix = indeks[r];
            for (int k = 0; k < NK; k++)
            {
                if (ix[k] < 0) continue;
                float v = Mathf.Clamp01(kanal[k] * IfadeGucu);   // referans videodaki gibi belirgin ifadeler
                if (r == 0 && Mathf.Abs(v - onceki[k]) < 0.002f) continue;
                smr.SetBlendShapeWeight(ix[k], v * o);
            }
            var vx = visIndeks[r];
            for (int v = 0; v < NV; v++) if (vx[v] >= 0) smr.SetBlendShapeWeight(vx[v], Mathf.Clamp01(vis[v]) * o);
        }
        System.Array.Copy(kanal, onceki, NK); for (int k = 0; k < NK; k++) onceki[k] = Mathf.Clamp01(onceki[k]);
    }

    // ---- gözler (kemik) ve baş: hedefe bakış, sakkadlar, korkuda kaçamak ----
    void Bakis(float dt, float t, float stres)
    {
        var on = bas.rotation * yerelOn; var yuk = bas.rotation * yerelYukari; var sag = Vector3.Cross(yuk, on).normalized;
        // baş hedefe kısmen döner (en çok 55°); korkuda ara sıra kaçırır, uykuda/sersemken hiç
        float takip = basTakip * (1f - ag[(int)Ifade.Uyku]) * (1f - ag[(int)Ifade.Sersem] * 0.7f);
        if (bakisHedefi && takip > 0.01f && boyun)
        {
            var d = bakisHedefi.position - bas.position; float aci = Vector3.Angle(on, d);
            if (aci < 100f)
            {
                float kac = Mathf.Max(ag[(int)Ifade.Korku], ag[(int)Ifade.Yalvar]) * Mathf.Clamp01(Mathf.PerlinNoise(t * 0.4f, 2f) * 2f - 0.8f);   // korkan bakışını kaçırır
                var q = Quaternion.FromToRotation(on, Vector3.RotateTowards(on, d.normalized, Mathf.Deg2Rad * Mathf.Min(aci, 55f), 0f));
                q = Quaternion.Slerp(Quaternion.identity, q, takip * (1f - kac * 0.8f));
                boyun.rotation = Quaternion.Slerp(Quaternion.identity, q, 0.4f) * boyun.rotation;
                bas.rotation = Quaternion.Slerp(Quaternion.identity, q, 0.6f) * bas.rotation;
                if (kac > 0.2f) bas.rotation = Quaternion.AngleAxis(kac * 14f, sag) * bas.rotation;   // başı eğer
            }
        }
        // kaçış arama: başı düzensiz aralıklarla sağa sola çevirir
        if (basTarama > 0.01f && boyun)
        {
            float y = (Mathf.Sin(t * 0.95f) + Mathf.Sin(t * 1.73f + 1.1f) * 0.6f) * 26f * basTarama;
            boyun.rotation = Quaternion.AngleAxis(y * 0.4f, Vector3.up) * boyun.rotation;
            bas.rotation = Quaternion.AngleAxis(y * 0.6f, Vector3.up) * bas.rotation;
        }
        // çığlık/bağırma: baş hafif geri, çene ileri (boyun gerilir)
        float cigl = Mathf.Max(ag[(int)Ifade.Bagir], ag[(int)Ifade.Dehset]) * Mathf.Max(konusma, ag[(int)Ifade.Bagir] * 0.5f);
        if (cigl > 0.05f) bas.rotation = Quaternion.AngleAxis(-7f * cigl, sag) * bas.rotation;
        // baş titremesi (korku/stres) ve ırkilmede geri çekilme
        float tit = Mathf.Max(Mathf.Max(ag[(int)Ifade.Korku], ag[(int)Ifade.Dehset]) * 0.6f, stres * 0.5f);
        if (tit > 0.05f) bas.rotation = Quaternion.Euler((Mathf.PerlinNoise(t * 13f, 0.5f) - 0.5f) * 3f * tit, (Mathf.PerlinNoise(t * 12f, 4.5f) - 0.5f) * 3f * tit, 0) * bas.rotation;
        if (tepkiT >= 0 && tepki == Ifade.Irkilme) { float z = Mathf.Sin(Mathf.Clamp01(tepkiT / tepkiSure) * Mathf.PI); bas.rotation = Quaternion.AngleAxis(-9f * z * tepkiGuc, sag) * bas.rotation; }
        if (!solGoz && !sagGoz) return;
        on = bas.rotation * yerelOn; yuk = bas.rotation * yerelYukari; sag = Vector3.Cross(yuk, on).normalized;
        // sakkad: 0,25–2,5 sn'de bir hızlı sıçrama; stres arttıkça sık ve geniş (kaçamak bakışlar)
        sakkadT -= dt * (1f + stres * 3f);
        if (sakkadT <= 0)
        {
            sakkadT = Random.Range(0.25f, 2.5f);
            float gen = 3f + stres * 12f + ag[(int)Ifade.Supheli] * 10f;
            sakkadHedef = Random.insideUnitCircle * gen;
            if (ag[(int)Ifade.Sersem] > 0.3f) sakkadHedef = new Vector2(Random.Range(-15f, 15f), Random.Range(-12f, 2f));   // odaksız
            if (ag[(int)Ifade.Yalvar] > 0.4f || ag[(int)Ifade.Aglama] > 0.4f) sakkadHedef.y -= 8f;                      // yere bakar
        }
        sakkad = Vector2.Lerp(sakkad, sakkadHedef, 1f - Mathf.Exp(-dt * (ag[(int)Ifade.Sersem] > 0.3f ? 4f : 40f)));    // sakkad çok hızlı, sersemken süzülür
        Vector3 yon = on;
        if (bakisHedefi) { var d = (bakisHedefi.position - bas.position).normalized; if (Vector3.Angle(on, d) < 40f) yon = d; }
        yon = Quaternion.AngleAxis(sakkad.x, yuk) * Quaternion.AngleAxis(-sakkad.y, sag) * yon;
        var gq = Quaternion.FromToRotation(on, yon);
        if (solGoz) { solGoz.localRotation = solGozD; solGoz.rotation = gq * solGoz.rotation; }
        if (sagGoz) { sagGoz.localRotation = sagGozD; sagGoz.rotation = gq * sagGoz.rotation; }
    }

    // ---- kemik yolu: kanalları yüz kemiklerine çevir ----
    void KemikUygula(float dt)
    {
        foreach (var kv in dinlenme) { kv.Key.localPosition = kv.Value.p; kv.Key.localRotation = kv.Value.r; }
        var on = bas.rotation * yerelOn; var yuk = bas.rotation * yerelYukari; var sag = Vector3.Cross(yuk, on).normalized;
        const float MM = 0.001f;
        float browDown = (kanal[(int)K.browDownL] + kanal[(int)K.browDownR]) * 0.5f, outer = (kanal[(int)K.browOuterUpL] + kanal[(int)K.browOuterUpR]) * 0.5f;
        float icYukari = kanal[(int)K.browInnerUp] * 7f - browDown * 4f, disYukari = outer * 6f - browDown * 2f, iceDogru = browDown * 2.5f;
        Kay(solIcKas, yuk * icYukari * MM + sag * iceDogru * MM); Kay(sagIcKas, yuk * icYukari * MM - sag * iceDogru * MM);
        Kay(solDisKas, yuk * disYukari * MM); Kay(sagDisKas, yuk * disYukari * MM); Kay(ortaKas, yuk * icYukari * 0.6f * MM - on * browDown * 1.5f * MM);
        ceneAci = Mathf.Lerp(ceneAci, Mathf.Clamp01(kanal[(int)K.jawOpen]) * 24f, 1f - Mathf.Exp(-dt * 18f));
        if (cene)
        {
            var uc = altDudak ? altDudak.position - cene.position : -yuk;
            float isaret = Vector3.Dot(Vector3.Cross(sag, uc), -yuk) >= 0 ? 1f : -1f;
            cene.rotation = Quaternion.AngleAxis(ceneAci * isaret, sag) * cene.rotation;
        }
        float asagi = (kanal[(int)K.mouthFrownL] + kanal[(int)K.mouthFrownR]) * 1.5f - (kanal[(int)K.mouthSmileL] + kanal[(int)K.mouthSmileR]) * 1.5f;
        float yanaL = kanal[(int)K.mouthStretchL] * 3f + kanal[(int)K.mouthSmileL] * 2f, yanaR = kanal[(int)K.mouthStretchR] * 3f + kanal[(int)K.mouthSmileR] * 2f;
        Kay(solKose, -yuk * asagi * MM + sag * yanaL * MM - on * yanaL * 0.5f * MM); Kay(sagKose, -yuk * asagi * MM - sag * yanaR * MM - on * yanaR * 0.5f * MM);
        Kay(ustDudak, yuk * (kanal[(int)K.mouthUpperUpL] + kanal[(int)K.mouthUpperUpR]) * 1.2f * MM);
        Kay(solYanak, yuk * kanal[(int)K.cheekSquintL] * 2f * MM); Kay(sagYanak, yuk * kanal[(int)K.cheekSquintR] * 2f * MM);
        float kapanL = kanal[(int)K.eyeBlinkL] * 6f + kanal[(int)K.eyeSquintL] * 2f - kanal[(int)K.eyeWideL] * 2.5f, kapanR = kanal[(int)K.eyeBlinkR] * 6f + kanal[(int)K.eyeSquintR] * 2f - kanal[(int)K.eyeWideR] * 2.5f;
        Kay(solUstKapak, -yuk * kapanL * MM); Kay(sagUstKapak, -yuk * kapanR * MM);
        Kay(solAltKapak, yuk * (kanal[(int)K.eyeBlinkL] * 1.5f + kanal[(int)K.eyeSquintL]) * MM); Kay(sagAltKapak, yuk * (kanal[(int)K.eyeBlinkR] * 1.5f + kanal[(int)K.eyeSquintR]) * MM);
    }
    static void Kay(Transform t, Vector3 dunya) { if (t) t.position += dunya; }

    /// <summary>Ölüm yüzü: göz kapakları yarı kapalı, çene gevşek. Bileşen kapanınca da uygulanır.</summary>
    public void Olum() { if (!hazir) return; olumAg = 1; Adim(0f); enabled = false; }
    void OnDisable() { if (hazir && olumAg < 0 && Application.isPlaying) { olumAg = 1; Adim(0f); } }
    void OnEnable() { olumAg = -1; }
}
