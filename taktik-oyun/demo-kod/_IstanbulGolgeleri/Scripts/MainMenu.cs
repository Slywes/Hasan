using System;
using UnityEngine;

namespace IstanbulGolgeleri
{
    /// <summary>
    /// Ana menü (v1.6). Arka planda Galata gecesi: kamera iki konum arasında yavaşça kayar, savaş gemisinin projektörü tarar,
    /// çatıda üç karakter bekler. Devam et · Yeni oyun · Kayıt yükle · Bölüm seç · Ayarlar · Emeği geçenler · Çıkış.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        [Header("Arka plan")]
        public Transform cameraRig;
        public Vector3 camFrom, camTo, lookFrom, lookTo;
        public float driftSeconds = 40f;
        public Transform searchlight;
        public float sweepAngle = 50f, sweepSpeed = 0.18f;

        enum Page { Main, Load, Chapters, Settings, Credits }
        Page page;
        string confirmText; Action confirmAction;
        SaveSlots.Meta latest;
        SaveSlots.Meta[] slots = new SaveSlots.Meta[SaveSlots.Count];
        float t0;
        Quaternion lightBase;

        void Awake()
        {
            if (GetComponent<AudioManager>() == null) gameObject.AddComponent<AudioManager>();
            GameSettings.ApplyOnce();
            Time.timeScale = 1f;
        }

        void Start()
        {
            t0 = Time.unscaledTime;
            if (searchlight != null) lightBase = searchlight.rotation;
            Refresh();
        }

        void Refresh()
        {
            latest = SaveSlots.Latest();
            for (int i = 0; i < SaveSlots.Count; i++) slots[i] = SaveSlots.Read(i);
        }

        void Update()
        {
            float t = Time.unscaledTime - t0;
            if (cameraRig != null)
            {
                float k = 0.5f - 0.5f * Mathf.Cos(t / driftSeconds * Mathf.PI * 2f); // ileri geri, yumuşak
                cameraRig.position = Vector3.Lerp(camFrom, camTo, k);
                cameraRig.rotation = Quaternion.LookRotation(Vector3.Lerp(lookFrom, lookTo, k) - cameraRig.position) * CineCam.Handheld(0.25f, 2f);
            }
            if (searchlight != null) searchlight.rotation = Quaternion.AngleAxis(Mathf.Sin(t * sweepSpeed * Mathf.PI * 2f) * sweepAngle, Vector3.up) * lightBase;
            if (GameInput.Down(GKey.Escape))
            {
                if (confirmText != null) confirmText = null;
                else if (page != Page.Main) page = Page.Main;
            }
        }

        void Ask(string text, Action a) { confirmText = text; confirmAction = a; }

        void OnGUI()
        {
            Vector2 sz = UIKit.Begin();
            float W = sz.x, H = sz.y, t = Time.unscaledTime - t0;
            // kenarlarda karartma: yazı okunur kalsın
            GUI.DrawTexture(new Rect(0, 0, W * 0.55f, H), HudArt.Gradient(new Color(0f, 0f, 0f, 0.55f), new Color(0f, 0f, 0f, 0.7f)));
            float a = Mathf.Clamp01((t - 0.3f) / 1.2f);
            Color prev = GUI.color; GUI.color = new Color(1f, 1f, 1f, a);

            // Başlık
            GUI.Label(new Rect(80f, H * 0.14f, 900f, 70f), "İSTANBUL GÖLGELERİ", UIKit.Label(58, UIKit.Paper, TextAnchor.UpperLeft, true));
            UIKit.Rect(new Rect(84f, H * 0.14f + 74f, 120f * a, 2f), UIKit.Gold);
            GUI.Label(new Rect(84f, H * 0.14f + 84f, 700f, 26f), "1920 · İşgal altında bir şehir, gölgelerde üç kişi", UIKit.Label(17, UIKit.Muted));

            float x = 70f, y = H * 0.36f, w = 420f, bh = 50f;
            if (confirmText == null)
            {
                switch (page)
                {
                    case Page.Main: Main(x, y, w, bh); break;
                    case Page.Load: Load(new Rect(x, y - 10f, 640f, 520f)); break;
                    case Page.Chapters: Chapters(new Rect(x, y - 10f, 640f, 560f)); break;
                    case Page.Settings: SettingsPanel.Draw(new Rect(x, y - 10f, 640f, 560f)); Back(x, y + 566f); break;
                    case Page.Credits: Credits(new Rect(x, y - 10f, 640f, 500f)); break;
                }
            }
            GUI.Label(new Rect(W - 330f, H - 34f, 310f, 20f), "Prototip v1.6 · gri kutu", UIKit.Label(12, UIKit.Muted, TextAnchor.MiddleRight));
            GUI.color = prev;
            if (confirmText != null) Confirm(W, H);
            UIKit.End();
        }

