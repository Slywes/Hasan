using UnityEditor;
using UnityEngine;

/// <summary>
/// Mixamo animasyonları (Assets/Vanta/Animasyon/Mixamo): içe aktarılırken Humanoid iskelete çevrilir (Rocketbox/VANTA karakterlerine uyar),
/// döngülü olanlar (yürüme, koşu, bekleme, sürünme, kıvranma, korku...) loop, tek seferlikler (ölüm, vurulma, el bombası...) loop değil.
/// Kök hareketi: "In Place" indirildiği için kök yatay konumu sabit; dikey (çökme/yatma) animasyondan gelir.
/// </summary>
public class MixamoIthal : AssetPostprocessor
{
    const string KLASOR = "Assets/Vanta/Animasyon/Mixamo";

    static bool Dongu(string ad)
    {
        ad = ad.ToLowerInvariant();
        string[] tek = { "death", "dying", "hit", "react", "stumble", "knocked", "getting up", "standing up", "to stand", "to crouch", "standing to", "toss", "jump",
                         "reload", "stabbing", "slash", "kick", "turn 90", "picking", "attack" };
        foreach (var t in tek) if (ad.Contains(t)) return false;
        return true;
    }

    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(KLASOR)) return;
        var m = (ModelImporter)assetImporter;
        m.animationType = ModelImporterAnimationType.Human;
        m.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        m.importAnimation = true; m.materialImportMode = ModelImporterMaterialImportMode.None;
        m.importCameras = false; m.importLights = false; m.resampleCurves = true;
        m.animationCompression = ModelImporterAnimationCompression.Optimal;
    }

    void OnPreprocessAnimation()
    {
        if (!assetPath.StartsWith(KLASOR)) return;
        var m = (ModelImporter)assetImporter;
        var ad = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        var klipler = m.defaultClipAnimations;
        if (klipler == null || klipler.Length == 0) return;
        bool d = Dongu(ad);
        foreach (var k in klipler)
        {
            k.name = ad; k.loopTime = d; k.loopPose = d;
            k.lockRootRotation = true; k.keepOriginalOrientation = true;
            k.lockRootHeightY = false; k.keepOriginalPositionY = true;
            k.lockRootPositionXZ = true; k.keepOriginalPositionXZ = true;
        }
        m.clipAnimations = klipler;
    }
}
