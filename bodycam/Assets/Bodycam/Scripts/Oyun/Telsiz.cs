using System.Collections.Generic;
using UnityEngine;

// Takım telsizi: botların seslenmeleri. Oyuncunun takımındakiler telsizden (2B, cızırtılı) ve sol altta yazıyla duyulur;
// düşman botların bağırışı ise bulunduğu yerden (3B, duvar arkasında boğuk) duyulur — dikkatli dinleyen yerini anlar.
// Her bot için 5 sn, her takım için 1,4 sn aralık (telsiz kanalı dolmasın).
public class Telsiz : MonoBehaviour
{
    public static Telsiz Ornek;
    public AudioClip[] sesler;                  // Ses/Telsiz/<anahtar>_<n>.wav
    readonly Dictionary<string, List<AudioClip>> klip = new Dictionary<string, List<AudioClip>>();
    readonly Dictionary<Object, float> sonKonusma = new Dictionary<Object, float>();
    readonly float[] takimSon = { -99f, -99f };
    readonly List<(string ad, string metin, int takim, float t)> akis = new List<(string, string, int, float)>();
    GUIStyle stil;

    public static readonly Dictionary<string, string> METIN = new Dictionary<string, string>
    {
        {"temas", "Temas!"}, {"dusman_goruldu", "Düşman görüldü!"}, {"el_bombasi", "El bombası!"}, {"flas", "Flaş, gözünü kapat!"},
        {"sarjor", "Şarjör değiştiriyorum!"}, {"vuruldum", "Vuruldum!"}, {"indirdim", "Bir tane indirdim!"}, {"siper", "Siperdeyim, koruyorum."},
        {"sariyorum", "Yanlarından dolaşıyorum."}, {"a_bolge", "A bölgesine gidiyoruz."}, {"b_bolge", "B bölgesine gidiyoruz."},
        {"bomba_kuruldu", "Bomba kuruldu, bölgeyi tutun!"}, {"cozuyorum", "Bombayı çözüyorum, koruyun beni!"}, {"rehine_bizde", "Rehine bizde, çekiliyoruz!"},
        {"arka", "Arkayı tutuyorum."}, {"yardim", "Destek lazım, baskı altındayım!"}, {"temiz", "Temiz."}, {"ses_duydum", "Ses duydum, kontrol ediyorum."},
        {"sis", "Sis atıyorum!"}, {"ilerle", "İlerliyoruz."}, {"kaybettim", "Gözden kaybettim."},
        {"rehine_yardim", "Lütfen ateş etmeyin! Yardım edin!"}, {"rehine_tamam", "Tamam, tamam, geliyorum!"},
        {"merkez_basla", "Baskın onaylandı, girişe hazırlanın."}, {"merkez_tamam", "Bölge güvenli, tebrikler."},
        {"rapor_supheli", "Bir şüpheli gözaltında."}, {"rapor_etkisiz", "Bir şüpheli etkisiz."}, {"rapor_sivil", "Sivil güvenceye alındı."},
    };

    void Awake()
    {
        Ornek = this;
        // görev replikleri (Araclar/baskin_replikler.tsv → Resources): altyazı metinleri
        var tsv = Resources.Load<TextAsset>("baskin_replikler");
        if (tsv)
            foreach (var satir in tsv.text.Split('\n'))
            {
                int t = satir.IndexOf('\t'); if (t <= 0) continue;
                string k = satir.Substring(0, t).Trim(); int u = k.LastIndexOf('_'); if (u > 0 && int.TryParse(k.Substring(u + 1), out _)) k = k.Substring(0, u);
                METIN[k] = satir.Substring(t + 1).Trim();
            }
        if (sesler != null)
            foreach (var c in sesler)
            {
                if (!c) continue; int i = c.name.LastIndexOf('_'); string k = i > 0 ? c.name.Substring(0, i) : c.name;
                if (!klip.TryGetValue(k, out var l)) klip[k] = l = new List<AudioClip>(); l.Add(c);
            }
    }

    public static void Konus(Asker a, string anahtar, bool zorla = false) { if (Ornek && a && !a.Olu) Ornek.Soyle(a, anahtar, zorla); }

    void Soyle(Asker a, string anahtar, bool zorla)
    {
        int t = Mathf.Clamp(a.takim, 0, 1);
        if (!zorla && (sonKonusma.TryGetValue(a, out var s) && Time.time - s < 5f || Time.time - takimSon[t] < 1.4f)) return;
        sonKonusma[a] = Time.time; takimSon[t] = Time.time;
        var c = Sec(anahtar);
        var o = OyuncuHedef.Ornek; bool dost = o && o.takim == a.takim;
        var ses = OyunSes.Ornek;
        if (dost)
        {
            if (ses && c) ses.CalPerde(c, 0.75f, a.ad.GetHashCode() % 2 == 0 ? 0.96f : 1.04f);   // her ses biraz farklı
            akis.Add((a.ad, METIN.TryGetValue(anahtar, out var m) ? m : anahtar, t, Time.time)); if (akis.Count > 5) akis.RemoveAt(0);
        }
        else if (ses && c) ses.Cal3B(c, a.Kafa ? a.Kafa.position : a.transform.position + Vector3.up * 1.6f, 0.85f, 0.93f, 3f, 28f);
    }

    /// <summary>Rehine gibi telsizsiz konuşmalar (3B).</summary>
    public static void Bagir(Vector3 p, string anahtar, float ses = 0.9f, float perde = 1f) { var c = Ornek ? Ornek.Sec(anahtar) : null; if (c && OyunSes.Ornek) OyunSes.Ornek.Cal3B(c, p, ses, perde, 2.5f, 28f); }

    /// <summary>Merkez (operasyon odası) telsizden konuşur: 2B, yazılı akışta "MERKEZ".</summary>
    public void Merkez(string anahtar)
    {
        var c = Sec(anahtar); if (c && OyunSes.Ornek) OyunSes.Ornek.CalPerde(c, 0.8f, 0.97f);
        akis.Add((BaskinGorevi.Ornek ? "KULE" : "MERKEZ", METIN.TryGetValue(anahtar, out var m) ? m : anahtar, 0, Time.time)); if (akis.Count > 5) akis.RemoveAt(0);
    }

    public bool Var(string k) => klip.ContainsKey(k);
    AudioClip Sec(string k) => klip.TryGetValue(k, out var l) && l.Count > 0 ? l[Random.Range(0, l.Count)] : null;

    void OnGUI()
    {
        if (akis.Count == 0 || OyunMenu.Acik) return;
        float w = Screen.width, h = Screen.height;
        if (stil == null) { stil = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(h / 62f), richText = true, alignment = TextAnchor.MiddleLeft }; stil.normal.textColor = new Color(0.9f, 0.9f, 0.86f); }
        float y = h * 0.68f;
        for (int i = 0; i < akis.Count; i++)
        {
            var (ad, metin, t, zaman) = akis[i]; float yas = Time.time - zaman; if (yas > 6f) continue;
            GUI.color = new Color(1, 1, 1, Mathf.Clamp01((6f - yas) * 1.5f));
            string renk = t == 0 ? "#73B8FF" : "#FF8C6B";
            GUI.Label(new Rect(w * 0.02f, y, w * 0.4f, h * 0.03f), $"<color={renk}><b>{ad}</b></color>  <color=#9a9a94>(telsiz)</color>  {metin}", stil);
            y += h * 0.03f;
        }
        GUI.color = Color.white;
    }
}
