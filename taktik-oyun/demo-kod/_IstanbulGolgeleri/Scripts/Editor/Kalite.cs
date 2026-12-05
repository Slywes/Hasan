using System;
using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace IstanbulGolgeleri.EditorTools
{
    /// <summary>
    /// v2.0 · Görüntü kalitesi (URP). URP ve Core paket türlerine yansımayla erişir (projede URP sürümü ne olursa olsun derlenir):
    ///   · Post-processing profili: ACES tonemapping, renk ayarı (pozlama/kontrast/doygunluk), bloom, vinyet, beyaz dengesi
    ///   · Kamera: post-processing açık, SMAA kenar yumuşatma
    ///   · Boru hattı: gölge mesafesi 150 m, 4 kademe, 4096 gölge haritası, yumuşak gölge, HDR, MSAA 4x
    ///   · Ekran alanı ortam gölgesi (SSAO): varsa açılır ve ayarlanır, yoksa eklenir
    /// Bir ayar bulunamazsa sessizce geçilir (Console'a not düşer); harita yine kurulur.
    /// </summary>
    public static class Kalite
    {
        const string URP = ", Unity.RenderPipelines.Universal.Runtime";
        const string CORE = ", Unity.RenderPipelines.Core.Runtime";

        // ---------------- yansıma yardımcıları ----------------
        static bool Set(object o, string name, object value)
        {
            if (o == null) return false;
            var t = o.GetType();
            for (var tt = t; tt != null; tt = tt.BaseType)
            {
                var p = tt.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (p != null && p.CanWrite) { p.SetValue(o, Conv(value, p.PropertyType)); return true; }
                var f = tt.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (f != null) { f.SetValue(o, Conv(value, f.FieldType)); return true; }
            }
            return false;
        }

        static object Get(object o, string name)
        {
            if (o == null) return null;
            for (var tt = o.GetType(); tt != null; tt = tt.BaseType)
            {
                var p = tt.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (p != null && p.CanRead) return p.GetValue(o);
                var f = tt.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (f != null) return f.GetValue(o);
            }
            return null;
        }

        static object Conv(object v, Type t)
        {
            if (v == null) return null;
            if (t.IsEnum) return v is string s ? Enum.Parse(t, s) : Enum.ToObject(t, v);
            if (t.IsInstanceOfType(v)) return v;
            return Convert.ChangeType(v, t);
        }

        /// <summary>VolumeComponent parametresi: alan → VolumeParameter.value ve overrideState.</summary>
        static void Param(object comp, string field, object value)
        {
            var p = Get(comp, field);
            if (p == null) { Debug.Log("[Kalite] parametre yok: " + comp.GetType().Name + "." + field); return; }
            Set(p, "value", value); Set(p, "overrideState", true);
        }

        // ---------------- post-processing ----------------
        public static void PostFx(string outDir, float expo, float temperature, bool night, bool pitchDark)
        {
            var volT = Type.GetType("UnityEngine.Rendering.Volume" + CORE);
            var profT = Type.GetType("UnityEngine.Rendering.VolumeProfile" + CORE);
            if (volT == null || profT == null) { Debug.Log("[Kalite] Volume türü bulunamadı (URP yok mu?)"); return; }
            var go = new GameObject("Goruntu_Ayarlari");
            var vol = go.AddComponent(volT);
            Set(vol, "isGlobal", true); Set(vol, "priority", 10f);
            var prof = ScriptableObject.CreateInstance(profT);
            AssetDatabase.CreateAsset(prof, outDir + "/Goruntu_Profili.asset");
            Set(vol, "sharedProfile", prof);
            var add = profT.GetMethod("Add", new[] { typeof(Type), typeof(bool) });
            Func<string, object> Comp = name =>
            {
                var t = Type.GetType("UnityEngine.Rendering.Universal." + name + URP);
                if (t == null || add == null) { Debug.Log("[Kalite] bileşen yok: " + name); return null; }
                var c = add.Invoke(prof, new object[] { t, true });
                if (c is UnityEngine.Object uo) { uo.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy; AssetDatabase.AddObjectToAsset(uo, prof); }
                return c;
            };
            var tm = Comp("Tonemapping"); if (tm != null) Param(tm, "mode", "ACES");
            var ca = Comp("ColorAdjustments");
            if (ca != null)
            {
                Param(ca, "postExposure", Mathf.Log(Mathf.Max(0.1f, expo), 2f));
                Param(ca, "contrast", night ? 12f : 10f);
                Param(ca, "saturation", pitchDark ? -25f : night ? -12f : -4f);
            }
            var bl = Comp("Bloom");
            if (bl != null) { Param(bl, "threshold", night ? 0.85f : 1.05f); Param(bl, "intensity", night ? 0.9f : 0.35f); Param(bl, "scatter", 0.65f); }
            var vg = Comp("Vignette");
            if (vg != null) { Param(vg, "intensity", night ? 0.32f : 0.2f); Param(vg, "smoothness", 0.45f); }
            var wb = Comp("WhiteBalance");
            if (wb != null) Param(wb, "temperature", temperature);
            var smh = Comp("ShadowsMidtonesHighlights");
            if (smh != null && night) Param(smh, "shadows", new Vector4(0.85f, 0.9f, 1.15f, 0f));   // gece gölgeleri mavimsi
            EditorUtility.SetDirty(prof);
        }

        // ---------------- kamera ----------------
        public static void CameraData(GameObject camGo)
        {
            var t = Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData" + URP);
            if (t == null) return;
            var d = camGo.GetComponent(t) ?? camGo.AddComponent(t);
            Set(d, "renderPostProcessing", true);
            Set(d, "antialiasing", "SubpixelMorphologicalAntiAliasing");
            Set(d, "antialiasingQuality", "High");
            Set(d, "renderShadows", true);
        }

        // ---------------- boru hattı ve SSAO ----------------
        public static void PipelineSettings()
        {
            var rp = QualitySettings.renderPipeline != null ? QualitySettings.renderPipeline : GraphicsSettings.defaultRenderPipeline;
            if (rp == null) { Debug.Log("[Kalite] aktif render pipeline yok"); return; }
            Set(rp, "shadowDistance", 150f);
            Set(rp, "shadowCascadeCount", 4);
            Set(rp, "supportsHDR", true);
            Set(rp, "msaaSampleCount", 4);
            Set(rp, "m_MainLightShadowmapResolution", 4096);
            Set(rp, "m_SoftShadowsSupported", true);
            Set(rp, "m_AdditionalLightsShadowmapResolution", 2048);
            EditorUtility.SetDirty(rp);
            try { SSAO(rp); } catch (Exception e) { Debug.Log("[Kalite] SSAO ayarlanamadı: " + e.Message); }
            AssetDatabase.SaveAssets();
        }

        static void SSAO(RenderPipelineAsset rp)
        {
            var list = Get(rp, "m_RendererDataList") as Array;
            if (list == null) return;
            var ssaoT = Type.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion" + URP);
            foreach (var rd in list)
            {
                if (rd == null) continue;
                var feats = Get(rd, "rendererFeatures") as IList;
                if (feats == null) continue;
                object ssao = null;
                foreach (var f in feats) if (f != null && f.GetType().Name.Contains("AmbientOcclusion")) { ssao = f; break; }
                if (ssao == null && ssaoT != null)
                {
                    ssao = ScriptableObject.CreateInstance(ssaoT);
                    ((UnityEngine.Object)ssao).name = "ScreenSpaceAmbientOcclusion";
                    AssetDatabase.AddObjectToAsset((UnityEngine.Object)ssao, (UnityEngine.Object)rd);
                    feats.Add(ssao);
                    if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier((UnityEngine.Object)ssao, out string _, out long id) && Get(rd, "m_RendererFeatureMap") is IList map) map.Add(id);
                }
                if (ssao == null) continue;
                var setAct = ssao.GetType().GetMethod("SetActive"); if (setAct != null) setAct.Invoke(ssao, new object[] { true });
                var st = Get(ssao, "m_Settings");
                if (st != null)
                {
                    Set(st, "Intensity", 1.6f); Set(st, "Radius", 0.45f); Set(st, "DirectLightingStrength", 0.35f);
                    Set(ssao, "m_Settings", st);
                }
                EditorUtility.SetDirty((UnityEngine.Object)ssao); EditorUtility.SetDirty((UnityEngine.Object)rd);
            }
        }
    }
}
