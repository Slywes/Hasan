using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using T = IstanbulGolgeleri.EditorTools.TestMapBuilder;

#pragma warning disable 0649
namespace IstanbulGolgeleri.EditorTools
{
    /// <summary>
    /// v2.0 · Chapter 1 v2 haritasını kurar ("İstanbul Gölgeleri → v2 · 3) ...").
    /// Kaynak: Araclar/harita/ch1v2_uret.py'nin yazdığı iki dosya (önizlemeyle aynı veri):
    ///   Haritalar/Ch1v2/ch1v2_yapilar.json.gz  · ağlar (zemin, sokaklar, binalar, ağaçlar...) ve malzeme listesi
    ///   Haritalar/Ch1v2/ch1v2_yerlesim.json     · eşyalar, ışıklar, siviller, muhafızlar, saklanma yerleri, noktalar
    /// Dokular: Varliklar/Dokular (ambientCG, indirici getirir) + Haritalar/Ch1v2/Dokular (üretilmiş yaprak kümeleri).
    /// Eşyalar: Varliklar/Esyalar (Poly Haven FBX). Malzemeleri URP Lit olarak yeniden kurulur (mor görünmez).
    /// Sahne oynanabilir deneme sürümüdür: ekip, muhafızlar, siviller, saklanma yerleri, çıkış. Hikâye ve karşılaşmalar sonraki adımda taşınır.
    /// </summary>
    public static class Ch1v2Kurucu
    {
        const string Dir = T.Root + "/Haritalar/Ch1v2";
        const string Out = Dir + "/Uretilen";
        const string MatDir = Out + "/Malzemeler";
        const string Doku1 = T.Root + "/Varliklar/Dokular";
        const string Doku2 = Dir + "/Dokular";
        const string Esya = T.Root + "/Varliklar/Esyalar";
        const int IgnoreRaycast = 2;

        [Serializable] class JMat { public string name, tex; public float tile = 1f; public float[] tint; public float rough = 0.8f; public bool alpha, water; public float[] emit; public float emit_power = 1f; }
        [Serializable] class JSub { public string mat; public int[] tri; }
        [Serializable] class JMesh { public string name; public bool collide = true, invisible; public float[] v, n, uv; public JSub[] sub; }
        [Serializable] class JData { public int surum; public JMat[] materialList; public JMesh[] meshes; }

        static readonly List<string> missing = new List<string>();
        static readonly Dictionary<string, Material> propMats = new Dictionary<string, Material>();
        static bool night;

        [MenuItem("İstanbul Gölgeleri/v2 · 3) Chapter 1 v2 Haritasını Kur (gündüz)", priority = 102)]
        static void BuildDay() => Build(false);

        [MenuItem("İstanbul Gölgeleri/v2 · 3) Chapter 1 v2 Haritasını Kur (gece, sokağa çıkma yasağı)", priority = 103)]
        static void BuildNight() => Build(true);

