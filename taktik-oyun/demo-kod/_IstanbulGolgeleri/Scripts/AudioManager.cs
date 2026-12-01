using System.Collections.Generic;
using UnityEngine;

namespace IstanbulGolgeleri
{
    /// <summary>
    /// Ses ve müzik (v1.3). Dışarıdan dosya yok: bütün efektler oyun başında kodla sentezlenir, müzik gerçek zamanlı üretilir.
    ///  - Efektler: konuma göre ses yüksekliği ve sağ/sol dengesi (izometrik kamerada 3D ses yerine).
    ///  - Konuşma "sesleri": her karaktere kendi perdesinde mırıltı (altyazıya eşlik eder).
    ///  - Gerilim tonu: bir muhafız seni fark etmek üzereyken yükselir.
    ///  - Uyarlanır müzik: sakin (dem + Hicaz makamında ud benzeri tınılar) → şüphe (nabız) → alarm (darbuka benzeri ritim).
    /// M: müziği aç / kapat.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }
        public static bool MusicOn = true;

        const int Rate = 44100;
        readonly Dictionary<string, AudioClip[]> clips = new Dictionary<string, AudioClip[]>();
        readonly List<AudioSource> pool = new List<AudioSource>();
        AudioSource tension;
        MusicGenerator music;
        AudioSource musicSrc;
        float lastBabble;
        System.Random rnd = new System.Random(316);