        void Main(float x, float y, float w, float bh)
        {
            if (latest != null)
            {
                if (UIKit.Button(new Rect(x, y, w, bh + 6f), "Devam et", true, latest.title + " · " + latest.date)) Flow.LoadSave(latest);
                y += bh + 12f;
            }
            if (UIKit.Button(new Rect(x, y, w, bh), "Yeni oyun"))
            {
                if (latest != null) Ask("Yeni oyun başlasın mı? Hikâye seçimlerin, ilişkiler ve teçhizat sıfırlanır. Kayıtların silinmez.", Flow.NewGame);
                else Flow.NewGame();
            }
            y += bh;
            if (UIKit.Button(new Rect(x, y, w, bh), "Kayıt yükle", latest != null)) { Refresh(); page = Page.Load; } y += bh;
            if (UIKit.Button(new Rect(x, y, w, bh), "Bölüm seç")) page = Page.Chapters; y += bh;
            if (UIKit.Button(new Rect(x, y, w, bh), "Ayarlar")) page = Page.Settings; y += bh;
            if (UIKit.Button(new Rect(x, y, w, bh), "Emeği geçenler")) page = Page.Credits; y += bh;
            if (UIKit.Button(new Rect(x, y, w, bh), "Çıkış")) Ask("Oyundan çıkılsın mı?", Quit);
        }

        void Back(float x, float y) { if (UIKit.Button(new Rect(x, y, 200f, 40f), "‹ Geri", true, null, 16)) page = Page.Main; }

        void Load(Rect r)
        {
            UIKit.Panel(r);
            GUI.Label(new Rect(r.x + 24f, r.y + 18f, r.width - 48f, 30f), "Kayıt yükle", UIKit.Title);
            float y = r.y + 62f;
            foreach (int s in new[] { SaveSlots.Auto, SaveSlots.Quick, 1, 2, 3 })
            {
                var m = slots[s];
                Rect row = new Rect(r.x + 16f, y, r.width - 32f, 74f);
                UIKit.Rect(row, new Color(1f, 1f, 1f, 0.035f));
                bool can = m != null && Flow.InBuild(m.scene);
                bool over = can && row.Contains(Event.current.mousePosition);
                if (over) UIKit.Rect(new Rect(row.x, row.y, 3f, row.height), UIKit.Gold);
                GUI.Label(new Rect(row.x + 14f, row.y + 6f, row.width - 120f, 22f), SaveSlots.Name(s) + (m != null ? "  ·  " + m.title : "  ·  boş"), UIKit.Label(16, over ? UIKit.Gold : can ? UIKit.Paper : UIKit.Muted, TextAnchor.UpperLeft, true));
                if (m != null) GUI.Label(new Rect(row.x + 14f, row.y + 30f, row.width - 120f, 40f), m.date + "  ·  " + UIKit.Time(m.playSeconds) + "\n" + m.objective, UIKit.Label(12, UIKit.Muted));
                if (m != null && UIKit.BoxButton(new Rect(row.xMax - 86f, row.y + 22f, 72f, 28f), "Sil"))
                {
                    int slot = s;
                    Ask(SaveSlots.Name(slot) + " silinsin mi?", () => { SaveSlots.Delete(slot); Refresh(); });
                }
                else if (can && GUI.Button(new Rect(row.x, row.y, row.width - 100f, row.height), GUIContent.none, GUIStyle.none)) Flow.LoadSave(m);
                y += 80f;
            }
            Back(r.x, r.yMax + 6f);
        }

