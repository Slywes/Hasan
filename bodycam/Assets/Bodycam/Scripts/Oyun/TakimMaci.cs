using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Takım deathmatch (yeniden doğmalı): Özel Harekât (0) – Silahlı Grup (1). Oyuncu seçtiği takımda bir botun yerini alır.
// Ölen herkes yeniden doğar; izleme yok. Oyuncu ölünce görüntü kesilir ("SİNYAL KAYBI"), 3 sn sonra takımının doğma
// noktasında, 2 sn doğma korumasıyla yeniden başlar. İlk 50 öldürmeye ulaşan ya da 10 dk sonunda önde olan takım kazanır.
public class TakimMaci : MonoBehaviour
{
    public static TakimMaci Ornek;
    public static void SkoruSifirla() { }          // eski raunt sistemiyle uyum (menü çağırıyor)
    public static int Hedef = 50; public static float Sure = 600f;   // menüden (Maç Kur)
    public static readonly string[] AD = { "ÖZEL HAREKÂT", "SİLAHLI GRUP" };

    public Asker[] takim0, takim1;
    public Vector3[] dogma0, dogma1; public float yon0 = 90, yon1 = -90;
    public GameObject oyuncu;
    public Camera kam;
    int oyuncuTakim; bool basladi, bitti; float bitisT, kalan = 600f; string son = ""; float sonT;
    int skor0, skor1;
    readonly Dictionary<Asker, GameObject> sablon = new Dictionary<Asker, GameObject>();   // yeniden doğma için botun ilk hali
    float sinyalKaybi = -1; Texture2D parazit; float parazitT;
    GUIStyle stil, kucuk;

    void Awake() { Ornek = this; Bot.Aktif = false; }

    public void Basla(int taraf)
    {
        if (basladi) return; basladi = true; oyuncuTakim = taraf; kalan = Sure;
        var benim = taraf == 0 ? takim0 : takim1;
        var yer = benim[benim.Length - 1];                     // son botun yerini oyuncu alır
        yer.gameObject.SetActive(false);
        Isinlan(yer.transform.position, yer.transform.eulerAngles.y);
        var oh = oyuncu.GetComponent<OyuncuHedef>(); if (oh) oh.takim = taraf;
        Istatistik.Sifirla();
        foreach (var a in takim0.Concat(takim1)) if (a && a != yer) Istatistik.Al(a.ad, a.takim);
        Istatistik.Al(Istatistik.OyuncuAdi, taraf, true);
        foreach (var s in oyuncu.GetComponentsInChildren<HazirSilah>(true)) s.takim = taraf;
        // yeniden doğma şablonları: botların henüz hiç oynamamış kopyaları (kapalı)
        foreach (var a in takim0.Concat(takim1))
        {
            if (!a || !a.gameObject.activeSelf) continue;
            a.gameObject.SetActive(false);                                   // kapalıyken kopyala: kopyada Awake çalışmasın
            var k = Instantiate(a.gameObject, a.transform.parent); k.name = a.name + "_Sablon";
            a.gameObject.SetActive(true);
            sablon[a] = k; a.oldu += Oldu;
        }
        Bot.Aktif = true;
        Duyur($"TAKIM ÖLÜM MAÇI   ·   {AD[taraf]}\nİlk {Hedef} öldürmeye ulaşan takım kazanır", 5f);
    }