        static void Build(bool atNight)
        {
            night = atNight;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string gz = Dir + "/ch1v2_yapilar.json.gz", yer = Dir + "/ch1v2_yerlesim.json";
            if (!File.Exists(gz) || !File.Exists(yer)) { EditorUtility.DisplayDialog("Ch1 v2", "Harita verisi bulunamadı:\n" + gz + "\n" + yer, "Tamam"); return; }
            missing.Clear(); propMats.Clear();
            try
            {
                EditorUtility.DisplayProgressBar("Ch1 v2", "Harita verisi okunuyor (büyük dosya, biraz sürer)...", 0.02f);
                JData data;
                using (var fs = File.OpenRead(gz)) using (var z = new GZipStream(fs, CompressionMode.Decompress)) using (var r = new StreamReader(z, Encoding.UTF8))
                    data = JsonUtility.FromJson<JData>(r.ReadToEnd());
                var place = (Dictionary<string, object>)MiniJson.Parse(File.ReadAllText(yer, Encoding.UTF8));

                if (AssetDatabase.IsValidFolder(Out)) AssetDatabase.DeleteAsset(Out);
                AssetDatabase.CreateFolder(Dir, "Uretilen"); AssetDatabase.CreateFolder(Out, "Malzemeler");
                T.EnsureFolder(T.Root, "Scenes");

                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                Lighting();

                // ---- malzemeler
                var mats = new Dictionary<string, Material>();
                for (int i = 0; i < data.materialList.Length; i++)
                {
                    var jm = data.materialList[i];
                    EditorUtility.DisplayProgressBar("Ch1 v2", "Malzeme: " + jm.name, 0.05f + 0.1f * i / data.materialList.Length);
                    mats[jm.name] = MakeMaterial(jm);
                }

                // ---- ağlar
                var world = new GameObject("Harita_v2").transform;
                for (int i = 0; i < data.meshes.Length; i++)
                {
                    var jm = data.meshes[i];
                    EditorUtility.DisplayProgressBar("Ch1 v2", "Ağ: " + jm.name, 0.15f + 0.45f * i / data.meshes.Length);
                    BuildMesh(world, jm, i, mats);
                }

                // ---- eşyalar, ışıklar
                var props = new GameObject("Esyalar").transform;
                var plist = (List<object>)place["props"];
                for (int i = 0; i < plist.Count; i++)
                {
                    if (i % 20 == 0) EditorUtility.DisplayProgressBar("Ch1 v2", "Eşyalar", 0.6f + 0.15f * i / plist.Count);
                    var p = (List<object>)plist[i];
                    PlaceProp(props, S(p[0]), F(p[1]), F(p[2]), F(p[3]), F(p[4]), F(p[5]));
                }
                var lights = new GameObject("Isiklar").transform;
                foreach (List<object> l in (List<object>)place["lights"])
                {
                    var L = new GameObject("Isik_" + S(l[0])).AddComponent<Light>();
                    L.transform.SetParent(lights); L.transform.position = new Vector3(F(l[1]), F(l[2]), F(l[3]));
                    L.type = LightType.Point; L.color = Hex(S(l[4])); L.range = F(l[6]);
                    L.intensity = (S(l[0]) == "ates" ? 3.2f : 2.4f) * F(l[5]); L.shadows = LightShadows.None;
                    L.enabled = night || S(l[0]) == "ates";
                }

                // ---- saklanma yerleri
                var hides = new GameObject("Saklanma").transform;
                int hi = 0;
                foreach (List<object> h in (List<object>)place["saklanma"])
                {
                    var kind = (HidingKind)Enum.Parse(typeof(HidingKind), S(h[0]));
                    T.Hiding(hides, "Saklanma_" + (hi++), new Vector3(F(h[1]), F(h[2]), F(h[3])), new Vector3(F(h[4]), F(h[5]), F(h[6])), kind, S(h[7]));
                }

                // ---- ekip, muhafızlar, siviller
                EditorUtility.DisplayProgressBar("Ch1 v2", "Ekip, muhafızlar, siviller", 0.8f);
                var pts = (Dictionary<string, object>)place["noktalar"];
                var st = (List<object>)pts["baslangic"];
                Chapter1Builder.BuildTeam(new Vector3(F(st[0]), F(st[1]), F(st[2])), out var haldun, out var leyla, out var hilmi);
                BuildGuards((List<object>)place["muhafizlar"]);
                BuildCivilians((List<object>)place["siviller"]);

                // ---- çıkış: Sığınak evinin kapısı
                var ex = (List<object>)pts["cikis"];
                var exit = new GameObject("Siginak_Cikis"); exit.layer = IgnoreRaycast;
                exit.transform.position = new Vector3(F(ex[0]), F(ex[1]) + 0.5f, F(ex[2]));
                var ec = exit.AddComponent<BoxCollider>(); ec.isTrigger = true; ec.size = new Vector3(3f, 1.2f, 2.4f);
                exit.AddComponent<ExitZone>();
                var mark = GameObject.CreatePrimitive(PrimitiveType.Cube);
                UnityEngine.Object.DestroyImmediate(mark.GetComponent<Collider>());
                mark.name = "Cikis_Isareti"; mark.transform.SetParent(exit.transform, false);
                mark.transform.localPosition = new Vector3(0f, -0.46f, 0f); mark.transform.localScale = new Vector3(3f, 0.04f, 2.4f);
                mark.GetComponent<Renderer>().sharedMaterial = T.Mat("Cikis", new Color(0.35f, 0.75f, 0.4f));

                // ---- yönetici, kamera, kontrol, arayüz
                var gm = new GameObject("GameManager").AddComponent<GameManager>();
                var nc = (List<object>)pts["nav_merkez"]; var ns = (List<object>)pts["nav_boyut"];
                gm.navBoundsCenter = new Vector3(F(nc[0]), F(nc[1]), F(nc[2])); gm.navBoundsSize = new Vector3(F(ns[0]), F(ns[1]), F(ns[2]));
                gm.objectiveText = "Galata'yı geç: Karaköy iskelesinden Kuledibi'ndeki Sığınak evine ulaş. (v2 haritası · deneme)";
                gm.victoryTitle = "Galata geçildi"; gm.victoryBody = "v2 haritası deneme sürümü · R: baştan başla";

                var camRig = new GameObject("Kamera");
                var camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera"; camGo.transform.SetParent(camRig.transform, false);
                var cam = camGo.AddComponent<Camera>();
                cam.clearFlags = night ? CameraClearFlags.SolidColor : CameraClearFlags.Skybox;
                cam.backgroundColor = new Color(0.03f, 0.04f, 0.08f);
                cam.nearClipPlane = 0.3f; cam.farClipPlane = 700f; cam.fieldOfView = 30f;
                camGo.AddComponent<AudioListener>();
                var iso = camRig.AddComponent<IsoCamera>(); iso.cam = cam; iso.focusTarget = haldun.transform; iso.maxDistance = 60f;
                camRig.transform.position = haldun.transform.position;
                var ctrlGo = new GameObject("Oyuncu_Kontrol");
                var ctrl = ctrlGo.AddComponent<PlayerController>(); ctrl.cam = cam; ctrl.isoCamera = iso;
                var hud = ctrlGo.AddComponent<HUD>(); hud.controller = ctrl; hud.demoHints = true; hud.skipIntroCards = true;

                string scenePath = T.Root + "/Scenes/Ch1v2_Galata" + (night ? "_Gece" : "") + ".unity";
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene, scenePath);
                T.AddToBuildSettings(scenePath);
                Selection.activeGameObject = haldun.gameObject;
                EditorUtility.ClearProgressBar();
                string warn = missing.Count > 0 ? "\n\nBulunamayan dokular/eşyalar (önce v2 · 1) Varlıkları İndir):\n" + string.Join(", ", missing.GetRange(0, Mathf.Min(12, missing.Count))) : "";
                EditorUtility.DisplayDialog("İstanbul Gölgeleri", "Chapter 1 v2 haritası kuruldu" + (night ? " (gece)" : " (gündüz)") + ":\n" + scenePath +
                    "\n\nPlay: ekip Karaköy iskelesinde. Hedef: Kuledibi'ndeki Sığınak evinin kapısı." + warn, "Tamam");
            }
            catch (Exception e)
            {
                EditorUtility.ClearProgressBar();
                Debug.LogException(e);
                EditorUtility.DisplayDialog("Ch1 v2", "Kurulum hatası: " + e.Message + "\nAyrıntı Console'da.", "Tamam");
            }
        }

