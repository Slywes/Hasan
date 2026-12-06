using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.HighDefinition;

// Baskın giriş sinematiği (motor içi, ~14 sn): helikopter kamerasından evin üstünde dönen projektör → sokağa giren zırhlı araç →
// ön kapıya yaklaşan kamera ve görev başlığı. Boşluk / Enter ile geçilir. Bittiğinde verilen eylemi çağırır (BaskinGorevi.Basla).
public class GirisSinematigi : MonoBehaviour
{
    [Serializable] public struct Anahtar { public float t; public Vector3 konum, bakis; public float fov; public bool kesme; }
    public Anahtar[] anahtarlar;
    public Transform arac; public Vector3 aracBas, aracSon; public Vector2 aracZaman = new Vector2(4.2f, 9.5f);
    public Transform heli; public Vector3 heliMerkez = new Vector3(0, 24, 5); public float heliYaricap = 16f;
    public Light heliIsik; public Vector3 isikHedef = new Vector3(0, 0, 5);
    public string baslik = "SEDİR SOKAK", alt = "03:40 · ÖZEL HAREKÂT TİMİ · ARAMA VE GÖZALTI KARARI";
    public float sure = 14f;
    public bool Oynuyor { get; private set; }
    public Camera Kamera => kam;

    Camera kam, oyuncuKam; float t; bool vurguCaldi; Action bitince; GUIStyle bs, als; AudioSource ses;
    public AudioClip heliSes, motorSes;

    public void Oynat(Action son)
    {
        bitince = son; t = 0; Oynuyor = true;
        oyuncuKam = Camera.main;
        var g = new GameObject("SinematikKamera"); g.transform.SetParent(transform, false);
        kam = g.AddComponent<Camera>(); kam.nearClipPlane = 0.1f; kam.farClipPlane = 600f; kam.depth = 50;
        var hd = g.AddComponent<HDAdditionalCameraData>(); hd.antialiasing = HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        if (oyuncuKam) oyuncuKam.enabled = false;
        if (heli) heli.gameObject.SetActive(true);
        if (heliIsik) heliIsik.enabled = true;
        if (arac) arac.position = aracBas;
        var hg = Resources.Load<AudioClip>("Ortam2/heli_gecis"); if (hg) heliSes = hg;   // gerçek helikopter kaydı (CC0)
        vurguCaldi = false;
        ses = gameObject.AddComponent<AudioSource>(); ses.spatialBlend = 0; ses.loop = true; ses.volume = 0.55f;
        if (heliSes) { ses.clip = heliSes; ses.Play(); }
        if (motorSes) { var m = gameObject.AddComponent<AudioSource>(); m.clip = motorSes; m.spatialBlend = 0; m.volume = 0.35f; m.PlayDelayed(aracZaman.x); }
        BodycamKontrol.Duraklatildi = true;
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        Uygula();
    }

    void Update()
    {
        if (!Oynuyor) return;
        t += Mathf.Min(Time.unscaledDeltaTime, 0.34f);   // yükleme takılmasında (ilk kareler) sinematik atlanmasın
        var k = Keyboard.current;
        if (t > 0.5f && k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame)) t = sure;
        if (t >= sure) { Bitir(); return; }
        if (!vurguCaldi && t > sure - 4.6f) { vurguCaldi = true; Ambiyans.Vurgu("sinematik_vurgu", 0.7f); }
        Uygula();
    }

    void Uygula()
    {
        // helikopter: evin üstünde yavaş daire, projektör evi tarar
        if (heli)
        {
            float a = t * 0.22f + 1.2f;
            var p = heliMerkez + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * heliYaricap + Vector3.up * Mathf.Sin(t * 0.7f) * 0.6f;
            var ileri = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a));
            heli.SetPositionAndRotation(p, Quaternion.LookRotation(ileri) * Quaternion.Euler(6, 0, -12));
            if (heliIsik)
            {
                heliIsik.transform.position = p + Vector3.down * 1.2f;
                var hedef = isikHedef + new Vector3(Mathf.Sin(t * 0.9f) * 4f, 0, Mathf.Cos(t * 0.6f) * 4f);
                heliIsik.transform.rotation = Quaternion.LookRotation(hedef - heliIsik.transform.position);
            }
        }
        // zırhlı araç: sokağa girer, yavaşlayıp durur
        if (arac)
        {
            float u = Mathf.InverseLerp(aracZaman.x, aracZaman.y, t);
            u = 1f - (1f - u) * (1f - u);
            arac.position = Vector3.Lerp(aracBas, aracSon, u);
        }
        // kamera: anahtarlar arası yumuşak geçiş, "kesme" anahtarında sert geçiş
        if (kam && anahtarlar != null && anahtarlar.Length > 0)
        {
            int i = 0; while (i + 1 < anahtarlar.Length && anahtarlar[i + 1].t <= t) i++;
            var a0 = anahtarlar[i]; var a1 = i + 1 < anahtarlar.Length ? anahtarlar[i + 1] : a0;
            float s = a1.kesme || a1.t <= a0.t ? 0f : Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a0.t, a1.t, t));
            var poz = Vector3.Lerp(a0.konum, a1.konum, s); var bak = Vector3.Lerp(a0.bakis, a1.bakis, s);
            poz += new Vector3(Mathf.PerlinNoise(t * 0.8f, 1.3f) - 0.5f, Mathf.PerlinNoise(2.1f, t * 0.8f) - 0.5f, 0) * 0.12f;   // elde/helikopterde hafif titreme
            kam.transform.SetPositionAndRotation(poz, Quaternion.LookRotation(bak - poz));
            kam.fieldOfView = Mathf.Lerp(a0.fov > 1 ? a0.fov : 50, a1.fov > 1 ? a1.fov : 50, s);
        }
    }

    void Bitir()
    {
        Oynuyor = false;
        if (kam) Destroy(kam.gameObject);
        if (oyuncuKam) oyuncuKam.enabled = true;
        if (arac) arac.position = aracSon;
        if (heli) heli.gameObject.SetActive(false);
        if (heliIsik) heliIsik.enabled = false;
        foreach (var a in GetComponents<AudioSource>()) Destroy(a);
        var b = bitince; bitince = null; b?.Invoke();
    }

    void OnGUI()
    {
        if (!Oynuyor) return;
        float h = Mathf.Max(0, (Screen.height - Screen.width / 2.39f) * 0.5f);   // 2.39:1 sinema bandı
        GUI.color = Color.black; GUI.DrawTexture(new Rect(0, 0, Screen.width, h), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(0, Screen.height - h, Screen.width, h), Texture2D.whiteTexture);
        if (bs == null)
        {
            bs = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(Screen.height * 0.05f), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            als = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(Screen.height * 0.02f), alignment = TextAnchor.MiddleLeft };
        }
        float g = Mathf.Clamp01((t - (sure - 4.5f)) / 0.8f) * Mathf.Clamp01((sure - t) / 0.5f);
        GUI.color = new Color(1, 1, 1, g);
        GUI.Label(new Rect(Screen.width * 0.06f, Screen.height * 0.62f, Screen.width, Screen.height * 0.08f), baslik, bs);
        GUI.color = new Color(0.95f, 0.62f, 0.22f, g);
        GUI.Label(new Rect(Screen.width * 0.06f, Screen.height * 0.7f, Screen.width, Screen.height * 0.04f), alt, als);
        GUI.color = new Color(1, 1, 1, 0.5f);
        GUI.Label(new Rect(Screen.width * 0.82f, Screen.height - h * 0.75f, Screen.width * 0.2f, h * 0.5f), "BOŞLUK · GEÇ", als);
        GUI.color = Color.white;
    }
}
