using System;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Vücut kamerası kayıt bozulması (HDRP özel son işlem, tonlamadan sonra):
// düşük bit hızı bloklanması, renk alt örneklemesi (4:2:0), kamera aşırı keskinleştirmesi, bantlaşma, karanlıkta parazit.
// Gece görüşü (gece > 0) aynı geçişte: otomatik kazanç (küçük GPU geri beslemesi), hale, sintilasyon, tüp maskesi, fosfor kalıcılığı.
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
    public ClampedFloatParameter gece = new ClampedFloatParameter(0f, 0f, 1f);         // gece görüş tüpü: 0 kalkık, 1 gözde (iniş animasyonu)
    public ClampedFloatParameter geceFosfor = new ClampedFloatParameter(0f, 0f, 2f);    // fosfor: 0 turkuaz (varsayılan), 1 yeşil, 2 beyaz
    public ClampedFloatParameter geceBeyaz => geceFosfor;                              // eski ad (uyumluluk): fosfor seçimi
    public ClampedFloatParameter geceTup = new ClampedFloatParameter(1f, 0f, 2f);      // 1 çift tüp (binoküler), 0 tek tüp, 2 maskesiz
    public ClampedFloatParameter geceIsinma = new ClampedFloatParameter(0f, 0f, 1f);   // açılış parlaması
    public ClampedFloatParameter geceGriBeyaz = new ClampedFloatParameter(0f, 0f, 1f); // açılış gri-beyaz beyazlaması
    public ClampedFloatParameter geceSis = new ClampedFloatParameter(0f, 0f, 1f);      // toz/duman: kazanç düşer, görüntü yumuşar
    public ClampedFloatParameter geceBeyazlat = new ClampedFloatParameter(0f, 0f, 1f); // dışarıdan beyazlama (flaş, fener)
    public ClampedFloatParameter geceKalicilik = new ClampedFloatParameter(0.08f, 0f, 0.5f);   // önceki karenin karışan payı (gerçek P43/P45'te iz neredeyse yok)
    public ClampedFloatParameter geceHedef = new ClampedFloatParameter(0.3f, 0.02f, 2f);       // kazancın hedeflediği ortalama (harita çarpanıyla)
    public ClampedFloatParameter geceKazancEnAz = new ClampedFloatParameter(0.35f, 0.1f, 20f);  // aydınlık odada otomatik kısma (auto-gating): kazanç 1'in altına iner, beyaza patlamaz
    public ClampedFloatParameter geceKazancEnCok = new ClampedFloatParameter(120f, 2f, 600f);  // zifiride en çok yükseltme
    public ClampedFloatParameter geceGren = new ClampedFloatParameter(1f, 0f, 1.5f);           // gren/sintilasyon çarpanı (erişilebilirlik)
    public Vector2Parameter geceKayma = new Vector2Parameter(Vector2.zero);                    // tüp maskesinin kayması (baş hareketi gecikmesi)
    Material mat;

    public static float ZamanAdimi = -1f;   // editör vitrini: sabit kare süresi
    public static bool Sifirla;              // bir sonraki karede kazanç hemen hedefe otursun
    public static float SonKazanc = 1f, SonBeyazlama;   // GPU'dan geri okunan kazanç (oto-gating sesi için)
    RTHandle lum, parlak, halo; readonly RTHandle[] kaz = new RTHandle[2], gec = new RTHandle[2]; int ki, gi; bool temiz = true, okunuyor;

    public bool IsActive() => mat != null && yogunluk.value > 0f;
    public override CustomPostProcessInjectionPoint injectionPoint => CustomPostProcessInjectionPoint.AfterPostProcess;

    public override void Setup()
    {
        var s = Shader.Find("Hidden/Bodycam/Sikistirma");
        if (s != null) mat = new Material(s);
        else Debug.LogError("HATA Bodycam sıkıştırma gölgelendiricisi bulunamadı");
    }

    void Hazirla()
    {
        if (lum != null) return;
        lum = RTHandles.Alloc(64, 36, GraphicsFormat.R16G16B16A16_SFloat, filterMode: FilterMode.Bilinear, wrapMode: TextureWrapMode.Clamp, name: "NVG_Parlaklik");
        parlak = RTHandles.Alloc(96, 54, GraphicsFormat.R16_SFloat, filterMode: FilterMode.Bilinear, wrapMode: TextureWrapMode.Clamp, name: "NVG_ParlakNokta");
        halo = RTHandles.Alloc(96, 54, GraphicsFormat.R16G16_SFloat, filterMode: FilterMode.Bilinear, wrapMode: TextureWrapMode.Clamp, name: "NVG_Hale");
        for (int i = 0; i < 2; i++)
        {
            kaz[i] = RTHandles.Alloc(1, 1, GraphicsFormat.R16G16B16A16_SFloat, filterMode: FilterMode.Point, wrapMode: TextureWrapMode.Clamp, name: "NVG_Kazanc" + i);
            gec[i] = RTHandles.Alloc(480, 270, GraphicsFormat.R16G16B16A16_SFloat, filterMode: FilterMode.Bilinear, wrapMode: TextureWrapMode.Clamp, name: "NVG_Gecmis" + i);
        }
        temiz = true;
    }

    public override void Render(CommandBuffer cmd, HDCamera camera, RTHandle source, RTHandle destination)
    {
        if (mat == null) return;
        mat.SetFloat("_Yogunluk", yogunluk.value); mat.SetFloat("_Blok", bloklanma.value);
        mat.SetFloat("_Keskin", keskinlik.value); mat.SetFloat("_Parazit", parazit.value); mat.SetFloat("_Renk", renkKaymasi.value); mat.SetFloat("_BodycamLens", lens.value); mat.SetFloat("_Kararma", kararma.value); mat.SetFloat("_Gece", gece.value); mat.SetFloat("_GeceFosfor", geceFosfor.value);
        mat.SetTexture("_MainTex", source);
        bool nvg = gece.value > 0.001f;
        bool oyun = camera.camera.cameraType == CameraType.Game;   // sahne görünümü geri beslemeyi bozmasın
        if (nvg)
        {
            Hazirla();
            if (temiz)
            {
                for (int i = 0; i < 2; i++) { CoreUtils.SetRenderTarget(cmd, kaz[i], ClearFlag.Color, Color.clear); CoreUtils.SetRenderTarget(cmd, gec[i], ClearFlag.Color, Color.clear); }
            }
            float dt = ZamanAdimi > 0 ? ZamanAdimi : Mathf.Clamp(Time.deltaTime, 0.001f, 0.1f);
            mat.SetFloat("_GeceTup", geceTup.value); mat.SetFloat("_GeceIsinma", geceIsinma.value); mat.SetFloat("_GeceBeyazlat", geceBeyazlat.value);
            mat.SetFloat("_GeceHedef", geceHedef.value); mat.SetFloat("_GeceKazancMin", geceKazancEnAz.value); mat.SetFloat("_GeceKazancMax", geceKazancEnCok.value);
            mat.SetFloat("_GeceGren", geceGren.value); mat.SetFloat("_GeceGriBeyaz", geceGriBeyaz.value); mat.SetFloat("_GeceSis", geceSis.value); mat.SetVector("_GeceKayma", geceKayma.value);
            mat.SetFloat("_GeceDt", dt); mat.SetFloat("_GeceSifirla", (Sifirla || temiz) ? 1f : 0f);
            mat.SetFloat("_GeceKalicilik", temiz ? 0f : geceKalicilik.value);
            mat.SetTexture("_LumDoku", lum); mat.SetTexture("_ParlakDoku", parlak); mat.SetTexture("_HaloDoku", halo); mat.SetTexture("_GecmisDoku", gec[gi]);
            if (oyun || temiz)
            {
                // sıra: parlaklık (önceki kazançla) → yeni kazanç → parlak noktalar → hale → ana geçiş
                mat.SetTexture("_OncekiKazanc", kaz[ki]); mat.SetTexture("_KazancDoku", kaz[1 - ki]);
                HDUtils.DrawFullScreen(cmd, mat, lum, shaderPassId: 1);
                HDUtils.DrawFullScreen(cmd, mat, kaz[1 - ki], shaderPassId: 2);
                HDUtils.DrawFullScreen(cmd, mat, parlak, shaderPassId: 4);
                HDUtils.DrawFullScreen(cmd, mat, halo, shaderPassId: 5);
                ki = 1 - ki; Sifirla = false;
                if (oyun && !okunuyor && SystemInfo.supportsAsyncGPUReadback)
                {
                    okunuyor = true;
                    cmd.RequestAsyncReadback(kaz[ki].rt, r =>
                    {
                        okunuyor = false; if (r.hasError) return;
                        var d = r.GetData<ushort>(); if (d.Length < 2) return;
                        SonKazanc = Mathf.HalfToFloat(d[0]); SonBeyazlama = Mathf.HalfToFloat(d[1]);
                    });
                }
            }
            else mat.SetTexture("_KazancDoku", kaz[ki]);
            temiz = false;
        }
        else temiz = true;   // gözlük çıkınca: tekrar takılınca kazanç ve iz sıfırdan başlar
        HDUtils.DrawFullScreen(cmd, mat, destination, shaderPassId: 0);
        if (nvg && oyun && geceKalicilik.value > 0.001f)
        {
            mat.SetTexture("_SonKare", destination);
            HDUtils.DrawFullScreen(cmd, mat, gec[1 - gi], shaderPassId: 3);
            gi = 1 - gi;
        }
    }

    public override void Cleanup()
    {
        CoreUtils.Destroy(mat);
        lum?.Release(); lum = null; parlak?.Release(); parlak = null; halo?.Release(); halo = null;
        for (int i = 0; i < 2; i++) { kaz[i]?.Release(); kaz[i] = null; gec[i]?.Release(); gec[i] = null; }
    }
}
