using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// 5'e 5 takım maçı: Özel Harekât (0) – Silahlı Grup (1). Oyuncu seçtiği takımda bir botun yerini alır.
// Bir takımın herkesi düşünce raunt biter; 5 raunt alan maçı kazanır. Oyuncu ölünce yaşayan takım arkadaşının bodycam'i izlenir.
public class TakimMaci : MonoBehaviour
{
    public static TakimMaci Ornek;
    static int skor0, skor1, raunt = 1;
    public static void SkoruSifirla() { skor0 = skor1 = 0; raunt = 1; }
    public const int HEDEF = 5;
    public static readonly string[] AD = { "ÖZEL HAREKÂT", "SİLAHLI GRUP" };

    public Asker[] takim0, takim1;
    public GameObject oyuncu;
    public Camera kam;
    int oyuncuTakim; bool basladi, bitti; float bitisT; string son = ""; float sonT;
    Asker izlenen; int izI;
    GUIStyle stil, kucuk;

    void Awake() { Ornek = this; Bot.Aktif = false; }

    public void Basla(int taraf)
    {
        if (basladi) return; basladi = true; oyuncuTakim = taraf;
        var benim = taraf == 0 ? takim0 : takim1;
        var yer = benim[benim.Length - 1];                     // son botun yerini oyuncu alır
        yer.gameObject.SetActive(false);
        var cc = oyuncu.GetComponent<CharacterController>(); if (cc) cc.enabled = false;
        oyuncu.transform.SetPositionAndRotation(yer.transform.position, yer.transform.rotation);
        if (cc) cc.enabled = true;
        var oh = oyuncu.GetComponent<OyuncuHedef>(); if (oh) oh.takim = taraf;
        foreach (var s in oyuncu.GetComponentsInChildren<HazirSilah>(true)) s.takim = taraf;
        foreach (var a in takim0.Concat(takim1)) if (a) a.oldu += Oldu;
        Bot.Aktif = true;
        Duyur($"RAUNT {raunt}   ·   {AD[taraf]}\nKarşı takımı etkisiz hale getir", 5f);
    }

    void Duyur(string s, float t) { son = s; sonT = t; }

    void Oldu(Asker a, int vuran) { }

    int Yasayan(int t)
    {
        var dizi = t == 0 ? takim0 : takim1;
        int n = dizi.Count(a => a && a.gameObject.activeInHierarchy && !a.Olu);
        if (basladi && t == oyuncuTakim && OyuncuHedef.Ornek && !OyuncuHedef.Ornek.Olu) n++;
        return n;
    }

    public void OyuncuOldu() { Invoke(nameof(IzlemeyeGec), 2.2f); }

    void IzlemeyeGec()
    {
        foreach (var s in oyuncu.GetComponentsInChildren<HazirSilah>(true)) s.gameObject.SetActive(false);
        var y = oyuncu.GetComponent<SilahYonetici>(); if (y) y.enabled = false;
        izI = 0; SonrakiArkadas();
    }

    void SonrakiArkadas()
    {
        var dizi = (oyuncuTakim == 0 ? takim0 : takim1).Where(a => a && a.gameObject.activeInHierarchy && !a.Olu).ToArray();
        izlenen = dizi.Length > 0 ? dizi[izI++ % dizi.Length] : null;
        if (izlenen && kam) { kam.transform.SetParent(null, true); }
    }

    void Update()
    {
        sonT -= Time.deltaTime;
        if (!basladi) return;
        if (OyuncuHedef.Ornek && OyuncuHedef.Ornek.Olu && izlenen == null && !IsInvoking(nameof(IzlemeyeGec)) && kam && kam.transform.parent == null) SonrakiArkadas();
        if (izlenen && (izlenen.Olu)) SonrakiArkadas();
        if (izlenen && UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame) SonrakiArkadas();
        if (bitti)
        {
            bitisT -= Time.deltaTime;
            if (bitisT <= 0)
            {
                if (skor0 >= HEDEF || skor1 >= HEDEF) { SkoruSifirla(); OyunMenu.MacSuruyor = false; }
                else raunt++;
                Bot.Aktif = false; Time.timeScale = 1; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
            return;
        }
        int y0 = Yasayan(0), y1 = Yasayan(1);
        if (y0 == 0 || y1 == 0)
        {
            int kazanan = y0 == 0 ? 1 : 0; if (kazanan == 0) skor0++; else skor1++;
            bitti = true; bitisT = 6f;
            bool mac = skor0 >= HEDEF || skor1 >= HEDEF;
            Duyur((mac ? "MAÇI " : "RAUNDU ") + AD[kazanan] + " KAZANDI" + (kazanan == oyuncuTakim ? "" : "") + $"\n{skor0} – {skor1}", 6f);
            if (OyunSes.Ornek) OyunSes.Ornek.Cal(kazanan == oyuncuTakim ? OyunSes.Ornek.telsizAtes : OyunSes.Ornek.telsiz, 0.8f);
        }
    }

    void LateUpdate()
    {
        // izleme: arkadaşın göğüs kamerası (bodycam), gövdesiyle birlikte döner
        if (izlenen && kam && !izlenen.Olu)
        {
            var g = izlenen.Gogus ? izlenen.Gogus : izlenen.transform;
            var ileri = Vector3.Slerp(izlenen.transform.forward, (izlenen.nisanNoktasi - g.position).normalized, izlenen.nisanAgirlik * 0.7f);
            kam.transform.position = g.position + izlenen.transform.forward * 0.22f + Vector3.up * 0.08f;
            kam.transform.rotation = Quaternion.Slerp(kam.transform.rotation, Quaternion.LookRotation(ileri, Vector3.up), 1f - Mathf.Exp(-Time.deltaTime * 10f));
        }
    }

    void OnGUI()
    {
        if (!basladi) return;
        if (stil == null)
        {
            stil = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(Screen.height / 40f), fontStyle = FontStyle.Bold };
            stil.normal.textColor = new Color(0.93f, 0.93f, 0.9f);
            kucuk = new GUIStyle(stil) { fontSize = Mathf.RoundToInt(Screen.height / 62f), fontStyle = FontStyle.Normal };
        }
        float w = Screen.width, h = Screen.height;
        string Noktalar(int t) { var dizi = t == 0 ? takim0 : takim1; int top = dizi.Length, yas = Yasayan(t); return new string('■', yas) + new string('□', Mathf.Max(0, top - yas)); }
        var golge = new Color(0, 0, 0, 0.55f);
        GUI.color = golge; GUI.DrawTexture(new Rect(w * 0.31f, h * 0.012f, w * 0.38f, h * 0.06f), Texture2D.whiteTexture); GUI.color = Color.white;
        GUI.Label(new Rect(w * 0.31f, h * 0.012f, w * 0.38f, h * 0.035f), $"{AD[0]}  {Noktalar(0)}   {skor0} : {skor1}   {Noktalar(1)}  {AD[1]}", kucuk);
        GUI.Label(new Rect(w * 0.31f, h * 0.042f, w * 0.38f, h * 0.03f), $"RAUNT {raunt}  ·  İLK {HEDEF} RAUNDU ALAN KAZANIR", kucuk);
        if (izlenen) GUI.Label(new Rect(0, h * 0.86f, w, h * 0.05f), $"İZLENİYOR: {izlenen.ad}   (sol tık: sonraki)", kucuk);
        if (sonT > 0) { GUI.color = new Color(1, 1, 1, Mathf.Clamp01(sonT)); GUI.Label(new Rect(0, h * 0.30f, w, h * 0.14f), son, stil); GUI.color = Color.white; }
    }
}
