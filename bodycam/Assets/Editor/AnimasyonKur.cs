using System.Linq;
using UnityEngine;
using UnityEditor;

// Quaternius UAL (CC0) animasyonlarını humanoid olarak içe aktarır; Rocketbox şüpheliyi humanoid yapar (retarget).
public static class AnimasyonKur
{
    public const string UAL = "Assets/Bodycam/Hazir/Quaternius/UAL.fbx";
    public const string SUP = "Assets/Bodycam/Hazir/Rocketbox/Male_Adult_07/Male_Adult_07.fbx";

    public static void Humanoid(string yol, bool animasyon)
    {
        var mi = (ModelImporter)AssetImporter.GetAtPath(yol);
        bool degisti = false;
        if (mi.animationType != ModelImporterAnimationType.Human) { mi.animationType = ModelImporterAnimationType.Human; mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; degisti = true; }
        if (mi.materialImportMode != ModelImporterMaterialImportMode.None) { mi.materialImportMode = ModelImporterMaterialImportMode.None; degisti = true; }
        if (animasyon && mi.importAnimation && (mi.clipAnimations.Length == 0 || mi.clipAnimations[0].keepOriginalOrientation))
        {
            var kl = mi.defaultClipAnimations;
            foreach (var k in kl)
            {
                k.name = k.name.Replace("Rig|Rig|", "").Replace("Rig|", "");
                k.loopTime = k.name.EndsWith("_Loop");
                k.lockRootRotation = true; k.lockRootHeightY = true; k.lockRootPositionXZ = true;
                k.keepOriginalOrientation = false;   // kök dönüşü gövde yönelimine göre (yürüme/koşu kliplerinde ileri = karakterin önü) k.keepOriginalPositionY = true; k.keepOriginalPositionXZ = true;
            }
            mi.clipAnimations = kl; degisti = true;
        }
        if (!animasyon) mi.importAnimation = false;
        if (degisti) mi.SaveAndReimport();
    }

    public static void Hazirla()
    {
        Humanoid(UAL, true);
        Humanoid(SUP, false);
    }

    public static AnimationClip Klip(string ad) =>
        AssetDatabase.LoadAllAssetsAtPath(UAL).OfType<AnimationClip>().FirstOrDefault(c => c.name == ad);

    public static void Test()
    {
        Hazirla();
        foreach (var y in new[] { UAL, SUP })
        {
            var av = AssetDatabase.LoadAllAssetsAtPath(y).OfType<Avatar>().FirstOrDefault();
            Debug.Log($"ANIM avatar {y}: {(av ? $"gecerli={av.isValid} insan={av.isHuman}" : "yok")}");
        }
        Debug.Log("ANIM klipler: " + string.Join(", ", AssetDatabase.LoadAllAssetsAtPath(UAL).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).Select(c => $"{c.name}({c.length:F2}s)")));
        Debug.Log("TAMAM animasyon test");
    }
}
