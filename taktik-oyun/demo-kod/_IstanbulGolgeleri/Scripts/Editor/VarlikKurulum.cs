using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace IstanbulGolgeleri.EditorTools
{
    /// <summary>
    /// v2.0 · İndirilen varlıkların içe aktarma ayarları (Varliklar/ altında):
    /// · Rocketbox karakterleri: Humanoid avatar, sadece yüksek detay (hipoly) görünür, Bip02 → Bip01 düzeltmesi.
    /// · Rocketbox animasyonları: Humanoid, kök hareketi gövdeye gömülü, döngüler addan belirlenir.
    /// · "normal" adlı dokular: normal haritası.
    /// Rocketbox'ın kendi "FixRocketboxMaxImport" betiğinden uyarlanmıştır (MIT, Prof. Anthony Steed / Microsoft).
    /// </summary>
    public class VarlikIceAktarma : AssetPostprocessor
    {
        bool InVarliklar => assetPath.Replace('\\', '/').Contains("/_IstanbulGolgeleri/Varliklar/");
        bool IsCharacter => InVarliklar && assetPath.Contains("/Varliklar/Karakterler/");
        bool IsAnimation => InVarliklar && assetPath.Contains("/Varliklar/Animasyonlar/");

        void OnPreprocessTexture()
        {
            if (!InVarliklar) return;
            var ti = (TextureImporter)assetImporter;
            string n = Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();
            if (n.Contains("normal") || n.Contains("_nor_gl") || n.EndsWith("_normalgl"))
            { ti.textureType = TextureImporterType.NormalMap; ti.convertToNormalmap = false; }
            if (IsCharacter) ti.maxTextureSize = n.Contains("opacity") ? 1024 : 2048;
            if (n.Contains("opacity")) ti.alphaIsTransparency = true;
            if (n.Contains("roughness") || n.Contains("_arm") || n.Contains("ambientocclusion") || n.Contains("displacement")) ti.sRGBTexture = false;
        }

        void OnPreprocessModel()
        {
            if (!InVarliklar) return;
            var mi = (ModelImporter)assetImporter;
            // eşyalar (fıçı, sandık...) yol ağına engel olarak pişer: ağ verisi okunabilir olmalı (yoksa oyun sürümünde NavMesh bozulur)
            if (assetPath.Contains("/Varliklar/Esyalar/")) mi.isReadable = true;
            if (IsCharacter || IsAnimation)
            {
                mi.animationType = ModelImporterAnimationType.Human;
                mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                mi.importAnimation = IsAnimation;
                mi.importBlendShapes = false;
                if (IsAnimation) { mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.importVisibility = false; mi.importCameras = false; mi.importLights = false; }
            }
        }

        void OnPreprocessAnimation()
        {
            if (!IsAnimation) return;
            var mi = (ModelImporter)assetImporter;
            var clips = mi.defaultClipAnimations;
            string n = Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();
            bool once = n.Contains("crouch_in") || n.Contains("crouch_out") || n.Contains("knock_door") || n.Contains("try_door") || n.Contains("documents_take") || n.Contains("wave");
            foreach (var c in clips)
            {
                c.name = Path.GetFileNameWithoutExtension(assetPath);
                c.loopTime = !once;
                c.lockRootRotation = true; c.lockRootHeightY = true; c.lockRootPositionXZ = true;
                c.keepOriginalOrientation = true; c.keepOriginalPositionY = true; c.keepOriginalPositionXZ = true;
            }
            mi.clipAnimations = clips;
        }

        void OnPostprocessMeshHierarchy(GameObject go)
        {
            if (!IsCharacter) return;
            string n = go.name.ToLowerInvariant();
            if (n.Contains("poly") && !n.Contains("hipoly")) go.SetActive(false); // düşük detay sürümleri kapalı
        }

        void OnPostprocessModel(GameObject g)
        {
            if (!IsCharacter && !IsAnimation) return;
            if (g.transform.Find("Bip02") != null) Rename(g.transform);
        }

        static void Rename(Transform t)
        {
            t.name = t.name.Replace("Bip02", "Bip01");
            for (int i = 0; i < t.childCount; i++) Rename(t.GetChild(i));
        }
    }

    /// <summary>
    /// v2.0 · "Karakterleri ve Animasyonları Kur": her rol için URP malzemeleri, Animator kontrolcüsü ve
    /// Resources/Insan/{Rol}.prefab üretir. Bu prefab'lar varsa oyundaki mankenler kendiliğinden gerçek insanla değişir.
    /// </summary>
    public static class KarakterKurulum
    {
        const string V = "Assets/_IstanbulGolgeleri/Varliklar";
        const string Out = V + "/Resources/Insan";

        /// <summary>Rol → (Rocketbox modeli, kadın mı). Rol adları Mannequin.RoleFor ile aynı.</summary>
        static readonly (string role, string avatar, bool female)[] Roles =
        {
            ("Haldun", "Male_Adult_07", false), ("Leyla", "Female_Adult_11", true), ("Hilmi", "Male_Adult_03", false),
            ("Selim", "Male_Adult_02", false), ("Hasan", "Male_Adult_05", false), ("NuriBaba", "Male_Adult_15", false),
            ("Subay", "Male_Adult_13", false), ("Muhafiz1", "Male_Adult_08", false), ("Muhafiz2", "Male_Adult_11", false),
            ("Kadin1", "Female_Adult_06", true), ("Kadin2", "Female_Adult_10", true),
        };

        // Animator durumları: oyun içi sürücü (InsanGovde) bunları adlarıyla çağırır.
        static readonly string[] Idles = { "idle_neutral_01" };
        public static readonly (string state, string clip)[] Extras =
        {
            ("Konus", "gestic_talk_neutral_01"), ("Konus2", "gestic_talk_neutral_02"), ("KonusCoskulu", "gestic_talk_excited_01"),
            ("KonusSakin", "gestic_talk_relaxed_01"), ("KonusOfkeli", "gestic_talk_angry_01"), ("Dinle", "gestic_listen_neutral_01"),
            ("Onayla", "gestic_listen_accept_01"), ("Omuz", "gestic_shrug_01"), ("Dusun", "gestic_thoughtful_01"),
            ("Esne", "idle_yawn_01"), ("KafaKasi", "idle_scratch_head_01"), ("EtrafaBak", "idle_look_around_01"),
            ("Sinirli", "idle_nervous_01"), ("Bekle2", "idle_waiting_01"), ("Ofkeli", "idle_angry_01"), ("Oksur", "idle_cough_01"), ("Toz", "idle_dust_01"),
            ("ComelBekle", "crouch_idle"), ("ComelJest", "crouch_gestic"), ("Comel", "crouch_in"), ("Kalk", "crouch_out"),
            ("KapiCal", "knock_door"), ("KapiDinle", "listen_door"), ("KapiDene", "try_door_inwards"),
            ("BelgeBak", "documents_check"), ("BelgeAl", "documents_take"), ("Masa", "work_table"), ("Ic", "drink_drinking"), ("ElSalla", "wave_01"),
            ("Otur", "sit_chair_idle_neutral_01"), ("OturDusun", "sit_chair_gestic_thoughtful"), ("OturMasa", "sit_table_idle_neutral_01"),
            ("Sarhos", "walk_drunk"), ("Yarali", "walk_bruised"),
        };

        [MenuItem("İstanbul Gölgeleri/v2 · 2) Karakterleri ve Animasyonları Kur", priority = 101)]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(V + "/Karakterler")) { EditorUtility.DisplayDialog("Karakterler", "Önce \"v2 · 1) Varlıkları İndir\" ile karakterleri ve animasyonları indir.", "Tamam"); return; }
            EnsureFolder(V, "Resources"); EnsureFolder(V + "/Resources", "Insan"); EnsureFolder(V, "Malzemeler");
            var male = MakeController("IG_Erkek", false);
            var female = MakeController("IG_Kadin", true);
            int made = 0; var report = new List<string>();
            var all = new List<(string role, string avatar, bool female)>(Roles);
            foreach (var av in Sivil.Avatarlar)                      // siviller: indirildiyse "S_<avatar>" prefabı
                if (AssetDatabase.IsValidFolder(V + "/Karakterler/" + av)) all.Add(("S_" + av, av, av.StartsWith("Female")));
            foreach (var r in all)
            {
                string folder = V + "/Karakterler/" + r.avatar;
                string fbx = folder + "/" + r.avatar + ".fbx";
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
                if (model == null) { report.Add("· " + r.role + ": model yok (" + r.avatar + ")"); continue; }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
                go.name = "Insan_" + r.role;
                AssignMaterials(go, folder, r.avatar);
                var anim = go.GetComponent<Animator>(); if (anim == null) anim = go.AddComponent<Animator>();
                anim.runtimeAnimatorController = r.female ? female : male;
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                if (anim.avatar == null || !anim.avatar.isHuman) report.Add("· " + r.role + ": Humanoid avatar oluşmadı (Rig ayarına bak)");
                // ölçek: Rocketbox metre ya da santim olabilir; boyu ~1,75 m'ye getir
                var b = Bounds(go);
                if (b.size.y > 10f) go.transform.localScale = Vector3.one * 0.01f;
                else if (b.size.y < 0.5f && b.size.y > 0.001f) go.transform.localScale = Vector3.one * (1.75f / b.size.y);
                PrefabUtility.SaveAsPrefabAsset(go, Out + "/" + r.role + ".prefab");
                Object.DestroyImmediate(go);
                made++;
            }
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("Karakterler", made + " karakter kuruldu: " + Out +
                (report.Count > 0 ? "\n\nUyarılar:\n" + string.Join("\n", report) : "") +
                "\n\nArtık bütün sahnelerde mankenler yerine gerçek insanlar görünür (sahneleri yeniden kurmak gerekmez).", "Tamam");
        }

        static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(false);
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
        }

        static void AssignMaterials(GameObject go, string folder, string avatar)
        {
            string tex = folder + "/Textures/";
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            Material Mat(string part)
            {
                string matPath = V + "/Malzemeler/" + avatar + "_" + part + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, matPath); }
                string prefix = FindPrefix(tex);
                var col = AssetDatabase.LoadAssetAtPath<Texture2D>(tex + prefix + "_" + part + "_color.tga");
                var nor = AssetDatabase.LoadAssetAtPath<Texture2D>(tex + prefix + "_" + part + "_normal.tga");
                m.SetTexture("_BaseMap", col); m.SetColor("_BaseColor", Color.white);
                if (nor != null) { m.SetTexture("_BumpMap", nor); m.EnableKeyword("_NORMALMAP"); }
                m.SetFloat("_Smoothness", part == "head" ? 0.38f : 0.22f);
                if (part == "opacity")
                {
                    m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.35f); m.EnableKeyword("_ALPHATEST_ON");
                    m.SetFloat("_Cull", 0f); // iki yüz (saç, kirpik)
                    m.SetOverrideTag("RenderType", "TransparentCutout");
                    m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
                }
                EditorUtility.SetDirty(m);
                return m;
            }
            var body = Mat("body"); var head = Mat("head"); Material opac = null;
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mats = smr.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    string n = (mats[i] != null ? mats[i].name : smr.name).ToLowerInvariant();
                    if (smr.name.ToLowerInvariant().Contains("opacity") || n.Contains("opacity")) mats[i] = opac ?? (opac = Mat("opacity"));
                    else if (n.Contains("head")) mats[i] = head;
                    else mats[i] = body;
                }
                smr.sharedMaterials = mats;
                smr.updateWhenOffscreen = true; // kemikler sınırdan çıkınca kaybolmasın (ragdoll)
            }
        }

        static string FindPrefix(string texFolder)
        {
            foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { texFolder.TrimEnd('/') }))
            {
                string n = Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(g));
                int i = n.IndexOf('_'); if (i > 0) return n.Substring(0, i);
            }
            return "x";
        }

        static AnimationClip Clip(string stem, bool female)
        {
            AnimationClip Load(string s)
            {
                string p = V + "/Animasyonlar/" + s + ".fbx";
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(p)) if (o is AnimationClip c && !c.name.StartsWith("__preview")) return c;
                return null;
            }
            return (female ? Load("f_" + stem) : null) ?? Load("m_" + stem);
        }

        /// <summary>Animator: "Hareket" (hıza göre bekle-yürü-koş karışımı) + adıyla çağrılan durumlar. Geçişleri oyun içi sürücü yapar (CrossFade).</summary>
        static AnimatorController MakeController(string name, bool female)
        {
            string path = V + "/Resources/Insan/" + name + ".controller";
            AssetDatabase.DeleteAsset(path);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(path);
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ac.AddParameter("CrouchSpeed", AnimatorControllerParameterType.Float);
            var sm = ac.layers[0].stateMachine;

            var hareket = ac.CreateBlendTreeInController("Hareket", out var tree, 0);
            tree.blendParameter = "Speed"; tree.blendType = BlendTreeType.Simple1D; tree.useAutomaticThresholds = false;
            void Add(BlendTree t, string stem, float th) { var c = Clip(stem, female); if (c != null) t.AddChild(c, th); }
            Add(tree, Idles[0], 0f); Add(tree, "walk_slow_01", 0.9f); Add(tree, "walk_neutral_01", 1.45f); Add(tree, "walk_fast_01", 2.1f);
            Add(tree, "run_slow_01", 3.1f); Add(tree, "run_neutral_01", 4.3f); Add(tree, "run_fast_01", 6.2f);
            sm.defaultState = hareket;

            // çömelerek yürüme: Rocketbox'ta yok; çömelme beklemesi + yavaş yürüyüş, gövde eğilmesini sürücü ekler
            var comel = ac.CreateBlendTreeInController("ComelHareket", out var ctree, 0);
            ctree.blendParameter = "CrouchSpeed"; ctree.blendType = BlendTreeType.Simple1D; ctree.useAutomaticThresholds = false;
            Add(ctree, "crouch_idle", 0f); Add(ctree, "walk_slow_01", 1.0f); Add(ctree, "walk_neutral_01", 1.8f);

            foreach (var (state, clip) in Extras)
            {
                var c = Clip(clip, female);
                if (c == null) continue;
                var st = sm.AddState(state);
                st.motion = c;
            }
            EditorUtility.SetDirty(ac);
            return ac;
        }

        static void EnsureFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + child)) AssetDatabase.CreateFolder(parent, child);
        }
    }
}
