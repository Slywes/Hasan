using System.Collections;
using System.IO;
using UnityEngine;

// Görsel doğrulama (yalnız editör testi: PlayerPrefs "vitrin"=1): yeni özelliklerin kamera görüntüleri Logs/vitrin/*.png.
// Bölge işareti, kapı (kapalı / aralık / tekmelenmiş), rehine, kurulu bomba, sis, flaş, patlama, aşağı bakınca kendi gövden,
// vücut kamerası efektleri (hafif / gerçekçi), ana menü ve ayarlar.
public class Vitrin : MonoBehaviour
{
    const string KL = "Logs/vitrin";
    void Awake() { if (PlayerPrefs.GetInt("vitrin", 0) != 1) { enabled = false; return; } PlayerPrefs.DeleteKey("vitrin"); PlayerPrefs.Save(); StartCoroutine(Calis()); }

    Camera Kam => Camera.main;
    void Cek(string ad, int w = 1280, int h = 720)
    {
        var k = Kam; if (!k) return;
        Directory.CreateDirectory(KL);
        var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
        var eski = k.targetTexture; k.targetTexture = rt; k.Render(); k.targetTexture = eski;
        var on = RenderTexture.active; RenderTexture.active = rt;
        var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
        RenderTexture.active = on; RenderTexture.ReleaseTemporary(rt);
        File.WriteAllBytes(Path.Combine(KL, ad + ".png"), t.EncodeToPNG()); Destroy(t);
        Debug.Log("VITRIN " + ad);
    }

    void Konum(Vector3 p, Vector3 bak)
    {
        var o = OyuncuHedef.Ornek; if (!o) return;
        var cc = o.GetComponent<CharacterController>(); if (cc) cc.enabled = false;
        var y = bak - p; y.y = 0; o.transform.SetPositionAndRotation(p, Quaternion.LookRotation(y.sqrMagnitude > 0.01f ? y : Vector3.forward));
        if (cc) cc.enabled = true;
        var k = o.GetComponent<BodycamKontrol>(); if (k) { var g = (bak - (p + Vector3.up * 1.6f)); k.Egim = -Mathf.Atan2(g.y, new Vector2(g.x, g.z).magnitude) * Mathf.Rad2Deg; }
    }

    IEnumerator Bekle(float s) { float t = 0; while (t < s) { t += Time.unscaledDeltaTime; yield return null; } }

