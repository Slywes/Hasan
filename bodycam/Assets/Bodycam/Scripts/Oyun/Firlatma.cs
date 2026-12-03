using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.HighDefinition;

// Fırlatılabilirler (oyuncu): flaş, sis, el bombası.
//   G basılı: pim çekilir (el bombasında fünye o an başlar: "pişirme"), G bırakınca fırlatır. Sağ tık basılıyken bırakırsan alttan, kısa yuvarlar.
//   H: tür değiştir. Raunt kiplerinde satın alınır (flaş en çok 2, sis 1, el bombası 1); takım ölüm maçında her doğuşta birer tane.
public class Firlatma : MonoBehaviour
{
    public static Firlatma Ornek;
    public enum Tur { Flas, Sis, ElBombasi }
    public static readonly string[] AD = { "FLAŞ", "SİS", "EL BOMBASI" };
    static readonly int[] EN_COK = { 2, 1, 1 };
    public GameObject[] sablonlar = new GameObject[3];      // editörde kurulan modeller (kapalı)
    public int[] adet = new int[3];
    public int secili;

    bool hazir; float pimT; Tur hazirTur; float korT, korSure, korGuc; Texture2D beyaz;
    BodycamKontrol kontrol; OyuncuHedef oh; GUIStyle stil;

    void Awake() { Ornek = this; kontrol = GetComponent<BodycamKontrol>(); oh = GetComponent<OyuncuHedef>(); }

    public bool Alabilir(Tur t) => adet[(int)t] < EN_COK[(int)t];
    public void Ekle(Tur t) { adet[(int)t] = Mathf.Min(EN_COK[(int)t], adet[(int)t] + 1); if (adet[secili] == 0) secili = (int)t; }
    public void Sifirla() { for (int i = 0; i < adet.Length; i++) adet[i] = 0; hazir = false; }
    public void BirerTane() { for (int i = 0; i < adet.Length; i++) adet[i] = 1; }

    void Update()
    {
        korT -= Time.deltaTime;
        if (OyunMenu.Acik || (oh && oh.Olu) || BodycamKontrol.Duraklatildi) { if (hazir && oh && oh.Olu) Birak(true); return; }
        var k = Keyboard.current; var m = Mouse.current; if (k == null) return;
        if (k.hKey.wasPressedThisFrame) for (int i = 1; i <= 3; i++) { int s = (secili + i) % 3; if (adet[s] > 0) { secili = s; break; } }
        if (adet[secili] <= 0) for (int s = 0; s < 3; s++) if (adet[s] > 0) { secili = s; break; }
        if (!hazir && k.gKey.wasPressedThisFrame && adet[secili] > 0 && !HazirSilah.AtesYasak)
        {
            hazir = true; hazirTur = (Tur)secili; pimT = 0;
            if (OyunSes.Ornek) OyunSes.Ornek.Cal(OyunSes.Ornek.pimCek, 0.7f);
        }
        if (hazir)
        {
            pimT += Time.deltaTime;
            if (hazirTur == Tur.ElBombasi && pimT >= 3.0f) { Birak(true); return; }   // elde patladı (fazla pişirdin)
            if (!k.gKey.isPressed && pimT > 0.25f) Firlat(m != null && m.rightButton.isPressed);
        }
    }

    void Birak(bool eldePatla)
    {
        hazir = false; adet[(int)hazirTur] = Mathf.Max(0, adet[(int)hazirTur] - 1);
        if (eldePatla) Olustur(hazirTur, transform.position + Vector3.up * 1.2f + transform.forward * 0.3f, Vector3.zero, pimT);
    }

    void Firlat(bool alttan)
    {
        var kam = Camera.main ? Camera.main.transform : transform;
        var yon = kam.forward; var p = kam.position + kam.forward * 0.35f + kam.right * 0.12f - kam.up * 0.05f;
        var hiz = alttan ? (yon * 5.5f + Vector3.up * 1.8f) : (yon * 14f + Vector3.up * 2.4f);
        var cc = GetComponent<CharacterController>(); if (cc) hiz += cc.velocity * 0.6f;
        adet[(int)hazirTur] = Mathf.Max(0, adet[(int)hazirTur] - 1); hazir = false;
        Olustur(hazirTur, p, hiz, pimT);
        if (OyunSes.Ornek) OyunSes.Ornek.Cal(OyunSes.Ornek.kasik, 0.5f);
        if (kontrol) kontrol.Sars(0.6f);
    }

