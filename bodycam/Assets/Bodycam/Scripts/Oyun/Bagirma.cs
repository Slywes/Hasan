using UnityEngine;

// Polisin bağırması: "Polis! Kıpırdama! Silahı bırak! Yere yat!"
// Oyuncu: F (bakılan yerde etkileşim yoksa). Önündeki 75°'lik koni içinde, 15 m'ye kadar, görüş hattı açık herkese uyum zarı atılır.
// Bakan polis sayısı (oyuncu + takım botları) zarı güçlendirir. Takım botları da gördükleri şüpheliye bağırır (BotBagir).
public static class Bagirma
{
    static float sonOyuncu;
    static readonly string[] SATIR = { "polis_kipirdama", "polis_silahi_birak", "polis_yere_yat", "polis_ellerini_goster", "polis_polis" };

    /// <summary>Hikâye bölümü atarsa oyuncunun bağırma sesi bununla çalar (null: polis sözleri).</summary>
    public static System.Action<Vector3> OyuncuSesi;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Sifirla() { OyuncuSesi = null; }

    public static void Oyuncu(Transform oyuncu)
    {
        if (Time.time - sonOyuncu < 1.1f) return; sonOyuncu = Time.time;
        var kam = Camera.main ? Camera.main.transform : oyuncu;
        // hikâye bölümleri kendi sesini verir (Prolog: Deniz'in asker sözleri); yoksa polis sözleri
        if (OyuncuSesi != null) OyuncuSesi(kam.position + kam.forward * 0.3f);
        else Telsiz.Bagir(kam.position + kam.forward * 0.3f, SATIR[Random.Range(0, SATIR.Length)], 1f, 1f);
        var k = oyuncu.GetComponent<BodycamKontrol>(); if (k) k.Sars(0.4f);
        Yay(kam.position, kam.forward, oyuncu, 15f, 75f);
    }

    /// <summary>Bot polis bağırır (kendi yönünde).</summary>
    public static void Bot(Bot b)
    {
        if (!b || b.Asker == null || !b.Asker.Kafa) return;
        Telsiz.Bagir(b.Asker.Kafa.position, SATIR[Random.Range(0, SATIR.Length)], 0.95f, b.name.GetHashCode() % 2 == 0 ? 0.93f : 1.06f);
        Yay(b.Asker.Kafa.position, b.transform.forward, b.transform, 15f, 70f);
    }

    static void Yay(Vector3 goz, Vector3 ileri, Transform kim, float menzil, float aci)
    {
        foreach (var u in Uyum.Hepsi.ToArray())
        {
            if (!u || u.hal != Uyum.Hal.Serbest) continue;
            var hedef = u.Gogus.position; var fark = hedef - goz; float m = fark.magnitude;
            if (m > menzil || Vector3.Angle(ileri, fark) > aci) continue;
            if (Physics.Linecast(goz, hedef, out var h, ~0, QueryTriggerInteraction.Ignore) && !h.collider.transform.IsChildOf(u.transform) && !h.collider.transform.IsChildOf(kim)) continue;
            int bakan = BakanPolis(hedef, u.transform);
            var s = u.GetComponent<Sivil>();
            if (s) s.Bagirildi(goz, bakan); else u.Bagirildi(goz, bakan);
        }
        OyunSes.SilahSesiYay(goz);   // duyan şüpheliler polisin yerini öğrenir (silah sesi kadar değil ama yeterli)
    }

    public static int BakanPolis(Vector3 hedef, Transform kok)
    {
        int n = 0;
        var o = OyuncuHedef.Ornek;
        if (o && !o.Olu && o.takim == 0 && Gorur(Camera.main ? Camera.main.transform.position : o.NisanNoktasi.position, hedef, kok)) n++;
        foreach (var b in global::Bot.Hepsi) if (b && b.Asker && !b.Asker.Olu && b.Asker.takim == 0 && b.Asker.Kafa && Gorur(b.Asker.Kafa.position, hedef, kok)) n++;
        return n;
    }

    static bool Gorur(Vector3 a, Vector3 b, Transform kok)
    {
        if ((a - b).sqrMagnitude > 18f * 18f) return false;
        return !Physics.Linecast(a, b, out var h, ~0, QueryTriggerInteraction.Ignore) || h.collider.transform.IsChildOf(kok);
    }
}
