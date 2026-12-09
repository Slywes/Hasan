using UnityEngine;

/// <summary>
/// Merkezi balistik ve hasar hesabı (VANTA). Bütün silah/mermi hasarı buradan geçer; iki taraf da aynı kurallara tabi.
///  Mermi tipi (silahtan çıkarılır): Tabanca 9 mm · Tüfek 5,56 · AK 7,62 · Pompalı 12 saçma · Keskin 7,62×51
///  Mesafe düşüşü: tam hasar → "dusmeBas" m, sonra doğrusal azalır, "dusmeSon" m'de "enAz" oranına iner.
///  Uzuv çarpanları (oyuncu): kafa ×2,2 (kask; tüfek/keskin yine öldürür) · gövde ×1 · bacak ×0,65 (topallatır). Düşmanda kafa anında öldürür (Asker).
///  Zorluk (düşmanın oyuncuya verdiği hasar): Hikâye ×0,6 · Gerçekçi ×1 · VANTA ×1,4.
///  Parçalanma: pompalı 6 m içinde ya da keskin/patlama, uzva tek isabette ≥ 60 hasar → uzuv kopabilir (Asker.Parcala).
/// </summary>
public static class Balistik
{
    public enum Tip { Tabanca, Tufek, AK, Pompali, Keskin, Bicak }

    struct Profil { public float dusmeBas, dusmeSon, enAz, parcalama; public Profil(float b, float s, float a, float p) { dusmeBas = b; dusmeSon = s; enAz = a; parcalama = p; } }

    static Profil Al(Tip t) => t switch
    {
        Tip.Tabanca => new Profil(22f, 60f, 0.55f, 0f),
        Tip.Tufek => new Profil(70f, 220f, 0.7f, 0f),
        Tip.AK => new Profil(60f, 200f, 0.7f, 0f),
        Tip.Pompali => new Profil(7f, 28f, 0.2f, 1f),
        Tip.Keskin => new Profil(300f, 800f, 0.85f, 1f),
        _ => new Profil(3f, 3f, 1f, 0f),
    };

    /// <summary>Silahın mermi tipi: saçmalıysa pompalı; adına göre tabanca/AK/keskin; aksi tüfek.</summary>
    public static Tip TipBul(HazirSilah s)
    {
        if (!s) return Tip.Tufek;
        if (s.yakin) return Tip.Bicak;
        if (s.sacma > 1) return Tip.Pompali;
        string a = (s.ad ?? "").ToLowerInvariant();
        if (a.Contains("tabanca") || a.Contains("glock") || a.Contains("pistol")) return Tip.Tabanca;
        if (a.Contains("keskin") || a.Contains("sniper") || a.Contains("m24") || a.Contains("svd")) return Tip.Keskin;
        if (a.Contains("ak") || a.Contains("krink")) return Tip.AK;
        return Tip.Tufek;
    }

    /// <summary>Mesafeye göre hasar oranı (0..1).</summary>
    public static float Dusme(Tip t, float mesafe)
    {
        var p = Al(t);
        if (mesafe <= p.dusmeBas) return 1f;
        return Mathf.Lerp(1f, p.enAz, Mathf.InverseLerp(p.dusmeBas, p.dusmeSon, mesafe));
    }

    /// <summary>Oyuncunun silahının tek mermi/saçma hasarı (mesafe düşüşü dahil). Son atış bilgisi parçalanma kararı için saklanır.</summary>
    public static float OyuncuHasari(HazirSilah s, float temel, float mesafe)
    {
        var t = TipBul(s); SonTip = t; SonMesafe = mesafe;
        return temel * Dusme(t, mesafe);
    }

    /// <summary>Düşmanın oyuncuya/dosta verdiği hasar: bot temel hasarı × mesafe (AK profili) × zorluk.</summary>
    public static float DusmanHasari(float temel, float mesafe, bool oyuncuya)
    {
        SonTip = Tip.AK; SonMesafe = mesafe;
        return temel * Dusme(Tip.AK, mesafe) * (oyuncuya ? Zorluk : 1f);
    }

    public static Tip SonTip = Tip.Tufek; public static float SonMesafe;

    /// <summary>Son isabet uzuv koparabilir mi (pompalı yakın / keskin, tek isabette yeterli hasar).</summary>
    public static bool Parcalar(float hasar)
    {
        var p = Al(SonTip); if (p.parcalama <= 0f) return false;
        if (SonTip == Tip.Pompali && SonMesafe > 6f) return false;
        return hasar >= 60f || (SonTip == Tip.Pompali && hasar >= 11f && SonMesafe < 3.5f);
    }

    public static float Zorluk => HikayeModu
        ? Mathf.Clamp(PlayerPrefs.GetInt("zorluk", 1), 0, 2) switch { 0 => 0.28f, 2 => 0.7f, _ => 0.42f }   // hikâye (CoD tarzı): oyuncu testinde düşman "hemen öldürüyordu"
        : Mathf.Clamp(PlayerPrefs.GetInt("zorluk", 1), 0, 2) switch { 0 => 0.6f, 2 => 1.4f, _ => 1f };
    public static bool HikayeModu => PrologAkisi.Ornek;

    /// <summary>Gerçekçi ve üstünde can kendiliğinden ancak bu orana kadar dolar (gerisi bandaj/tıbbi çanta).</summary>
    public static float CanDolmaSiniri => PlayerPrefs.GetInt("zorluk", 1) == 0 ? 100f : 60f;
}
