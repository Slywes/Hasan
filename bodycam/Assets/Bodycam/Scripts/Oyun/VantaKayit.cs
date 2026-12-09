using System;
using System.IO;
using System.Linq;
using UnityEngine;

/// <summary>
/// VANTA otomatik kayıt: bölüm başında, her kontrol noktasında (hedef tamamlanınca) ve bölüm sonunda yazılır; savaşın ortasında yazılmaz.
/// Dosya: persistentDataPath/kayit/otomatik.json (+ .yedek). Önce geçici dosyaya yazılır, sonra yer değiştirilir: çökmede kayıt bozulmaz.
/// Okuma bozuksa yedekten döner. "DEVAM ET" → <see cref="Devam"/> → yükleme ekranı → sahne açılır → bölüm yöneticisi <see cref="Yuklenecek"/>'i uygular.
/// Kaydederken sağ üstte VANTA "V" simgesi (D2) en az 1,5 sn görünür (VantaHUD.KayitGoster).
/// </summary>
public static class VantaKayit
{
    public const int SURUM = 1;

    [Serializable]
    public class Veri
    {
        public int surum = SURUM;
        public string sahne, bolum, yer, tarih;
        public int faz;
        public float[] konum, yon;
        public float can = 100f, zirh, sure;
        public int aktifSilah = -1;
        public bool[] sahip;
        public int[] mermi, yedek;
        public string[] hedefId, hedefBaslik, hedefAlt;
        public bool[] hedefBitti;
        public string[] kisiAd;
        public int[] kisiDurum;
    }

    static string Klasor => Path.Combine(Application.persistentDataPath, "kayit");
    static string Yol => Path.Combine(Klasor, "otomatik.json");
    static string Yedek => Yol + ".yedek";

    /// <summary>Sahne açılınca bölüm yöneticisinin uygulayacağı kayıt (DEVAM ET ile dolar, uygulanınca boşalır).</summary>
    public static Veri Yuklenecek;
    public static bool Var => File.Exists(Yol) || File.Exists(Yedek);
    static float oncekiSure;

    /// <summary>Kontrol noktası: oyuncunun durumu + hedefler + kişiler. yer: kartta görünen konum adı ("Pazar yeri").</summary>
    /// <summary>sonrakiSahne verilirse bölüm sonu kaydıdır: bir sonraki bölümün başına yazılır (konum yok; silahlar/hedefler taşınmaz).</summary>
    public static void Kaydet(string bolum, string yer, int faz, string sonrakiSahne = null)
    {
        try
        {
            var v = new Veri { sahne = sonrakiSahne ?? UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, bolum = bolum, yer = yer, faz = faz, tarih = DateTime.Now.ToString("yyyy-MM-dd HH:mm") };
            v.sure = oncekiSure + Time.timeSinceLevelLoad;
            if (sonrakiSahne != null) { oncekiSure = v.sure; Yaz(v); return; }
            var k = UnityEngine.Object.FindFirstObjectByType<BodycamKontrol>();
            if (k)
            {
                var t = k.transform; v.konum = new[] { t.position.x, t.position.y, t.position.z }; v.yon = new[] { t.eulerAngles.y };
                var c = k.GetComponent<OyuncuCan>(); if (c) { v.can = c.can; v.zirh = c.zirh; }
                var y = k.GetComponent<SilahYonetici>();
                if (y && y.silahlar != null)
                {
                    v.aktifSilah = y.aktif; v.sahip = y.silahlar.Select((s, i) => y.Sahip(i)).ToArray();
                    v.mermi = y.silahlar.Select(s => s ? s.mermi : 0).ToArray(); v.yedek = y.silahlar.Select(s => s ? s.yedek : 0).ToArray();
                }
            }
            var h = VantaGorev.Hedefler; v.hedefId = h.Select(x => x.id).ToArray(); v.hedefBaslik = h.Select(x => x.baslik).ToArray(); v.hedefAlt = h.Select(x => x.alt ?? "").ToArray(); v.hedefBitti = h.Select(x => x.bitti).ToArray();
            var p = VantaGorev.Kisiler; v.kisiAd = p.Select(x => x.ad).ToArray(); v.kisiDurum = p.Select(x => (int)x.durum).ToArray();
            Yaz(v);
        }
        catch (Exception e) { Debug.LogWarning("[VANTA] kayıt yazılamadı: " + e.Message); }
    }

