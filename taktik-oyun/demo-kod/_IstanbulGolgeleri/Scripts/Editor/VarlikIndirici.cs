using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

#pragma warning disable 0649
namespace IstanbulGolgeleri.EditorTools
{
    /// <summary>
    /// v2.0 · Varlık indirici. "varlik_listesi.json"daki bedava varlıkları senin bilgisayarına indirir:
    /// Microsoft Rocketbox karakterleri ve mocap animasyonları (MIT), Poly Haven eşyaları (CC0), ambientCG dokuları (CC0).
    /// Dosyalar önce Library/IG_Indirme'ye iner (Unity her dosyada yeniden içe aktarmasın), bitince
    /// Assets/_IstanbulGolgeleri/Varliklar/ altına taşınır, zip'ler açılır ve tek seferde içe aktarılır.
    /// Yarıda kalırsa tekrar bas: var olan dosyalar atlanır.
    /// </summary>
    public class VarlikIndirici : EditorWindow
    {
        [Serializable] class Entry { public string grp, url, path; public long size; public bool zip; }
        [Serializable] class Manifest { public string aciklama; public Entry[] files; }

        const string Target = "Assets/_IstanbulGolgeleri/Varliklar";
        static string Staging => Path.Combine(Path.GetDirectoryName(Application.dataPath), "Library", "IG_Indirme");

        Manifest manifest;
        readonly Dictionary<string, bool> groups = new Dictionary<string, bool>();
        readonly Queue<Entry> queue = new Queue<Entry>();
        readonly List<(UnityWebRequest req, Entry e, string tmp)> active = new List<(UnityWebRequest, Entry, string)>();
        readonly List<string> errors = new List<string>();
        int total, done; long bytesDone, bytesTotal;
        bool running;
        Vector2 scroll;

        [MenuItem("İstanbul Gölgeleri/v2 · 1) Varlıkları İndir (karakter, animasyon, eşya, doku)", priority = 100)]
        static void Open() { var w = GetWindow<VarlikIndirici>(true, "Varlıkları İndir", true); w.minSize = new Vector2(520, 520); w.Load(); }

