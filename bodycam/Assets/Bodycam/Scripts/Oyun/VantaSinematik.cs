using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;

/// <summary>
/// VANTA motor içi sinematik: çekim listesi (her çekim başlangıç → bitiş kamera pozu, yumuşak hareket), çekimler arası kesme ya da
/// siyaha geçiş, ekranda başlık / alt yazı. Bitince ya başka sahneyi yükler (dış → iç) ya da kontrolü oyuncuya verir.
/// Boşluk / Enter / Esc ile geçilir. <see cref="Poz"/> zamanı verilen kamera pozunu döndürür (editörde video kaydı için).
/// </summary>
public class VantaSinematik : MonoBehaviour
{
    [Serializable] public class Cekim
    {
        public string ad; public float sure = 5f;
        public Vector3 bas, basBakis, son, sonBakis; public float fov = 40f;
        public string baslik, alt;   // bu çekim boyunca ekranda
        public bool siyahGecis = true;   // çekim başında kısa siyah açılış
        public Transform takip;           // doluysa bakış noktaları (basBakis/sonBakis) bu nesneye göre ofsettir
        public bool kameraTakip;          // takip doluysa kamera konumu da ofset olur (yanında yürüyen kamera)
    }
    public Cekim[] cekimler = new Cekim[0];
    public bool otomatikBasla = true;
    public string sonrakiSahne = "";        // boşsa oyuncuya kontrol verilir
    public GameObject oyuncu;                // kontrol verilecek oyuncu (kamerası sinematik boyunca kapalı)
    public Camera kamera;
    public VantaVideoSinematik sonrakiVideo;  // varsa bittikten sonra oynatılır (Blender CGI), ardından kontrol oyuncuda
    public VantaVideoSinematik oncekiVideo;   // varsa motor içi çekimlerden önce oynatılır (açılış sinematiği); oturum başına bir kez
    static bool oncekiOynadi;

    public float Toplam { get { float s = 0; foreach (var c in cekimler) s += c.sure; return s; } }
    public bool Oynuyor { get; private set; }
    float t; GUIStyle bs, als;

    void Start()
    {
        if (!otomatikBasla || !Application.isPlaying) return;
        if (oncekiVideo && !oncekiOynadi) { oncekiOynadi = true; BodycamKontrol.Duraklatildi = true; oncekiVideo.Oynat(Oynat); return; }
        Oynat();
    }

    public void Oynat()
    {
        t = 0; Oynuyor = true;
        if (!kamera)
        {
            var g = new GameObject("SinematikKamera"); g.transform.SetParent(transform, false);
            kamera = g.AddComponent<Camera>(); kamera.nearClipPlane = 0.1f; kamera.farClipPlane = 3000f; kamera.depth = 50;
            var hd = g.AddComponent<HDAdditionalCameraData>(); hd.antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;
        }
        kamera.enabled = true;
        if (oyuncu) foreach (var c in oyuncu.GetComponentsInChildren<Camera>(true)) if (c != kamera) c.enabled = false;
        BodycamKontrol.Duraklatildi = true;
        Uygula();
    }

