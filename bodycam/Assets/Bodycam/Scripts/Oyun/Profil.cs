using UnityEngine;

// Oyuncu profili (PlayerPrefs): rütbe/XP, görev kilitleri, en iyi notlar, toplam istatistik.
// Baskın görevi bitince GorevBitti, takım maçı bitince MacBitti XP verir. Kampanya: bir görev, öncekini geçince açılır.
public static class Profil
{
    public static readonly (string ad, int xp)[] RUTBE =
    {
        ("Polis Memuru", 0), ("Kıdemli Polis Memuru", 600), ("Komiser Yardımcısı", 1600), ("Komiser", 3200),
        ("Başkomiser", 5500), ("Emniyet Amiri", 8500), ("Emniyet Müdürü", 12500),
    };
    static readonly string[] NOTLAR = { "S", "A+", "A", "B", "C", "D", "F" };
    static readonly int[] NOT_XP = { 450, 330, 240, 160, 110, 45, 20 };

    public static string Ad { get => PlayerPrefs.GetString("profil_ad", "Demir-1"); set => PlayerPrefs.SetString("profil_ad", value); }
    public static int XP => PlayerPrefs.GetInt("profil_xp", 0);
    public static int RutbeNo { get { int r = 0; for (int i = 0; i < RUTBE.Length; i++) if (XP >= RUTBE[i].xp) r = i; return r; } }
    public static string Rutbe => RUTBE[RutbeNo].ad;
    public static int SonrakiXp => RutbeNo + 1 < RUTBE.Length ? RUTBE[RutbeNo + 1].xp : RUTBE[RUTBE.Length - 1].xp;
    public static float Oran { get { int a = RUTBE[RutbeNo].xp, b = SonrakiXp; return b > a ? Mathf.Clamp01((XP - a) / (float)(b - a)) : 1f; } }
    public static int Sayac(string k) => PlayerPrefs.GetInt("profil_" + k, 0);
    static void Arttir(string k, int n = 1) => PlayerPrefs.SetInt("profil_" + k, Sayac(k) + n);

    public static string EnIyiNot(string gorevId) => PlayerPrefs.GetString("gorev_not_" + gorevId, "");
    public static bool Gecti(string gorevId) => PlayerPrefs.GetInt("gorev_gecti_" + gorevId, 0) == 1;
    /// <summary>İlk görev hep açık; sonrakiler, kampanyada bir öncekini geçince.</summary>
    public static bool Acik(Gorev g)
    {
        if (g == null) return false;
        int i = System.Array.IndexOf(GorevKatalogu.Hepsi, g);
        return i <= 0 || Gecti(GorevKatalogu.Hepsi[i - 1].id);
    }
    public static int AcikGorev { get { int n = 0; foreach (var g in GorevKatalogu.Hepsi) if (Acik(g)) n++; return n; } }

    public struct Sonuc { public int xp, notXp, gecmeXp, temizXp; public bool rutbeAtladi; public string eskiRutbe, yeniRutbe; }

    static Sonuc Ekle(Sonuc s)
    {
        s.eskiRutbe = Rutbe; int eski = RutbeNo;
        PlayerPrefs.SetInt("profil_xp", XP + s.xp);
        s.yeniRutbe = Rutbe; s.rutbeAtladi = RutbeNo > eski; PlayerPrefs.Save();
        return s;
    }

    public static Sonuc GorevBitti(Gorev g, int puan, string not, bool gecti, bool polisKaybiYok, int tutuklama, int etkisiz)
    {
        int ni = Mathf.Max(0, System.Array.IndexOf(NOTLAR, not));
        var s = new Sonuc { notXp = NOT_XP[ni], gecmeXp = gecti ? 120 : 0, temizXp = polisKaybiYok ? 60 : 0 };
        s.xp = Mathf.Max(0, puan) + s.notXp + s.gecmeXp + s.temizXp;
        Arttir("baskin"); Arttir("tutuklama", tutuklama); Arttir("etkisiz", etkisiz);
        if (g != null)
        {
            if (gecti) PlayerPrefs.SetInt("gorev_gecti_" + g.id, 1);
            string e = EnIyiNot(g.id);
            if (string.IsNullOrEmpty(e) || System.Array.IndexOf(NOTLAR, e) > ni) PlayerPrefs.SetString("gorev_not_" + g.id, not);
        }
        return Ekle(s);
    }

    public static Sonuc MacBitti(int oldurme, bool kazandi)
    {
        var s = new Sonuc { notXp = oldurme * 12, gecmeXp = kazandi ? 150 : 40 };
        s.xp = s.notXp + s.gecmeXp; Arttir("mac"); Arttir("oldurme", oldurme);
        return Ekle(s);
    }

    /// <summary>Menüde gösterilen tek satırlık özet.</summary>
    public static string Ozet => $"{Ad}  ·  {Rutbe}  ·  {XP} XP" + (RutbeNo + 1 < RUTBE.Length ? $" / {SonrakiXp}" : "") +
                                 $"\nBaskın {Sayac("baskin")} · tutuklama {Sayac("tutuklama")} · kampanya {AcikGorev}/{GorevKatalogu.Hepsi.Length} açık";
}
