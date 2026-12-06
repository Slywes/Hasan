using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace IstanbulGolgeleri
{
    /// <summary>
    /// Seslendirme (v1.5). Her replik "konuşmacı|metin" çiftinin FNV-1a özetiyle adlandırılmış bir ses dosyasıdır:
    /// Resources/Ses/{özet}.ogg. Dosya yoksa eski "mırıltı" sesi çalar, oyun bozulmaz.
    /// Şimdiki sesler GEÇİCİDİR (Piper tr_TR-dfki, CC BY-NC-SA 4.0: ticari sürümde kullanılamaz), üretici: Araclar/seslendirme_uret.py.
    /// Replik çalarken konuşan figür el-kol jestleri yapar (Mannequin.SetSpeaker).
    /// </summary>
    public static class VoiceOver
    {
        static AudioSource src;
        static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

        public static bool Enabled
        {
            get => PlayerPrefs.GetInt("ig_vo", 1) == 1;
            set { PlayerPrefs.SetInt("ig_vo", value ? 1 : 0); if (!value) Stop(); }
        }

        public static float Volume
        {
            get => PlayerPrefs.GetFloat("ig_vo_vol", 1f);
            set { PlayerPrefs.SetFloat("ig_vo_vol", Mathf.Clamp01(value)); if (src != null) src.volume = Volume; }
        }

        /// <summary>Python üreticiyle birebir aynı: UTF-8 baytları üzerinde 32 bit FNV-1a, 8 haneli küçük onaltılık.</summary>
        public static string Key(string speaker, string text)
        {
            byte[] bytes = Encoding.UTF8.GetBytes((speaker ?? "") + "|" + (text ?? ""));
            uint h = 2166136261u;
            for (int i = 0; i < bytes.Length; i++) { h ^= bytes[i]; h *= 16777619u; }
            return h.ToString("x8");
        }

        public static AudioClip Find(string speaker, string text)
        {
            if (string.IsNullOrEmpty(speaker) || string.IsNullOrEmpty(text)) return null;
            string k = Key(speaker, text);
            if (cache.TryGetValue(k, out var c)) return c;
            c = Resources.Load<AudioClip>("Ses/" + k);
            cache[k] = c;
            return c;
        }

        /// <summary>Repliği seslendirir. Ses varsa süresini döndürür (yoksa 0). Her durumda konuşma jestini başlatır.</summary>
        public static float Play(string speaker, string text, float fallbackDuration = 2.5f, bool whisper = false)
        {
            var clip = Enabled ? Find(speaker, text) : null;
            float len = clip != null ? clip.length : 0f;
            Mannequin.SetSpeaker(speaker, len > 0f ? len : fallbackDuration, Key(speaker, text).GetHashCode());
            if (clip == null) return 0f;
            Ensure();
            src.Stop();
            src.clip = clip;
            src.volume = Volume * (whisper ? 0.75f : 1f);
            src.Play();
            return len;
        }

        public static void Stop()
        {
            if (src != null) src.Stop();
            Mannequin.ClearSpeaker();
        }

        public static bool Busy => src != null && src.isPlaying;

        static void Ensure()
        {
            if (src != null) return;
            var go = new GameObject("Seslendirme");
            Object.DontDestroyOnLoad(go);
            src = go.AddComponent<AudioSource>();
            src.spatialBlend = 0f; src.playOnAwake = false; src.ignoreListenerPause = true; src.priority = 10;
            src.volume = Volume;
        }
    }
}
