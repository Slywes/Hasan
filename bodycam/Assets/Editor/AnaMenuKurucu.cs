using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

/// <summary>
/// VANTA ana menü sahnesini kurar (Assets/Vanta/Scenes/AnaMenu.unity) ve Build Settings'te ilk sıraya koyar:
/// oyun açılınca intro/uyarılar (VantaAcilis) → ana menü (VantaAnaMenu). Oyun içi "Ana menüye dön" sahne 0'ı yükler.
/// Çalıştırma: Araclar/unity_calistir.sh AnaMenuKurucu.Kur
/// </summary>
public static class AnaMenuKurucu
{
    public const string SAHNE = "Assets/Vanta/Scenes/AnaMenu.unity";

    [MenuItem("VANTA/Ana Menü Sahnesini Kur")]
    public static void Kur()
    {
        var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var kg = new GameObject("Kamera"); var kam = kg.AddComponent<Camera>(); kg.tag = "MainCamera";
        kam.clearFlags = CameraClearFlags.SolidColor; kam.backgroundColor = Color.black; kam.cullingMask = 0;   // sahnede çizilecek bir şey yok: menü OnGUI
        var hd = kg.AddComponent<HDAdditionalCameraData>(); hd.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color; hd.backgroundColorHDR = Color.black;
        kg.AddComponent<AudioListener>();
        new GameObject("VantaAnaMenu").AddComponent<VantaAnaMenu>();
        EditorSceneManager.SaveScene(s, SAHNE);

        var liste = EditorBuildSettings.scenes.Where(x => x.path != SAHNE).ToList();
        liste.Insert(0, new EditorBuildSettingsScene(SAHNE, true));
        EditorBuildSettings.scenes = liste.ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("ANAMENU TAMAM: " + string.Join(", ", EditorBuildSettings.scenes.Select(x => System.IO.Path.GetFileNameWithoutExtension(x.path))));
    }
}