        // ================= Işık =================
        static void Lighting()
        {
            var sun = new GameObject(night ? "Ay_Isigi" : "Gunes").AddComponent<Light>();
            sun.type = LightType.Directional; sun.shadows = LightShadows.Soft;
            if (night)
            {
                sun.color = new Color(0.55f, 0.62f, 0.95f); sun.intensity = 0.35f; sun.transform.rotation = Quaternion.Euler(52f, 30f, 0f);
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.16f, 0.2f, 0.32f); RenderSettings.ambientEquatorColor = new Color(0.1f, 0.12f, 0.18f); RenderSettings.ambientGroundColor = new Color(0.05f, 0.05f, 0.06f);
                RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential; RenderSettings.fogColor = new Color(0.07f, 0.09f, 0.15f); RenderSettings.fogDensity = 0.006f;
                RenderSettings.skybox = null;
            }
            else
            {
                // güneş ~42° yükseklikte, gölgeler kameraya göre çapraz düşer (docs/15, 4.2)
                sun.color = new Color(1f, 0.94f, 0.85f); sun.intensity = 1.35f; sun.transform.rotation = Quaternion.Euler(42f, 140f, 0f);
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.56f, 0.64f, 0.76f); RenderSettings.ambientEquatorColor = new Color(0.48f, 0.47f, 0.45f); RenderSettings.ambientGroundColor = new Color(0.25f, 0.22f, 0.19f);
                RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential; RenderSettings.fogColor = new Color(0.71f, 0.75f, 0.8f); RenderSettings.fogDensity = 0.0017f;
                RenderSettings.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
            }
            RenderSettings.sun = sun;
        }

        // ================= Malzemeler =================
        static string TexDir(string tex)
        {
            foreach (var root in new[] { Doku1, Doku2 })
                if (File.Exists(root + "/" + tex + "/" + tex + "_1K-JPG_Color.jpg")) return root + "/" + tex;
            return null;
        }

        static Texture2D LoadTex(string path, bool normal)
        {
            if (!File.Exists(path)) return null;
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null)
            {
                bool dirty = false;
                if (normal && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; dirty = true; }
                if (ti.maxTextureSize > 1024) { ti.maxTextureSize = 1024; dirty = true; }
                if (ti.anisoLevel < 4) { ti.anisoLevel = 4; dirty = true; }
                if (dirty) ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Renk + ayrı opaklık dokusunu tek RGBA PNG'de birleştirir (URP Lit alfa kırpmayı temel dokunun alfasından okur).</summary>
        static Texture2D Combine(string colorPath, string opacityPath, string outPath)
        {
            if (!File.Exists(colorPath) || !File.Exists(opacityPath)) return null;
            if (!File.Exists(outPath))
            {
                var c = new Texture2D(2, 2, TextureFormat.RGBA32, false); c.LoadImage(File.ReadAllBytes(colorPath));
                var o = new Texture2D(2, 2, TextureFormat.RGBA32, false); o.LoadImage(File.ReadAllBytes(opacityPath));
                if (o.width != c.width || o.height != c.height) { var rt = RenderTexture.GetTemporary(c.width, c.height); Graphics.Blit(o, rt); var prev = RenderTexture.active; RenderTexture.active = rt; o = new Texture2D(c.width, c.height, TextureFormat.RGBA32, false); o.ReadPixels(new Rect(0, 0, c.width, c.height), 0, 0); o.Apply(); RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt); }
                var cp = c.GetPixels32(); var op = o.GetPixels32();
                for (int i = 0; i < cp.Length; i++) cp[i].a = op[i].r;
                c.SetPixels32(cp); c.Apply();
                File.WriteAllBytes(outPath, c.EncodeToPNG());
                AssetDatabase.ImportAsset(outPath);
                var ti = AssetImporter.GetAtPath(outPath) as TextureImporter;
                if (ti != null) { ti.alphaSource = TextureImporterAlphaSource.FromInput; ti.alphaIsTransparency = true; ti.maxTextureSize = 1024; ti.SaveAndReimport(); }
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(outPath);
        }

        static Material NewLit(string path)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(sh);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static void SetAlphaClip(Material m, bool twoSided)
        {
            m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.5f); m.EnableKeyword("_ALPHATEST_ON");
            if (twoSided) { m.SetFloat("_Cull", 0f); m.doubleSidedGI = true; }
        }

        static Material MakeMaterial(JMat j)
        {
            var m = NewLit(MatDir + "/" + j.name + ".mat");
            Color tint = j.tint != null && j.tint.Length >= 3 ? new Color(j.tint[0], j.tint[1], j.tint[2]) : Color.white;
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Smoothness", Mathf.Clamp01((1f - j.rough) * 0.7f)); m.SetFloat("_Metallic", 0f);
            if (!string.IsNullOrEmpty(j.tex))
            {
                string d = TexDir(j.tex);
                if (d == null) missing.Add(j.tex);
                else
                {
                    string b = d + "/" + j.tex + "_1K-JPG_";
                    Texture2D col = j.alpha ? Combine(b + "Color.jpg", b + "Opacity.jpg", d + "/" + j.tex + "_RGBA.png") : null;
                    if (col == null) col = LoadTex(b + "Color.jpg", false);
                    m.SetTexture("_BaseMap", col);
                    var nrm = LoadTex(b + "NormalGL.jpg", true);
                    if (nrm != null) { m.SetTexture("_BumpMap", nrm); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale", 1f); }
                }
            }
            if (j.alpha) SetAlphaClip(m, true);
            if (j.emit != null && j.emit.Length >= 3)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", new Color(j.emit[0], j.emit[1], j.emit[2]) * j.emit_power * (night ? 1.6f : 0.15f));
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            if (j.water) { m.SetColor("_BaseColor", night ? new Color(0.04f, 0.08f, 0.12f) : new Color(0.12f, 0.26f, 0.32f)); m.SetFloat("_Smoothness", 0.93f); m.SetFloat("_Metallic", 0.15f); }
            EditorUtility.SetDirty(m);
            return m;
        }

        // ================= Ağlar =================
        static void BuildMesh(Transform world, JMesh jm, int k, Dictionary<string, Material> mats)
        {
            int n = jm.v.Length / 3;
            if (n == 0 || jm.sub == null || jm.sub.Length == 0) return;
            var mesh = new Mesh { name = jm.name };
            if (n > 65000) mesh.indexFormat = IndexFormat.UInt32;
            var V = new Vector3[n]; var N = new Vector3[n]; var U = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                V[i] = new Vector3(jm.v[i * 3], jm.v[i * 3 + 1], jm.v[i * 3 + 2]);
                N[i] = new Vector3(jm.n[i * 3], jm.n[i * 3 + 1], jm.n[i * 3 + 2]);
                U[i] = new Vector2(jm.uv[i * 2], jm.uv[i * 2 + 1]);
            }
            mesh.vertices = V; mesh.normals = N; mesh.uv = U;
            mesh.subMeshCount = jm.sub.Length;
            var ms = new Material[jm.sub.Length];
            for (int s = 0; s < jm.sub.Length; s++)
            {
                mesh.SetTriangles(jm.sub[s].tri, s, false);
                ms[s] = mats.TryGetValue(jm.sub[s].mat, out var m) ? m : null;
            }
            mesh.RecalculateBounds();
            if (!jm.invisible) mesh.RecalculateTangents();
            string safe = jm.name.Replace("/", "_").Replace(" ", "_");
            AssetDatabase.CreateAsset(mesh, Out + "/Ag_" + k.ToString("000") + "_" + safe + ".asset");

            var go = new GameObject(jm.name);
            go.transform.SetParent(world, false);
            if (!jm.invisible)
            {
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = ms;
                bool noShadow = jm.name.StartsWith("Deniz") || jm.name.StartsWith("Tarihi") || jm.name.StartsWith("Zemin_Lekeleri");
                r.shadowCastingMode = noShadow ? ShadowCastingMode.Off : ShadowCastingMode.On;
            }
            if (jm.collide || jm.invisible)
            {
                var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = mesh;
            }
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
        }

        // ================= Eşyalar =================
        static readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();

        static GameObject PropPrefab(string a)
        {
            if (prefabs.TryGetValue(a, out var p)) return p;
            string dir = Esya + "/" + a;
            p = null;
            if (AssetDatabase.IsValidFolder(dir))
                foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { dir }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(g);
                    if (path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)) { p = AssetDatabase.LoadAssetAtPath<GameObject>(path); break; }
                }
            if (p == null) missing.Add(a);
            prefabs[a] = p;
            return p;
        }

        static void PlaceProp(Transform parent, string a, float x, float y, float z, float rot, float sc)
        {
            var pf = PropPrefab(a);
            if (pf == null) return;
            // tutucu: konum/dönüş/ölçek; FBX kökünün kendi eksen düzeltmesi (Blender -90°) korunur
            var holder = new GameObject(a).transform;
            holder.SetParent(parent, false);
            holder.position = new Vector3(x, y, z); holder.rotation = Quaternion.Euler(0f, rot, 0f); holder.localScale = Vector3.one * sc;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(pf, holder);
            FixPropMaterials(inst, a);
            bool cover = a.Contains("crate") || a.Contains("barrel") || a.Contains("cannon") || a.Contains("Table") || a.Contains("bench") || a.Contains("fire_pit") || a.Contains("boulder") || a.Contains("pier") || a.Contains("ship");
            if (cover)
                foreach (var mf in inst.GetComponentsInChildren<MeshFilter>())
                    if (mf.sharedMesh != null && mf.GetComponent<Collider>() == null) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            if (a.Contains("lamp") || a.Contains("lantern")) inst.layer = 0;
        }

        /// <summary>Poly Haven eşyalarına URP Lit malzeme: textures klasöründen diff (+opacity), nor_gl. Malzeme adına en uygun doku seti seçilir.</summary>
        static void FixPropMaterials(GameObject inst, string a)
        {
            string tdir = Esya + "/" + a + "/textures";
            if (!AssetDatabase.IsValidFolder(tdir)) return;
            var files = Directory.GetFiles(tdir);
            foreach (var r in inst.GetComponentsInChildren<Renderer>())
            {
                var src = r.sharedMaterials; var dst = new Material[src.Length];
                for (int i = 0; i < src.Length; i++)
                {
                    string mname = src[i] != null ? src[i].name.ToLowerInvariant() : a.ToLowerInvariant();
                    string diff = null;
                    foreach (var f in files)
                    {
                        string fn = Path.GetFileName(f).ToLowerInvariant();
                        if (!fn.Contains("_diff_") || fn.EndsWith(".meta")) continue;
                        if (diff == null) diff = f;
                        string prefix = fn.Substring(0, fn.IndexOf("_diff_"));
                        if (mname.StartsWith(prefix) || prefix.StartsWith(mname)) { diff = f; break; }
                    }
                    if (diff == null) { dst[i] = src[i]; continue; }
                    string pre = Path.GetFileName(diff); pre = pre.Substring(0, pre.ToLowerInvariant().IndexOf("_diff_"));
                    if (!propMats.TryGetValue(pre, out var m))
                    {
                        m = NewLit(MatDir + "/Esya_" + pre + ".mat");
                        string diffA = diff.Replace('\\', '/');
                        string opa = null, nor = null;
                        foreach (var f in files)
                        {
                            string fn = Path.GetFileName(f);
                            if (fn.EndsWith(".meta") || !fn.StartsWith(pre)) continue;
                            if (fn.Contains("_opacity_")) opa = f.Replace('\\', '/');
                            if (fn.Contains("_nor_gl_")) nor = f.Replace('\\', '/');
                        }
                        Texture2D col = opa != null ? Combine(diffA, opa, tdir + "/" + pre + "_RGBA.png") : null;
                        if (col == null) col = LoadTex(diffA, false);
                        m.SetTexture("_BaseMap", col); m.SetColor("_BaseColor", Color.white);
                        m.SetFloat("_Smoothness", 0.25f); m.SetFloat("_Metallic", 0f);
                        if (nor != null) { var nt = LoadTex(nor, true); if (nt != null) { m.SetTexture("_BumpMap", nt); m.EnableKeyword("_NORMALMAP"); } }
                        if (opa != null) SetAlphaClip(m, true);
                        EditorUtility.SetDirty(m);
                        propMats[pre] = m;
                    }
                    dst[i] = m;
                }
                r.sharedMaterials = dst;
            }
        }

        // ================= Muhafızlar ve siviller =================
        static void BuildGuards(List<object> list)
        {
            var en = new GameObject("Muhafizlar").transform;
            Trait[] traits = { Trait.Normal, Trait.Dikkatli, Trait.Tembel, Trait.Normal, Trait.Merakli, Trait.Cesur, Trait.Normal, Trait.Dikkatli };
            for (int i = 0; i < list.Count; i++)
            {
                var g = (List<object>)list[i];
                string durum = S(g[5]);
                var rl = (List<object>)g[6];
                var rps = new RoutePoint[rl.Count];
                for (int k = 0; k < rl.Count; k++)
                {
                    var r = (List<object>)rl[k];
                    rps[k] = new RoutePoint { position = new Vector3(F(r[0]), F(r[1]), F(r[2])), wait = F(r[3]), lookYaw = F(r[4]) };
                }
                bool elite = i == 3;                                     // karakol avlusundaki subay
                var e = T.BuildEnemy(en, "v2_" + i, elite, traits[i % traits.Length], durum == "nobet", rps);
                if (night && durum == "devriye") T.GiveLantern(e);
            }
        }

        static void BuildCivilians(List<object> list)
        {
            var root = new GameObject("Siviller").transform;
            var groupCount = new Dictionary<int, int>();
            for (int i = 0; i < list.Count; i++)
            {
                var c = (List<object>)list[i];
                var go = new GameObject("Sivil_" + i + "_" + S(c[5]));
                go.transform.SetParent(root, false);
                go.transform.position = new Vector3(F(c[1]), F(c[2]), F(c[3]));
                go.transform.rotation = Quaternion.Euler(0f, F(c[4]), 0f);
                go.layer = IgnoreRaycast;
                var s = go.AddComponent<Sivil>();
                s.rol = S(c[0]); s.etkinlik = S(c[5]); s.grup = (int)F(c[6]);
                if (s.grup != 0) { groupCount.TryGetValue(s.grup, out int nn); s.sira = nn; groupCount[s.grup] = nn + 1; }
                if (c.Count > 7 && c[7] is List<object> path)
                    foreach (List<object> p in path) s.yol.Add(new Vector3(F(p[0]), F(p[1]), F(p[2])));
            }
        }

        // ================= Yardımcılar =================
        static float F(object o) => o is double d ? (float)d : o is long l ? l : o is int i ? i : o is bool b ? (b ? 1f : 0f) : 0f;
        static string S(object o) => o as string ?? "";
        static Color Hex(string h)
        {
            if (h.Length < 6) return Color.white;
            return new Color(int.Parse(h.Substring(0, 2), NumberStyles.HexNumber) / 255f, int.Parse(h.Substring(2, 2), NumberStyles.HexNumber) / 255f, int.Parse(h.Substring(4, 2), NumberStyles.HexNumber) / 255f);
        }
    }

    /// <summary>Küçük JSON ayrıştırıcı (yerleşim dosyası karışık dizi içerir; JsonUtility okuyamaz). Sözlük, liste, double, string, bool, null.</summary>
    static class MiniJson
    {
        public static object Parse(string s) { int i = 0; return Value(s, ref i); }

        static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

        static object Value(string s, ref int i)
        {
            Ws(s, ref i);
            char c = s[i];
            if (c == '{')
            {
                var d = new Dictionary<string, object>(); i++;
                Ws(s, ref i); if (s[i] == '}') { i++; return d; }
                while (true)
                {
                    Ws(s, ref i); string k = Str(s, ref i); Ws(s, ref i); i++; // ':'
                    d[k] = Value(s, ref i); Ws(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    i++; return d;                                              // '}'
                }
            }
            if (c == '[')
            {
                var l = new List<object>(); i++;
                Ws(s, ref i); if (s[i] == ']') { i++; return l; }
                while (true)
                {
                    l.Add(Value(s, ref i)); Ws(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    i++; return l;                                              // ']'
                }
            }
            if (c == '"') return Str(s, ref i);
            if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; return true; }
            if (s.Length - i >= 5 && string.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; return false; }
            if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; return null; }
            int st = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            return double.Parse(s.Substring(st, i - st), CultureInfo.InvariantCulture);
        }

        static string Str(string s, ref int i)
        {
            var sb = new StringBuilder(); i++;
            while (s[i] != '"')
            {
                if (s[i] == '\\')
                {
                    i++;
                    char e = s[i];
                    if (e == 'u') { sb.Append((char)Convert.ToInt32(s.Substring(i + 1, 4), 16)); i += 4; }
                    else sb.Append(e == 'n' ? '\n' : e == 't' ? '\t' : e == 'r' ? '\r' : e == 'b' ? '\b' : e == 'f' ? '\f' : e);
                }
                else sb.Append(s[i]);
                i++;
            }
            i++;
            return sb.ToString();
        }
    }
}
