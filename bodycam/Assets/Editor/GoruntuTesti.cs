using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using System.IO;

// Ekran kartı olmayan makinede HDRP'nin görüntü üretebildiğini doğrular.
public static class GoruntuTesti
{
    public static void Calistir()
    {
        ShaderUtil.allowAsyncCompilation = false;                    // gölgelendiriciler hemen derlensin
        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var zemin = GameObject.CreatePrimitive(PrimitiveType.Plane); zemin.transform.localScale = Vector3.one * 2;
        var kup = GameObject.CreatePrimitive(PrimitiveType.Cube); kup.transform.position = new Vector3(0, 0.5f, 0); kup.transform.rotation = Quaternion.Euler(0, 30, 0);
        var kure = GameObject.CreatePrimitive(PrimitiveType.Sphere); kure.transform.position = new Vector3(1.5f, 0.5f, 0.5f);
        var isik = Object.FindFirstObjectByType<Light>();
        isik.transform.rotation = Quaternion.Euler(40, -30, 0);
        var hd = isik.GetComponent<HDAdditionalLightData>() ?? isik.gameObject.AddComponent<HDAdditionalLightData>();
        isik.intensity = 100000f;                                     // gün ışığı (lüks)
        // sabit pozlama + fiziksel gökyüzü
        var hacim = new GameObject("Hacim").AddComponent<Volume>(); hacim.isGlobal = true;
        var profil = ScriptableObject.CreateInstance<VolumeProfile>(); hacim.sharedProfile = profil;
        var poz = profil.Add<Exposure>(true); poz.mode.Override(ExposureMode.Fixed); poz.fixedExposure.Override(13.5f);
        var gok = profil.Add<VisualEnvironment>(true); gok.skyType.Override((int)SkyType.PhysicallyBased);
        profil.Add<PhysicallyBasedSky>(true);
        var kam = Camera.main;
        kam.transform.position = new Vector3(0, 1.6f, -4); kam.transform.LookAt(new Vector3(0, 0.5f, 0));
        var rt = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32);
        kam.targetTexture = rt;
        for (int i = 0; i < 24; i++) kam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
        var yol = Path.GetFullPath("Logs/goruntu_testi.png");
        File.WriteAllBytes(yol, tex.EncodeToPNG());
        Debug.Log("GORUNTU_TESTI yazildi " + yol + " orta piksel " + tex.GetPixel(480, 200) + " cihaz " + SystemInfo.graphicsDeviceType);
    }
}
