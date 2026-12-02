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
    public const int HEDEF = 50; public const float SURE = 600f;
    public static readonly string[] AD = { "ÖZEL HAREKÂT", "SİLAHLI GRUP" };

    public Asker[] takim0, takim1;
    public Vector3[] dogma0, dogma1; public float yon0 = 90, yon1 = -90;
    public GameObject oyuncu;
    public Camera kam;
    int oyuncuTakim; bool basladi, bitti; float bitisT, kalan = SURE; string son = ""; float sonT;
    int skor0, skor1;
    readonly Dictionary<Asker, GameObject> sablon = new Dictionary<Asker, GameObject>();   // yeniden doğma için botun ilk hali
    float sinyalKaybi = -1; Texture2D parazit; float parazitT;
    GUIStyle stil, kucuk;

    void Awake() { Ornek = this; Bot.Aktif = false; }

    public void Basla(int taraf)
    {
        if (basladi) return; basladi = true; oyuncuTakim = taraf;
        var benim = taraf == 0 ? takim0 : takim1;
        var yer = benim[benim.Length - 1];                     // son botun yerini oyuncu alır
        yer.gameObject.SetActive(false);
        Isinlan(yer.transform.position, yer.transform.eulerAngles.y);
        var oh = oyuncu.GetComponent<OyuncuHedef>(); if (oh) oh.takim = taraf;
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
        Duyur($"TAKIM DEATHMATCH   ·   {AD[taraf]}\nİlk {HEDEF} öldürmeye ulaşan takım kazanır", 5f);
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
        if (skor0 >= HEDEF || skor1 >= HEDEF) Bitir();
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
        GUI.Label(new Rect(w * 0.33f, h * 0.042f, w * 0.34f, h * 0.03f), $"{(int)(kalan / 60):00}:{(int)(kalan % 60):00}  ·  {HEDEF} ÖLDÜRME", kucuk);
        if (sonT > 0) { GUI.color = new Color(1, 1, 1, Mathf.Clamp01(sonT)); GUI.Label(new Rect(0, h * 0.30f, w, h * 0.14f), son, stil); GUI.color = Color.white; }
    }
}