    /// <summary>Fırlatılan nesneyi kurar (oyuncu ve botlar kullanır).</summary>
    public static FirlatilanNesne Olustur(Tur t, Vector3 p, Vector3 hiz, float gecenFunye, int takim = -9, string atan = null)
    {
        GameObject g;
        var s = Ornek && Ornek.sablonlar != null && (int)t < Ornek.sablonlar.Length ? Ornek.sablonlar[(int)t] : null;
        if (s) { g = Instantiate(s, p, Random.rotation); g.SetActive(true); }
        else { g = GameObject.CreatePrimitive(PrimitiveType.Capsule); g.transform.position = p; g.transform.localScale = new Vector3(0.06f, 0.06f, 0.06f); }
        foreach (var c in g.GetComponentsInChildren<Collider>()) Destroy(c);
        var kure = g.AddComponent<SphereCollider>(); kure.radius = 0.05f / Mathf.Max(0.001f, g.transform.lossyScale.x);
        kure.material = new PhysicsMaterial("bomba") { bounciness = 0.32f, dynamicFriction = 0.7f, staticFriction = 0.8f, bounceCombine = PhysicsMaterialCombine.Maximum };
        var rb = g.AddComponent<Rigidbody>(); rb.mass = 0.4f; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; rb.linearDamping = 0.05f; rb.angularDamping = 0.6f;
        rb.linearVelocity = hiz; rb.angularVelocity = Random.insideUnitSphere * 10f;
        var f = g.AddComponent<FirlatilanNesne>(); f.tur = t; f.gecen = gecenFunye;
        var oyuncu = OyuncuHedef.Ornek;
        f.takim = takim != -9 ? takim : (oyuncu ? oyuncu.takim : 0);
        f.atan = atan ?? Istatistik.OyuncuAdi;
        // atanın kendi gövdesine çarpmasın
        if (oyuncu && takim == -9) foreach (var c in oyuncu.GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(kure, c);
        return f;
    }

    /// <summary>Flaş: oyuncunun gözü. guc 0..1 (bakış açısı + mesafe), sure sn.</summary>
    public void Kor(float guc, float sure)
    {
        if (guc <= 0.02f) return;
        if (korT <= 0 || guc > korGuc * Mathf.Clamp01(korT / korSure)) { korGuc = guc; korSure = sure; korT = sure; }
        if (OyunSes.Ornek) OyunSes.Ornek.Cal(OyunSes.Ornek.kulak, 0.9f * guc);
        Sagirlik(sure * guc);
    }

    // kulak çınlarken dünya sesleri boğulur
    AudioLowPassFilter sagir; float sagirT, sagirSure;
    void Sagirlik(float sure)
    {
        var d = FindFirstObjectByType<AudioListener>(); if (!d) return;
        if (!sagir) sagir = d.GetComponent<AudioLowPassFilter>() ?? d.gameObject.AddComponent<AudioLowPassFilter>();
        sagirSure = Mathf.Max(sagirSure, sure); sagirT = sagirSure;
    }
    void LateUpdate()
    {
        if (!sagir) return;
        sagirT -= Time.deltaTime;
        float u = sagirSure > 0 ? Mathf.Clamp01(sagirT / sagirSure) : 0;
        sagir.cutoffFrequency = Mathf.Lerp(22000f, 450f, u * u); sagir.enabled = u > 0.001f;
        if (u <= 0) sagirSure = 0;
    }

    void OnGUI()
    {
        float w = Screen.width, h = Screen.height;
        // flaş: beyaz perde, sonra yavaşça açılır (son yarıda hızlı)
        if (korT > 0)
        {
            float u = Mathf.Clamp01(korT / korSure), a = korGuc * Mathf.Clamp01(u * 1.6f);
            GUI.color = new Color(1, 1, 1, a); GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture); GUI.color = Color.white;
        }
        if (OyunMenu.Acik || (oh && oh.Olu) || GeceGorus.ArayuzGizli) return;   // gece görüşünde arayüz yok (realizm)
        int top = adet[0] + adet[1] + adet[2]; if (top == 0) return;
        if (stil == null) { stil = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(h / 64f), alignment = TextAnchor.MiddleRight, richText = true }; stil.normal.textColor = new Color(0.9f, 0.9f, 0.88f); }
        var parca = new List<string>();
        for (int i = 0; i < 3; i++) if (adet[i] > 0) parca.Add(i == secili ? $"<b><color=#F2A040>{AD[i]} ×{adet[i]}</color></b>" : $"{AD[i]} ×{adet[i]}");
        string pis = hazir && hazirTur == Tur.ElBombasi ? $"   <color=#FF5544>{3f - pimT:F1}</color>" : "";
        GUI.Label(new Rect(w * 0.55f, h * 0.935f, w * 0.43f, h * 0.035f), "G " + string.Join("  ·  ", parca) + pis + "   (H: değiştir)", stil);
    }
}
