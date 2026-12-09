using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using T = IstanbulGolgeleri.EditorTools.TestMapBuilder;

namespace IstanbulGolgeleri.EditorTools
{
    /// <summary>
    /// v1.6 sahneleri: "Ana Menü" (Galata gecesi dioraması) ve "Sığınak" (Nuri Baba'nın kahvehanesi, arka oda).
    /// Ana menü derleme listesinde ilk sahnedir: oyun oradan açılır.
    /// </summary>
    public static class MenuBuilders
    {
        const string MenuPath = T.Root + "/Scenes/AnaMenu.unity";
        const string SiginakPath = T.Root + "/Scenes/Siginak.unity";

        static Transform Figure(Transform parent, string name, string actor, Vector3 pos, float yaw, Color clothes, Mannequin.Preset preset, string pose)
        {
            var root = new GameObject(name).transform; root.SetParent(parent); root.position = pos; root.rotation = Quaternion.Euler(0f, yaw, 0f);
            var m = T.Body(root, "Govde", clothes, preset).GetComponent<Mannequin>();
            m.actorName = actor; m.fixedPose = pose;
            return root;
        }

        static GameObject NoCol(GameObject g) { var c = g.GetComponent<Collider>(); if (c != null) Object.DestroyImmediate(c); return g; }

        static Light PointLight(Transform parent, string name, Vector3 pos, Color c, float intensity, float range, bool shadows = false, bool flicker = false)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.transform.SetParent(parent, true); l.transform.position = pos;
            l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range; l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            if (flicker) { var f = l.gameObject.AddComponent<LightFlicker>(); f.baseIntensity = intensity; }
            return l;
        }

        static Camera MakeCamera(out Transform rig, float fov)
        {
            rig = new GameObject("Kamera").transform;
            var camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera"; camGo.transform.SetParent(rig, false);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.02f, 0.03f, 0.06f);
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 600f; cam.fieldOfView = fov;
            camGo.AddComponent<AudioListener>();
            return cam;
        }

