using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Video;

/// <summary>
/// VANTA CGI sinematik oynatıcı: Blender Cycles ile hazırlanmış MP4'ü (StreamingAssets/Sinematik/) tam ekran oynatır.
/// Video Unity'ye içe aktarılmaz (dönüştürme yok); VideoPlayer URL ile okur ve RenderTexture'ı ekrana çizer.
/// Boşluk / Enter / Esc ile geçilir. Bitince <see cref="Oynat(Action)"/>'a verilen geri çağrı çalışır.
/// </summary>
public class VantaVideoSinematik : MonoBehaviour
{
    public string dosya = "Sinematik/brifing_1_1.mp4";   // StreamingAssets altına göre
    public bool Oynuyor { get; private set; }
    /// <summary>İçerik uyarısında "SAHNEYİ KARART" seçildi: görüntü gizlenir, ses sürer.</summary>
    public bool karart;
    VideoPlayer vp; RenderTexture rt; Action bitince; float t; bool hazir;
    readonly System.Collections.Generic.List<Camera> kapali = new System.Collections.Generic.List<Camera>();

    public static bool Var(string dosya) => File.Exists(Path.Combine(Application.streamingAssetsPath, dosya));

    public void Oynat(Action bitinceCagri)
    {
        bitince = bitinceCagri;
        if (!Var(dosya)) { Debug.LogWarning("[VANTA] sinematik video yok: " + dosya); Bitir(); return; }
        rt = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "SinematikVideo", filterMode = FilterMode.Bilinear };
        vp = gameObject.AddComponent<VideoPlayer>();
        vp.source = VideoSource.Url; vp.url = Path.Combine(Application.streamingAssetsPath, dosya);
        vp.renderMode = VideoRenderMode.RenderTexture; vp.targetTexture = rt; vp.isLooping = false; vp.playOnAwake = false;
        vp.audioOutputMode = VideoAudioOutputMode.AudioSource;
        var src = gameObject.AddComponent<AudioSource>(); src.spatialBlend = 0; vp.SetTargetAudioSource(0, src);
        vp.prepareCompleted += p => { hazir = true; p.Play(); };
        vp.loopPointReached += _ => Bitir();
        vp.errorReceived += (_, m) => { Debug.LogWarning("[VANTA] video hatası: " + m); Bitir(); };
        vp.Prepare();
        Oynuyor = true; t = 0; BodycamKontrol.Duraklatildi = true;
        // video oynarken arkadaki 3B sahne çizilmesin: ekran kartı videoya kalsın (oyuncu testi: açılış "144p gibi", takılarak oynuyordu)
        kapali.Clear(); foreach (var c in Camera.allCameras) if (c.enabled) { c.enabled = false; kapali.Add(c); }
    }

    void Update()
    {
        if (!Oynuyor) return;
        t += Time.unscaledDeltaTime;
        var k = Keyboard.current;
        if (t > 0.6f && k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame)) Bitir();
    }

    void Bitir()
    {
        if (!Oynuyor && bitince == null) return;
        Oynuyor = false;
        if (vp) { vp.Stop(); Destroy(vp); }
        if (rt) { rt.Release(); Destroy(rt); }
        foreach (var k in kapali) if (k) k.enabled = true; kapali.Clear();
        var c = bitince; bitince = null; c?.Invoke();
    }

    void OnGUI()
    {
        if (!Oynuyor) return;
        GUI.depth = -100;
        GUI.color = Color.black; GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); GUI.color = Color.white;
        if (hazir && rt && !karart) GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), rt, ScaleMode.ScaleToFit);
        if (karart) VantaEkran.Metin(VantaEkran.R(0, 1080 - 90, 1920, 30), Dil.D("Sahne karartıldı  ·  yalnızca ses", "Scene blacked out  ·  audio only"), VantaEkran.Yazi.Orta, 15, VantaEkran.KOYU, TextAnchor.UpperCenter);
    }
}