    void Update()
    {
        if (!Oynuyor) return;
        t += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        var k = Keyboard.current;
        if (t > 0.5f && k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame)) t = Toplam;
        if (t >= Toplam) { Bitir(); return; }
        Uygula();
    }

    void Uygula() { Hareketler(t); var (p, r, f, _, _, _) = Poz(t); kamera.transform.SetPositionAndRotation(p, r); kamera.fieldOfView = f; }

    ISinematikZaman[] hareketler;
    /// <summary>Sahnedeki zamana bağlı hareketleri (araç, kepenk, ekip) t anına getirir. Editörde kare kare kayıtta da çağrılır.</summary>
    public void Hareketler(float zaman)
    {
        hareketler ??= System.Linq.Enumerable.ToArray(System.Linq.Enumerable.OfType<ISinematikZaman>(FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)));
        foreach (var h in hareketler) h.Uygula(zaman);
    }

    /// <summary>t anındaki kamera konumu, yönü, görüş açısı, siyah örtü (0–1), başlık ve alt yazı.</summary>
    public (Vector3, Quaternion, float, float, string, string) Poz(float zaman)
    {
        float bas = 0;
        foreach (var c in cekimler)
        {
            if (zaman < bas + c.sure || c == cekimler[cekimler.Length - 1])
            {
                float u = Mathf.Clamp01((zaman - bas) / c.sure), e = u * u * (3 - 2 * u);   // yumuşak başla/dur
                var p = Vector3.Lerp(c.bas, c.son, e); var h = Vector3.Lerp(c.basBakis, c.sonBakis, e);
                if (c.takip) { h += c.takip.position; if (c.kameraTakip) p += c.takip.position; }
                float siyah = 0;
                float yerel = zaman - bas;
                if (c.siyahGecis && yerel < 0.6f) siyah = 1 - yerel / 0.6f;
                if (c == cekimler[cekimler.Length - 1] && c.sure - yerel < 1.2f) siyah = Mathf.Max(siyah, 1 - (c.sure - yerel) / 1.2f);
                if (c == cekimler[0] && yerel < 1.5f) siyah = Mathf.Max(siyah, 1 - yerel / 1.5f);
                return (p, Quaternion.LookRotation(h - p), c.fov, siyah, c.baslik, c.alt);
            }
            bas += c.sure;
        }
        return (Vector3.zero, Quaternion.identity, 40, 1, null, null);
    }

    void Bitir()
    {
        Oynuyor = false;
        if (hareketler != null) foreach (var h in hareketler) h.Bitti();
        if (!string.IsNullOrEmpty(sonrakiSahne)) { SceneManager.LoadScene(sonrakiSahne); return; }
        if (sonrakiVideo) { var v = sonrakiVideo; sonrakiVideo = null; v.Oynat(KontrolVer); return; }   // CGI sinematik, sonra kontrol
        KontrolVer();
    }

    void KontrolVer()
    {
        if (kamera) kamera.enabled = false;
        if (oyuncu) foreach (var c in oyuncu.GetComponentsInChildren<Camera>(true)) c.enabled = true;
        BodycamKontrol.Duraklatildi = false;
    }

    void OnGUI()
    {
        if (!Oynuyor) return;
        var (_, _, _, siyah, baslik, alt) = Poz(t);
        if (siyah > 0.001f) { GUI.color = new Color(0, 0, 0, siyah); GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); GUI.color = Color.white; }
        // sinema şeritleri
        float bant = Screen.height * 0.1f; GUI.color = Color.black;
        GUI.DrawTexture(new Rect(0, 0, Screen.width, bant), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(0, Screen.height - bant, Screen.width, bant), Texture2D.whiteTexture); GUI.color = Color.white;
        if (string.IsNullOrEmpty(baslik) && string.IsNullOrEmpty(alt)) return;
        bs ??= new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(Screen.height * 0.055f), alignment = TextAnchor.LowerLeft, fontStyle = FontStyle.Bold };
        als ??= new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(Screen.height * 0.022f), alignment = TextAnchor.UpperLeft };
        bs.normal.textColor = new Color(0.93f, 0.86f, 0.7f); als.normal.textColor = new Color(0.85f, 0.85f, 0.85f);
        float x = Screen.width * 0.06f, y = Screen.height - bant - Screen.height * 0.2f;
        if (!string.IsNullOrEmpty(baslik)) GUI.Label(new Rect(x, y, Screen.width, Screen.height * 0.1f), baslik, bs);
        if (!string.IsNullOrEmpty(alt)) GUI.Label(new Rect(x, y + Screen.height * 0.1f, Screen.width, Screen.height * 0.05f), alt, als);
    }
}