        void Load()
        {
            var guids = AssetDatabase.FindAssets("varlik_listesi");
            foreach (var g in guids)
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                if (!p.EndsWith(".json")) continue;
                manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(p));
                break;
            }
            groups.Clear();
            if (manifest == null) return;
            foreach (var e in manifest.files) { string k = GroupName(e); if (!groups.ContainsKey(k)) groups[k] = true; }
        }

        static string GroupName(Entry e) => e.grp.StartsWith("karakter:") ? "Karakter · " + e.grp.Substring(9) : e.grp.StartsWith("sivil:") ? "Siviller (Rocketbox, 23 kişi · isteğe bağlı)" :
            e.grp == "animasyon" ? "Animasyonlar (Rocketbox mocap)" : e.grp == "esya" ? "Eşyalar (Poly Haven)" : e.grp == "gokyuzu" ? "Gökyüzü (Poly Haven HDRI · günün saatleri)" : e.grp == "ses" ? "Ortam sesleri (Wikimedia Commons: dalga, çan, taş plaklar)" : "Dokular (Poly Haven 2K PBR + ambientCG)";

        void OnGUI()
        {
            if (manifest == null) { EditorGUILayout.HelpBox("varlik_listesi.json bulunamadı. Scripts/Editor klasöründe olmalı.", MessageType.Error); if (GUILayout.Button("Yeniden dene")) Load(); return; }
            EditorGUILayout.LabelField("İstanbul Gölgeleri v2 · bedava varlıklar", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Karakterler ve animasyonlar: Microsoft Rocketbox (MIT lisansı). Eşyalar: Poly Haven (CC0). Dokular: ambientCG (CC0). " +
                                    "Hepsi ticari kullanıma açık. İnternet bağlantısı gerekir. Toplam yaklaşık 3,1 GB (siviller olmadan 1,6 GB).", MessageType.Info);
            scroll = EditorGUILayout.BeginScrollView(scroll, GUILayout.Height(300));
            var sizes = new Dictionary<string, long>(); var counts = new Dictionary<string, int>();
            foreach (var e in manifest.files) { string k = GroupName(e); sizes[k] = (sizes.TryGetValue(k, out var s) ? s : 0) + e.size; counts[k] = (counts.TryGetValue(k, out var c) ? c : 0) + 1; }
            var keys = new List<string>(groups.Keys);
            foreach (var k in keys)
            {
                EditorGUI.BeginDisabledGroup(running);
                groups[k] = EditorGUILayout.ToggleLeft(k + "   (" + counts[k] + " dosya, " + (sizes[k] / 1e6f).ToString("0") + " MB)", groups[k]);
                EditorGUI.EndDisabledGroup();
            }
            EditorGUILayout.EndScrollView();
            if (running)
            {
                float k = bytesTotal > 0 ? Mathf.Clamp01(bytesDone / (float)bytesTotal) : (total > 0 ? done / (float)total : 0f);
                EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(false, 22f), k, done + " / " + total + " dosya · " + (bytesDone / 1e6f).ToString("0") + " MB");
                if (GUILayout.Button("Durdur")) Stop();
            }
            else
            {
                if (GUILayout.Button("Seçilenleri İndir", GUILayout.Height(36))) Begin();
                if (GUILayout.Button("İndirilenleri Projeye Al (zip aç, içe aktar)")) Finish();
            }
            if (errors.Count > 0)
            {
                EditorGUILayout.HelpBox(errors.Count + " dosya inemedi. Tekrar \"İndir\"e basınca sadece eksikler iner.\n" + string.Join("\n", errors.GetRange(0, Mathf.Min(6, errors.Count))), MessageType.Warning);
            }
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Sonra: İstanbul Gölgeleri → v2 · 2) Karakterleri ve Animasyonları Kur", EditorStyles.miniLabel);
        }

        void Begin()
        {
            errors.Clear(); queue.Clear(); active.Clear();
            total = done = 0; bytesDone = bytesTotal = 0;
            Directory.CreateDirectory(Staging);
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            foreach (var e in manifest.files)
            {
                if (!groups[GroupName(e)]) continue;
                string staged = Path.Combine(Staging, e.path);
                string final = Path.Combine(projectRoot, Target, e.path);
                string unzipped = e.zip ? Path.GetDirectoryName(final) : null;
                bool have = File.Exists(staged) || File.Exists(final) || (e.zip && Directory.Exists(unzipped) && Directory.GetFiles(unzipped, "*.jpg").Length > 0);
                if (have) continue;
                queue.Enqueue(e); total++; bytesTotal += e.size;
            }
            if (total == 0) { Finish(); return; }
            running = true;
            EditorApplication.update += Tick;
        }

        void Stop()
        {
            foreach (var a in active) { a.req.Abort(); a.req.Dispose(); }
            active.Clear(); queue.Clear(); running = false;
            EditorApplication.update -= Tick;
        }

        void Tick()
        {
            // en fazla 4 eşzamanlı indirme
            while (active.Count < 4 && queue.Count > 0)
            {
                var e = queue.Dequeue();
                string staged = Path.Combine(Staging, e.path);
                Directory.CreateDirectory(Path.GetDirectoryName(staged));
                string tmp = staged + ".part";
                var req = new UnityWebRequest(e.url, UnityWebRequest.kHttpVerbGET) { downloadHandler = new DownloadHandlerFile(tmp) { removeFileOnAbort = true }, timeout = 600 };
                req.SetRequestHeader("User-Agent", "IstanbulGolgeleri-Unity/2.0");
                req.SendWebRequest();
                active.Add((req, e, tmp));
            }
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var a = active[i];
                if (!a.req.isDone) continue;
                active.RemoveAt(i);
                done++;
                if (a.req.result == UnityWebRequest.Result.Success)
                {
                    string staged = a.tmp.Substring(0, a.tmp.Length - 5);
                    if (File.Exists(staged)) File.Delete(staged);
                    File.Move(a.tmp, staged);
                    bytesDone += a.e.size > 0 ? a.e.size : (long)a.req.downloadedBytes;
                }
                else errors.Add(Path.GetFileName(a.e.path) + ": " + a.req.error);
                a.req.Dispose();
            }
            Repaint();
            if (queue.Count == 0 && active.Count == 0)
            {
                running = false;
                EditorApplication.update -= Tick;
                Finish();
            }
        }

        /// <summary>İnen dosyaları Assets altına taşır, zip'leri açar (sadece OpenGL normali), tek seferde içe aktarır.</summary>
        void Finish()
        {
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            if (!Directory.Exists(Staging)) { EditorUtility.DisplayDialog("Varlıklar", "İndirilmiş dosya yok.", "Tamam"); return; }
            int moved = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var f in Directory.GetFiles(Staging, "*", SearchOption.AllDirectories))
                {
                    if (f.EndsWith(".part")) continue;
                    string rel = f.Substring(Staging.Length + 1);
                    string dest = Path.Combine(projectRoot, Target, rel);
                    Directory.CreateDirectory(Path.GetDirectoryName(dest));
                    if (f.EndsWith(".zip"))
                    {
                        using (var z = ZipFile.OpenRead(f))
                            foreach (var en in z.Entries)
                            {
                                if (string.IsNullOrEmpty(en.Name) || en.Name.Contains("NormalDX") || en.Name.EndsWith(".usdc") || en.Name.EndsWith(".mtlx") || en.Name.EndsWith(".tres")) continue;
                                string outp = Path.Combine(Path.GetDirectoryName(dest), en.Name);
                                en.ExtractToFile(outp, true);
                            }
                        File.Delete(f);
                    }
                    else
                    {
                        if (File.Exists(dest)) File.Delete(dest);
                        File.Move(f, dest);
                    }
                    moved++;
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Varlıklar", moved + " dosya projeye alındı:\n" + Target +
                (errors.Count > 0 ? "\n\n" + errors.Count + " dosya inemedi; tekrar \"İndir\"e bas." : "") +
                "\n\nSıradaki adım: İstanbul Gölgeleri → v2 · 2) Karakterleri ve Animasyonları Kur", "Tamam");
        }
    }
}
