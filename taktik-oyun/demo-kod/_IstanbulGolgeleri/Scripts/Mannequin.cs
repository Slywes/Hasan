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

        void OnEnable() { if (!all.Contains(this)) all.Add(this); }
        void OnDisable() { all.Remove(this); }

        // eklemler
        Transform hips, spine, chest, neck, head;
        Transform lSh, lEl, rSh, rEl, lHip, lKnee, rHip, rKnee;
        readonly Dictionary<Transform, Vector3> cur = new Dictionary<Transform, Vector3>();
        float hipsBaseY, phase, actionT;
        string lastPose = "";
        bool lastStepSign;
        Vector3 lastPos;
        PlayerUnit unit; Enemy enemy;
        bool built;
        static readonly Dictionary<Color, Material> mats = new Dictionary<Color, Material>();
        readonly List<Renderer> clothesParts = new List<Renderer>();

        /// <summary>Kılık değiştirme: ana kıyafet rengini değiştirir.</summary>
        public void SetClothesColor(Color c) { foreach (var r in clothesParts) if (r != null) r.sharedMaterial = Mat(c); }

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

            Pose p = Locomotion(speed, crouch, dt);
            // ayak sesi: her adımda (yürüyüş döngüsünün yarısı)
            bool sgn = Mathf.Sin(phase) >= 0f;
            if (sgn != lastStepSign && speed > 0.4f && pose != "dead")
            {
                float vol = crouch ? 0.12f : speed > 4.2f ? 0.75f : 0.35f;
                if (enemy != null) vol *= 0.8f;
                AudioManager.Instance?.Play("step", transform.position, vol, 0.15f, 26f);
            }
            lastStepSign = sgn;
            if (carry) Carry(ref p);
            Action(pose, ref p);
            Acting(pose, speed, ref p);

            float rate = pose == "stab" || pose == "aim" ? 22f : 12f;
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
            float stride = crouch ? 0.9f : speed > 4.2f ? 1.9f : 1.35f;
            phase += speed * dt / stride * Mathf.PI * 2f;
            float moving = Mathf.Clamp01(speed / 1.2f);
            float s = Mathf.Sin(phase), c2 = Mathf.Abs(Mathf.Sin(phase));
            float swing = (speed > 4.2f ? 42f : 28f) * moving * (crouch ? 0.6f : 1f);
            float breathe = Mathf.Sin(Time.time * 1.6f) * 1.5f * (1f - moving);

            p.lHip = new Vector3(-s * swing, 0f, 0f);
            p.rHip = new Vector3(s * swing, 0f, 0f);
            p.lKnee = new Vector3(Mathf.Max(0f, Mathf.Sin(phase + 1.2f)) * swing * 1.3f, 0f, 0f);
            p.rKnee = new Vector3(Mathf.Max(0f, Mathf.Sin(phase + 1.2f + Mathf.PI)) * swing * 1.3f, 0f, 0f);
            p.lSh = new Vector3(s * swing * 0.7f, 0f, -6f);
            p.rSh = new Vector3(-s * swing * 0.7f, 0f, 6f);
            p.lEl = new Vector3(-12f - moving * 18f, 0f, 0f);
            p.rEl = new Vector3(-12f - moving * 18f, 0f, 0f);
            p.hipsY = -c2 * 0.03f * moving;
            p.spine = new Vector3((speed > 4.2f ? 10f : 3f) * moving + (hunch ? 10f : 0f) + breathe, Mathf.Sin(phase) * 4f * moving, 0f);
            p.chest = new Vector3(hunch ? 8f : 0f, -Mathf.Sin(phase) * 5f * moving, 0f);
            p.head = new Vector3(hunch ? -10f : 0f, 0f, 0f);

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
                    float k = Mathf.Clamp01(t / 0.35f);
                    p.rSh = new Vector3(Mathf.Lerp(-150f, -40f, k), 0f, 15f); p.rEl = new Vector3(Mathf.Lerp(-90f, -10f, k), 0f, 0f);
                    p.lSh = new Vector3(-70f, 0f, -10f); p.lEl = new Vector3(-60f, 0f, 0f);
                    p.spine.x += 18f * k;
                    break;
                }
                case "choke":
                    p.lSh = new Vector3(-85f, 0f, 30f); p.lEl = new Vector3(-95f, 0f, 0f);
                    p.rSh = new Vector3(-85f, 0f, -30f); p.rEl = new Vector3(-95f, 0f, 0f);
                    p.spine.x += 12f + Mathf.Sin(t * 14f) * 3f;
                    break;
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
