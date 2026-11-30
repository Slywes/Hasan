using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace IstanbulGolgeleri
{
    /// <summary>
    /// Tırmanma noktası: merdiven (herkes) ya da sarmaşık / cumba (sadece tırmanıcı: Leyla).
    /// Her uç ayrı bir nesnedir: alttaki "çık", üstteki "in". Kullanınca karakter öbür uca geçer.
    /// Yüksekteyken çömelen karakteri aşağıdaki muhafızlar görmez (yükseklik kuralı) ve aşağı atlayarak saldırabilir.
    /// </summary>
    public class Climbable : Interactable
    {
        public Transform destination;
        public bool climbersOnly = false;

        /// <summary>Karakter bu ucun yüksekliğinde mi? (yerdeyken üst uç, çatıdayken alt uç kullanılamaz)</summary>
        public bool AtThisLevel(PlayerUnit u) => u != null && Mathf.Abs(u.transform.position.y - transform.position.y) < 1.2f;

        public override bool CanUse(PlayerUnit u) => u != null && destination != null && AtThisLevel(u) && u.Carrying.Count == 0 && (!climbersOnly || u.climber);

        public override void Use(PlayerUnit u)
        {
            if (destination == null) return;
            u.ClimbTo(destination.position);
        }

        public override string WhyNot(PlayerUnit u)
        {
            if (u == null || !AtThisLevel(u)) return null;
            if (u.Carrying.Count > 0) return "Ceset taşırken tırmanılmaz.";
            if (climbersOnly && !u.climber) return "Buraya sadece Leyla tırmanabilir.";
            return null;
        }
    }

    /// <summary>İkmal sandığı: mermi (Hilmi) ya da sargı (Leyla). Bir kez kullanılır.</summary>
    public class SupplyCrate : Interactable
    {
        public AbilityKind kind = AbilityKind.Rifle;
        public int amount = 2;
        bool used;

        public override bool StateFlag { get => used; set { used = value; Refresh(); } }

        public override bool CanUse(PlayerUnit u) => !used && u != null && u.HasAbility(kind);

        public override void Use(PlayerUnit u)
        {
            if (used) return;
            if (!u.Refill(kind, amount + (kind == AbilityKind.Rifle ? u.ammoBonus : 0))) { GameManager.Instance.Push(u.displayName + ": zaten dolu.", ToastKind.Info); return; }
            used = true;
            Refresh();
            GameManager.Instance.Push(u.displayName + " ikmal yaptı: " + (kind == AbilityKind.Rifle ? "+" + amount + " mermi" : kind == AbilityKind.Heal ? "+" + amount + " sargı" : "dolduruldu"), ToastKind.Good);
        }

        void Refresh()
        {
            string what = kind == AbilityKind.Rifle ? "Mermi sandığı (Hilmi)" : kind == AbilityKind.Heal ? "Sıhhiye çantası (Leyla)" : "İkmal";
            label = used ? what + " · boş" : what;
            foreach (var r in GetComponentsInChildren<Renderer>()) r.material.color = used ? new Color(0.25f, 0.25f, 0.25f) : r.material.color;
        }

        protected override void Start() { base.Start(); Refresh(); }
    }

    /// <summary>
    /// Takviye noktası (kışla kapısı). Genel alarm (çan) çalınca buradan N asker çıkar, alarm yerine koşar,
    /// alarm sönünce orada nöbete kalır. Harita bu sayıyı baştan gösterir: oyuncu riski bilir.
    /// </summary>
    public class ReinforcementPoint : MonoBehaviour
    {
        public int count = 3;
        public string label = "Kışla";
        public bool Spawned { get; private set; }
        public Vector3 Center { get; private set; }
        readonly List<Enemy> spawned = new List<Enemy>();

        /// <summary>Telgraf hattı kesildi: çan çalsa da takviye çağrılamaz (Hilmi).</summary>
        public bool lineCut;

        public void Trigger(Vector3 alarmPos)
        {
            if (Spawned) return;
            if (lineCut) { GameManager.Instance.Push("Çan çaldı ama telgraf hattı kesik: kışladan takviye gelmedi!", ToastKind.Good); return; }
            Spawn(alarmPos, true);
            GameManager.Instance.Push("Takviye geldi: kışladan " + count + " asker çıktı!", ToastKind.Alarm);
        }

        public void Spawn(Vector3 center, bool respond)
        {
            if (Spawned) return;
            Spawned = true;
            Center = center;
            for (int i = 0; i < count; i++)
            {
                float a = i * Mathf.PI * 2f / Mathf.Max(1, count);
                Vector3 post = center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 3f;
                NavMeshHit nh;
                if (NavMesh.SamplePosition(post, out nh, 3f, NavMesh.AllAreas)) post = nh.position;
                Vector3 start = transform.position + transform.right * (i - (count - 1) * 0.5f) * 1.1f;
                Trait tr = i == 0 ? Trait.Dikkatli : Trait.Normal;
                var e = EnemyFactory.Create("t" + (i + 1), start, tr, new List<RoutePoint>
                {
                    new RoutePoint { position = post, wait = 4f, lookYaw = a * Mathf.Rad2Deg + 90f },
                    new RoutePoint { position = post, wait = 4f, lookYaw = a * Mathf.Rad2Deg - 90f },
                });
                spawned.Add(e);
                if (respond) e.QueueAlarm(center);
            }
        }

        public void Despawn()
        {
            foreach (var e in spawned) if (e != null) Destroy(e.gameObject);
            spawned.Clear();
            Spawned = false;
        }
    }

    /// <summary>Oyun sırasında muhafız üretir (takviye). Harita kurucusundaki muhafızın aynısı.</summary>
    public static class EnemyFactory
    {
        static Material bodyMat, skinMat;

        static Material MakeMat(Color c)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) s = Shader.Find("Standard");
            var m = new Material(s) { color = c };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            return m;
        }

        public static Enemy Create(string id, Vector3 pos, Trait trait, List<RoutePoint> route)
        {
            if (bodyMat == null) bodyMat = MakeMat(new Color(0.36f, 0.42f, 0.33f));
            if (skinMat == null) skinMat = MakeMat(new Color(0.86f, 0.68f, 0.52f));
            var go = new GameObject("Takviye_" + id);
            go.transform.position = pos;
            var col = go.AddComponent<CapsuleCollider>(); col.height = 1.8f; col.radius = 0.35f; col.center = new Vector3(0f, 0.9f, 0f);
            var agent = go.AddComponent<NavMeshAgent>(); agent.radius = 0.35f; agent.height = 1.8f;
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Object.Destroy(body.GetComponent<Collider>());
            body.name = "Govde"; body.transform.SetParent(go.transform, false);
            body.transform.localPosition = new Vector3(0f, 1f, 0f); body.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);
            body.GetComponent<Renderer>().sharedMaterial = bodyMat;
            var nose = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(nose.GetComponent<Collider>());
            nose.name = "Yuz"; nose.transform.SetParent(body.transform, false);
            nose.transform.localScale = new Vector3(0.35f, 0.12f, 0.3f); nose.transform.localPosition = new Vector3(0f, 0.6f, 0.45f);
            nose.GetComponent<Renderer>().sharedMaterial = skinMat;
            SetLayer(go, Vision.IgnoreRaycastLayer);
            var e = go.AddComponent<Enemy>();
            e.id = id; e.trait = trait; e.model = body.transform; e.route = route; e.runSpeed = 4.4f;
            var cone = go.AddComponent<VisionCone>();
            cone.enemy = e;
            return e;
        }

        static void SetLayer(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform t in go.transform) SetLayer(t.gameObject, layer);
        }
    }
}
