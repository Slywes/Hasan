using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Maç istatistikleri: öldürme / ölüm / asist, oyuncu adları, öldürme akışı.
// Vuran, hedefin Vur() çağrısından hemen önce Istatistik.Atan'a kendi adını yazar (botlar ve oyuncu).
// Ölümde son vuran öldürmeyi alır; son 10 sn içinde en az 25 hasar veren diğerleri asist alır.
public static class Istatistik
{
    public class Kayit { public string ad; public int takim, oldurme, olum, asist; public bool oyuncu; }
    public static readonly Dictionary<string, Kayit> K = new Dictionary<string, Kayit>();
    public static readonly List<(string katil, int katilTakim, string kurban, int kurbanTakim, float t, bool kafa)> Akis = new List<(string, int, string, int, float, bool)>();
    public static string Atan; public static bool KafaVurusu;
    public static string OyuncuAdi => PlayerPrefs.GetString("isim", "SEN");
    static readonly Dictionary<string, Dictionary<string, (float hasar, float t)>> hasarlar = new Dictionary<string, Dictionary<string, (float, float)>>();

    public static void Sifirla() { K.Clear(); Akis.Clear(); hasarlar.Clear(); Atan = null; }

    public static Kayit Al(string ad, int takim, bool oyuncu = false)
    {
        if (string.IsNullOrEmpty(ad)) ad = "?";
        if (!K.TryGetValue(ad, out var k)) K[ad] = k = new Kayit { ad = ad, takim = takim, oyuncu = oyuncu };
        k.takim = takim; k.oyuncu |= oyuncu; return k;
    }

    public static void Hasar(string kurban, float miktar)
    {
        if (string.IsNullOrEmpty(Atan) || Atan == kurban || miktar <= 0) return;
        if (!hasarlar.TryGetValue(kurban, out var d)) hasarlar[kurban] = d = new Dictionary<string, (float, float)>();
        d.TryGetValue(Atan, out var v);
        d[Atan] = (v.hasar + miktar, Time.time);
    }

    public static void Olum(string kurban, int kurbanTakim)
    {
        Al(kurban, kurbanTakim).olum++;
        string katil = null; float enSon = -1;
        if (hasarlar.TryGetValue(kurban, out var d))
        {
            foreach (var kv in d) if (kv.Value.t > enSon) { enSon = kv.Value.t; katil = kv.Key; }
            foreach (var kv in d)
                if (kv.Key != katil && kv.Value.hasar >= 25f && Time.time - kv.Value.t < 10f && K.TryGetValue(kv.Key, out var ak) && ak.takim != kurbanTakim) ak.asist++;
            hasarlar.Remove(kurban);
        }
        if (katil != null && K.TryGetValue(katil, out var kk) && kk.takim != kurbanTakim) kk.oldurme++;
        Akis.Add((katil ?? "—", katil != null && K.TryGetValue(katil, out var k2) ? k2.takim : -1, kurban, kurbanTakim, Time.time, KafaVurusu));
        if (Akis.Count > 30) Akis.RemoveAt(0);
        KafaVurusu = false;
    }

    public static IEnumerable<Kayit> Takim(int t) => K.Values.Where(k => k.takim == t).OrderByDescending(k => k.oldurme).ThenBy(k => k.olum);
}