        // =====================================================================
        [MenuItem("İstanbul Gölgeleri/Ana Menü Sahnesini Kur (v1.6)", priority = 0)]
        public static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            T.EnsureFolder(T.Root, "Scenes"); T.EnsureFolder(T.Root, "Materials");
            T.mats.Clear();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var moon = new GameObject("Ay Isigi").AddComponent<Light>();
            moon.type = LightType.Directional; moon.color = new Color(0.5f, 0.6f, 0.95f); moon.intensity = 0.38f;
            moon.shadows = LightShadows.Soft; moon.transform.rotation = Quaternion.Euler(28f, 200f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.16f, 0.19f, 0.3f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = new Color(0.06f, 0.08f, 0.14f); RenderSettings.fogDensity = 0.012f;

            Transform w = new GameObject("Diorama").transform;
            Color stone = new Color(0.6f, 0.55f, 0.48f), stone2 = new Color(0.5f, 0.45f, 0.4f), roof = new Color(0.45f, 0.22f, 0.16f);

            // Çatı terası: üç karakter burada
            T.Box(w, "Teras", new Vector3(0f, 8.8f, 0f), new Vector3(9f, 0.4f, 7f), "Duvar", new Color(0.42f, 0.38f, 0.34f));
            T.Box(w, "Teras_Korkuluk", new Vector3(0f, 9.45f, 3.4f), new Vector3(9f, 0.9f, 0.2f), "Duvar", stone2);
            GreyboxKit.Building(w, "Teras_Ev", new Vector3(0f, 0f, 0f), new Vector3(9f, 8.6f, 7f), stone, 0, false, false);
            // Aşağıdaki şehir: Galata yokuşu boyunca evler
            for (int r = 0; r < 3; r++) // yokuş: kademeli zemin
                NoCol(T.Box(w, "Yokus_" + r, new Vector3(0f, -6.5f + r * 4f, 18f + r * 12f), new Vector3(110f, 1f, 12f), "Arnavut", new Color(0.33f, 0.3f, 0.28f)));
            NoCol(T.Box(w, "Teras_Ev_Zemin", new Vector3(0f, -3.5f, 0f), new Vector3(30f, 7f, 14f), "Duvar", stone2));
            var rnd = new System.Random(1920);
            for (int i = 0; i < 26; i++)
            {
                float x = -40f + (i % 9) * 10f + (float)rnd.NextDouble() * 3f, z = 14f + (i / 9) * 12f + (float)rnd.NextDouble() * 4f;
                float h = 6f + (float)rnd.NextDouble() * 7f + (i / 9) * 3f;
                GreyboxKit.Building(w, "Ev_" + i, new Vector3(x, -6f + (i / 9) * 4f, z), new Vector3(7f + (float)rnd.NextDouble() * 3f, h, 7f), i % 2 == 0 ? stone : stone2, 2, true, i % 3 == 0);
            }
            // Galata Kulesi
            var tower = NoCol(GameObject.CreatePrimitive(PrimitiveType.Cylinder));
            tower.name = "Galata_Kulesi"; tower.transform.SetParent(w); tower.transform.position = new Vector3(14f, 14f, 52f); tower.transform.localScale = new Vector3(7f, 18f, 7f);
            tower.GetComponent<Renderer>().sharedMaterial = T.Mat("Kule", new Color(0.58f, 0.54f, 0.5f));
            var cone = NoCol(GameObject.CreatePrimitive(PrimitiveType.Cylinder));
            cone.name = "Kule_Kulah"; cone.transform.SetParent(tower.transform, false); cone.transform.localPosition = new Vector3(0f, 1.12f, 0f); cone.transform.localScale = new Vector3(1.15f, 0.14f, 1.15f);
            cone.GetComponent<Renderer>().sharedMaterial = T.Mat("Cati", new Color(0.28f, 0.3f, 0.34f));
            for (int i = 0; i < 8; i++) // pencere ışıkları
            {
                float a = i * 45f * Mathf.Deg2Rad;
                var win = NoCol(GameObject.CreatePrimitive(PrimitiveType.Cube));
                win.name = "Kule_Penceresi"; win.transform.SetParent(w); win.transform.position = new Vector3(14f + Mathf.Sin(a) * 3.52f, 26f, 52f + Mathf.Cos(a) * 3.52f);
                win.transform.rotation = Quaternion.Euler(0f, i * 45f, 0f); win.transform.localScale = new Vector3(0.6f, 1.2f, 0.05f);
                win.GetComponent<Renderer>().sharedMaterial = T.Mat("FenerCam", new Color(1f, 0.8f, 0.45f));
            }
            // Haliç ve savaş gemisi
            var sea = NoCol(T.Box(w, "Halic", new Vector3(0f, -8f, -60f), new Vector3(400f, 0.2f, 120f), "Su", new Color(0.05f, 0.11f, 0.2f)));
            var ship = T.Box(w, "Savas_Gemisi", new Vector3(-30f, -6.5f, -70f), new Vector3(40f, 3f, 7f), "Celik", new Color(0.2f, 0.22f, 0.26f)); NoCol(ship);
            NoCol(T.Box(w, "Gemi_Kopru", new Vector3(-26f, -3.5f, -70f), new Vector3(8f, 4f, 5f), "Celik", new Color(0.22f, 0.24f, 0.28f)));
            NoCol(T.Box(w, "Gemi_Bacasi", new Vector3(-34f, -2.5f, -70f), new Vector3(2.2f, 6f, 2.2f), "Celik", new Color(0.16f, 0.17f, 0.2f)));
            // Projektör: gemiden şehre doğru tarar
            var pivot = new GameObject("Projektor_Mafsal").transform; pivot.SetParent(w); pivot.position = new Vector3(-26f, -1f, -70f);
            pivot.rotation = Quaternion.LookRotation(new Vector3(16f, 18f, 120f));
            var spot = new GameObject("Projektor").AddComponent<Light>();
            spot.transform.SetParent(pivot, false); spot.type = LightType.Spot; spot.range = 220f; spot.spotAngle = 9f; spot.intensity = 9f;
            spot.color = new Color(0.85f, 0.92f, 1f); spot.shadows = LightShadows.Soft;
            var beam = NoCol(GameObject.CreatePrimitive(PrimitiveType.Cylinder));
            beam.name = "Projektor_Huzmesi"; beam.transform.SetParent(pivot, false);
            beam.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); beam.transform.localPosition = new Vector3(0f, 0f, 70f); beam.transform.localScale = new Vector3(3.5f, 70f, 3.5f);
            var bm = new Material(Shader.Find("Sprites/Default")) { color = new Color(0.8f, 0.88f, 1f, 0.06f) };
            AssetDatabase.CreateAsset(bm, T.Root + "/Materials/Menu_Huzme.mat");
            beam.GetComponent<Renderer>().sharedMaterial = bm;
            beam.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // Sokak fenerleri ve ev pencereleri (sıcak ışık adaları)
            Vector3[] lamps = { new Vector3(-18f, -3f, 18f), new Vector3(6f, -3f, 20f), new Vector3(24f, 1f, 30f), new Vector3(-6f, 1f, 33f), new Vector3(30f, 5f, 44f), new Vector3(-2f, 7.6f, 3f) };
            for (int i = 0; i < lamps.Length; i++)
            {
                PointLight(w, "Fener_Isigi_" + i, lamps[i], new Color(1f, 0.72f, 0.4f), i == lamps.Length - 1 ? 2.2f : 3f, i == lamps.Length - 1 ? 7f : 12f, false, true);
                var g = NoCol(GameObject.CreatePrimitive(PrimitiveType.Cube)); g.name = "Fener_Cami"; g.transform.SetParent(w);
                g.transform.position = lamps[i]; g.transform.localScale = Vector3.one * 0.3f; g.GetComponent<Renderer>().sharedMaterial = T.Mat("FenerCam", new Color(1f, 0.8f, 0.45f));
            }
            // Üç karakter: şehre bakıyorlar
            Figure(w, "Haldun_Menu", "Haldun", new Vector3(-0.6f, 9f, 2.3f), 15f, new Color(0.88f, 0.48f, 0.22f), Mannequin.Preset.Haldun, "");
            Figure(w, "Leyla_Menu", "Leyla", new Vector3(1.1f, 9f, 1.6f), -10f, new Color(0.7f, 0.42f, 0.85f), Mannequin.Preset.Leyla, "");
            Figure(w, "Hilmi_Menu", "Hilmi", new Vector3(-2.3f, 9f, 1.0f), 35f, new Color(0.25f, 0.72f, 0.66f), Mannequin.Preset.Hilmi, "");

