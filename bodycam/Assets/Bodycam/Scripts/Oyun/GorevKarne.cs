using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Görev karnesi (polis baskını): olaylar, angajman kuralları (ROE) ve harf notu.
//  + tutuklama (kelepçe) 35, etkisiz bırakılan tehdit 5, kurtarılan/güvenceye alınan sivil 20, bildirilen kişi 5, toplanan delil 5, ölü polis yok 50
//  − yetkisiz güç (bağırmadan, tehdit etmeyen kişiye ateş) 50, yetkisiz ölümcül güç (tehdit etmeyeni öldürmek) 150, teslim olmuşa ateş 150,
//    ölen sivil 100, takım arkadaşı vurma 30
//  + yaralı gözaltı (yere yığılan yaralıyı kelepçelemek) 25;  − etkisiz yaralıya ateş 150
// Not = puan / en yüksek olası puan: S ≥ %95 (ve ölüm/ceza yok), A+ ≥ 90, A ≥ 80, B ≥ 70, C ≥ 60, D ≥ 50, F altı. Geçme: C.
public static class GorevKarne
{
    public enum Tur { Teslim, Kelepce, Etkisiz, Rapor, Delil, SivilKurtarildi, SivilOldu, YetkisizGuc, YetkisizOlumcul, TesliminAtes, DostAtes, PolisOldu, YaraliGozalti, YaraliyaAtes }
    public struct Kayit { public Tur tur; public string kim, kisi; public float t; public int puan; }
    public static readonly List<Kayit> Olaylar = new List<Kayit>();
    public static int SupheliSayisi, SivilSayisi, DelilSayisi, PolisSayisi = 4;
    public static bool Aktif;

    public static void Sifirla(int supheli, int sivil, int delil, int polis) { Olaylar.Clear(); SupheliSayisi = supheli; SivilSayisi = sivil; DelilSayisi = delil; PolisSayisi = polis; Aktif = true; }

    static readonly Dictionary<Tur, int> PUAN = new Dictionary<Tur, int>
    {
        { Tur.Teslim, 0 }, { Tur.Kelepce, 35 }, { Tur.Etkisiz, 5 }, { Tur.Rapor, 5 }, { Tur.Delil, 5 }, { Tur.SivilKurtarildi, 20 },
        { Tur.SivilOldu, -100 }, { Tur.YetkisizGuc, -50 }, { Tur.YetkisizOlumcul, -150 }, { Tur.TesliminAtes, -150 }, { Tur.DostAtes, -30 }, { Tur.PolisOldu, -50 },
        { Tur.YaraliGozalti, 25 }, { Tur.YaraliyaAtes, -150 },
    };
    public static readonly Dictionary<Tur, string> AD = new Dictionary<Tur, string>
    {
        { Tur.Teslim, "Teslim aldı" }, { Tur.Kelepce, "Tutuklama" }, { Tur.Etkisiz, "Tehdit etkisiz bırakıldı" }, { Tur.Rapor, "Merkeze bildirildi" }, { Tur.Delil, "Delil toplandı" },
        { Tur.SivilKurtarildi, "Sivil güvenceye alındı" }, { Tur.SivilOldu, "Sivil öldü" }, { Tur.YetkisizGuc, "Yetkisiz güç kullanımı" }, { Tur.YetkisizOlumcul, "Yetkisiz ölümcül güç" },
        { Tur.TesliminAtes, "Teslim olmuş kişiye ateş" }, { Tur.DostAtes, "Takım arkadaşına ateş" }, { Tur.PolisOldu, "Polis kaybı" },
        { Tur.YaraliGozalti, "Yaralı gözaltı" }, { Tur.YaraliyaAtes, "Etkisiz yaralıya ateş" },
    };
    public static bool Ceza(Tur t) => PUAN[t] < 0;

    public static void Olay(Tur t, Uyum u, string kim = null)
    {
        if (!Aktif) return;
        // aynı kişiye aynı türde ikinci ceza yazılmaz (tek olay)
        if (u && Olaylar.Any(o => o.tur == t && o.kisi == u.ad && Ceza(t))) return;
        if (u && (t == Tur.Kelepce || t == Tur.YaraliGozalti || t == Tur.Rapor || t == Tur.Etkisiz || t == Tur.SivilKurtarildi) && Olaylar.Any(o => o.tur == t && o.kisi == u.ad)) return;
        Olaylar.Add(new Kayit { tur = t, kim = kim ?? "", kisi = u ? u.ad : "", t = Time.time, puan = PUAN[t] });
        if (Ceza(t) && OyunArayuz.Ornek) OyunArayuz.Ornek.Mesaj($"{AD[t].ToUpperInvariant()}  {PUAN[t]}", 2.5f);
    }
    public static void Delil() { if (Aktif) Olaylar.Add(new Kayit { tur = Tur.Delil, t = Time.time, puan = PUAN[Tur.Delil] }); }

    /// <summary>Oyuncunun mermisi bir kişiye değdi: ROE değerlendirmesi. olduMu: bu isabetle öldü mü.</summary>
    /// <summary>onceki: vuruştan önceki hal (verilmezse şimdiki).</summary>
    public static void Isabet(Uyum u, bool olduMu, Uyum.Hal? onceki = null)
    {
        if (!Aktif || !u) return;
        var hal = onceki ?? u.hal;
        if (!u.supheli) { if (olduMu) Olay(Tur.SivilOldu, u); else Olay(Tur.YetkisizGuc, u); return; }
        if (hal == Uyum.Hal.Teslim || hal == Uyum.Hal.Kelepceli) { Olay(Tur.TesliminAtes, u); return; }
        if (hal == Uyum.Hal.Yarali) { Olay(Tur.YaraliyaAtes, u); return; }
        bool tehdit = Time.time - u.SonTehdit < 4f;
        bool uyarildi = Time.time - u.SonBagirilma < 8f && u.Silahli;
        if (!tehdit && !uyarildi) Olay(olduMu ? Tur.YetkisizOlumcul : Tur.YetkisizGuc, u);
        else if (!tehdit && !u.Silahli) Olay(olduMu ? Tur.YetkisizOlumcul : Tur.YetkisizGuc, u);
        if (olduMu) Olay(Tur.Etkisiz, u);
    }

    public static int Puan => Olaylar.Sum(o => o.puan) + (Olaylar.Any(o => o.tur == Tur.PolisOldu) ? 0 : 50);
    public static int EnYuksek => SupheliSayisi * (35 + 5) + SivilSayisi * (20 + 5) + DelilSayisi * 5 + 50;
    public static float Oran => EnYuksek > 0 ? Mathf.Clamp01(Puan / (float)EnYuksek) : 0f;
    public static string Not
    {
        get
        {
            float o = Oran; bool temiz = !Olaylar.Any(k => Ceza(k.tur)) && !Olaylar.Any(k => k.tur == Tur.Etkisiz);
            if (o >= 0.95f && temiz) return "S";
            if (o >= 0.9f) return "A+"; if (o >= 0.8f) return "A"; if (o >= 0.7f) return "B"; if (o >= 0.6f) return "C"; if (o >= 0.5f) return "D"; return "F";
        }
    }
    public static bool Gecti => Not != "D" && Not != "F";
}
