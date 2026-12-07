using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bölüm hedefleri ve kişiler (kurtarılan / tutuklanan / kaybedilen). Bütün bölümlerde ortak.
/// Yeni hedef eklenince VantaHUD üst ortada "YENİ HEDEF" bildirimi gösterir; ESC menüsünde liste görünür.
/// Kullanım: VantaGorev.Ekle("bianchi", "Yardım ekibini bul", "Cami avlusu · Dr. Bianchi"); VantaGorev.Tamamla("bianchi");
///           VantaGorev.Kisi("Dr. Bianchi", VantaGorev.Durum.Kurtarildi);
/// </summary>
public static class VantaGorev
{
    public enum Durum { Kurtarildi, Tutuklandi, Kaybedildi }
    public class Hedef { public string id, baslik, alt; public bool bitti; public float zaman; }
    public class KisiKaydi { public string ad; public Durum durum; }

    public static readonly List<Hedef> Hedefler = new List<Hedef>();
    public static readonly List<KisiKaydi> Kisiler = new List<KisiKaydi>();
    public static System.Action<Hedef> YeniHedef, HedefBitti;
    public static System.Action<KisiKaydi> KisiEklendi;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Sifirla() { Hedefler.Clear(); Kisiler.Clear(); YeniHedef = HedefBitti = null; KisiEklendi = null; }

    public static Hedef Aktif { get { for (int i = Hedefler.Count - 1; i >= 0; i--) if (!Hedefler[i].bitti) return Hedefler[i]; return null; } }

    public static void Ekle(string id, string baslik, string alt = null)
    {
        var h = Hedefler.Find(x => x.id == id);
        if (h != null) { h.baslik = baslik; h.alt = alt; h.bitti = false; }
        else { h = new Hedef { id = id, baslik = baslik, alt = alt, zaman = Time.time }; Hedefler.Add(h); }
        YeniHedef?.Invoke(h);
    }

    public static void Tamamla(string id)
    {
        var h = Hedefler.Find(x => x.id == id); if (h == null || h.bitti) return;
        h.bitti = true; HedefBitti?.Invoke(h);
    }

    public static void Kisi(string ad, Durum d)
    {
        var k = Kisiler.Find(x => x.ad == ad);
        if (k != null) k.durum = d; else { k = new KisiKaydi { ad = ad, durum = d }; Kisiler.Add(k); }
        KisiEklendi?.Invoke(k);
    }

    /// <summary>Bölüm başında temiz sayfa.</summary>
    public static void Temizle() { Hedefler.Clear(); Kisiler.Clear(); }
}
