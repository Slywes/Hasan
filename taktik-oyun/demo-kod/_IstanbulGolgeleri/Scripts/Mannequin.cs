using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace IstanbulGolgeleri
{
    /// <summary>
    /// Prototip insan modeli (v1.1): gerçek oranlarda eklemli manken + kodla sürülen animasyon.
    /// Kaplama yok, şekil ve hareket var. Oyun başında kendini kurar (sahneye malzeme kaydı gerekmez).
    /// Sahibinden (PlayerUnit / Enemy) durumu okur: hız, çömelme, eylem pozu, taşıma, yerde yatma, nişan, körlük, sohbet.
    /// İleride iskeletli gerçek modele (Mixamo / Blender) geçince bu sınıfın yerini Animator alır, oyun kodu değişmez.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class Mannequin : MonoBehaviour
    {
        public enum Preset { Man, Haldun, Leyla, Hilmi, Selim, Guard, Officer, Civilian, Woman }

        public Preset preset = Preset.Man;
        public Color clothes = new Color(0.45f, 0.4f, 0.35f);
        public Color clothes2 = new Color(0.25f, 0.22f, 0.2f);
        public Color skin = new Color(0.86f, 0.68f, 0.52f);
        [Tooltip("Boy (m)")] public float height = 1.78f;
        [Tooltip("Omuz genişliği çarpanı")] public float bulk = 1f;
        [Tooltip("Sahibi olmayan figürler (sinematik setleri) için sabit poz: sit, row, lean, talk, kneel, look...")]
        public string fixedPose = "";
        [Tooltip("Sinematik konuşmacı adı (boşsa sahibinin adı ya da kök nesne adının ilk parçası)")]
        public string actorName = "";

        // ---------------- Sinematik oyunculuk (v1.5) ----------------
        // Konuşan karakter el-kol hareketiyle konuşur (oturuyorsa oturarak), yakındaki diğerleri başını ona çevirir.
        static string speakerName; static float speakerUntil; static int speakerSeed; static Mannequin speakerDirect;
        static readonly List<Mannequin> all = new List<Mannequin>();

        /// <summary>Bir replik başladı: o adı taşıyan figür konuşma jestleri yapar, diğerleri dinler.</summary>
        public static void SetSpeaker(string name, float duration, int seed = 0)
        {
            speakerName = string.IsNullOrEmpty(name) ? null : name; speakerDirect = null;
            speakerUntil = Time.unscaledTime + Mathf.Max(0.5f, duration);
            speakerSeed = seed != 0 ? seed : (name != null ? name.Length * 7 + (int)(Time.unscaledTime * 10f) : 0);
        }
        /// <summary>Adı başkalarıyla aynı olan figür için (ör. iki "Nöbetçi"): doğrudan bu manken konuşur.</summary>
        public static void SetSpeaker(Mannequin m, float duration)
        {
            if (m == null) return;
            speakerDirect = m; speakerName = m.ActorName;
            speakerUntil = Time.unscaledTime + Mathf.Max(0.5f, duration);
            speakerSeed = m.GetInstanceID() + (int)(Time.unscaledTime * 10f);
        }
        public static void ClearSpeaker() { speakerName = null; speakerDirect = null; }

        static bool SpeakerActive => speakerName != null && Time.unscaledTime < speakerUntil;

        public string ActorName
        {
            get
            {
                if (!string.IsNullOrEmpty(actorName)) return actorName;
                if (unit != null) return unit.displayName;
                if (enemy != null) return enemy.DisplayName;
                var root = transform.parent != null ? transform.parent : transform;
                string n = root.name; int i = n.IndexOf('_');
                return i > 0 ? n.Substring(0, i) : n;
            }
        }

        static Mannequin FindSpeaker()
        {
            if (!SpeakerActive) return null;
            if (speakerDirect != null && speakerDirect.isActiveAndEnabled) return speakerDirect;
            Mannequin best = null;
            for (int i = 0; i < all.Count; i++)
            {
                var m = all[i];
                if (m == null || !m.isActiveAndEnabled) continue;
                if (m.ActorName == speakerName) { best = m; if (m.unit == null && m.enemy == null) break; }
            }
            return best;
        }

        /// <summary>Bu adı taşıyan etkin figür (sahipsiz set figürü önce gelir).</summary>
        public static Mannequin FindActor(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            Mannequin best = null;
            for (int i = 0; i < all.Count; i++)
            {
                var m = all[i];
                if (m == null || !m.isActiveAndEnabled || m.ActorName != name) continue;
                if (m.unit == null && m.enemy == null) return m;
                if (best == null) best = m;
            }
            return best;
        }

        /// <summary>Şu an konuşan figür (yoksa null).</summary>
        public static Mannequin CurrentSpeaker => FindSpeaker();

        /// <summary>Yakındaki en yakın başka figür (dinleyen): yerde yatanlar sayılmaz.</summary>
        public static Mannequin NearestOther(Mannequin m, float radius)
        {
            if (m == null) return null;
            Mannequin best = null; float bd = radius * radius;
            for (int i = 0; i < all.Count; i++)
            {
                var o = all[i];
                if (o == null || o == m || !o.isActiveAndEnabled) continue;
                if (o.enemy != null && o.enemy.IsDown) continue;
                if (o.unit != null && o.unit.IsDead) continue;
                float d = (o.transform.position - m.transform.position).sqrMagnitude;
                if (d < bd) { bd = d; best = o; }
            }
            return best;
        }

        public Vector3 HeadPos => human != null && human.Head != null ? human.Head.position + Vector3.up * 0.1f : head != null ? head.position + Vector3.up * 0.08f : transform.position + Vector3.up * 1.65f;
        public Vector3 ChestPos => human != null && human.Chest != null ? human.Chest.position + Vector3.up * 0.1f : chest != null ? chest.position + Vector3.up * 0.1f : transform.position + Vector3.up * 1.3f;

        // ---------------- v2.0: gerçek insan modeli ----------------
        InsanGovde human;
        /// <summary>Gerçek insan modeliyle mi çiziliyor (Rocketbox)? Değilse manken.</summary>
        public bool IsHuman => human != null;
        public InsanGovde Human => human;
        float idleTimer, nextIdle = 9f;

        /// <summary>Bu figür için hangi gerçek model (Resources/Insan/{rol}).</summary>
        string RoleFor()
        {
            string an = ActorName ?? "";
            int h = Mathf.Abs((an + (enemy != null ? enemy.id : "") + transform.root.name).GetHashCode());
            switch (preset)
            {
                case Preset.Haldun: return "Haldun";
                case Preset.Leyla: return "Leyla";
                case Preset.Hilmi: return "Hilmi";
                case Preset.Selim: return "Selim";
                case Preset.Guard: return h % 2 == 0 ? "Muhafiz1" : "Muhafiz2";
                case Preset.Officer: return "Subay";
                case Preset.Woman: return an.Contains("Tutuklu") || h % 3 == 0 ? "Kadin2" : "Kadin1";
                case Preset.Civilian: return an.Contains("Nuri") ? "NuriBaba" : an.Contains("Hasan") ? "Hasan" : "Hasan";
                default: return an.Contains("Yorgo") ? "Muhafiz2" : an.Contains("Genç") ? "Selim" : "Hasan";
            }
        }

        bool TryHuman()
        {
            human = InsanGovde.Create(transform, RoleFor(), gameObject.layer);
            if (human == null) return false;
            Color khaki = new Color(0.72f, 0.74f, 0.55f);
            switch (preset)
            {
                case Preset.Haldun: human.AddHat(InsanGovde.Hat.Kasket, new Color(0.22f, 0.19f, 0.16f)); break;
                case Preset.Hilmi: human.AddHat(InsanGovde.Hat.Fes, new Color(0.62f, 0.1f, 0.09f)); break;
                case Preset.Selim: human.AddHat(InsanGovde.Hat.Kasket, new Color(0.32f, 0.33f, 0.36f)); break;
                case Preset.Guard: human.Tint(khaki); human.AddHat(InsanGovde.Hat.Kep, new Color(0.42f, 0.44f, 0.32f)); break;
                case Preset.Officer: human.Tint(new Color(0.55f, 0.55f, 0.62f)); human.AddHat(InsanGovde.Hat.SubayKep, new Color(0.16f, 0.16f, 0.2f)); break;
                case Preset.Civilian: if (!ActorName.Contains("Nuri")) human.AddHat(InsanGovde.Hat.Fes, new Color(0.6f, 0.12f, 0.1f)); break;
                case Preset.Man: human.AddHat(ActorName.Contains("Hasan") ? InsanGovde.Hat.Kasket : InsanGovde.Hat.Fes, ActorName.Contains("Hasan") ? new Color(0.3f, 0.25f, 0.18f) : new Color(0.6f, 0.12f, 0.1f)); break;
            }
            return true;
        }
        public Vector3 Facing { get { Vector3 f = transform.forward; f.y = 0f; return f.sqrMagnitude > 0.001f ? f.normalized : Vector3.forward; } }

        void OnEnable() { if (!all.Contains(this)) all.Add(this); }
        void OnDisable() { all.Remove(this); }

        // eklemler
        Transform hips, spine, chest, neck, head;
        Transform lSh, lEl, rSh, rEl, lHip, lKnee, rHip, rKnee;
        readonly Dictionary<Transform, Vector3> cur = new Dictionary<Transform, Vector3>();
        float hipsBaseY, phase, actionT;
        // v1.5 hareket katmanı: yumuşatılmış hız, ivme ve dönüş eğilmesi, bekleme kişiliği
        float smoothSpeed, prevSmooth, lastYaw, yawRate, leanFwd, leanSide, seed;
        string lastPose = "";
        bool lastStepSign;
        Vector3 lastPos;
        PlayerUnit unit; Enemy enemy;
        bool built;
        static readonly Dictionary<Color, Material> mats = new Dictionary<Color, Material>();
        readonly List<Renderer> clothesParts = new List<Renderer>();

        /// <summary>Kılık değiştirme: ana kıyafet rengini değiştirir.</summary>
        public void SetClothesColor(Color c)
        {
            if (human != null) { human.Tint(Color.Lerp(Color.white, c, 0.55f)); return; }
            foreach (var r in clothesParts) if (r != null) r.sharedMaterial = Mat(c);
        }

        void Awake() { Build(); }

        // ---------------- Kurulum ----------------
        public void Build()
        {
            if (built) return;
            built = true;
            unit = GetComponentInParent<PlayerUnit>();
            enemy = GetComponentInParent<Enemy>();
            // eski kapsül gövde kalıntılarını temizle
            foreach (var r in GetComponents<Renderer>()) r.enabled = false;
            // v2.0: indirilmiş gerçek insan modeli varsa onu kullan (yoksa aşağıdaki manken kurulur)
            if (TryHuman())
            {
                lastPos = transform.position;
                seed = Mathf.Abs(GetInstanceID() * 0.137f) % 10f;
                lastYaw = transform.eulerAngles.y;
                nextIdle = 7f + seed;
                return;
            }

            float k = height / 1.78f;
            float sw = 0.2f * bulk;            // omuz yarım genişliği
            float legLen = 0.46f * k, armUp = 0.29f * k, armLo = 0.27f * k;
            hipsBaseY = 0.95f * k;

            hips = Joint("Kalca", transform, new Vector3(0f, hipsBaseY, 0f));
            Part(hips, PrimitiveType.Cube, new Vector3(0f, 0.02f, 0f), new Vector3(0.32f * bulk, 0.16f, 0.2f), clothes2);
            spine = Joint("Bel", hips, new Vector3(0f, 0.08f, 0f));
            Part(spine, PrimitiveType.Capsule, new Vector3(0f, 0.12f, 0f), new Vector3(0.3f * bulk, 0.14f, 0.19f), clothes);
            chest = Joint("Gogus", spine, new Vector3(0f, 0.22f * k, 0f));
            Part(chest, PrimitiveType.Capsule, new Vector3(0f, 0.09f, 0f), new Vector3(0.38f * bulk, 0.16f, 0.22f), clothes);
            neck = Joint("Boyun", chest, new Vector3(0f, 0.24f * k, 0f));
            Part(neck, PrimitiveType.Cylinder, new Vector3(0f, 0.03f, 0f), new Vector3(0.09f, 0.04f, 0.09f), skin);
            head = Joint("Bas", neck, new Vector3(0f, 0.08f, 0f));
            Part(head, PrimitiveType.Sphere, new Vector3(0f, 0.1f, 0f), new Vector3(0.2f, 0.24f, 0.22f), skin);
            Part(head, PrimitiveType.Cube, new Vector3(0f, 0.09f, 0.1f), new Vector3(0.05f, 0.05f, 0.05f), skin * 0.92f); // burun: bakış yönü

            lSh = Joint("Omuz_Sol", chest, new Vector3(-sw, 0.18f * k, 0f));
            Part(lSh, PrimitiveType.Capsule, new Vector3(0f, -armUp * 0.5f, 0f), new Vector3(0.1f, armUp * 0.5f, 0.1f), clothes);
            lEl = Joint("Dirsek_Sol", lSh, new Vector3(0f, -armUp, 0f));
            Part(lEl, PrimitiveType.Capsule, new Vector3(0f, -armLo * 0.5f, 0f), new Vector3(0.085f, armLo * 0.5f, 0.085f), clothes);
            Part(lEl, PrimitiveType.Sphere, new Vector3(0f, -armLo - 0.04f, 0f), new Vector3(0.08f, 0.09f, 0.06f), skin);
            rSh = Joint("Omuz_Sag", chest, new Vector3(sw, 0.18f * k, 0f));
            Part(rSh, PrimitiveType.Capsule, new Vector3(0f, -armUp * 0.5f, 0f), new Vector3(0.1f, armUp * 0.5f, 0.1f), clothes);
            rEl = Joint("Dirsek_Sag", rSh, new Vector3(0f, -armUp, 0f));
            Part(rEl, PrimitiveType.Capsule, new Vector3(0f, -armLo * 0.5f, 0f), new Vector3(0.085f, armLo * 0.5f, 0.085f), clothes);
            var rHand = Part(rEl, PrimitiveType.Sphere, new Vector3(0f, -armLo - 0.04f, 0f), new Vector3(0.08f, 0.09f, 0.06f), skin);

            lHip = Joint("Kalca_Sol", hips, new Vector3(-0.1f * bulk, -0.04f, 0f));
            Part(lHip, PrimitiveType.Capsule, new Vector3(0f, -legLen * 0.5f, 0f), new Vector3(0.14f, legLen * 0.5f, 0.14f), clothes2);
            lKnee = Joint("Diz_Sol", lHip, new Vector3(0f, -legLen, 0f));
            Part(lKnee, PrimitiveType.Capsule, new Vector3(0f, -legLen * 0.5f, 0f), new Vector3(0.11f, legLen * 0.5f, 0.11f), clothes2);
            Part(lKnee, PrimitiveType.Cube, new Vector3(0f, -legLen - 0.02f, 0.05f), new Vector3(0.1f, 0.06f, 0.24f), new Color(0.15f, 0.12f, 0.1f));
            rHip = Joint("Kalca_Sag", hips, new Vector3(0.1f * bulk, -0.04f, 0f));
            Part(rHip, PrimitiveType.Capsule, new Vector3(0f, -legLen * 0.5f, 0f), new Vector3(0.14f, legLen * 0.5f, 0.14f), clothes2);
            rKnee = Joint("Diz_Sag", rHip, new Vector3(0f, -legLen, 0f));
            Part(rKnee, PrimitiveType.Capsule, new Vector3(0f, -legLen * 0.5f, 0f), new Vector3(0.11f, legLen * 0.5f, 0.11f), clothes2);
            Part(rKnee, PrimitiveType.Cube, new Vector3(0f, -legLen - 0.02f, 0.05f), new Vector3(0.1f, 0.06f, 0.24f), new Color(0.15f, 0.12f, 0.1f));

            Accessories(rHand.transform);
            lastPos = transform.position;
            seed = Mathf.Abs(GetInstanceID() * 0.137f) % 10f;
            lastYaw = transform.eulerAngles.y;
        }

        void Accessories(Transform rHand)
        {
            Color dark = new Color(0.14f, 0.13f, 0.12f), metal = new Color(0.45f, 0.46f, 0.5f), wood = new Color(0.35f, 0.24f, 0.15f);
            switch (preset)
            {
                case Preset.Haldun:
                    Part(chest, PrimitiveType.Cube, new Vector3(0f, 0.08f, -0.15f), new Vector3(0.4f, 0.32f, 0.1f), new Color(0.42f, 0.3f, 0.18f)); // semer
                    Part(rHand.parent, PrimitiveType.Cylinder, new Vector3(0f, -0.4f, 0.05f), new Vector3(0.025f, 0.08f, 0.025f), metal);       // kanca sapı
                    Part(rHand.parent, PrimitiveType.Cube, new Vector3(0f, -0.48f, 0.1f), new Vector3(0.02f, 0.02f, 0.1f), metal);              // kanca ucu
                    Part(head, PrimitiveType.Cylinder, new Vector3(0f, 0.2f, 0f), new Vector3(0.2f, 0.02f, 0.2f), dark);                         // takke
                    break;
                case Preset.Leyla:
                    Part(hips, PrimitiveType.Cylinder, new Vector3(0f, -0.3f, 0f), new Vector3(0.42f, 0.3f, 0.36f), clothes2);                  // uzun etek
                    Part(head, PrimitiveType.Cylinder, new Vector3(0f, 0.22f, 0f), new Vector3(0.36f, 0.012f, 0.36f), clothes2 * 0.8f);          // geniş şapka
                    Part(head, PrimitiveType.Cylinder, new Vector3(0f, 0.25f, 0f), new Vector3(0.18f, 0.04f, 0.18f), clothes2 * 0.8f);
                    Part(head, PrimitiveType.Sphere, new Vector3(0f, 0.12f, -0.1f), new Vector3(0.14f, 0.14f, 0.1f), new Color(0.2f, 0.12f, 0.08f)); // topuz
                    break;
                case Preset.Hilmi:
                    Part(head, PrimitiveType.Cylinder, new Vector3(0f, 0.24f, 0f), new Vector3(0.15f, 0.06f, 0.15f), new Color(0.65f, 0.12f, 0.1f)); // fes
                    Part(head, PrimitiveType.Cube, new Vector3(0f, 0.12f, 0.11f), new Vector3(0.14f, 0.02f, 0.01f), dark);                     // gözlük
                    Rifle(chest, new Vector3(0.05f, 0.05f, -0.16f), Quaternion.Euler(0f, 0f, 25f), wood, metal);                                 // sırtta Mauser
                    Part(chest, PrimitiveType.Cube, new Vector3(0f, -0.05f, 0.12f), new Vector3(0.34f, 0.3f, 0.02f), clothes2);                 // yelek
                    break;
                case Preset.Selim:
                    Part(head, PrimitiveType.Cylinder, new Vector3(0f, 0.2f, 0.02f), new Vector3(0.22f, 0.03f, 0.24f), clothes2);               // kasket
                    Part(head, PrimitiveType.Cube, new Vector3(0f, 0.19f, 0.12f), new Vector3(0.14f, 0.015f, 0.08f), clothes2);
                    Part(chest, PrimitiveType.Cube, new Vector3(0.18f, -0.15f, 0.05f), new Vector3(0.06f, 0.25f, 0.2f), new Color(0.85f, 0.82f, 0.7f)); // gazete çantası
                    break;
                case Preset.Guard:
                    Part(head, PrimitiveType.Cylinder, new Vector3(0f, 0.21f, 0f), new Vector3(0.21f, 0.05f, 0.21f), clothes2);                 // kep
                    Part(head, PrimitiveType.Cube, new Vector3(0f, 0.18f, 0.11f), new Vector3(0.16f, 0.015f, 0.07f), dark);
                    Rifle(rEl, new Vector3(0.03f, -0.3f, 0.12f), Quaternion.Euler(80f, 0f, 0f), wood, metal);                                   // elinde tüfek
                    Part(hips, PrimitiveType.Cube, new Vector3(0f, 0.08f, 0f), new Vector3(0.34f, 0.04f, 0.22f), dark);                         // kemer
                    break;
                case Preset.Officer:
                    Part(head, PrimitiveType.Cylinder, new Vector3(0f, 0.22f, 0f), new Vector3(0.24f, 0.05f, 0.24f), clothes2);                 // şapka
                    Part(head, PrimitiveType.Cube, new Vector3(0f, 0.19f, 0.12f), new Vector3(0.18f, 0.015f, 0.08f), dark);
                    Part(hips, PrimitiveType.Cylinder, new Vector3(0f, -0.25f, 0f), new Vector3(0.38f, 0.22f, 0.3f), clothes);                  // palto eteği
                    Part(chest, PrimitiveType.Cube, new Vector3(0f, 0.08f, 0.11f), new Vector3(0.1f, 0.02f, 0.02f), new Color(0.85f, 0.65f, 0.2f)); // nişan
                    Part(hips, PrimitiveType.Cube, new Vector3(0f, 0.08f, 0f), new Vector3(0.34f, 0.04f, 0.22f), new Color(0.85f, 0.65f, 0.2f)); // altın kemer
                    break;
                case Preset.Civilian:
                    Part(head, PrimitiveType.Cylinder, new Vector3(0f, 0.22f, 0f), new Vector3(0.15f, 0.05f, 0.15f), new Color(0.6f, 0.12f, 0.1f)); // fes
                    break;
                case Preset.Woman:
                    Part(hips, PrimitiveType.Cylinder, new Vector3(0f, -0.3f, 0f), new Vector3(0.42f, 0.3f, 0.36f), clothes2);
                    Part(head, PrimitiveType.Sphere, new Vector3(0f, 0.12f, -0.1f), new Vector3(0.14f, 0.14f, 0.1f), new Color(0.2f, 0.12f, 0.08f));
                    break;
            }
        }

        void Rifle(Transform parent, Vector3 pos, Quaternion rot, Color wood, Color metal)
        {
            var r = new GameObject("Tufek").transform;
            r.SetParent(parent, false); r.localPosition = pos; r.localRotation = rot;
            Part(r, PrimitiveType.Cube, new Vector3(0f, -0.15f, 0f), new Vector3(0.05f, 0.5f, 0.07f), wood);
            Part(r, PrimitiveType.Cylinder, new Vector3(0f, 0.25f, 0f), new Vector3(0.025f, 0.3f, 0.025f), metal);
        }

        Transform Joint(string n, Transform parent, Vector3 localPos)
        {
            var t = new GameObject(n).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            cur[t] = Vector3.zero;
            return t;
        }

        GameObject Part(Transform parent, PrimitiveType type, Vector3 localPos, Vector3 scale, Color c)
        {
            var go = GameObject.CreatePrimitive(type);
            var col = go.GetComponent<Collider>(); if (col != null) Destroy(col);
            go.name = "Parca";
            go.layer = gameObject.layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = Mat(c);
            if (c == clothes) clothesParts.Add(r);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return go;
        }

        static Material Mat(Color c)
        {
            Material m;
            if (mats.TryGetValue(c, out m) && m != null) return m;
            Shader s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) s = Shader.Find("Standard");
            m = new Material(s) { color = c };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.2f);
            mats[c] = m;
            return m;
        }

        // ---------------- Animasyon ----------------
        struct Pose
        {
            public float hipsY;                  // kalça yüksekliği farkı
            public Vector3 spine, chest, head;   // gövde
            public Vector3 lSh, lEl, rSh, rEl;   // kollar
            public Vector3 lHip, lKnee, rHip, rKnee;
        }

        void LateUpdate()
        {
            if (!built) return;
            float dt = Time.deltaTime;
            // Sinematiklerde zaman durur: sahipsiz figürler ve oyuncular yine de nefes alsın, konuşsun
            if (dt <= 0f && ((unit == null && enemy == null) || (GameManager.Instance != null && GameManager.Instance.CinematicPause))) dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;

            // hız: ajandan, yoksa konum farkından
            float speed;
            NavMeshAgent ag = unit != null ? unit.Agent : enemy != null ? enemy.Agent : null;
            if (ag != null && ag.enabled) { Vector3 v = ag.velocity; v.y = 0f; speed = v.magnitude; }
            else { Vector3 d = transform.position - lastPos; d.y = 0f; speed = d.magnitude / dt; }
            lastPos = transform.position;
            if (speed > 12f) speed = 0f; // ışınlanma
            if (unit == null && enemy == null && !string.IsNullOrEmpty(fixedPose)) speed = 0f; // kayıktaki figür yürümez

            string pose = CurrentPose(out bool crouch, out bool carry);
            if (pose != lastPose) { actionT = 0f; lastPose = pose; }
            actionT += dt;

            // yumuşak hız, ivme ve dönüş hızı: gövde hızlanınca öne, yavaşlayınca geriye, dönüşte içe eğilir
            smoothSpeed = Mathf.Lerp(smoothSpeed, speed, 1f - Mathf.Exp(-9f * dt));
            float accel = (smoothSpeed - prevSmooth) / dt; prevSmooth = smoothSpeed;
            float yaw = transform.eulerAngles.y;
            yawRate = Mathf.Lerp(yawRate, Mathf.DeltaAngle(lastYaw, yaw) / dt, 1f - Mathf.Exp(-10f * dt)); lastYaw = yaw;
            float lk = 1f - Mathf.Exp(-6f * dt);
            leanFwd = Mathf.Lerp(leanFwd, Mathf.Clamp(accel * 1.8f, -9f, 11f), lk);
            leanSide = Mathf.Lerp(leanSide, Mathf.Clamp(-yawRate * 0.035f * Mathf.Clamp01(smoothSpeed / 2f), -11f, 11f), lk);

            Pose p = Locomotion(smoothSpeed, crouch, dt);
            if (pose == "idle" || pose == "run") Idle(ref p, smoothSpeed, crouch);
            p.spine.x += leanFwd; p.spine.z += leanSide; p.chest.z += leanSide * 0.4f; p.head.z -= leanSide * 0.7f; p.head.x -= leanFwd * 0.5f;
            // ayak sesi: her adımda (yürüyüş döngüsünün yarısı)
            bool sgn = Mathf.Sin(phase) >= 0f;
            if (sgn != lastStepSign && speed > 0.4f && pose != "dead")
            {
                float vol = crouch ? 0.12f : speed > 4.2f ? 0.75f : 0.35f;
                if (enemy != null) vol *= 0.8f;
                AudioManager.Instance?.Play("step", transform.position, vol, 0.15f, 26f);
            }
            lastStepSign = sgn;
            if (human != null) { DriveHuman(pose, crouch, carry, dt); return; }
            if (carry) Carry(ref p);
            Action(pose, ref p);
            Reactions(pose, ref p);
            Acting(pose, speed, ref p);

            float rate = pose == "stab" || pose == "aim" || pose == "stabbed" ? 22f : pose == "grabbed" ? 16f : 12f;
            float kk = 1f - Mathf.Exp(-rate * dt);
            hips.localPosition = Vector3.Lerp(hips.localPosition, new Vector3(0f, hipsBaseY + p.hipsY, 0f), kk);
            Apply(spine, p.spine, kk); Apply(chest, p.chest, kk); Apply(neck, p.head * 0.4f, kk); Apply(head, p.head * 0.6f, kk);
            Apply(lSh, p.lSh, kk); Apply(lEl, p.lEl, kk); Apply(rSh, p.rSh, kk); Apply(rEl, p.rEl, kk);
            Apply(lHip, p.lHip, kk); Apply(lKnee, p.lKnee, kk); Apply(rHip, p.rHip, kk); Apply(rKnee, p.rKnee, kk);
        }

        /// <summary>Konuşma jestleri ve dinleyenin başını konuşana çevirmesi (oyuncu, muhafız ya da set figürü).</summary>
        void Acting(string pose, float speed, ref Pose p)
        {
            if (!SpeakerActive || pose == "dead" || pose == "stab" || pose == "choke" || pose == "aim" || pose == "climb") return;
            var sp = FindSpeaker();
            if (sp == null) return;
            float t = Time.unscaledTime;
            if (sp == this)
            {
                if (speed > 0.6f) { p.head.x -= Mathf.Abs(Mathf.Sin(t * 5f)) * 4f; return; }
                bool armsBusy = pose == "row" || pose == "kneel" || pose == "interact";
                int g = Mathf.Abs(speakerSeed) % 4;
                float a = Mathf.Sin(t * 3.3f), b = Mathf.Sin(t * 2.1f + 1.3f);
                p.head.x += Mathf.Sin(t * 4.6f) * 4f + 3f; p.head.y += Mathf.Sin(t * 1.3f) * 7f;
                p.chest.y += Mathf.Sin(t * 1.1f) * 4f;
                if (armsBusy) return;
                switch (g)
                {
                    case 0: // açık avuç, anlatır
                        p.rSh = new Vector3(-45f + a * 14f, 0f, -8f); p.rEl = new Vector3(-65f + b * 15f, -20f, 0f);
                        p.lSh = new Vector3(-25f + b * 8f, 0f, 10f); p.lEl = new Vector3(-50f, 10f, 0f);
                        break;
                    case 1: // elini göğsüne koyar
                        p.lSh = new Vector3(-55f, 0f, -18f); p.lEl = new Vector3(-115f, 0f, 0f);
                        p.rSh = new Vector3(-30f + a * 10f, 0f, -6f); p.rEl = new Vector3(-45f + b * 10f, 0f, 0f);
                        p.spine.x += 4f;
                        break;
                    case 2: // işaret eder, kararlı
                        p.rSh = new Vector3(-82f + a * 4f, 0f, -4f); p.rEl = new Vector3(-12f, 0f, 0f);
                        p.lSh = new Vector3(-10f, 0f, 6f); p.lEl = new Vector3(-20f, 0f, 0f);
                        p.head.x -= 4f;
                        break;
                    default: // iki elle, heyecanlı
                        p.rSh = new Vector3(-50f + a * 18f, 0f, -14f); p.rEl = new Vector3(-70f + b * 18f, 0f, 0f);
                        p.lSh = new Vector3(-50f - a * 16f, 0f, 14f); p.lEl = new Vector3(-70f - b * 16f, 0f, 0f);
                        break;
                }
                return;
            }
            // Dinleyen: konuşana döner (yakındaysa)
            Vector3 d = sp.transform.position - transform.position; d.y = 0f;
            if (d.sqrMagnitude > 14f * 14f || d.sqrMagnitude < 0.01f) return;
            float yaw = Vector3.SignedAngle(transform.forward, d, Vector3.up);
            yaw = Mathf.Clamp(yaw, -75f, 75f);
            p.head.y = yaw * 0.7f; p.chest.y += yaw * 0.25f;
            p.head.x += Mathf.Sin(t * 0.8f + GetInstanceID()) * 2f;
        }

        // ================= v2.0: gerçek insan sürüşü =================
        static readonly string[] TalkStates = { "Konus", "Konus2", "KonusSakin", "KonusCoskulu" };

        void DriveHuman(string pose, bool crouch, bool carry, float dt)
        {
            var h = human;
            var gm = GameManager.Instance;
            bool cine = (unit == null && enemy == null) || (gm != null && gm.CinematicPause);
            h.UseUnscaledTime(cine);
            float t = Time.unscaledTime;

            // ---- ölü / baygın: yerde ragdoll, taşınırken omuzda
            if (pose == "dead")
            {
                bool carried = enemy != null && enemy.CarriedBy != null;
                if (carried)
                {
                    if (h.RagdollOn) h.SetRagdoll(false);
                    transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    transform.localPosition = new Vector3(0f, -0.1f, -0.85f);
                    h.Play("Hareket", 0.1f, 0f, true); h.SetSpeed(0f, 0f);
                    h.Set(InsanGovde.K.RArmFwd, 0.9f); h.Set(InsanGovde.K.LArmFwd, 0.9f);
                    h.Set(InsanGovde.K.RLegFwd, 0.5f); h.Set(InsanGovde.K.LLegFwd, 0.45f);
                    h.Set(InsanGovde.K.RKnee, 0.35f); h.Set(InsanGovde.K.LKnee, 0.3f);
                    h.Set(InsanGovde.K.HeadDown, 0.6f);
                    h.ApplyMuscles();
                    return;
                }
                transform.localRotation = Quaternion.identity; transform.localPosition = Vector3.zero;
                if (!h.RagdollOn) h.SetRagdoll(true, transform.forward * 0.8f + Vector3.up * 0.2f);
                h.TickRagdoll(dt);
                return;
            }
            if (h.RagdollOn) { h.SetRagdoll(false); transform.localRotation = Quaternion.identity; transform.localPosition = Vector3.zero; }

            // ---- temel durum: hareket, çömelme, oturma, konuşma
            var sp = FindSpeaker();
            bool speaking = SpeakerActive && sp == this;
            bool action = pose != "idle" && pose != "run" && pose != "look" && pose != "sit" && pose != "row" && pose != "lean" && pose != "talk";
            bool still = smoothSpeed < 0.35f;
            string state = crouch ? "ComelHareket" : "Hareket";
            if (pose == "sit" || pose == "row") state = h.HasState("Otur") ? "Otur" : "Hareket";
            else if (still && !action && (speaking || pose == "talk")) state = TalkStates[Mathf.Abs(speakerSeed + GetInstanceID()) % TalkStates.Length];
            else if (still && pose == "look") state = "EtrafaBak";
            h.SetSpeed(crouch ? 0f : smoothSpeed, crouch ? smoothSpeed : 0f);

            // bekleme çeşitleri: kişiliğe göre ara sıra esner, kafa kaşır, etrafa bakar
            if (state == "Hareket" && still && pose == "idle" && !speaking && !cine)
            {
                idleTimer += dt;
                if (idleTimer > nextIdle)
                {
                    idleTimer = 0f; nextIdle = 9f + (seed * 1.7f) % 8f;
                    string v = PickIdleVariant();
                    if (v != null) { h.Play(v, 0.35f, 3.6f); }
                }
                if (h.Locked) { HumanOverlay(pose, carry, t); h.ApplyMuscles(); return; }
            }
            else idleTimer = 0f;
            h.Play(state, still ? 0.3f : 0.18f, 0f, !still || action || speaking);

            HumanOverlay(pose, carry, t);
            // çömelerek yürürken gövde eğik ve alçak
            if (crouch && !still)
            {
                h.Set(InsanGovde.K.SpineFwd, 0.45f, 0.8f); h.Set(InsanGovde.K.ChestFwd, 0.25f, 0.8f);
                h.Set(InsanGovde.K.RKnee, 0.55f, 0.7f); h.Set(InsanGovde.K.LKnee, 0.55f, 0.7f);
                h.Set(InsanGovde.K.RLegFwd, 0.25f, 0.5f); h.Set(InsanGovde.K.LLegFwd, 0.25f, 0.5f);
                h.Set(InsanGovde.K.HeadDown, -0.25f, 0.6f);
                h.Drop(0.32f, 1f);
            }
            h.ApplyMuscles();
        }

        string PickIdleVariant()
        {
            if (enemy != null)
            {
                switch (enemy.trait)
                {
                    case Trait.Tembel: return seed > 5f ? "Esne" : "KafaKasi";
                    case Trait.Dikkatli: return "EtrafaBak";
                    case Trait.Korkak: return "Sinirli";
                    case Trait.Cesur: return "Ofkeli";
                    case Trait.Merakli: return "EtrafaBak";
                }
                return seed > 6f ? "Oksur" : seed > 3f ? "Bekle2" : "Toz";
            }
            if (unit != null) return preset == Preset.Hilmi ? "Dusun" : preset == Preset.Leyla ? "Bekle2" : preset == Preset.Haldun ? "EtrafaBak" : "Toz";
            return "Bekle2";
        }

        /// <summary>Animasyonun üstüne eylem ve tepki kas pozları (bıçak, boğma, nişan, fırlatma, taşıma, kurban, dinleme...).</summary>
        void HumanOverlay(string pose, bool carry, float t)
        {
            var h = human;
            float pr = unit != null && unit.InAction ? unit.ActionProgress : Mathf.Clamp01(actionT / 0.8f);
            float at = actionT;
            switch (pose)
            {
                case "stab":
                {
                    float grab = Mathf.Clamp01(pr / 0.25f), wind = Mathf.Clamp01((pr - 0.15f) / 0.3f), hit = Mathf.Clamp01((pr - 0.5f) / 0.12f);
                    hit = 1f - (1f - hit) * (1f - hit);
                    h.Set(InsanGovde.K.LArmFwd, 0.85f, grab); h.Set(InsanGovde.K.LArmUp, 0.25f, grab); h.Set(InsanGovde.K.LElbow, 0.55f, grab);
                    h.Set(InsanGovde.K.RArmFwd, Mathf.Lerp(-0.1f, 0.95f, hit), Mathf.Max(wind, hit)); h.Set(InsanGovde.K.RArmUp, Mathf.Lerp(0.75f, 0.2f, hit), Mathf.Max(wind, hit));
                    h.Set(InsanGovde.K.RElbow, Mathf.Lerp(0.85f, 0.1f, hit), Mathf.Max(wind, hit));
                    h.Set(InsanGovde.K.SpineFwd, Mathf.Lerp(-0.1f, 0.35f, hit), 0.8f); h.Set(InsanGovde.K.ChestTwist, Mathf.Lerp(-0.4f, 0.3f, hit), 0.8f);
                    h.Set(InsanGovde.K.RKnee, 0.25f * grab, 0.6f); h.Set(InsanGovde.K.LKnee, 0.35f * grab, 0.6f); h.Drop(0.08f * grab);
                    break;
                }
                case "choke":
                {
                    float lk = Mathf.Clamp01(pr / 0.2f), sh = Mathf.Sin(at * 16f) * 0.08f * (1f - pr);
                    h.Set(InsanGovde.K.LArmFwd, 0.8f, lk); h.Set(InsanGovde.K.LArmUp, 0.35f, lk); h.Set(InsanGovde.K.LElbow, 0.95f + sh, lk);
                    h.Set(InsanGovde.K.RArmFwd, 0.75f, lk); h.Set(InsanGovde.K.RArmUp, 0.3f, lk); h.Set(InsanGovde.K.RElbow, 0.9f - sh, lk);
                    h.Set(InsanGovde.K.SpineFwd, Mathf.Lerp(0.2f, -0.35f, pr), 0.9f); h.Set(InsanGovde.K.ChestTwist, Mathf.Sin(at * 9f) * 0.15f * (1f - pr), 0.6f);
                    h.Set(InsanGovde.K.RKnee, 0.45f * pr, 0.8f); h.Set(InsanGovde.K.LKnee, 0.55f * pr, 0.8f); h.Drop(0.16f * pr);
                    break;
                }
                case "grabbed":
                {
                    float p = attackerProgress, sh = Mathf.Sin(at * 19f) * 0.12f * (1f - p * 0.8f);
                    h.Set(InsanGovde.K.RArmFwd, 0.55f + sh, 1f); h.Set(InsanGovde.K.RArmUp, 0.65f, 1f); h.Set(InsanGovde.K.RElbow, 0.95f, 1f);
                    h.Set(InsanGovde.K.LArmFwd, 0.55f - sh, 1f); h.Set(InsanGovde.K.LArmUp, 0.65f, 1f); h.Set(InsanGovde.K.LElbow, 0.95f, 1f);
                    h.Set(InsanGovde.K.HeadDown, -0.6f + sh, 1f); h.Set(InsanGovde.K.SpineFwd, -0.3f, 1f);
                    h.Set(InsanGovde.K.RKnee, 0.7f * p, 1f); h.Set(InsanGovde.K.LKnee, 0.6f * p, 1f); h.Set(InsanGovde.K.RLegFwd, 0.3f * p, 1f); h.Drop(0.38f * p);
                    break;
                }
                case "stabbed":
                {
                    float hit = Mathf.Clamp01((attackerProgress - 0.5f) / 0.15f);
                    h.Set(InsanGovde.K.SpineFwd, -0.5f * hit, 1f); h.Set(InsanGovde.K.HeadDown, -0.7f * hit, 1f);
                    h.Set(InsanGovde.K.RArmUp, 0.5f * hit, 1f); h.Set(InsanGovde.K.LArmUp, 0.5f * hit, 1f);
                    h.Set(InsanGovde.K.RKnee, 0.3f * hit, 1f); h.Set(InsanGovde.K.LKnee, 0.2f * hit, 1f);
                    break;
                }
                case "aim":
                {
                    float k = Mathf.Clamp01(at / 0.25f);
                    h.Set(InsanGovde.K.RArmFwd, 0.85f, k); h.Set(InsanGovde.K.RArmUp, 0.15f, k); h.Set(InsanGovde.K.RElbow, 0.4f, k);
                    h.Set(InsanGovde.K.LArmFwd, 0.95f, k); h.Set(InsanGovde.K.LArmUp, 0.05f, k); h.Set(InsanGovde.K.LElbow, 0.15f, k);
                    h.Set(InsanGovde.K.ChestTwist, -0.25f, k); h.Set(InsanGovde.K.HeadDown, 0.12f, k);
                    break;
                }
                case "throw":
                {
                    float k = Mathf.Clamp01(at / 0.3f);
                    h.Set(InsanGovde.K.RArmUp, Mathf.Lerp(0.95f, 0.3f, k), 1f); h.Set(InsanGovde.K.RArmFwd, Mathf.Lerp(-0.4f, 0.95f, k), 1f);
                    h.Set(InsanGovde.K.RElbow, Mathf.Lerp(0.75f, 0.05f, k), 1f); h.Set(InsanGovde.K.SpineFwd, Mathf.Lerp(-0.2f, 0.35f, k), 0.9f);
                    h.Set(InsanGovde.K.ChestTwist, Mathf.Lerp(-0.5f, 0.35f, k), 0.9f); h.Set(InsanGovde.K.LArmFwd, 0.5f, 0.7f);
                    break;
                }
                case "kneel":
                {
                    float w = Mathf.Sin(at * 7f) * 0.1f;
                    h.Set(InsanGovde.K.RLegFwd, 0.9f, 1f); h.Set(InsanGovde.K.RKnee, 0.95f, 1f); h.Set(InsanGovde.K.LLegFwd, 0.1f, 1f); h.Set(InsanGovde.K.LKnee, 0.95f, 1f);
                    h.Drop(0.5f, 1f); h.Set(InsanGovde.K.SpineFwd, 0.45f, 1f); h.Set(InsanGovde.K.HeadDown, 0.45f, 1f);
                    h.Set(InsanGovde.K.RArmFwd, 0.65f + w, 1f); h.Set(InsanGovde.K.RElbow, 0.55f, 1f); h.Set(InsanGovde.K.LArmFwd, 0.55f - w, 1f); h.Set(InsanGovde.K.LElbow, 0.5f, 1f);
                    break;
                }
                case "interact":
                    h.Set(InsanGovde.K.RArmFwd, 0.65f + Mathf.Sin(at * 6f) * 0.06f, 0.9f); h.Set(InsanGovde.K.RElbow, 0.45f, 0.9f); h.Set(InsanGovde.K.SpineFwd, 0.2f, 0.7f); h.Set(InsanGovde.K.HeadDown, 0.3f, 0.7f);
                    break;
                case "shout":
                    h.Set(InsanGovde.K.RArmUp, 0.35f, 1f); h.Set(InsanGovde.K.LArmUp, 0.35f, 1f); h.Set(InsanGovde.K.RArmFwd, 0.4f, 1f); h.Set(InsanGovde.K.LArmFwd, 0.4f, 1f);
                    h.Set(InsanGovde.K.HeadDown, -0.35f, 1f); h.Set(InsanGovde.K.SpineFwd, -0.15f, 1f);
                    break;
                case "climb":
                {
                    float a = Mathf.Sin(at * 9f);
                    h.Set(InsanGovde.K.RArmUp, 0.95f, 1f); h.Set(InsanGovde.K.LArmUp, 0.95f, 1f); h.Set(InsanGovde.K.RArmFwd, 0.6f + a * 0.2f, 1f); h.Set(InsanGovde.K.LArmFwd, 0.6f - a * 0.2f, 1f);
                    h.Set(InsanGovde.K.RLegFwd, 0.4f + a * 0.3f, 1f); h.Set(InsanGovde.K.LLegFwd, 0.4f - a * 0.3f, 1f); h.Set(InsanGovde.K.RKnee, 0.6f, 1f); h.Set(InsanGovde.K.LKnee, 0.6f, 1f);
                    break;
                }
                case "blind":
                case "stagger":
                    h.Set(InsanGovde.K.RArmFwd, 0.75f, 1f); h.Set(InsanGovde.K.RArmUp, 0.55f, 1f); h.Set(InsanGovde.K.RElbow, 0.97f, 1f);
                    h.Set(InsanGovde.K.LArmFwd, 0.75f, 1f); h.Set(InsanGovde.K.LArmUp, 0.55f, 1f); h.Set(InsanGovde.K.LElbow, 0.97f, 1f);
                    h.Set(InsanGovde.K.SpineFwd, pose == "stagger" ? 0.4f : 0.15f, 1f); h.Set(InsanGovde.K.SpineSide, Mathf.Sin(at * 5f) * 0.25f, 1f);
                    break;
                case "lean":
                    h.Set(InsanGovde.K.SpineFwd, 0.6f, 1f); h.Set(InsanGovde.K.ChestFwd, 0.3f, 1f); h.Set(InsanGovde.K.HeadDown, 0.4f + Mathf.Sin(t * 0.7f) * 0.1f, 1f);
                    h.Set(InsanGovde.K.RArmFwd, 0.55f, 1f); h.Set(InsanGovde.K.LArmFwd, 0.5f, 1f); h.Set(InsanGovde.K.RElbow, 0.25f, 1f); h.Set(InsanGovde.K.LElbow, 0.2f, 1f);
                    break;
                case "row":
                {
                    float a = Mathf.Sin(t * 1.9f);
                    h.Set(InsanGovde.K.RArmFwd, 0.6f - a * 0.25f, 1f); h.Set(InsanGovde.K.LArmFwd, 0.6f - a * 0.25f, 1f);
                    h.Set(InsanGovde.K.RElbow, 0.4f + a * 0.3f, 1f); h.Set(InsanGovde.K.LElbow, 0.4f + a * 0.3f, 1f); h.Set(InsanGovde.K.SpineFwd, 0.15f + a * 0.2f, 1f);
                    break;
                }
            }
            if (carry)
            {
                // omuzdaki cesedi iki eliyle tutar, hafif öne eğik
                h.Set(InsanGovde.K.RArmUp, 0.9f, 0.9f); h.Set(InsanGovde.K.RArmFwd, 0.2f, 0.9f); h.Set(InsanGovde.K.RElbow, 0.9f, 0.9f);
                h.Set(InsanGovde.K.LArmUp, 0.75f, 0.9f); h.Set(InsanGovde.K.LArmFwd, 0.35f, 0.9f); h.Set(InsanGovde.K.LElbow, 0.85f, 0.9f);
                h.Set(InsanGovde.K.SpineFwd, 0.25f, 0.8f);
            }
            // muhafız şüphelenince başını oyuncuya çevirir; dinleyen konuşana döner
            Vector3? lookAt = null; float lw = 0f;
            if (enemy != null && enemy.SeenPlayer != null && !enemy.InCombat) { lookAt = enemy.SeenPlayer.transform.position; lw = Mathf.Clamp01(enemy.DetectProgress * 3f + 0.3f); }
            else if (SpeakerActive) { var sp = FindSpeaker(); if (sp != null && sp != this && (sp.transform.position - transform.position).sqrMagnitude < 196f) { lookAt = sp.transform.position; lw = 0.85f; } }
            if (lookAt.HasValue)
            {
                Vector3 d = lookAt.Value - transform.position; d.y = 0f;
                if (d.sqrMagnitude > 0.01f)
                {
                    float yaw = Mathf.Clamp(Vector3.SignedAngle(transform.forward, d, Vector3.up), -80f, 80f);
                    h.Set(InsanGovde.K.HeadTurn, yaw / 80f, lw); h.Set(InsanGovde.K.ChestTwist, yaw / 240f, lw * 0.7f);
                }
            }
        }

        void Apply(Transform t, Vector3 target, float k)
        {
            Vector3 c = cur[t];
            c = Vector3.Lerp(c, target, k);
            cur[t] = c;
            t.localRotation = Quaternion.Euler(c);
        }

        string CurrentPose(out bool crouch, out bool carry)
        {
            crouch = false; carry = false;
            if (unit != null)
            {
                if (unit.IsDead) return "dead";
                crouch = unit.Crouched;
                carry = unit.Carrying.Count > 0;
                if (unit.InAction) return string.IsNullOrEmpty(unit.ActionPose) ? "interact" : unit.ActionPose;
                return unit.Running ? "run" : "idle";
            }
            if (enemy != null)
            {
                if (enemy.IsDown) return "dead";
                var atk = Attacker(out attackerProgress);
                if (atk != null) return atk.ActionPose == "stab" ? "stabbed" : "grabbed";
                if (enemy.IsStaggered) return "stagger";
                if (enemy.IsBlind) return "blind";
                if (enemy.EngagedBy != null) return "talk";
                if (enemy.InCombat && enemy.SeesPlayerNow) return "aim";
                if (enemy.State == EnemyState.RunToBell || enemy.InCombat) return "run";
                if (enemy.State == EnemyState.Investigate) return enemy.IsRelighting ? "interact" : "look";
                return "idle";
            }
            return string.IsNullOrEmpty(fixedPose) ? "idle" : fixedPose;
        }

        Pose Locomotion(float speed, bool crouch, float dt)
        {
            var p = new Pose();
            bool hunch = preset == Preset.Hilmi;
            float run = Mathf.InverseLerp(3.4f, 5.2f, speed);                 // yürüyüş → koşu karışımı (pat diye geçmez)
            float stride = crouch ? 0.9f : Mathf.Lerp(1.35f, 1.95f, run);
            phase += speed * dt / stride * Mathf.PI * 2f;
            float moving = Mathf.Clamp01(speed / 1.2f);
            float s = Mathf.Sin(phase), c2 = Mathf.Abs(Mathf.Sin(phase));
            float swing = Mathf.Lerp(28f, 44f, run) * moving * (crouch ? 0.6f : 1f);
            float breathe = Mathf.Sin(Time.unscaledTime * 1.6f + seed) * 1.5f * (1f - moving);

            p.lHip = new Vector3(-s * swing, 0f, 0f);
            p.rHip = new Vector3(s * swing, 0f, 0f);
            // diz: arkadaki bacak toplanır, öndeki adım basarken hafif bükülür (topuk vuruşu)
            float kneeL = Mathf.Max(0f, Mathf.Sin(phase + 1.2f)) * swing * Mathf.Lerp(1.3f, 1.8f, run) + Mathf.Max(0f, -s) * 6f * moving;
            float kneeR = Mathf.Max(0f, Mathf.Sin(phase + 1.2f + Mathf.PI)) * swing * Mathf.Lerp(1.3f, 1.8f, run) + Mathf.Max(0f, s) * 6f * moving;
            p.lKnee = new Vector3(kneeL, 0f, 0f);
            p.rKnee = new Vector3(kneeR, 0f, 0f);
            // kollar bacakların tersine; koşuda dirsek kırılır, omuz hafif açılır
            p.lSh = new Vector3(s * swing * 0.75f, 0f, -6f - run * 6f);
            p.rSh = new Vector3(-s * swing * 0.75f, 0f, 6f + run * 6f);
            p.lEl = new Vector3(-12f - moving * Mathf.Lerp(18f, 72f, run) - Mathf.Max(0f, s) * 10f * run, 0f, 0f);
            p.rEl = new Vector3(-12f - moving * Mathf.Lerp(18f, 72f, run) - Mathf.Max(0f, -s) * 10f * run, 0f, 0f);
            // kalça: adım başına iki kez iner kalkar, yana hafif salınır
            p.hipsY = -c2 * Mathf.Lerp(0.03f, 0.055f, run) * moving;
            p.spine = new Vector3(Mathf.Lerp(3f, 12f, run) * moving + (hunch ? 10f : 0f) + breathe, s * 5f * moving, s * 2.5f * moving);
            p.chest = new Vector3(hunch ? 8f : 0f, -s * Mathf.Lerp(6f, 9f, run) * moving, 0f);
            p.head = new Vector3((hunch ? -10f : 0f) - Mathf.Lerp(2f, 8f, run) * moving, s * 2f * moving, 0f); // baş dengede kalır
            // muhafız çatışmada koşarken tüfeği göğüste tutar
            if (enemy != null && enemy.InCombat && moving > 0.3f && (preset == Preset.Guard || preset == Preset.Officer))
            {
                p.rSh = new Vector3(-50f, 0f, 22f); p.rEl = new Vector3(-85f, 0f, 0f);
                p.lSh = new Vector3(-58f, 0f, -28f); p.lEl = new Vector3(-75f, 0f, 0f);
            }

            if (crouch)
            {
                p.hipsY = -0.36f * height / 1.78f - c2 * 0.02f * moving;
                p.lHip.x -= 62f; p.rHip.x -= 62f;
                p.lKnee.x += 105f; p.rKnee.x += 105f;
                p.spine.x += 28f; p.head.x -= 20f;
                p.lSh.x -= 20f; p.rSh.x -= 25f; p.lEl.x -= 20f; p.rEl.x -= 25f;
            }
            return p;
        }

        PlayerUnit Attacker(out float progress)
        {
            progress = 0f;
            var gm = GameManager.Instance;
            if (gm == null || enemy == null) return null;
            for (int i = 0; i < gm.Players.Count; i++)
            {
                var u = gm.Players[i];
                if (u != null && u.InAction && u.ActionVictim == enemy && (u.ActionPose == "stab" || u.ActionPose == "choke")) { progress = u.ActionProgress; return u; }
            }
            return null;
        }
        float attackerProgress;

        /// <summary>Bekleme duruşu: her karakterin ve muhafız tipinin kendi hali. Ağırlık bir bacaktan ötekine geçer, baş etrafa bakar.</summary>
        void Idle(ref Pose p, float speed, bool crouch)
        {
            float k = 1f - Mathf.Clamp01(speed / 0.7f);
            if (k <= 0.01f || crouch) return;
            float t = Time.unscaledTime + seed * 10f;
            // ağırlık aktarımı: yavaş, düzensiz
            float shift = Mathf.Sin(t * 0.42f) * 0.7f + Mathf.Sin(t * 0.17f + 1.3f) * 0.3f;
            p.lKnee.x += Mathf.Max(0f, shift) * 9f * k; p.rKnee.x += Mathf.Max(0f, -shift) * 9f * k;
            p.lHip.z += -3f * shift * k; p.rHip.z += -3f * shift * k; p.spine.z += 2.5f * shift * k;
            p.hipsY -= Mathf.Abs(shift) * 0.012f * k;
            // baş: Perlin gürültüsüyle etrafa göz atar
            float hy = (Mathf.PerlinNoise(t * 0.18f, seed) - 0.5f) * 30f, hx = (Mathf.PerlinNoise(seed, t * 0.21f) - 0.5f) * 8f;
            Vector3 lSh = p.lSh, lEl = p.lEl, rSh = p.rSh, rEl = p.rEl;
            switch (preset)
            {
                case Preset.Guard:
                    // tüfek elde, dipçik yerde: sağ kol hafif bükük
                    rSh = new Vector3(-14f, 0f, 9f); rEl = new Vector3(-38f, 0f, 0f);
                    lSh = new Vector3(-4f, 0f, -6f); lEl = new Vector3(-14f, 0f, 0f);
                    if (enemy != null)
                    {
                        switch (enemy.trait)
                        {
                            case Trait.Tembel: // kambur, başı önde, arada esner
                                p.spine.x += 9f * k; hx += 10f;
                                float yawn = Mathf.Repeat(t + seed * 7f, 14f);
                                if (yawn < 2.2f) { float w = Mathf.Sin(yawn / 2.2f * Mathf.PI); hx -= 35f * w; lSh = Vector3.Lerp(lSh, new Vector3(-155f, 0f, -18f), w); lEl = Vector3.Lerp(lEl, new Vector3(-45f, 0f, 0f), w); p.chest.x -= 8f * w; }
                                break;
                            case Trait.Dikkatli: hy = Mathf.Sin(t * 0.55f) * 38f; p.spine.x -= 3f * k; break; // dik durur, düzenli tarar
                            case Trait.Korkak: hy = (Mathf.PerlinNoise(t * 0.9f, seed) - 0.5f) * 70f; p.chest.y += Mathf.Sin(t * 7f) * 1.5f; rSh.x -= 25f; rEl.x -= 30f; break; // tedirgin, tüfek hazır
                            case Trait.Cesur: p.spine.x -= 5f * k; p.lHip.z -= 5f * k; p.rHip.z += 5f * k; break; // göğüs önde, geniş duruş
                            case Trait.Merakli: p.head.z += Mathf.Sin(t * 0.7f) * 8f; hy = (Mathf.PerlinNoise(t * 0.4f, seed) - 0.5f) * 55f; break;
                        }
                    }
                    break;
                case Preset.Officer:
                case Preset.Hilmi:
                    // eller arkada kenetli
                    lSh = new Vector3(32f, 0f, -14f); lEl = new Vector3(-95f, 25f, 0f);
                    rSh = new Vector3(32f, 0f, 14f); rEl = new Vector3(-95f, -25f, 0f);
                    if (preset == Preset.Officer) p.spine.x -= 4f * k;
                    break;
                case Preset.Leyla:
                case Preset.Woman:
                    // eller önde kenetli, dik
                    lSh = new Vector3(-28f, 0f, 18f); lEl = new Vector3(-62f, 0f, 0f);
                    rSh = new Vector3(-28f, 0f, -18f); rEl = new Vector3(-62f, 0f, 0f);
                    p.spine.x -= 2f * k;
                    break;
                case Preset.Haldun:
                    // iri, kollar gövdeden açık, derin nefes
                    lSh = new Vector3(-6f, 0f, -14f); lEl = new Vector3(-18f, 0f, 0f);
                    rSh = new Vector3(-6f, 0f, 14f); rEl = new Vector3(-18f, 0f, 0f);
                    p.chest.x -= Mathf.Sin(t * 1.2f) * 2.5f * k;
                    break;
                case Preset.Selim:
                    // yerinde duramaz
                    hy = (Mathf.PerlinNoise(t * 0.6f, seed) - 0.5f) * 60f;
                    p.lKnee.x += Mathf.Max(0f, Mathf.Sin(t * 1.3f)) * 8f * k;
                    break;
            }
            p.lSh = Vector3.Lerp(p.lSh, lSh, k); p.lEl = Vector3.Lerp(p.lEl, lEl, k);
            p.rSh = Vector3.Lerp(p.rSh, rSh, k); p.rEl = Vector3.Lerp(p.rEl, rEl, k);
            p.head.y += hy * k; p.head.x += hx * k;
        }

        /// <summary>Muhafız tepkileri: şüphelenince başını sana çevirir; araştırmaya başlarken irkilir; nişan alırken tüfeği kaldırır.</summary>
        void Reactions(string pose, ref Pose p)
        {
            if (enemy == null || pose == "dead" || pose == "grabbed" || pose == "stabbed") return;
            var sp = enemy.SeenPlayer;
            if (sp != null && !enemy.InCombat)
            {
                Vector3 d = sp.transform.position - transform.position; d.y = 0f;
                if (d.sqrMagnitude > 0.01f)
                {
                    float yaw = Mathf.Clamp(Vector3.SignedAngle(transform.forward, d, Vector3.up), -80f, 80f);
                    float k = Mathf.Clamp01(enemy.DetectProgress * 3f + 0.3f);
                    p.head.y = Mathf.Lerp(p.head.y, yaw * 0.85f, k); p.chest.y += yaw * 0.25f * k;
                    p.head.x -= 6f * k; // gözlerini kısar, öne uzanır
                    p.spine.x += 4f * k;
                }
            }
            if (pose == "look" && actionT < 0.5f) // irkilme
            {
                float w = Mathf.Sin(actionT / 0.5f * Mathf.PI);
                p.spine.x -= 8f * w; p.head.x -= 12f * w; p.rSh.x -= 45f * w; p.rEl.x -= 40f * w;
            }
            if (pose == "aim" && actionT < 0.3f) // tüfeği kaldırma
            {
                float w = 1f - actionT / 0.3f;
                p.rSh.x += 50f * w; p.lSh.x += 40f * w;
            }
        }

        void Carry(ref Pose p)
        {
            // cesedi omuzda taşıma: iki kol yukarıda, gövde öne eğik
            p.lSh = new Vector3(-160f, 0f, -20f); p.lEl = new Vector3(-60f, 0f, 0f);
            p.rSh = new Vector3(-150f, 0f, 20f); p.rEl = new Vector3(-70f, 0f, 0f);
            p.spine.x += 12f;
        }

        void Action(string pose, ref Pose p)
        {
            float t = actionT;
            switch (pose)
            {
                case "dead":
                    p = new Pose { lSh = new Vector3(0f, 0f, -40f), rSh = new Vector3(0f, 0f, 50f), lEl = new Vector3(-10f, 0f, 0f), rEl = new Vector3(-20f, 0f, 0f),
                                   lHip = new Vector3(0f, 0f, -8f), rHip = new Vector3(0f, 0f, 10f), head = new Vector3(0f, 25f, 0f) };
                    break;
                case "stab":
                {
                    // üç evre: sol el ağzı kapatır ve kurbanı yakalar → sağ el geri çekilir → hızlı vuruş ve devam
                    float pr = unit != null ? unit.ActionProgress : Mathf.Clamp01(t / 0.6f);
                    float grab = Mathf.Clamp01(pr / 0.25f), wind = Mathf.Clamp01((pr - 0.15f) / 0.3f), hit = Mathf.Clamp01((pr - 0.5f) / 0.12f);
                    hit = 1f - (1f - hit) * (1f - hit); // vuruşta hızlanır
                    p.lSh = Vector3.Lerp(p.lSh, new Vector3(-88f, 0f, -18f), grab); p.lEl = Vector3.Lerp(p.lEl, new Vector3(-55f, 0f, 0f), grab);
                    Vector3 rBack = new Vector3(-160f, 0f, 22f), rHit = new Vector3(-55f, 0f, 8f);
                    p.rSh = Vector3.Lerp(Vector3.Lerp(p.rSh, rBack, wind), rHit, hit);
                    p.rEl = Vector3.Lerp(Vector3.Lerp(p.rEl, new Vector3(-100f, 0f, 0f), wind), new Vector3(-12f, 0f, 0f), hit);
                    p.spine.x += Mathf.Lerp(-6f * wind, 20f, hit); p.chest.y += Mathf.Lerp(-18f * wind, 10f, hit);
                    p.hipsY -= 0.06f * grab; p.lKnee.x += 15f * grab; p.rKnee.x += 8f * grab; p.lHip.x -= 10f * grab;
                    break;
                }
                case "choke":
                {
                    // kolu boyna kenetler, gittikçe geriye yaslanıp çöker; kurbanın çırpınması kollara geçer
                    float pr = unit != null ? unit.ActionProgress : Mathf.Clamp01(t / 1.3f);
                    float lockK = Mathf.Clamp01(pr / 0.2f);
                    float shake = Mathf.Sin(t * 16f) * 4f * (1f - pr);
                    p.lSh = Vector3.Lerp(p.lSh, new Vector3(-88f, 0f, 34f), lockK); p.lEl = Vector3.Lerp(p.lEl, new Vector3(-110f + shake, 0f, 0f), lockK);
                    p.rSh = Vector3.Lerp(p.rSh, new Vector3(-80f, 0f, -26f), lockK); p.rEl = Vector3.Lerp(p.rEl, new Vector3(-100f - shake, 0f, 0f), lockK);
                    p.spine.x += 14f - 26f * pr + shake * 0.5f; p.chest.y += Mathf.Sin(t * 9f) * 5f * (1f - pr);
                    p.hipsY -= 0.16f * pr; p.lHip.x -= 25f * pr; p.rHip.x -= 10f * pr; p.lKnee.x += 45f * pr; p.rKnee.x += 30f * pr;
                    break;
                }
                case "grabbed":
                {
                    // boğulan kurban: elleri boynundaki kolda, başı geride, dizleri gittikçe çözülür
                    float pr = attackerProgress;
                    float shake = Mathf.Sin(t * 19f) * 6f * (1f - pr * 0.8f);
                    p.lSh = new Vector3(-125f + shake, 0f, 24f); p.lEl = new Vector3(-95f, 0f, 0f);
                    p.rSh = new Vector3(-118f - shake, 0f, -24f); p.rEl = new Vector3(-100f, 0f, 0f);
                    p.head = new Vector3(-24f + shake * 0.5f, Mathf.Sin(t * 7f) * 10f * (1f - pr), 0f);
                    p.spine.x = -10f; p.chest.x = -6f;
                    p.hipsY = -0.3f * pr * height / 1.78f;
                    p.lHip = new Vector3(-30f * pr + shake, 0f, -4f); p.rHip = new Vector3(-20f * pr - shake, 0f, 4f);
                    p.lKnee = new Vector3(60f * pr, 0f, 0f); p.rKnee = new Vector3(45f * pr, 0f, 0f);
                    break;
                }
                case "stabbed":
                {
                    // önce ağzı kapanır ve irkilir, vuruşla birlikte sırtı kavislenir, kolları açılır
                    float pr = attackerProgress;
                    float hit = Mathf.Clamp01((pr - 0.5f) / 0.15f);
                    p.head = new Vector3(-10f - 20f * hit, 0f, 0f);
                    p.spine.x = -6f - 16f * hit; p.chest.x = -4f * hit;
                    p.lSh = Vector3.Lerp(new Vector3(-60f, 0f, 20f), new Vector3(-30f, 0f, -55f), hit); p.lEl = new Vector3(-50f + 30f * hit, 0f, 0f);
                    p.rSh = Vector3.Lerp(new Vector3(-60f, 0f, -20f), new Vector3(-30f, 0f, 55f), hit); p.rEl = new Vector3(-50f + 30f * hit, 0f, 0f);
                    p.hipsY = -0.05f * hit; p.lKnee.x += 18f * hit; p.rKnee.x += 12f * hit;
                    break;
                }
                case "aim":
                    p.rSh = new Vector3(-88f, 0f, -5f); p.rEl = new Vector3(-15f, 0f, 0f);
                    p.lSh = new Vector3(-80f, 0f, 25f); p.lEl = new Vector3(-30f, 0f, 0f);
                    p.chest.y += 10f; p.head = new Vector3(5f, -10f, 0f);
                    break;
                case "throw":
                {
                    float k = Mathf.Clamp01(t / 0.3f);
                    p.rSh = new Vector3(Mathf.Lerp(-170f, -60f, k), 0f, 10f); p.rEl = new Vector3(Mathf.Lerp(-70f, -10f, k), 0f, 0f);
                    p.spine.x += Mathf.Lerp(-8f, 14f, k);
                    break;
                }
                case "kneel":
                    p.hipsY = -0.45f * height / 1.78f;
                    p.lHip = new Vector3(-90f, 0f, 0f); p.lKnee = new Vector3(90f, 0f, 0f);
                    p.rHip = new Vector3(-10f, 0f, 0f); p.rKnee = new Vector3(110f, 0f, 0f);
                    p.spine.x = 25f; p.rSh = new Vector3(-55f, 0f, 5f); p.rEl = new Vector3(-30f + Mathf.Sin(t * 8f) * 10f, 0f, 0f);
                    p.lSh = new Vector3(-40f, 0f, -5f); p.lEl = new Vector3(-40f, 0f, 0f);
                    break;
                case "interact":
                    p.rSh = new Vector3(-75f + Mathf.Sin(t * 6f) * 6f, 0f, 5f); p.rEl = new Vector3(-25f, 0f, 0f);
                    break;
                case "talk":
                    p.rSh = new Vector3(-35f + Mathf.Sin(t * 3.1f) * 15f, 0f, 10f); p.rEl = new Vector3(-60f, 0f, 0f);
                    p.lSh = new Vector3(-20f + Mathf.Sin(t * 2.3f + 1f) * 10f, 0f, -10f); p.lEl = new Vector3(-50f, 0f, 0f);
                    p.head = new Vector3(Mathf.Sin(t * 1.7f) * 5f, Mathf.Sin(t * 1.1f) * 8f, 0f);
                    break;
                case "shout":
                    p.lSh = new Vector3(-30f, 0f, -40f); p.rSh = new Vector3(-30f, 0f, 40f); p.head = new Vector3(-15f, 0f, 0f); p.chest.x -= 8f;
                    break;
                case "climb":
                {
                    float a = Mathf.Sin(t * 9f);
                    p.lSh = new Vector3(-165f + a * 15f, 0f, -5f); p.rSh = new Vector3(-165f - a * 15f, 0f, 5f);
                    p.lEl = new Vector3(-20f, 0f, 0f); p.rEl = new Vector3(-20f, 0f, 0f);
                    p.lHip = new Vector3(-40f - a * 25f, 0f, 0f); p.rHip = new Vector3(-40f + a * 25f, 0f, 0f);
                    p.lKnee = new Vector3(60f, 0f, 0f); p.rKnee = new Vector3(60f, 0f, 0f);
                    break;
                }
                case "blind":
                case "stagger":
                    p.lSh = new Vector3(-125f, 0f, 20f); p.lEl = new Vector3(-120f, 0f, 0f);
                    p.rSh = new Vector3(-125f, 0f, -20f); p.rEl = new Vector3(-120f, 0f, 0f);
                    p.spine.x += pose == "stagger" ? 25f : 8f; p.head.x += 15f;
                    p.spine.y += Mathf.Sin(t * 5f) * 10f;
                    break;
                case "sit":
                case "row":
                {
                    p.hipsY = -0.48f * height / 1.78f;
                    p.lHip = new Vector3(-85f, 0f, 4f); p.rHip = new Vector3(-85f, 0f, -4f);
                    p.lKnee = new Vector3(85f, 0f, 0f); p.rKnee = new Vector3(85f, 0f, 0f);
                    if (pose == "row")
                    {
                        float a = Mathf.Sin(t * 1.9f);
                        p.spine.x = 10f + a * 16f;
                        p.lSh = new Vector3(-70f - a * 25f, 0f, 12f); p.rSh = new Vector3(-70f - a * 25f, 0f, -12f);
                        p.lEl = new Vector3(-40f + a * 30f, 0f, 0f); p.rEl = new Vector3(-40f + a * 30f, 0f, 0f);
                    }
                    else
                    {
                        p.spine.x = 12f + Mathf.Sin(t * 0.9f) * 2f;
                        p.lSh = new Vector3(-35f, 0f, 8f); p.rSh = new Vector3(-35f, 0f, -8f);
                        p.lEl = new Vector3(-55f, 0f, 0f); p.rEl = new Vector3(-55f, 0f, 0f);
                        p.head = new Vector3(8f, Mathf.Sin(t * 0.6f) * 6f, 0f);
                    }
                    break;
                }
                case "lean":
                    p.spine.x = 32f; p.chest.x = 6f;
                    p.lSh = new Vector3(-60f, 0f, 18f); p.rSh = new Vector3(-60f + Mathf.Sin(t * 1.3f) * 8f, 0f, -18f);
                    p.lEl = new Vector3(-20f, 0f, 0f); p.rEl = new Vector3(-25f, 0f, 0f);
                    p.head = new Vector3(18f, Mathf.Sin(t * 0.7f) * 10f, 0f);
                    break;
                case "look":
                    p.head = new Vector3(0f, Mathf.Sin(t * 1.4f) * 45f, 0f);
                    p.rSh = new Vector3(-20f, 0f, 8f);
                    break;
            }
        }
    }
}
