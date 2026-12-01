using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace IstanbulGolgeleri.EditorTools
{
    /// <summary>
    /// v2.0 · Tanılama ve Onarım. "Kaplamalar, karakterler, NPC'ler bozuk" durumunun olağan nedenlerini bulur ve onarır:
    ///   1) URP kurulu mu, etkin mi (Graphics ve bütün kalite seviyelerinde boru hattı varlığı atanmış mı)? Değilse atar / kurar.
    ///   2) Renk uzayı Linear mı? (Gamma'da PBR dokular soluk ve yanlış görünür.)
    ///   3) Pembe (bozuk) malzemeler: gölgelendiricisi kayıp ya da URP'de çalışmayan Standard olanları URP Lit'e çevirir (doku ve renk korunur).
    ///   4) İndirilen varlıklar: kaç doku, karakter, eşya, gökyüzü, ses; harita malzemelerinden kaçı dokusuz.
    /// Raporu Console'a ve Assets/_IstanbulGolgeleri/tanilama.txt dosyasına yazar: o dosyayı gönder.
    /// </summary>
    public static class Tanilama
    {
        const string Root = "Assets/_IstanbulGolgeleri";
        const string URPAsset = "UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset, Unity.RenderPipelines.Universal.Runtime";
        const string URPData = "UnityEngine.Rendering.Universal.UniversalRendererData, Unity.RenderPipelines.Universal.Runtime";

        [MenuItem("İstanbul Gölgeleri/v2 · 0) Tanılama ve Onarım (görüntü bozuksa önce bunu çalıştır)", priority = 99)]
        public static void Run()
        {
            var r = new StringBuilder();
            r.AppendLine("İstanbul Gölgeleri · tanılama · " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            r.AppendLine("Unity " + Application.unityVersion + " · " + SystemInfo.operatingSystem + " · GPU: " + SystemInfo.graphicsDeviceName + " (" + SystemInfo.graphicsDeviceType + ")");
            var fixes = new List<string>();

            // ---- 1) URP
            var assetT = Type.GetType(URPAsset);
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (assetT == null || lit == null)
            {
                r.AppendLine("URP: KURULU DEĞİL. Bütün malzemeler URP Lit kullanır, bu yüzden pembe/bozuk görünür.");
                if (EditorUtility.DisplayDialog("Tanılama", "Projede Universal Render Pipeline (URP) kurulu değil. Oyunun bütün malzemeleri URP kullanıyor; görüntünün bozuk olmasının nedeni bu.\n\nURP şimdi Package Manager'dan kurulsun mu? (Kurulum bitince bu menüyü bir kez daha çalıştır.)", "Kur", "Vazgeç"))
                {
                    UnityEditor.PackageManager.Client.Add("com.unity.render-pipelines.universal");
                    fixes.Add("URP paketi kuruluyor: bitince menüyü yeniden çalıştır");
                }
                Finish(r, fixes); return;
            }
            var current = GraphicsSettings.defaultRenderPipeline;
            r.AppendLine("Graphics boru hattı: " + (current != null ? current.name + " (" + current.GetType().Name + ")" : "YOK (Built-in) → URP malzemeleri pembe görünür"));
            RenderPipelineAsset urp = current != null && assetT.IsInstanceOfType(current) ? current : null;
            if (urp == null)
            {
                foreach (var g in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset"))
                {
                    var a = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(g));
                    if (a != null) { urp = a; break; }
                }
                if (urp == null) urp = CreateURP(r);
                if (urp != null) { GraphicsSettings.defaultRenderPipeline = urp; fixes.Add("Graphics boru hattı → " + urp.name); }
            }
            if (urp != null)
            {
                int cur = QualitySettings.GetQualityLevel(); var names = QualitySettings.names;
                for (int i = 0; i < names.Length; i++)
                {
                    QualitySettings.SetQualityLevel(i, false);
                    var q = QualitySettings.renderPipeline;
                    if (q == null || !assetT.IsInstanceOfType(q)) { QualitySettings.renderPipeline = urp; fixes.Add("Kalite \"" + names[i] + "\" → " + urp.name); }
                }
                QualitySettings.SetQualityLevel(cur, true);
                r.AppendLine("Etkin kalite: " + names[cur] + " · boru hattı: " + (QualitySettings.renderPipeline != null ? QualitySettings.renderPipeline.name : "Graphics'teki"));
            }

            // ---- 2) renk uzayı
            r.AppendLine("Renk uzayı: " + PlayerSettings.colorSpace);
            if (PlayerSettings.colorSpace != ColorSpace.Linear) { PlayerSettings.colorSpace = ColorSpace.Linear; fixes.Add("Renk uzayı → Linear (PBR dokular için şart)"); }

            // ---- 3) bozuk malzemeler
            int conv = 0, total = 0; var bad = new List<string>();
            foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { Root }))
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) continue;
                total++;
                if (!Bozuk(m)) continue;
                if (bad.Count < 12) bad.Add(Path.GetFileName(path) + " (" + (m.shader != null ? m.shader.name : "gölgelendirici yok") + ")");
                Cevir(m, lit); conv++;
            }
            r.AppendLine("Malzeme: " + total + " · bozuk olup URP Lit'e çevrilen: " + conv + (bad.Count > 0 ? "\n   örnek: " + string.Join(", ", bad) : ""));
            if (conv > 0) fixes.Add(conv + " malzeme URP Lit'e çevrildi");

            // ---- 4) varlıklar
            string V = Root + "/Varliklar";
            r.AppendLine("İndirilen varlıklar (" + V + "):");
            r.AppendLine("   dokular: " + Count(V + "/Dokular", true) + " klasör · karakterler: " + Count(V + "/Karakterler", true) + " · animasyon: " + Files(V + "/Animasyonlar", ".fbx") +
                         " · eşyalar: " + Count(V + "/Esyalar", true) + " · gökyüzü: " + Files(V + "/Gokyuzu", ".hdr"));
            r.AppendLine("   kurulmuş insan prefabı (v2 · 2): " + Files(V + "/Resources/Insan", ".prefab") + " · sesler: " + (Files(Root + "/Resources/Ortam", ".ogg") + Files(V + "/Resources/Ortam", ".ogg")));
            int noTex = 0; var noTexNames = new List<string>();
            foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { Root + "/Haritalar" }))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g));
                if (m == null || !m.HasProperty("_BaseMap") || m.GetTexture("_BaseMap") != null) continue;
                noTex++; if (noTexNames.Count < 15) noTexNames.Add(m.name);
            }
            r.AppendLine("   harita malzemelerinden dokusuz olan: " + noTex + (noTexNames.Count > 0 ? " (" + string.Join(", ", noTexNames) + ")" : ""));
            if (Files(V + "/Resources/Insan", ".prefab") == 0) r.AppendLine("   UYARI: insan prefabı yok → karakterler ve siviller manken görünür. v2 · 1 (karakterler) ve v2 · 2'yi çalıştır.");
            if (noTex > 10) r.AppendLine("   UYARI: dokular eksik → v2 · 1'de \"Dokular\" grubunu indir, sonra v2 · 4'ü yeniden kur.");

            // ---- açık sahne
            int pink = 0, empty = 0;
            foreach (var rd in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                foreach (var m in rd.sharedMaterials) { if (m == null) empty++; else if (Bozuk(m)) pink++; }
            r.AppendLine("Açık sahne: bozuk gölgelendiricili malzeme " + pink + " · boş malzeme yuvası " + empty);

            AssetDatabase.SaveAssets();
            Finish(r, fixes);
        }

        static bool Bozuk(Material m)
        {
            if (m.shader == null) return true;
            string n = m.shader.name;
            return n == "Hidden/InternalErrorShader" || n == "Standard" || n == "Standard (Specular setup)" || n == "Autodesk Interactive" || n.StartsWith("Legacy Shaders/");
        }

        /// <summary>URP Lit'e çevir: ana doku, renk, normal haritası korunur (Unity eski adlarla kaydedilen değerleri saklar).</summary>
        static void Cevir(Material m, Shader lit)
        {
            Texture main = null, nor = null; Color col = Color.white; bool cutout = false;
            var so = new SerializedObject(m);
            var texs = so.FindProperty("m_SavedProperties.m_TexEnvs");
            if (texs != null)
                for (int i = 0; i < texs.arraySize; i++)
                {
                    var e = texs.GetArrayElementAtIndex(i);
                    string k = e.FindPropertyRelative("first").stringValue;
                    var t = e.FindPropertyRelative("second.m_Texture").objectReferenceValue as Texture;
                    if (t == null) continue;
                    if (k == "_MainTex" || k == "_BaseMap" || k == "_BaseColorMap") main = main ?? t;
                    if (k == "_BumpMap" || k == "_NormalMap") nor = nor ?? t;
                }
            var cols = so.FindProperty("m_SavedProperties.m_Colors");
            if (cols != null)
                for (int i = 0; i < cols.arraySize; i++)
                {
                    var e = cols.GetArrayElementAtIndex(i);
                    if (e.FindPropertyRelative("first").stringValue == "_Color") col = e.FindPropertyRelative("second").colorValue;
                }
            cutout = m.name.ToLowerInvariant().Contains("opacity") || m.IsKeywordEnabled("_ALPHATEST_ON");
            m.shader = lit;
            if (main != null) m.SetTexture("_BaseMap", main);
            m.SetColor("_BaseColor", col);
            if (nor != null) { m.SetTexture("_BumpMap", nor); m.EnableKeyword("_NORMALMAP"); }
            if (cutout) { m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.35f); m.EnableKeyword("_ALPHATEST_ON"); m.renderQueue = (int)RenderQueue.AlphaTest; }
            EditorUtility.SetDirty(m);
        }

        /// <summary>Projede hiç URP varlığı yoksa: varsayılan renderer ile bir tane oluştur (yansımayla; URP sürümünden bağımsız).</summary>
        static RenderPipelineAsset CreateURP(StringBuilder r)
        {
            try
            {
                var assetT = Type.GetType(URPAsset); var dataT = Type.GetType(URPData);
                if (!AssetDatabase.IsValidFolder(Root + "/Ayarlar")) AssetDatabase.CreateFolder(Root, "Ayarlar");
                var data = ScriptableObject.CreateInstance(dataT);
                AssetDatabase.CreateAsset(data, Root + "/Ayarlar/IG_Renderer.asset");
                MethodInfo create = null;
                foreach (var mi in assetT.GetMethods(BindingFlags.Public | BindingFlags.Static))
                    if (mi.Name == "Create" && mi.GetParameters().Length == 1) { create = mi; break; }
                var asset = (RenderPipelineAsset)create.Invoke(null, new object[] { data });
                AssetDatabase.CreateAsset(asset, Root + "/Ayarlar/IG_URP.asset");
                r.AppendLine("URP varlığı yoktu: " + Root + "/Ayarlar/IG_URP.asset oluşturuldu");
                return asset;
            }
            catch (Exception e)
            {
                r.AppendLine("URP varlığı oluşturulamadı: " + e.Message + " → Project Settings > Graphics'te bir URP varlığı seç.");
                return null;
            }
        }

        static int Count(string folder, bool dirs) => AssetDatabase.IsValidFolder(folder) ? AssetDatabase.GetSubFolders(folder).Length : 0;

        static int Files(string folder, string ext)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return 0;
            string full = Path.Combine(Path.GetDirectoryName(Application.dataPath), folder);
            return Directory.Exists(full) ? Directory.GetFiles(full, "*" + ext, SearchOption.AllDirectories).Length : 0;
        }

        static void Finish(StringBuilder r, List<string> fixes)
        {
            r.AppendLine();
            r.AppendLine(fixes.Count > 0 ? "YAPILAN ONARIMLAR:\n · " + string.Join("\n · ", fixes) : "Onarım gerekmedi.");
            string text = r.ToString();
            Debug.Log("[Tanılama]\n" + text);
            try { File.WriteAllText(Path.Combine(Path.GetDirectoryName(Application.dataPath), Root, "tanilama.txt"), text); AssetDatabase.Refresh(); } catch { }
            EditorUtility.DisplayDialog("Tanılama ve Onarım", (text.Length > 1800 ? text.Substring(0, 1800) + "\n…" : text) +
                "\n\nRapor: Assets/_IstanbulGolgeleri/tanilama.txt (bu dosyayı gönder). Onarım yapıldıysa v2 · 4'ü yeniden kur.", "Tamam");
        }
    }
}