        void Awake()
        {
            Instance = this;
            Build();
            GercekSesler();
            for (int i = 0; i < 16; i++) { var s = gameObject.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 0f; pool.Add(s); }
            tension = gameObject.AddComponent<AudioSource>();
            tension.clip = Make("gerilim", 2f, (t, i) => Mathf.Sin(2f * Mathf.PI * 220f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 331f * t) * 0.3f * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 6f * t)));
            tension.loop = true; tension.volume = 0f; tension.playOnAwake = false; tension.Play();
            var mgo = new GameObject("Muzik");
            mgo.transform.SetParent(transform, false);
            var src = mgo.AddComponent<AudioSource>();
            src.clip = AudioClip.Create("sessiz", Rate, 1, Rate, false);
            src.loop = true; src.volume = 1f; src.playOnAwake = false;
            music = mgo.AddComponent<MusicGenerator>();
            musicSrc = src;
            src.ignoreListenerPause = true;
            src.Play();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        // ---------------- Sentez ----------------
        delegate float Gen(float t, int i);

        AudioClip Make(string name, float seconds, Gen g)
        {
            int n = Mathf.Max(1, (int)(seconds * Rate));
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(g(i / (float)Rate, i), -1f, 1f);
            var c = AudioClip.Create(name, n, 1, Rate, false);
            c.SetData(data, 0);
            return c;
        }

        float Noise() => (float)(rnd.NextDouble() * 2.0 - 1.0);

        void Add(string key, params AudioClip[] c) { clips[key] = c; }

        // ---------------- v2.0 gerçek kayıtlar (Resources/Ortam) ----------------
        // Kaynaklar ve lisanslar: docs/16-ses-kaynaklari.md. Kayıt yoksa sentez kalır.
        void GercekSesler()
        {
            Over("step", "adim_"); Over("adim_ahsap", "adim_ahsap_"); Over("gunshot", "tabanca_"); Over("splash", "su_");
            Over("pebble", "para_"); Over("ip", "ip_"); Over("sandik_ac", "sandik_ac"); Over("sandik_kapa", "sandik_kapa");
            Over("bardak", "bardak_"); Over("gicirti", "gicirti"); Over("duduk", "duduk"); Over("can", "can"); Over("ezan", "ezan");
        }

        void Over(string key, string name)
        {
            var list = new List<AudioClip>();
            var one = Resources.Load<AudioClip>("Ortam/" + name);
            if (one != null) list.Add(one);
            for (int i = 1; i <= 24; i++)
            {
                var c = Resources.Load<AudioClip>("Ortam/" + name + i);
                if (c == null) break;
                list.Add(c);
            }
            if (list.Count > 0) clips[key] = list.ToArray();
        }

        /// <summary>Ortam kaydı (döngüler için): Resources/Ortam/ad. Yoksa null.</summary>
        public static AudioClip Kayit(string name) => Resources.Load<AudioClip>("Ortam/" + name);
        public bool Var(string key) => clips.ContainsKey(key);

        void Build()
        {
            // ayak sesi: alçak geçiren gürültü patlaması (4 çeşit)
            var steps = new AudioClip[4];
            for (int v = 0; v < 4; v++)
            {
                float lp = 0f, k = 0.18f + v * 0.04f;
                steps[v] = Make("adim" + v, 0.09f, (t, i) => { lp += (Noise() - lp) * k; return lp * Mathf.Exp(-t * 55f) * 1.6f; });
            }
            Add("step", steps);
            // tramvay zili: iki vuruşlu pirinç çan (çın çın), metalik kısmi tonlar
            Add("zil", Make("zil", 1.1f, (t, i) => { float s = 0f; foreach (float t0 in new[] { 0f, 0.26f }) { float u = t - t0; if (u < 0f) continue; float e = Mathf.Exp(-u * 5f); s += (Mathf.Sin(2f * Mathf.PI * 1320f * u) * 0.5f + Mathf.Sin(2f * Mathf.PI * 2970f * u) * 0.25f + Mathf.Sin(2f * Mathf.PI * 4410f * u) * 0.12f) * e; } return s * 0.8f; }));
            // güvercin kanadı: hızlı, sönen kanat çırpışı (gürültü darbeleri)
            { float lp = 0f; Add("kanat", Make("kanat", 1.4f, (t, i) => { lp += (Noise() - lp) * 0.3f; float f = Mathf.Pow(Mathf.Abs(Mathf.Sin(2f * Mathf.PI * 8.5f * t * (1f + t * 0.4f))), 5f); return lp * f * 1.8f * Mathf.Exp(-t * 1.5f); })); }
            { float lp = 0f; Add("thud", Make("darbe", 0.25f, (t, i) => { lp += (Noise() - lp) * 0.08f; return (Mathf.Sin(2f * Mathf.PI * 70f * t) * 0.9f + lp * 0.8f) * Mathf.Exp(-t * 18f); })); }
            Add("stab", Make("bicak", 0.18f, (t, i) => (Noise() * 0.6f * Mathf.Exp(-t * 40f)) + Mathf.Sin(2f * Mathf.PI * 1800f * t) * 0.2f * Mathf.Exp(-t * 60f) + Mathf.Sin(2f * Mathf.PI * 90f * t) * 0.6f * Mathf.Exp(-t * 20f)));
            { float lp = 0f; Add("choke", Make("bogusma", 0.6f, (t, i) => { lp += (Noise() - lp) * 0.05f; return lp * 1.4f * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 9f * t)) * Mathf.Exp(-t * 3f); })); }
            { float lp = 0f; Add("rifle", Make("tufek", 0.9f, (t, i) => { lp += (Noise() - lp) * (0.6f - Mathf.Min(0.5f, t * 1.2f)); return (lp * Mathf.Exp(-t * 7f) + Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.6f * Mathf.Exp(-t * 9f)) * 1.1f; })); }
            { float lp = 0f; Add("shotgun", Make("cifte", 1.2f, (t, i) => { lp += (Noise() - lp) * (0.7f - Mathf.Min(0.6f, t)); return (lp * 1.3f * Mathf.Exp(-t * 5f) + Mathf.Sin(2f * Mathf.PI * 45f * t) * 0.8f * Mathf.Exp(-t * 6f)); })); }
            Add("gunshot", clips["rifle"]);
            Add("bell", Make("can", 3.2f, (t, i) =>
            {
                float s = 0f, tt = t % 1.05f; // üç vuruş
                s += Mathf.Sin(2f * Mathf.PI * 520f * tt) * 0.5f + Mathf.Sin(2f * Mathf.PI * 1186f * tt) * 0.25f + Mathf.Sin(2f * Mathf.PI * 1560f * tt) * 0.15f + Mathf.Sin(2f * Mathf.PI * 262f * tt) * 0.3f;
                return s * Mathf.Exp(-tt * 2.6f) * 0.8f;
            }));
            Add("clock", Make("saat", 1.6f, (t, i) => Mathf.Sign(Mathf.Sin(2f * Mathf.PI * (Mathf.Repeat(t * 12f, 1f) < 0.5f ? 2093f : 2637f) * t)) * 0.18f * (Mathf.Repeat(t * 24f, 1f) < 0.6f ? 1f : 0f) * Mathf.Min(1f, (1.6f - t) * 3f)));
            { float lp = 0f; Add("splash", Make("su", 0.8f, (t, i) => { lp += (Noise() - lp) * Mathf.Lerp(0.6f, 0.05f, t / 0.8f); return lp * Mathf.Exp(-t * 4f) * 1.2f; })); }
            { float lp = 0f; Add("crash", Make("carpma", 0.9f, (t, i) => { lp += (Noise() - lp) * 0.3f; float rattle = Mathf.Repeat(t * 23f, 1f) < 0.2f ? Noise() * 0.4f : 0f; return (lp * Mathf.Exp(-t * 5f) + Mathf.Sin(2f * Mathf.PI * 60f * t) * 0.7f * Mathf.Exp(-t * 7f) + rattle * Mathf.Exp(-t * 3f)); })); }
            { float lp = 0f; Add("pebble", Make("tas", 0.15f, (t, i) => { lp += (Noise() - lp) * 0.7f; return (lp + Mathf.Sin(2f * Mathf.PI * 2400f * t) * 0.3f) * Mathf.Exp(-t * 50f); })); }
            { float lp = 0f; Add("puff", Make("sondur", 0.3f, (t, i) => { lp += (Noise() - lp) * 0.12f; return lp * Mathf.Sin(Mathf.PI * t / 0.3f) * 0.9f; })); }
            { float lp = 0f; Add("paper", Make("kagit", 0.18f, (t, i) => { lp += (Noise() - lp) * 0.5f; return lp * 0.35f * Mathf.Sin(Mathf.PI * t / 0.18f); })); }
            Add("sting", Make("fark", 0.6f, (t, i) => (Mathf.Sin(2f * Mathf.PI * 311f * t) + Mathf.Sin(2f * Mathf.PI * 466f * t) * 0.6f) * 0.35f * Mathf.Exp(-t * 4f)));
            Add("nara", Make("nara", 0.7f, (t, i) =>
            {
                float f = 170f + Mathf.Sin(2f * Mathf.PI * 6f * t) * 6f;
                float saw = 2f * Mathf.Repeat(f * t, 1f) - 1f;
                return saw * 0.35f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, t / 0.7f)) * (0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 700f * t));
            }));
            Add("whistle", Make("dudukl", 0.6f, (t, i) => Mathf.Sin(2f * Mathf.PI * (2300f + Mathf.Sin(2f * Mathf.PI * 30f * t) * 150f) * t) * 0.25f * Mathf.Sin(Mathf.PI * t / 0.6f)));
        }

        // ---------------- Çalma ----------------
        public Vector3 Listener()
        {
            var ctrl = FindCtrl();
            if (ctrl != null && ctrl.Selected != null) return ctrl.Selected.transform.position;
            var cam = Camera.main;
            return cam != null ? cam.transform.position : Vector3.zero;
        }

        PlayerController ctrlCache;
        PlayerController FindCtrl() { if (ctrlCache == null) ctrlCache = FindFirstObjectByType<PlayerController>(); return ctrlCache; }

        public void Play(string key, Vector3 pos, float volume = 1f, float pitchVar = 0.08f, float maxDist = 40f)
        {
            if (!clips.TryGetValue(key, out var arr) || arr.Length == 0) return;
            Vector3 l = Listener();
            Vector3 d = pos - l; d.y = 0f;
            float att = Mathf.Clamp01(1f - d.magnitude / maxDist);
            att *= att;
            if (att * volume < 0.01f) return;
            var src = Free();
            if (src == null) return;
            var cam = Camera.main;
            float pan = 0f;
            if (cam != null) { Vector3 vp = cam.WorldToViewportPoint(pos); pan = Mathf.Clamp((vp.x - 0.5f) * 1.6f, -0.9f, 0.9f); }
            src.clip = arr[rnd.Next(arr.Length)];
            src.volume = Mathf.Clamp01(att * volume * GameSettings.Sfx);
            src.pitch = 1f + (float)(rnd.NextDouble() * 2 - 1) * pitchVar;
            src.panStereo = pan;
            src.Play();
        }

        public void Play2D(string key, float volume = 1f, float pitch = 1f)
        {
            if (!clips.TryGetValue(key, out var arr) || arr.Length == 0) return;
            var src = Free(); if (src == null) return;
            src.clip = arr[rnd.Next(arr.Length)]; src.volume = volume; src.pitch = pitch; src.panStereo = 0f; src.ignoreListenerPause = true; src.Play();
        }

        AudioSource Free()
        {
            foreach (var s in pool) if (!s.isPlaying) return s;
            return null;
        }

        readonly Dictionary<string, AudioClip[]> babbles = new Dictionary<string, AudioClip[]>();

        /// <summary>Konuşma mırıltısı: hece hece kısa tonlar. Her karakterin kendi perdesi (karakter başına 6 hazır çeşit).</summary>
        public void Babble(string speaker, int length, bool whisper)
        {
            if (Time.unscaledTime - lastBabble < 0.15f) return;
            lastBabble = Time.unscaledTime;
            string key = (speaker ?? "") + (whisper ? "_f" : "");
            if (!babbles.TryGetValue(key, out var set))
            {
                float basePitch = speaker == "Haldun" ? 0.62f : speaker == "Leyla" ? 1.35f : speaker == "Hilmi" ? 0.85f : speaker == "Selim" ? 1.5f : speaker == "Hasan" ? 0.75f : speaker == "Nuri Baba" ? 0.7f : speaker == "Subay" ? 0.8f : 0.95f;
                set = new AudioClip[6];
                for (int v = 0; v < set.Length; v++) set[v] = MakeBabble(basePitch, 3 + v, whisper);
                babbles[key] = set;
            }
            int idx = Mathf.Clamp(length / 12, 0, set.Length - 1);
            idx = Mathf.Clamp(idx + rnd.Next(-1, 2), 0, set.Length - 1);
            var src = Free(); if (src == null) return;
            src.clip = set[idx]; src.volume = (whisper ? 0.25f : 0.35f) * GameSettings.Sfx; src.pitch = 0.95f + (float)rnd.NextDouble() * 0.1f; src.panStereo = 0f; src.Play();
        }

        AudioClip MakeBabble(float basePitch, int syll, bool whisper)
        {
            var data = new float[(int)(syll * 0.085f * Rate)];
            int per = data.Length / syll;
            for (int s = 0; s < syll; s++)
            {
                float f = 210f * basePitch * (0.85f + (float)rnd.NextDouble() * 0.35f);
                float formant = 600f + (float)rnd.NextDouble() * 900f;
                for (int i = 0; i < per; i++)
                {
                    float t = i / (float)Rate;
                    float env = Mathf.Sin(Mathf.PI * i / per);
                    float saw = 2f * Mathf.Repeat(f * t, 1f) - 1f;
                    float v = whisper ? Noise() * 0.5f : saw * 0.6f;
                    data[s * per + i] = v * env * (0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * formant * t)) * 0.5f;
                }
            }
            var c = AudioClip.Create("mirilti", data.Length, 1, Rate, false);
            c.SetData(data, 0);
            return c;
        }

        // ---------------- Durum: gerilim ve müzik ----------------
        void Update()
        {
            if (GameInput.Down(GKey.M)) { MusicOn = !MusicOn; GameManager.Instance?.Push(MusicOn ? "Müzik açık" : "Müzik kapalı (efektler açık)", ToastKind.Info); }
            if (musicSrc != null) musicSrc.volume = GameSettings.Music;
            var gm = GameManager.Instance;
            if (gm == null)
            {
                // menü ve sığınak: sakin müzik, gerilim sesi yok
                tension.volume = 0f;
                if (music != null) music.SetState(MusicOn ? 0 : -1, false);
                return;
            }
            float det = 0f; bool investigating = false;
            foreach (var e in gm.Enemies)
            {
                if (e == null || e.IsDown) continue;
                if (e.IsDetectingPlayer && e.SeenPlayer != null)
                {
                    float dist = Vector3.Distance(e.transform.position, e.SeenPlayer.transform.position);
                    det = Mathf.Max(det, Mathf.Clamp01(e.DetectProgress / Mathf.Max(0.5f, dist)));
                }
                if (e.State == EnemyState.Investigate || e.State == EnemyState.RunToBell) investigating = true;
            }
            float tv = gm.AlarmActive || gm.Victory || gm.GameOver || gm.Paused ? 0f : det * 0.5f * GameSettings.Sfx;
            tension.volume = Mathf.Lerp(tension.volume, tv, 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime));
            tension.pitch = 0.8f + det * 0.9f;
            if (music != null)
            {
                int state = gm.AlarmActive ? 2 : (det > 0.05f || investigating || gm.Runner != null) ? 1 : 0;
                music.SetState(MusicOn && !gm.Victory ? state : -1, gm.CinematicPause);
            }
        }
    }

    /// <summary>
    /// Gerçek zamanlı müzik üreticisi (ses iş parçacığında çalışır, Unity API kullanmaz).
    /// Sakin: re–la demi ve Hicaz dizisinde seyrek ud benzeri tınılar (Karplus–Strong telli çalgı sentezi).
    /// Şüphe: kalp atışı gibi alçak nabız. Alarm: darbuka benzeri düm–tek ritmi ve gergin dem.
    /// </summary>
    public class MusicGenerator : MonoBehaviour
    {
        volatile int targetState = 0;
        volatile bool cinematic;
        float gCalm, gSus, gAlarm;
        double sampleRate = 44100;
        long n;
        readonly System.Random r = new System.Random(1920);

        // Hicaz (re): D Eb F# G A Bb C D
        static readonly int[] Pattern = { 2, 0, 1, 1, 2, 0, 1, 0 }; // 2 düm, 1 tek
        static readonly float[] Hicaz = { 146.83f, 155.56f, 185.0f, 196.0f, 220.0f, 233.08f, 261.63f, 293.66f };

        class Pluck { public float[] buf; public int idx; public float amp; public bool alive; }
        readonly Pluck[] plucks = new Pluck[6];
        long nextNote;
        float drumEnvLow, drumEnvHigh, beatEnv;
        long nextBeat, nextDrum;
        int drumStep;

        void Awake() { sampleRate = AudioSettings.outputSampleRate; for (int i = 0; i < plucks.Length; i++) plucks[i] = new Pluck(); }

        public void SetState(int s, bool cine) { targetState = s; cinematic = cine; }

        void Trigger(float freq, float amp)
        {
            foreach (var p in plucks)
            {
                if (p.alive) continue;
                int len = Mathf.Max(2, (int)(sampleRate / freq));
                if (p.buf == null || p.buf.Length != len) p.buf = new float[len];
                for (int i = 0; i < len; i++) p.buf[i] = (float)(r.NextDouble() * 2 - 1);
                p.idx = 0; p.amp = amp; p.alive = true;
                return;
            }
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            int st = targetState;
            float tc = st == 0 ? 1f : st == 1 ? 0.55f : st == 2 ? 0.25f : 0f;
            float ts = st == 1 ? 1f : 0f, ta = st == 2 ? 1f : 0f;
            if (cinematic) { tc = Mathf.Min(tc, 0.6f); ts = 0f; ta = 0f; }
            float k = 1f / (float)(sampleRate * 1.5f);
            int frames = data.Length / channels;
            for (int f = 0; f < frames; f++, n++)
            {
                gCalm += (tc - gCalm) * k * 3f; gSus += (ts - gSus) * k * 3f; gAlarm += (ta - gAlarm) * k * 4f;
                double t = n / sampleRate;
                // dem: re ve la, yavaş nefes
                float drone = (Mathf.Sin((float)(2 * Mathf.PI * 73.42 * t)) + Mathf.Sin((float)(2 * Mathf.PI * 110.0 * t)) * 0.6f) * (0.6f + 0.4f * Mathf.Sin((float)(2 * Mathf.PI * 0.08 * t)));
                float s = drone * 0.05f * (gCalm + gSus * 0.8f + gAlarm * 0.6f);
                if (gAlarm > 0.01f) s += Mathf.Sin((float)(2 * Mathf.PI * 77.78 * t)) * 0.04f * gAlarm; // gergin yarım ton
                // ud benzeri tınılar (sakin)
                if (n >= nextNote)
                {
                    if (gCalm > 0.2f && r.NextDouble() < 0.7) Trigger(Hicaz[r.Next(Hicaz.Length)] * (r.NextDouble() < 0.3 ? 2f : 1f), 0.22f * gCalm);
                    nextNote = n + (long)(sampleRate * (0.45 + r.NextDouble() * 1.4));
                }
                float pl = 0f;
                foreach (var p in plucks)
                {
                    if (!p.alive) continue;
                    int i0 = p.idx, i1 = (p.idx + 1) % p.buf.Length;
                    float v = p.buf[i0];
                    p.buf[i0] = (p.buf[i0] + p.buf[i1]) * 0.4985f;
                    p.idx = i1;
                    pl += v * p.amp;
                    p.amp *= 0.99996f;
                    if (p.amp < 0.002f) p.alive = false;
                }
                s += pl;
                // şüphe: kalp atışı (60 vuruş/dk, çift vuruş)
                if (n >= nextBeat) { beatEnv = 1f; nextBeat = n + (long)(sampleRate * 1.0); }
                long since = n - (nextBeat - (long)sampleRate);
                if (since == (long)(sampleRate * 0.22)) beatEnv = 0.8f;
                beatEnv *= 0.9993f;
                s += Mathf.Sin((float)(2 * Mathf.PI * 52 * t)) * beatEnv * 0.25f * (gSus + gAlarm * 0.5f);
                // alarm: düm-tek ritmi (8'lik, 132 vuruş/dk)
                if (n >= nextDrum)
                {
                    int pv = Pattern[drumStep % Pattern.Length];
                    if (pv == 2) drumEnvLow = 1f; else if (pv == 1) drumEnvHigh = 1f;
                    drumStep++;
                    nextDrum = n + (long)(sampleRate * 60.0 / 132.0 / 2.0);
                }
                drumEnvLow *= 0.9992f; drumEnvHigh *= 0.9975f;
                float noise = (float)(r.NextDouble() * 2 - 1);
                s += (Mathf.Sin((float)(2 * Mathf.PI * (60 + 40 * drumEnvLow) * t)) * drumEnvLow * 0.4f + noise * drumEnvHigh * 0.18f) * gAlarm;
                s = Mathf.Clamp(s, -1f, 1f);
                for (int c = 0; c < channels; c++) data[f * channels + c] += s;
            }
        }
    }
}
