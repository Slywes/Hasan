using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Yayınlanan bodycam görüntülerindeki yüz sansürü: ekrandaki yüz bölgesi kaba piksel mozaiğiyle örtülür.
// Lens bozulmasından ÖNCE çalışır; böylece yüz konumu düz kamera izdüşümüyle (WorldToViewportPoint) birebir eşleşir.
// Bölgeler genel gölgelendirici değişkenlerinden okunur: _BodycamSansur0/1 = (merkez u, merkez v, yarıçap u, yarıçap v).
[Serializable, VolumeComponentMenu("Post-processing/Custom/Bodycam Sansür")]
public sealed class BodycamSansur : CustomPostProcessVolumeComponent, IPostProcessComponent
{
    public ClampedFloatParameter yogunluk = new ClampedFloatParameter(0f, 0f, 1f);
    Material mat; static bool logYazildi;

    public bool IsActive() => mat != null && yogunluk.value > 0f;
    public override CustomPostProcessInjectionPoint injectionPoint => CustomPostProcessInjectionPoint.BeforePostProcess;

    public override void Setup()
    {
        var s = Shader.Find("Hidden/Bodycam/Sansur");
        if (s != null) mat = new Material(s); else Debug.LogError("HATA sansür gölgelendiricisi yok");
    }

    public override void Render(CommandBuffer cmd, HDCamera camera, RTHandle source, RTHandle destination)
    {
        if (mat == null) return;
        if (!logYazildi) { logYazildi = true; Debug.Log("SANSUR geçişi çalışıyor"); }
        mat.SetTexture("_MainTex", source);
        HDUtils.DrawFullScreen(cmd, mat, destination, shaderPassId: 0);
    }

    public override void Cleanup() => CoreUtils.Destroy(mat);

    /// <summary>Dünyadaki bir yüzü (merkez, yarıçap m) ekranda sansürle; görünmüyorsa kapat.</summary>
    public static void Ayarla(int i, Camera kam, Vector3 merkez, float yaricap, bool goster)
    {
        string ad = "_BodycamSansur" + i;
        if (!goster) { Shader.SetGlobalVector(ad, Vector4.zero); return; }
        var v = kam.WorldToViewportPoint(merkez);
        if (v.z <= 0.05f) { Shader.SetGlobalVector(ad, Vector4.zero); return; }
        var u = kam.WorldToViewportPoint(merkez + kam.transform.up * yaricap);
        float ry = Mathf.Max(Mathf.Abs(u.y - v.y), 0.006f), rx = ry / kam.aspect;   // yalnız yüz: uzakta küçülür (eski 0,024 alt sınırı uzaktaki askerin tüm gövdesini örtüyordu)
        Shader.SetGlobalVector(ad, new Vector4(v.x, v.y, rx, ry));
    }
}