    IEnumerator Calis()
    {
        yield return null; yield return null;
        var menu = FindFirstObjectByType<OyunMenu>();
        if (menu) menu.SendMessage("VitrinPanel", -1, SendMessageOptions.DontRequireReceiver);
        var mac = TakimMaci.Ornek;
        // 2) bomba bölgesi işareti
        if (mac && mac.bombaBolge.Length > 0)
        {
            var b = mac.bombaBolge[0];
            Konum(b + new Vector3(-3.2f, 0, -2.2f), b); yield return Bekle(4f); Cek("05_bolge_A");
            if (mac.bombaBolge.Length > 1) { var b2 = mac.bombaBolge[1]; Konum(b2 + new Vector3(-3.5f, 0, 1.5f), b2); yield return Bekle(0.6f); Cek("06_bolge_B"); }
        }
        // 3) kapı: kapalı, yavaşça aralık, tekmelenmiş
        var kapi = FindFirstObjectByType<Kapi>();
        if (kapi)
        {
            var merkez = kapi.transform.position + kapi.transform.right * kapi.genislik * 0.5f + Vector3.up * 1f;
            var p = merkez - kapi.transform.forward * 2.4f; p.y = kapi.transform.position.y;
            Konum(p, merkez); yield return Bekle(0.5f); Cek("07_kapi_kapali");
            kapi.Ac(p, 28f, 60f); yield return Bekle(0.8f); Cek("08_kapi_aralik");
            kapi.Kapat(400f); yield return Bekle(0.4f);
            kapi.Tekme(OyuncuHedef.Ornek.transform); yield return Bekle(0.15f); Cek("09_kapi_tekme");
        }
        // 4) rehine
        if (mac && mac.rehineSablon && mac.rehineNokta.Length > 0)
        {
            var rp = mac.rehineNokta[0];
            var g = Instantiate(mac.rehineSablon, rp, Quaternion.Euler(0, 200, 0)); g.SetActive(true);
            Konum(rp + new Vector3(1.6f, 0, -2.2f), rp + Vector3.up * 0.7f); yield return Bekle(1.0f); Cek("10_rehine");
            Destroy(g);
        }
        // 5) kurulu bomba (LED yanıp söner)
        if (mac && mac.bomba && mac.bombaBolge.Length > 0)
        {
            var b = mac.bombaBolge[0]; mac.bomba.gameObject.SetActive(true);
            mac.bomba.Kur(b, 0, "VITRIN"); Konum(b + new Vector3(-1.1f, 0, -1.0f), b);
            yield return Bekle(0.15f); Cek("11_bomba_kurulu");
            mac.bomba.gameObject.SetActive(false);
        }
        // 6) sis, flaş, el bombası (oyuncunun önünde)
        var o = OyuncuHedef.Ornek;
        if (o && mac && mac.dogma0.Length > 0)
        {
            var d = mac.dogma0[0]; var ileri = new Vector3(1, 0, 0);
            Konum(d, d + ileri * 6f);
            Firlatma.Olustur(Firlatma.Tur.Sis, d + ileri * 6f + Vector3.up * 0.3f, Vector3.zero, 1.4f, 1, "VITRIN"); yield return Bekle(3.5f); Cek("12_sis");
            yield return Bekle(16f);
            Firlatma.Olustur(Firlatma.Tur.ElBombasi, d + ileri * 9f + Vector3.up * 0.2f, Vector3.zero, 2.95f, 1, "VITRIN"); yield return Bekle(0.12f); Cek("13_el_bombasi");
            yield return Bekle(3f);
            if (o.GetComponent<OyuncuCan>()) o.GetComponent<OyuncuCan>().YenidenDog(5f);
        }
        // 7) aşağı bakınca kendi gövden (yürürken)
        if (o)
        {
            var k = o.GetComponent<BodycamKontrol>();
            if (k) { k.Egim = 62f; yield return Bekle(0.5f); Cek("14_govde_asagi"); k.Egim = 35f; yield return Bekle(0.3f); Cek("15_govde_yarim"); k.Egim = 0; }
        }
        // 8) vücut kamerası efektleri
        if (mac && mac.dogma0.Length > 0)
        {
            var d = mac.dogma0[0]; Konum(d, d + new Vector3(8, 0, 0));
            KameraAyar.Hazir = 1; KameraAyar.Uygula(); yield return Bekle(0.4f); Cek("16_kamera_hafif");
            KameraAyar.Hazir = 2; KameraAyar.Uygula(); yield return Bekle(0.4f); Cek("17_kamera_gercekci");
            KameraAyar.Hazir = 0; KameraAyar.Uygula();
        }
        // menü kareleri en sonda (tuval kameraya bağlanınca otomatik pozlama bozuluyordu)
        // 1) ana menü (tuval kameraya bağlanıp çizilir)
        if (menu) menu.SendMessage("VitrinPanel", 0, SendMessageOptions.DontRequireReceiver);
        var tuval = menu ? menu.GetComponentInChildren<Canvas>(true) : null;
        if (tuval) { tuval.renderMode = RenderMode.ScreenSpaceCamera; tuval.worldCamera = Kam; tuval.planeDistance = 0.4f; yield return Bekle(0.3f); Cek("01_ana_menu"); }
        if (menu) menu.SendMessage("VitrinPanel", 1, SendMessageOptions.DontRequireReceiver);
        yield return Bekle(0.2f); Cek("02_mac_kur");
        if (menu) menu.SendMessage("VitrinPanel", 2, SendMessageOptions.DontRequireReceiver);
        yield return Bekle(0.2f); Cek("03_ayarlar_goruntu");
        if (menu) menu.SendMessage("VitrinPanel", 3, SendMessageOptions.DontRequireReceiver);
        yield return Bekle(0.2f); Cek("04_ayarlar_kamera");
        if (tuval) tuval.renderMode = RenderMode.ScreenSpaceOverlay;
        if (menu) menu.SendMessage("VitrinPanel", -1, SendMessageOptions.DontRequireReceiver);
        Debug.Log("VITRIN bitti");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.Exit(0);
#endif
    }
}