    static void Yaz(Veri v)
    {
        try
        {
            Directory.CreateDirectory(Klasor);
            string gecici = Yol + ".gecici";
            File.WriteAllText(gecici, JsonUtility.ToJson(v, true));
            if (File.Exists(Yol)) File.Copy(Yol, Yedek, true);
            if (File.Exists(Yol)) File.Delete(Yol);
            File.Move(gecici, Yol);
            VantaHUD.KayitGoster();
            Debug.Log($"[VANTA] otomatik kayıt: {v.bolum} · {v.yer} (faz {v.faz}, {v.sahne})");
        }
        catch (Exception e) { Debug.LogWarning("[VANTA] kayıt yazılamadı: " + e.Message); }
    }

    public static Veri Oku()
    {
        foreach (var yol in new[] { Yol, Yedek })
        {
            try
            {
                if (!File.Exists(yol)) continue;
                var v = JsonUtility.FromJson<Veri>(File.ReadAllText(yol));
                if (v != null && !string.IsNullOrEmpty(v.sahne)) return Gocur(v);
            }
            catch (Exception e) { Debug.LogWarning($"[VANTA] kayıt okunamadı ({Path.GetFileName(yol)}): {e.Message}"); }
        }
        return null;
    }

    /// <summary>Eski sürüm kayıtları yeni biçime taşır (şimdilik tek sürüm).</summary>
    static Veri Gocur(Veri v) { v.surum = SURUM; return v; }

    /// <summary>Ana menü "DEVAM ET": son kaydı yükleme ekranıyla açar.</summary>
    public static bool Devam()
    {
        var v = Oku(); if (v == null) return false;
        Yuklenecek = v; oncekiSure = v.sure;
        VantaYukleme.Yukle(v.sahne);
        return true;
    }

    /// <summary>Yeni oyun: eski kayıt yedeğe alınır (silinmez), süre sıfırlanır.</summary>
    public static void YeniOyun()
    {
        Yuklenecek = null; oncekiSure = 0f;
        try { if (File.Exists(Yol)) { File.Copy(Yol, Yedek, true); File.Delete(Yol); } } catch (Exception e) { Debug.LogWarning(e.Message); }
    }

    /// <summary>Oyuncu, can, silahlar, hedefler ve kişiler kayıttan geri yüklenir (bölüm yöneticisi kendi aşamasını ayrıca kurar).</summary>
    public static void Uygula(Veri v, BodycamKontrol k)
    {
        if (v == null) return;
        if (k && v.konum != null && v.konum.Length == 3)
        {
            var cc = k.GetComponent<CharacterController>(); if (cc) cc.enabled = false;
            k.transform.position = new Vector3(v.konum[0], v.konum[1], v.konum[2]);
            if (v.yon != null && v.yon.Length > 0) k.transform.rotation = Quaternion.Euler(0, v.yon[0], 0);
            if (cc) cc.enabled = true;
            var c = k.GetComponent<OyuncuCan>(); if (c) { c.can = v.can; c.zirh = v.zirh; }
            var y = k.GetComponent<SilahYonetici>();
            if (y && y.silahlar != null && v.mermi != null)
            {
                for (int i = 0; i < y.silahlar.Length && i < v.mermi.Length; i++)
                {
                    if (!y.silahlar[i]) continue;
                    y.silahlar[i].mermi = v.mermi[i]; if (v.yedek != null && i < v.yedek.Length) y.silahlar[i].yedek = v.yedek[i];
                    if (v.sahip != null && i < v.sahip.Length && y.sahip != null && i < y.sahip.Length) y.sahip[i] = v.sahip[i];
                }
                if (v.aktifSilah >= 0 && v.aktifSilah < y.silahlar.Length) y.AnindaSec(v.aktifSilah);
            }
        }
        VantaGorev.Temizle();
        if (v.hedefId != null)
            for (int i = 0; i < v.hedefId.Length; i++)
            {
                VantaGorev.Hedefler.Add(new VantaGorev.Hedef { id = v.hedefId[i], baslik = v.hedefBaslik[i], alt = v.hedefAlt[i], bitti = v.hedefBitti[i] });
            }
        if (v.kisiAd != null)
            for (int i = 0; i < v.kisiAd.Length; i++) VantaGorev.Kisiler.Add(new VantaGorev.KisiKaydi { ad = v.kisiAd[i], durum = (VantaGorev.Durum)v.kisiDurum[i] });
    }
}
