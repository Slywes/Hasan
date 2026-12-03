using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Vücut kamerası kayıt bozulması (HDRP özel son işlem, tonlamadan sonra):
// düşük bit hızı bloklanması, renk alt örneklemesi (4:2:0), kamera aşırı keskinleştirmesi, bantlaşma, karanlıkta parazit.
[Serializable, VolumeComponentMenu("Post-processing/Custom/Bodycam Sıkıştırma")]
public sealed class BodycamSikistirma : CustomPostProcessVolumeComponent, IPostProcessComponent
{
    public ClampedFloatParameter yogunluk = new ClampedFloatParameter(0f, 0f, 1f);
    public ClampedFloatParameter bloklanma = new ClampedFloatParameter(0.35f, 0f, 1f);
    public ClampedFloatParameter keskinlik = new ClampedFloatParameter(0.55f, 0f, 2f);
    public ClampedFloatParameter parazit = new ClampedFloatParameter(0.35f, 0f, 1f);
    public ClampedFloatParameter renkKaymasi = new ClampedFloatParameter(0.5f, 0f, 1f);
    public ClampedFloatParameter lens = new ClampedFloatParameter(0.8f, 0f, 2f);       // balıkgözü bükülmesi
    public ClampedFloatParameter kararma = new ClampedFloatParameter(0.32f, 0f, 1f);   // köşe kararması
    public ClampedFloatParameter gece = new ClampedFloatParameter(0f, 0f, 1f);         // gece görüş gözlüğü
    public ClampedFloatParameter geceBeyaz = new ClampedFloatParameter(0f, 0f, 1f);    // beyaz fosfor
    Material mat;

    public bool IsActive() => mat != null && yogunluk.value > 0f;
    public override CustomPostProcessInjectionPoint injectionPoint => CustomPostProcessInjectionPoint.AfterPostProcess;

    public override void Setup()
    {
        var s = Shader.Find("Hidden/Bodycam/Sikistirma");
        if (s != null) mat = new Material(s);
        else Debug.LogError("HATA Bodycam sıkıştırma gölgelendiricisi bulunamadı");
    }

    public override void Render(CommandBuffer cmd, HDCamera camera, RTHandle source, RTHandle destination)
    {
        if (mat == null) return;
        mat.SetFloat("_Yogunluk", yogunluk.value); mat.SetFloat("_Blok", bloklanma.value);
        mat.SetFloat("_Keskin", keskinlik.value); mat.SetFloat("_Parazit", parazit.value); mat.SetFloat("_Renk", renkKaymasi.value); mat.SetFloat("_BodycamLens", lens.value); mat.SetFloat("_Kararma", kararma.value); mat.SetFloat("_Gece", gece.value); mat.SetFloat("_GeceBeyaz", geceBeyaz.value);
        mat.SetTexture("_MainTex", source);
        HDUtils.DrawFullScreen(cmd, mat, destination, shaderPassId: 0);
    }

    public override void Cleanup() => CoreUtils.Destroy(mat);
}