            var cam = MakeCamera(out var rig, 32f);
            var mm = new GameObject("Ana_Menu").AddComponent<MainMenu>();
            mm.cameraRig = rig;
            mm.camFrom = new Vector3(-6.5f, 10.4f, -5.5f); mm.camTo = new Vector3(-3.5f, 10.9f, -6.8f);
            mm.lookFrom = new Vector3(2f, 10.2f, 8f); mm.lookTo = new Vector3(6f, 11f, 14f);
            mm.searchlight = pivot; mm.sweepAngle = 32f; mm.sweepSpeed = 0.035f;
            rig.position = mm.camFrom; rig.rotation = Quaternion.LookRotation(mm.lookFrom - mm.camFrom);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MenuPath);
            T.AddToBuildSettings(MenuPath);
            EditorUtility.DisplayDialog("İstanbul Gölgeleri", "Ana menü kuruldu:\n" + MenuPath + "\n\nDerleme listesinde ilk sahne. Play'e bas: Devam et · Yeni oyun · Bölüm seç · Ayarlar.\n\nSığınak sahnesini de kurmayı unutma (Chapter 1 sonu oraya gider).", "Tamam");
        }

        // =====================================================================
        [MenuItem("İstanbul Gölgeleri/Sığınak Sahnesini Kur (v1.6)", priority = 4)]
        public static void BuildSiginak()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            T.EnsureFolder(T.Root, "Scenes"); T.EnsureFolder(T.Root, "Materials");
            T.mats.Clear();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.18f, 0.15f, 0.14f);
            RenderSettings.fog = false;

            Transform w = new GameObject("Kahvehane_Arka_Oda").transform;
            Color plaster = new Color(0.62f, 0.52f, 0.4f), wood = new Color(0.33f, 0.22f, 0.14f), dark = new Color(0.22f, 0.15f, 0.1f), rug = new Color(0.5f, 0.16f, 0.12f);
            // Oda: 8 × 6 m, 3,2 m tavan. Her yüzey ayrı kutu (içeriden görünsün)
            T.Box(w, "Taban", new Vector3(0f, -0.1f, 0f), new Vector3(8f, 0.2f, 6f), "Ahsap", wood);
            T.Box(w, "Tavan", new Vector3(0f, 3.3f, 0f), new Vector3(8f, 0.2f, 6f), "Ahsap", dark);
            T.Box(w, "Duvar_Kuzey", new Vector3(0f, 1.6f, 3.1f), new Vector3(8f, 3.2f, 0.2f), "Siva", plaster);
            T.Box(w, "Duvar_Bati", new Vector3(-4.1f, 1.6f, 0f), new Vector3(0.2f, 3.2f, 6f), "Siva", plaster * 0.95f);
            T.Box(w, "Duvar_Guney", new Vector3(0f, 1.6f, -3.1f), new Vector3(8f, 3.2f, 0.2f), "Siva", plaster * 0.9f);
            // Doğu duvarı: pencereli (pencereden ay ışığı)
            T.Box(w, "Duvar_Dogu_G", new Vector3(4.1f, 1.6f, -1.9f), new Vector3(0.2f, 3.2f, 2.2f), "Siva", plaster * 0.92f);
            T.Box(w, "Duvar_Dogu_K", new Vector3(4.1f, 1.6f, 1.9f), new Vector3(0.2f, 3.2f, 2.2f), "Siva", plaster * 0.92f);
            T.Box(w, "Duvar_Dogu_Alt", new Vector3(4.1f, 0.45f, 0f), new Vector3(0.2f, 0.9f, 1.6f), "Siva", plaster * 0.92f);
            T.Box(w, "Duvar_Dogu_Ust", new Vector3(4.1f, 2.85f, 0f), new Vector3(0.2f, 0.9f, 1.6f), "Siva", plaster * 0.92f);
            NoCol(T.Box(w, "Pencere_Kafes", new Vector3(4.12f, 1.65f, 0f), new Vector3(0.05f, 1.5f, 0.06f), "Ahsap", dark));
            NoCol(T.Box(w, "Pencere_Kafes2", new Vector3(4.12f, 1.65f, 0f), new Vector3(0.05f, 0.06f, 1.6f), "Ahsap", dark));
            NoCol(T.Box(w, "Gece", new Vector3(6f, 1.6f, 0f), new Vector3(0.2f, 6f, 8f), "Gece", new Color(0.05f, 0.08f, 0.16f)));
            var moon = new GameObject("Pencere_Ay_Isigi").AddComponent<Light>();
            moon.type = LightType.Spot; moon.transform.position = new Vector3(5.5f, 2.6f, 0f); moon.transform.rotation = Quaternion.LookRotation(new Vector3(-1f, -0.45f, 0f));
            moon.color = new Color(0.55f, 0.65f, 1f); moon.intensity = 2.2f; moon.range = 9f; moon.spotAngle = 50f; moon.shadows = LightShadows.Soft;
            // Kilim, sedir, masa, sandalyeler, mangal, tezgâh, raflar
            NoCol(T.Box(w, "Kilim", new Vector3(-0.6f, 0.01f, 0.2f), new Vector3(3.6f, 0.02f, 2.4f), "Kilim", rug));
            T.Box(w, "Sedir", new Vector3(-3.4f, 0.22f, 0.4f), new Vector3(1.2f, 0.44f, 4.2f), "Ahsap", wood);
            NoCol(T.Box(w, "Sedir_Minder", new Vector3(-3.4f, 0.5f, 0.4f), new Vector3(1.1f, 0.12f, 4.1f), "Minder", new Color(0.55f, 0.2f, 0.15f)));
            NoCol(T.Box(w, "Sedir_Yastik", new Vector3(-3.9f, 0.8f, 0.4f), new Vector3(0.2f, 0.5f, 4f), "Minder", new Color(0.45f, 0.35f, 0.18f)));
            T.Box(w, "Masa", new Vector3(-0.4f, 0.38f, 0.6f), new Vector3(1.6f, 0.06f, 0.9f), "Ahsap", wood);
            foreach (var lp in new[] { new Vector3(-1.05f, 0.18f, 0.25f), new Vector3(0.25f, 0.18f, 0.25f), new Vector3(-1.05f, 0.18f, 0.95f), new Vector3(0.25f, 0.18f, 0.95f) })
                NoCol(T.Box(w, "Masa_Ayagi", lp, new Vector3(0.06f, 0.36f, 0.06f), "Ahsap", dark));
            NoCol(T.Box(w, "Sandalye", new Vector3(-0.4f, 0.22f, -0.25f), new Vector3(0.45f, 0.44f, 0.45f), "Ahsap", dark));
            NoCol(T.Box(w, "Kahve_Fincani", new Vector3(-0.2f, 0.45f, 0.5f), new Vector3(0.07f, 0.07f, 0.07f), "Fincan", new Color(0.9f, 0.88f, 0.82f)));
            NoCol(T.Box(w, "Sevk_Sayfasi", new Vector3(-0.6f, 0.415f, 0.7f), new Vector3(0.3f, 0.005f, 0.4f), "Belge", new Color(0.95f, 0.9f, 0.75f)));
            var mangal = NoCol(GameObject.CreatePrimitive(PrimitiveType.Cylinder)); mangal.name = "Mangal"; mangal.transform.SetParent(w);
            mangal.transform.position = new Vector3(-2.3f, 0.2f, -1.2f); mangal.transform.localScale = new Vector3(0.6f, 0.2f, 0.6f);
            mangal.GetComponent<Renderer>().sharedMaterial = T.Mat("Bronz", new Color(0.6f, 0.4f, 0.18f));
            var coals = NoCol(GameObject.CreatePrimitive(PrimitiveType.Cylinder)); coals.name = "Kor"; coals.transform.SetParent(w);
            coals.transform.position = new Vector3(-2.3f, 0.41f, -1.2f); coals.transform.localScale = new Vector3(0.5f, 0.02f, 0.5f);
            coals.GetComponent<Renderer>().sharedMaterial = T.Mat("Ates", new Color(1f, 0.42f, 0.12f));
            PointLight(w, "Mangal_Isigi", new Vector3(-2.3f, 0.8f, -1.2f), new Color(1f, 0.5f, 0.2f), 2.6f, 6f, true, true);
            T.Box(w, "Tezgah", new Vector3(2.6f, 0.45f, 2.55f), new Vector3(2f, 0.9f, 0.7f), "Ahsap", wood);
            NoCol(T.Box(w, "Tezgah_Saat", new Vector3(2.4f, 0.95f, 2.5f), new Vector3(0.25f, 0.08f, 0.25f), "Bronz", new Color(0.75f, 0.6f, 0.25f)));
            PointLight(w, "Tezgah_Lambasi", new Vector3(2.6f, 1.5f, 2.3f), new Color(1f, 0.78f, 0.5f), 1.8f, 4f, false, true);
            for (int i = 0; i < 3; i++) NoCol(T.Box(w, "Raf", new Vector3(-1.5f + i * 1.4f, 2.1f, 3.0f), new Vector3(1.2f, 0.05f, 0.25f), "Ahsap", dark));
            for (int i = 0; i < 6; i++) NoCol(T.Box(w, "Cezve", new Vector3(-1.9f + i * 0.5f, 2.22f, 3.0f), new Vector3(0.12f, 0.2f, 0.12f), "Bronz", new Color(0.7f, 0.45f, 0.2f)));
            var hang = PointLight(w, "Asili_Lamba", new Vector3(-0.4f, 2.6f, 0.6f), new Color(1f, 0.75f, 0.45f), 2.2f, 6.5f, true, true);
            NoCol(T.Box(w, "Lamba_Cami", new Vector3(-0.4f, 2.7f, 0.6f), new Vector3(0.22f, 0.3f, 0.22f), "FenerCam", new Color(1f, 0.8f, 0.45f)));

            // Figürler
            Figure(w, "Nuri_Baba_Sedirde", "Nuri Baba", new Vector3(-3.2f, 0.07f, -0.9f), 90f, new Color(0.62f, 0.55f, 0.4f), Mannequin.Preset.Civilian, "sit");
            Figure(w, "Leyla_Masada", "Leyla", new Vector3(-0.4f, 0.0f, -0.25f), 0f, new Color(0.7f, 0.42f, 0.85f), Mannequin.Preset.Leyla, "sit");
            Figure(w, "Hilmi_Tezgahta", "Hilmi", new Vector3(2.5f, 0f, 1.85f), 0f, new Color(0.25f, 0.72f, 0.66f), Mannequin.Preset.Hilmi, "lean");
            Figure(w, "Haldun_Pencerede", "Haldun", new Vector3(3.3f, 0f, -0.2f), 95f, new Color(0.88f, 0.48f, 0.22f), Mannequin.Preset.Haldun, "");

            var cam = MakeCamera(out var rig, 34f);
            cam.backgroundColor = new Color(0.03f, 0.03f, 0.05f);
            var sg = new GameObject("Siginak").AddComponent<Siginak>();
            sg.cameraRig = rig; sg.basePos = new Vector3(-2.8f, 1.9f, -2.6f); sg.baseLook = new Vector3(0.8f, 0.9f, 1.0f); sg.baseFov = 40f;
            rig.position = sg.basePos; rig.rotation = Quaternion.LookRotation(sg.baseLook - sg.basePos);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, SiginakPath);
            T.AddToBuildSettings(SiginakPath);
            EditorUtility.DisplayDialog("İstanbul Gölgeleri", "Sığınak kuruldu:\n" + SiginakPath + "\n\nChapter 1 bitince \"Devam\" buraya getirir. Play ile doğrudan da açabilirsin.", "Tamam");
        }

        [MenuItem("İstanbul Gölgeleri/Derleme Sırasını Düzelt (v1.6)", priority = 20)]
        public static void FixOrder()
        {
            T.SortBuildSettings();
            var names = new List<string>();
            foreach (var s in EditorBuildSettings.scenes) names.Add(System.IO.Path.GetFileNameWithoutExtension(s.path));
            EditorUtility.DisplayDialog("İstanbul Gölgeleri", "Derleme sırası:\n" + string.Join("\n", names), "Tamam");
        }
    }
}
