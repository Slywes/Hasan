using UnityEngine;
using UnityEngine.InputSystem;

// Oyun akışı ve en sade arayüz (Bodycam gibi: HUD yok, yalnız kısa görev mesajları).
// Ayrıca: fener aç/kapa (F), çıkış (Esc), sansür takibi, görev tamam kontrolü.
public class OyunArayuz : MonoBehaviour
{
    public static OyunArayuz Ornek;
    public Light fener;
    public Camera kam;
    public SupheliYZ[] supheliler;
    string mesaj; float mesajSure; bool bitti; GUIStyle stil, golge;

    void Awake() { Ornek = this; }

    void Start()
    {
        Mesaj("GÖREV: Atölyeyi kontrol et, silahlı şüpheliyi etkisiz hale getir.\n\nWASD yürü · Shift koş · Ctrl çömel · Fare bak\nSol tık ateş · Sağ tık nişan · R şarjör · F fener · Esc çıkış", 9f);
    }

    public void Mesaj(string m, float sure) { mesaj = m; mesajSure = sure; }

    void Update()
    {
        var k = Keyboard.current;
        if (k != null)
        {
            if (k.fKey.wasPressedThisFrame && fener) fener.enabled = !fener.enabled;
            if (k.escapeKey.wasPressedThisFrame) Application.Quit();
        }
        mesajSure -= Time.deltaTime;
        if (!bitti && supheliler != null && supheliler.Length > 0)
        {
            bool silahliBitti = true;
            foreach (var s in supheliler) if (s && s.tip == SupheliYZ.Tip.Silahli && !s.Etkisiz) silahliBitti = false;
            if (silahliBitti)
            {
                bitti = true;
                Invoke(nameof(Bitir), 2.5f);
            }
        }
    }

    void Bitir()
    {
        bool kacan = false; foreach (var s in supheliler) if (s && s.Kacti) kacan = true;
        Mesaj(kacan ? "ŞÜPHELİ ETKİSİZ · BİR ŞÜPHELİ KAÇTI\nGörev tamamlandı (kısmen)" : "ŞÜPHELİLER ETKİSİZ\nGörev tamamlandı", 12f);
        if (OyunSes.Ornek) { OyunSes.Ornek.Cal(OyunSes.Ornek.telsizAtes, 0.7f); OyunSes.Ornek.Invoke("MerkezCevap", 4.2f); }
    }

    void LateUpdate()
    {
        // yüz sansürü: sahnedeki şüphelilerin yüzleri
        if (!kam || supheliler == null) return;
        for (int i = 0; i < 2; i++)
        {
            var yz = i < supheliler.Length ? supheliler[i] : null;
            if (!yz || !yz.gameObject.activeInHierarchy) { BodycamSansur.Ayarla(i, kam, Vector3.zero, 0, false); continue; }
            var sup = yz.GetComponent<Supheli>();
            var yuz = sup.Kafa.position + Vector3.up * 0.06f;
            bool gor = !Physics.Linecast(kam.transform.position, yuz, out var h) || h.collider.transform.IsChildOf(sup.transform) || (sup.tabanca && h.collider.transform.IsChildOf(sup.tabanca));
            BodycamSansur.Ayarla(i, kam, yuz, 0.16f, gor);
        }
    }

    void OnGUI()
    {
        if (mesajSure <= 0 || string.IsNullOrEmpty(mesaj)) return;
        if (stil == null)
        {
            stil = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerCenter, fontSize = Mathf.RoundToInt(Screen.height / 42f), wordWrap = true };
            stil.normal.textColor = new Color(0.92f, 0.92f, 0.9f);
            golge = new GUIStyle(stil); golge.normal.textColor = new Color(0, 0, 0, 0.8f);
        }
        float a = Mathf.Clamp01(mesajSure); var r = new Rect(Screen.width * 0.1f, Screen.height * 0.55f, Screen.width * 0.8f, Screen.height * 0.38f);
        var eski = GUI.color; GUI.color = new Color(1, 1, 1, a);
        GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), mesaj, golge); GUI.Label(r, mesaj, stil);
        GUI.color = eski;
    }
}