        void Chapters(Rect r)
        {
            UIKit.Panel(r);
            GUI.Label(new Rect(r.x + 24f, r.y + 18f, r.width - 48f, 30f), "Bölüm seç", UIKit.Title);
            float y = r.y + 62f;
            foreach (var c in Flow.Chapters)
            {
                bool open = Flow.IsUnlocked(c.id), built = Flow.InBuild(c.scene);
                bool can = open && built;
                string sub = !open ? "Kilitli · önceki bölümü bitir" : !built ? (c.scene == null ? c.blurb : "Sahne kurulmamış: Unity menüsünden kur") : c.blurb;
                if (UIKit.Button(new Rect(r.x + 10f, y, r.width - 20f, 66f), c.title + "  ·  " + c.subtitle, can, sub)) Flow.LoadScene(c.scene);
                y += 72f;
            }
            if (Flow.InBuild("RihtimTesti") && UIKit.Button(new Rect(r.x + 10f, y, r.width - 20f, 56f), "Rıhtım Testi", true, "Geliştirici haritası: bütün karakterler ve sistemler")) Flow.LoadScene("RihtimTesti");
            y += 62f;
            if (UIKit.BoxButton(new Rect(r.x + 24f, r.yMax - 46f, 260f, 30f), "Bütün bölümleri aç (prototip)"))
                foreach (var c in Flow.Chapters) Flow.Unlock(c.id);
            Back(r.x, r.yMax + 6f);
        }

        void Credits(Rect r)
        {
            UIKit.Panel(r);
            GUI.Label(new Rect(r.x + 24f, r.y + 18f, r.width - 48f, 30f), "Emeği geçenler", UIKit.Title);
            string text =
                "<b>Yapım, yönetim ve oyun testi</b>\nİstanbul Gölgeleri ekibi\n\n" +
                "<b>Oyun tasarımı, bütün kod, araçlar ve belgeler</b>\nClaude (Anthropic) ile birlikte\n\n" +
                "<b>Müzik ve ses efektleri</b>\nOyun içinde gerçek zamanlı sentezlenir (Hicaz dizisi, Karplus–Strong telli çalgı)\n\n" +
                "<b>Geçici seslendirme</b>\nPiper TTS · tr_TR-dfki-medium sesi (CC BY-NC-SA 4.0, ticari olmayan). Satış sürümünde gerçek seslendirmeyle değişecek.\n\n" +
                "<b>Motor</b>\nUnity 6.3 LTS · URP\n\n" +
                "Bu oyun 1920 İstanbul'unda geçen kurgusal bir hikâyedir. İşgal güçleri bilerek bayraksız ve isimsiz bırakılmıştır.";
            GUI.Label(new Rect(r.x + 26f, r.y + 60f, r.width - 52f, r.height - 70f), text, UIKit.Label(14, UIKit.Paper));
            Back(r.x, r.yMax + 6f);
        }

        void Confirm(float W, float H)
        {
            UIKit.Rect(new Rect(0, 0, W, H), new Color(0f, 0f, 0f, 0.55f));
            Rect r = new Rect(W * 0.5f - 240f, H * 0.5f - 90f, 480f, 180f);
            UIKit.Panel(r);
            GUI.Label(new Rect(r.x + 26f, r.y + 24f, r.width - 52f, 80f), confirmText, UIKit.Label(16, null, TextAnchor.UpperCenter));
            if (UIKit.BoxButton(new Rect(r.x + 60f, r.yMax - 56f, 150f, 34f), "Evet")) { var a = confirmAction; confirmText = null; a?.Invoke(); }
            if (UIKit.BoxButton(new Rect(r.xMax - 210f, r.yMax - 56f, 150f, 34f), "Vazgeç")) confirmText = null;
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

namespace IstanbulGolgeleri
{
    /// <summary>Ateş ve lamba titremesi (menü, sığınak): yoğunluk ve hafif konum oynaması.</summary>
    public class LightFlicker : MonoBehaviour
    {
        public float baseIntensity = 2f, amount = 0.35f, speed = 9f;
        Light l; Vector3 basePos; float seed;
        void Awake() { l = GetComponent<Light>(); basePos = transform.localPosition; seed = UnityEngine.Random.value * 10f; if (l != null && baseIntensity <= 0f) baseIntensity = l.intensity; }
        void Update()
        {
            if (l == null) return;
            float t = Time.unscaledTime * speed + seed;
            float n = Mathf.PerlinNoise(t, seed) - 0.5f;
            l.intensity = baseIntensity * (1f + n * amount * 2f);
            transform.localPosition = basePos + new Vector3(Mathf.PerlinNoise(seed, t * 0.5f) - 0.5f, 0f, Mathf.PerlinNoise(t * 0.5f, seed + 3f) - 0.5f) * 0.04f;
        }
    }
}