    void Isinlan(Vector3 p, float yaw)
    {
        var cc = oyuncu.GetComponent<CharacterController>(); if (cc) cc.enabled = false;
        oyuncu.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0));
        if (cc) cc.enabled = true;
    }

    void Duyur(string s, float t) { son = s; sonT = t; }

    // en güvenli doğma noktası: canlı düşmanlara en uzak olan
    Vector3 DogmaNoktasi(int t)
    {
        var dizi = t == 0 ? dogma0 : dogma1; if (dizi == null || dizi.Length == 0) return Vector3.zero;
        var dusman = (t == 0 ? takim1 : takim0).Where(a => a && a.gameObject.activeInHierarchy && !a.Olu).Select(a => a.transform.position).ToList();
        if (OyuncuHedef.Ornek && oyuncuTakim != t && !OyuncuHedef.Ornek.Olu) dusman.Add(oyuncu.transform.position);
        Vector3 en = dizi[0]; float enD = -1;
        foreach (var p in dizi)
        {
            float d = dusman.Count == 0 ? Random.value : dusman.Min(q => (q - p).sqrMagnitude);
            if (d > enD) { enD = d; en = p; }
        }
        return en + new Vector3(Random.Range(-0.6f, 0.6f), 0, Random.Range(-0.6f, 0.6f));
    }

    void Oldu(Asker a, int vuran)
    {
        if (bitti) return;
        Skor(a.takim == 0 ? 1 : 0);
        Destroy(a.gameObject, 25f);                                       // ceset bir süre kalır
        if (sablon.TryGetValue(a, out var s)) StartCoroutine(BotDogur(a, s));
    }

    System.Collections.IEnumerator BotDogur(Asker eski, GameObject s)
    {
        yield return new WaitForSeconds(Random.Range(3.5f, 5.5f));
        if (bitti || !s) yield break;
        var p = DogmaNoktasi(eski.takim);
        var g = Instantiate(s, p, Quaternion.Euler(0, eski.takim == 0 ? yon0 : yon1, 0), s.transform.parent);
        g.name = eski.name.Replace("_Sablon", ""); g.SetActive(true);
        var yeni = g.GetComponent<Asker>(); yeni.oldu += Oldu; sablon[yeni] = s;
        var dizi = eski.takim == 0 ? takim0 : takim1;
        for (int i = 0; i < dizi.Length; i++) if (dizi[i] == eski) dizi[i] = yeni;
    }

    void Skor(int takim)
    {
        if (takim == 0) skor0++; else skor1++;
        if (skor0 >= Hedef || skor1 >= Hedef) Bitir();
    }

    public void OyuncuOldu()
    {
        if (bitti) return;
        Skor(oyuncuTakim == 0 ? 1 : 0);
        sinyalKaybi = 0;
        Invoke(nameof(OyuncuDogur), 3f);
    }

    void OyuncuDogur()
    {
        if (bitti) return;
        Isinlan(DogmaNoktasi(oyuncuTakim), oyuncuTakim == 0 ? yon0 : yon1);
        var can = oyuncu.GetComponent<OyuncuCan>(); if (can) can.YenidenDog(2f);
        sinyalKaybi = -1;
        Duyur("YENİDEN GÖREVDE", 1.5f);
    }

    void Bitir()
    {
        if (bitti) return; bitti = true; bitisT = 8f; Bot.Aktif = false;
        int kazanan = skor0 == skor1 ? -1 : (skor0 > skor1 ? 0 : 1);
        Duyur((kazanan < 0 ? "BERABERE" : "MAÇI " + AD[kazanan] + " KAZANDI") + $"\n{skor0} – {skor1}", 8f);
        if (OyunSes.Ornek) OyunSes.Ornek.Cal(kazanan == oyuncuTakim ? OyunSes.Ornek.telsizAtes : OyunSes.Ornek.telsiz, 0.8f);
    }

    void Update()
    {
        sonT -= Time.deltaTime;
        if (!basladi) return;
        if (sinyalKaybi >= 0) sinyalKaybi += Time.deltaTime;
        if (bitti)
        {
            bitisT -= Time.deltaTime;
            if (bitisT <= 0) { OyunMenu.MacSuruyor = false; Time.timeScale = 1; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
            return;
        }
        kalan -= Time.deltaTime; if (kalan <= 0) { kalan = 0; Bitir(); }
    }

    void OnGUI()
    {
        if (!basladi) return;
        float w = Screen.width, h = Screen.height;
        // ölüm: kamera sinyali kesilir (bodycam kaydı kopar gibi parazit + yazı)
        if (sinyalKaybi >= 0)
        {
            if (!parazit) { parazit = new Texture2D(160, 90, TextureFormat.RGB24, false) { filterMode = FilterMode.Point }; }
            if (Time.unscaledTime - parazitT > 0.05f)
            {
                parazitT = Time.unscaledTime; var px = parazit.GetPixels32();
                for (int i = 0; i < px.Length; i++) { byte v = (byte)Random.Range(0, 90); px[i] = new Color32(v, v, v, 255); }
                parazit.SetPixels32(px); parazit.Apply(false);
            }
            GUI.color = new Color(1, 1, 1, Mathf.Clamp01(sinyalKaybi * 3f)); GUI.DrawTexture(new Rect(0, 0, w, h), parazit); GUI.color = Color.white;
        }
        if (stil == null)
        {
            stil = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(h / 40f), fontStyle = FontStyle.Bold };
            stil.normal.textColor = new Color(0.93f, 0.93f, 0.9f);
            kucuk = new GUIStyle(stil) { fontSize = Mathf.RoundToInt(h / 62f), fontStyle = FontStyle.Normal };
        }
        if (sinyalKaybi >= 0) GUI.Label(new Rect(0, h * 0.45f, w, h * 0.1f), "SİNYAL KAYBI", stil);
        GUI.color = new Color(0, 0, 0, 0.5f); GUI.DrawTexture(new Rect(w * 0.33f, h * 0.012f, w * 0.34f, h * 0.06f), Texture2D.whiteTexture); GUI.color = Color.white;
        GUI.Label(new Rect(w * 0.33f, h * 0.012f, w * 0.34f, h * 0.035f), $"{AD[0]}   {skor0} : {skor1}   {AD[1]}", kucuk);
        GUI.Label(new Rect(w * 0.33f, h * 0.042f, w * 0.34f, h * 0.03f), $"{(int)(kalan / 60):00}:{(int)(kalan % 60):00}  ·  {Hedef} ÖLDÜRME", kucuk);
        if (sonT > 0) { GUI.color = new Color(1, 1, 1, Mathf.Clamp01(sonT)); GUI.Label(new Rect(0, h * 0.30f, w, h * 0.14f), son, stil); GUI.color = Color.white; }
        OldurmeAkisi(w, h);
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (bitti || (kb != null && kb.tabKey.isPressed && !OyunMenu.Acik)) SkorTablosu(w, h);
    }

    static readonly Color[] TR = { new Color(0.45f, 0.72f, 1f), new Color(1f, 0.55f, 0.42f) };
    GUIStyle tSatir, tBaslik, tAkis;

    void OldurmeAkisi(float w, float h)
    {
        if (tAkis == null) { tAkis = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(h / 60f), alignment = TextAnchor.MiddleRight, richText = true }; tAkis.normal.textColor = Color.white; }
        float y = h * 0.1f; int n = 0;
        for (int i = Istatistik.Akis.Count - 1; i >= 0 && n < 5; i--)
        {
            var a = Istatistik.Akis[i]; float yas = Time.time - a.t; if (yas > 6f) break;
            string Renk(int t) => t < 0 ? "#BBBBBB" : (t == 0 ? "#73B8FF" : "#FF8C6B");
            string metin = $"<color={Renk(a.katilTakim)}>{a.katil}</color>  {(a.kafa ? "⊕" : "›")}  <color={Renk(a.kurbanTakim)}>{a.kurban}</color>";
            GUI.color = new Color(1, 1, 1, Mathf.Clamp01((6f - yas) * 2f));
            GUI.color = new Color(0, 0, 0, 0.35f * GUI.color.a); GUI.DrawTexture(new Rect(w * 0.70f, y, w * 0.285f, h * 0.032f), Texture2D.whiteTexture);
            GUI.color = new Color(1, 1, 1, Mathf.Clamp01((6f - yas) * 2f)); GUI.Label(new Rect(w * 0.70f, y, w * 0.28f, h * 0.032f), metin, tAkis);
            y += h * 0.036f; n++;
        }
        GUI.color = Color.white;
    }

    /// <summary>TAB: iki takımın oyuncuları, öldürme / ölüm / asist; oyuncunun satırı vurgulu.</summary>
    void SkorTablosu(float w, float h)
    {
        if (tSatir == null)
        {
            tSatir = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(h / 46f), alignment = TextAnchor.MiddleLeft }; tSatir.normal.textColor = new Color(0.92f, 0.92f, 0.9f);
            tBaslik = new GUIStyle(tSatir) { fontStyle = FontStyle.Bold, fontSize = Mathf.RoundToInt(h / 38f) };
        }
        float pw = w * 0.62f, ph = h * 0.62f, px = (w - pw) / 2, py = h * 0.17f;
        GUI.color = new Color(0.03f, 0.035f, 0.04f, 0.82f); GUI.DrawTexture(new Rect(px, py, pw, ph), Texture2D.whiteTexture); GUI.color = Color.white;
        var orta = new GUIStyle(tBaslik) { alignment = TextAnchor.MiddleCenter };
        GUI.Label(new Rect(px, py + h * 0.01f, pw, h * 0.05f), $"TAKIM ÖLÜM MAÇI   ·   {skor0} : {skor1}   ·   {(int)(kalan / 60):00}:{(int)(kalan % 60):00}", orta);
        for (int t = 0; t < 2; t++)
        {
            float cx = px + pw * 0.03f + t * pw * 0.5f, cw = pw * 0.44f, y = py + h * 0.075f;
            GUI.color = TR[t]; GUI.DrawTexture(new Rect(cx, y, cw, h * 0.004f), Texture2D.whiteTexture); GUI.color = Color.white;
            var bs = new GUIStyle(tBaslik); bs.normal.textColor = TR[t];
            GUI.Label(new Rect(cx, y + h * 0.008f, cw, h * 0.04f), $"{AD[t]}  ({(t == 0 ? skor0 : skor1)})", bs);
            y += h * 0.05f;
            var ks = new GUIStyle(tSatir) { alignment = TextAnchor.MiddleRight }; ks.normal.textColor = new Color(0.65f, 0.65f, 0.65f);
            GUI.Label(new Rect(cx, y, cw * 0.52f, h * 0.035f), "OYUNCU", new GUIStyle(ks) { alignment = TextAnchor.MiddleLeft });
            GUI.Label(new Rect(cx + cw * 0.52f, y, cw * 0.16f, h * 0.035f), "ÖLDÜRME", ks); GUI.Label(new Rect(cx + cw * 0.68f, y, cw * 0.16f, h * 0.035f), "ÖLÜM", ks); GUI.Label(new Rect(cx + cw * 0.84f, y, cw * 0.16f, h * 0.035f), "ASİST", ks);
            y += h * 0.04f;
            foreach (var k in Istatistik.Takim(t))
            {
                if (k.oyuncu) { GUI.color = new Color(1, 1, 1, 0.12f); GUI.DrawTexture(new Rect(cx - 4, y, cw + 8, h * 0.042f), Texture2D.whiteTexture); GUI.color = Color.white; }
                var ss = new GUIStyle(tSatir); if (k.oyuncu) ss.fontStyle = FontStyle.Bold;
                var sr = new GUIStyle(ss) { alignment = TextAnchor.MiddleRight };
                GUI.Label(new Rect(cx, y, cw * 0.52f, h * 0.042f), (k.oyuncu ? "► " : "") + k.ad, ss);
                GUI.Label(new Rect(cx + cw * 0.52f, y, cw * 0.16f, h * 0.042f), k.oldurme.ToString(), sr);
                GUI.Label(new Rect(cx + cw * 0.68f, y, cw * 0.16f, h * 0.042f), k.olum.ToString(), sr);
                GUI.Label(new Rect(cx + cw * 0.84f, y, cw * 0.16f, h * 0.042f), k.asist.ToString(), sr);
                y += h * 0.046f;
            }
        }
        var alt = new GUIStyle(tSatir) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(h / 64f) }; alt.normal.textColor = new Color(0.6f, 0.6f, 0.6f);
        GUI.Label(new Rect(px, py + ph - h * 0.045f, pw, h * 0.04f), "Asist: ölümden önceki 10 sn içinde en az 25 hasar   ·   ⊕ kafadan", alt);
    }
}
