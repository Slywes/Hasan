using System.Collections.Generic;
using UnityEngine;

namespace IstanbulGolgeleri
{
    public enum Targeting { None, Lethal, Knockout, Shout }

    /// <summary>
    /// Oyuncu girdisi: seçim, fareyle hedefleme, emir verme, Plan Modu kuyruğu ve görsel önizlemeler
    /// (yol çizgisi, ses halkası, hedef halkası).
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        public Camera cam;
        public IsoCamera isoCamera;

        public PlayerUnit Selected { get; private set; }
        public Targeting Mode { get; private set; }
        public Enemy HoverEnemy { get; private set; }
        public Enemy HoverBody { get; private set; }
        public Interactable HoverInteractable { get; private set; }
        public string Hint { get; private set; }
        public bool HintValid { get; private set; }
        public bool ShowHelp { get; set; }
        public readonly Dictionary<PlayerUnit, Order> Planned = new Dictionary<PlayerUnit, Order>();

        Vector3 mouseGround;
        bool mouseOnGround;
        LineRenderer pathLine, circle, targetRing;
        readonly List<LineRenderer> planLines = new List<LineRenderer>();

        void Start()
        {
            if (cam == null) cam = Camera.main;
            pathLine = MakeLine("YolOnizleme", 0.06f, new Color(1f, 0.6f, 0.25f, 0.8f), false);
            circle = MakeLine("HedefHalkasi", 0.07f, new Color(0.45f, 0.7f, 1f, 0.9f), true);
            targetRing = MakeLine("SecimHalkasi", 0.08f, new Color(0.5f, 1f, 0.55f, 1f), true);
            var gm = GameManager.Instance;
            if (gm != null && gm.Players.Count > 0) Select(gm.Players[0]);
        }

        LineRenderer MakeLine(string n, float w, Color c, bool loop)
        {
            var go = new GameObject(n);
            var lr = go.AddComponent<LineRenderer>();
            lr.material = GameManager.LineMaterial;
            lr.widthMultiplier = w;
            lr.startColor = c; lr.endColor = c;
            lr.loop = loop;
            lr.positionCount = 0;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return lr;
        }

        public void Select(PlayerUnit u)
        {
            if (u == null || u.IsDead) return;
            Selected = u;
            Mode = Targeting.None;
            if (isoCamera != null) isoCamera.focusTarget = u.transform;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            if (gm.GameOver || gm.Victory)
            {
                if (GameInput.Down(GKey.F9) || GameInput.Down(GKey.L)) gm.QuickLoad();
                if (GameInput.Down(GKey.R)) gm.Restart();
                ClearPreviews();
                return;
            }

            if (Selected == null || Selected.IsDead)
            {
                foreach (var p in gm.Players) if (p != null && !p.IsDead) { Select(p); break; }
                if (Selected == null) return;
            }

            UpdateHover(gm);
            HandleKeys(gm);
            HandleMouse(gm);
            UpdateHint(gm);
            UpdatePreviews(gm);
        }

        // ---------------- Fare ----------------
        void UpdateHover(GameManager gm)
        {
            HoverEnemy = null; HoverBody = null; HoverInteractable = null;
            mouseOnGround = false;
            if (cam == null) return;
            Ray ray = cam.ScreenPointToRay(GameInput.MousePosition);
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit, 300f, Vision.ObstacleMask, QueryTriggerInteraction.Ignore))
            {
                mouseGround = hit.point; mouseOnGround = true;
            }
            else
            {
                Plane ground = new Plane(Vector3.up, Vector3.zero);
                float enter;
                if (ground.Raycast(ray, out enter)) { mouseGround = ray.GetPoint(enter); mouseOnGround = true; }
            }
            if (!mouseOnGround) return;

            // Birimler fare ışınına en yakın olanla seçilir (ekranda gövde boyunca tıklanabilsin diye)
            float best = 1.1f;
            foreach (var e in gm.Enemies)
            {
                if (e == null || (e.IsDown && (e.Sunk || e.CarriedBy != null))) continue;
                float d = DistanceToRay(ray, e.transform.position + Vector3.up * (e.IsDown ? 0.3f : 1f));
                if (d < best)
                {
                    best = d;
                    if (e.IsDown) { HoverBody = e; HoverEnemy = null; }
                    else { HoverEnemy = e; HoverBody = null; }
                }
            }
            float bi = 1.4f;
            foreach (var it in gm.Interactables)
            {
                if (it == null || !it.isActiveAndEnabled) continue;
                float d = DistanceToRay(ray, it.transform.position);
                float dp = DistanceToRay(ray, it.InteractPosition + Vector3.up * 0.5f);
                d = Mathf.Min(d, dp);
                if (d < bi) { bi = d; HoverInteractable = it; }
            }
            VisionCone.Highlighted = HoverEnemy;
        }

        static float DistanceToRay(Ray r, Vector3 p)
        {
            return Vector3.Cross(r.direction, p - r.origin).magnitude;
        }

        void HandleMouse(GameManager gm)
        {
            if (GameInput.RightDown)
            {
                if (Mode != Targeting.None) Mode = Targeting.None;
                else if (gm.PlanMode) Planned.Remove(Selected);
                return;
            }
            if (!GameInput.LeftDown || IsPointerOverHud()) return;

            switch (Mode)
            {
                case Targeting.Lethal:
                case Targeting.Knockout:
                    if (HoverEnemy != null)
                    {
                        if (Mode == Targeting.Knockout && HoverEnemy.elite) { gm.Push("Subay bayıltılamaz: kanca gerekir.", ToastKind.Warn); return; }
                        Give(Order.TakedownOf(HoverEnemy, Mode == Targeting.Lethal));
                        Mode = Targeting.None;
                    }
                    else gm.Push("Bir muhafıza tıkla.", ToastKind.Warn);
                    return;
                case Targeting.Shout:
                    Give(Order.ShoutOrder());
                    Mode = Targeting.None;
                    return;
            }

            if (HoverInteractable != null && HoverInteractable.CanUse(Selected)) { Give(Order.InteractWith(HoverInteractable)); return; }
            if (HoverBody != null && HoverBody.CarriedBy == null) { Give(Order.PickUpBody(HoverBody)); return; }
            if (mouseOnGround) Give(Order.MoveTo(mouseGround, GameInput.Held(GKey.LeftShift)));
        }

        bool IsPointerOverHud()
        {
            var hud = FindHud();
            return hud != null && hud.IsMouseOverHud(GameInput.MousePosition);
        }

        HUD hudCache;
        HUD FindHud()
        {
            if (hudCache == null) hudCache = FindFirstObjectByType<HUD>();
            return hudCache;
        }

        // ---------------- Klavye ----------------
        void HandleKeys(GameManager gm)
        {
            if (GameInput.Down(GKey.Alpha1)) ToggleMode(Targeting.Lethal);
            if (GameInput.Down(GKey.Alpha2)) ToggleMode(Targeting.Knockout);
            if (GameInput.Down(GKey.Alpha3))
            {
                if (Mode == Targeting.Shout) { Give(Order.ShoutOrder()); Mode = Targeting.None; }
                else ToggleMode(Targeting.Shout);
            }
            if (GameInput.Down(GKey.C)) Selected.ToggleCrouch();
            if (GameInput.Down(GKey.E)) CarryKey();
            if (GameInput.Down(GKey.Space)) TogglePlan(gm);
            if (GameInput.Down(GKey.F5) || GameInput.Down(GKey.K)) gm.QuickSave();
            if (GameInput.Down(GKey.F9) || GameInput.Down(GKey.L)) { Planned.Clear(); Mode = Targeting.None; gm.QuickLoad(); }
            if (GameInput.Down(GKey.V)) { VisionCone.ShowAll = !VisionCone.ShowAll; gm.Push(VisionCone.ShowAll ? "Tüm koniler açık" : "Sadece seçili koniler", ToastKind.Info); }
            if (GameInput.Down(GKey.H)) ShowHelp = !ShowHelp;
            if (GameInput.Down(GKey.Escape)) { Mode = Targeting.None; ShowHelp = false; }
            if (GameInput.Down(GKey.Tab))
            {
                int i = gm.Players.IndexOf(Selected);
                for (int k = 1; k <= gm.Players.Count; k++)
                {
                    var p = gm.Players[(i + k) % gm.Players.Count];
                    if (p != null && !p.IsDead) { Select(p); break; }
                }
            }
        }

        public void ToggleMode(Targeting m)
        {
            Mode = Mode == m ? Targeting.None : m;
        }

        public void CarryKey()
        {
            if (Selected == null) return;
            if (Selected.Carrying.Count > 0 && (HoverBody == null || Selected.Carrying.Count >= Selected.carryCapacity)) { Selected.DropAll(); return; }
            // en yakın cesedi al
            Enemy nearest = null; float bd = 1.6f;
            foreach (var e in GameManager.Instance.Enemies)
            {
                if (e == null || !e.IsDown || e.CarriedBy != null || e.Sunk) continue;
                float d = Vector3.Distance(e.transform.position, Selected.transform.position);
                if (d < bd) { bd = d; nearest = e; }
            }
            if (nearest != null) Give(Order.PickUpBody(nearest));
            else if (Selected.Carrying.Count > 0) Selected.DropAll();
            else GameManager.Instance.Push("Yakında ceset yok.", ToastKind.Warn);
        }

        public void TogglePlan(GameManager gm)
        {
            if (!gm.PlanMode) { gm.SetPlanMode(true); Mode = Targeting.None; return; }
            gm.SetPlanMode(false);
            foreach (var kv in Planned) if (kv.Key != null) kv.Key.Issue(kv.Value);
            Planned.Clear();
        }

        void Give(Order o)
        {
            var gm = GameManager.Instance;
            if (gm.PlanMode)
            {
                Planned[Selected] = o;
                gm.Push(Selected.displayName + ": plana eklendi. Space ile uygula.", ToastKind.Info);
                return;
            }
            Selected.Issue(o);
        }

        // ---------------- İpucu ----------------
        void UpdateHint(GameManager gm)
        {
            HintValid = true;
            switch (Mode)
            {
                case Targeting.Lethal:
                    Hint = HoverEnemy != null ? "Kanca: " + (HoverEnemy.elite ? "Subay" : "Muhafız") + " · tıkla" : "Kanca (öldürücü): bir muhafıza tıkla · Sağ tık: iptal";
                    break;
                case Targeting.Knockout:
                    HintValid = HoverEnemy == null || !HoverEnemy.elite;
                    Hint = HoverEnemy != null ? (HoverEnemy.elite ? "Subay kapışla bayıltılamaz" : "Kapış: muhafızı bayılt · tıkla") : "Kapış (bayıltma): bir muhafıza tıkla · Sağ tık: iptal";
                    break;
                case Targeting.Shout:
                    HintValid = Selected.ShoutCooldownLeft <= 0f;
                    Hint = HintValid ? "Nara: halkadaki muhafızlar sesi araştırır · tıkla ya da 3" : "Nara hazır değil";
                    break;
                default:
                    if (gm.PlanMode) Hint = "PLAN MODU: emir ver, Space ile uygula · Sağ tık: emri sil";
                    else if (HoverInteractable != null && HoverInteractable.CanUse(Selected)) Hint = HoverInteractable.label + " · tıkla";
                    else if (HoverBody != null) Hint = (HoverBody.IsDead ? "Ceset" : "Baygın muhafız") + " · tıkla: taşı";
                    else Hint = null;
                    break;
            }
        }

        // ---------------- Önizlemeler ----------------
        void ClearPreviews()
        {
            pathLine.positionCount = 0; circle.positionCount = 0; targetRing.positionCount = 0;
            foreach (var l in planLines) l.positionCount = 0;
        }

        void UpdatePreviews(GameManager gm)
        {
            // seçili birimin yolu
            var ag = Selected.Agent;
            if (ag != null && ag.enabled && ag.hasPath && ag.path.corners.Length > 1)
            {
                var c = ag.path.corners;
                pathLine.positionCount = c.Length;
                for (int i = 0; i < c.Length; i++) pathLine.SetPosition(i, c[i] + Vector3.up * 0.1f);
            }
            else pathLine.positionCount = 0;

            // ses ve hedef halkaları
            float r = 0f; Vector3 center = Vector3.zero;
            if (Mode == Targeting.Shout) { r = Selected.shoutRadius; center = Selected.transform.position; }
            else if ((Mode == Targeting.Lethal || Mode == Targeting.Knockout) && HoverEnemy != null)
            { r = Mode == Targeting.Lethal ? Selected.lethalNoise : Selected.knockoutNoise; center = HoverEnemy.transform.position; }
            DrawCircle(circle, center, r);

            if (HoverEnemy != null && Mode != Targeting.None) DrawCircle(targetRing, HoverEnemy.transform.position, 0.7f);
            else DrawCircle(targetRing, Selected.transform.position, 0.6f);

            // plan çizgileri
            int n = 0;
            foreach (var kv in Planned)
            {
                if (kv.Key == null) continue;
                while (planLines.Count <= n) planLines.Add(MakeLine("PlanCizgisi", 0.1f, new Color(0.55f, 0.75f, 1f, 0.95f), false));
                Vector3 to = PlannedPoint(kv.Value, kv.Key);
                var lr = planLines[n++];
                lr.positionCount = 2;
                lr.SetPosition(0, kv.Key.transform.position + Vector3.up * 0.15f);
                lr.SetPosition(1, to + Vector3.up * 0.15f);
            }
            for (int i = n; i < planLines.Count; i++) planLines[i].positionCount = 0;
        }

        static Vector3 PlannedPoint(Order o, PlayerUnit u)
        {
            switch (o.type)
            {
                case OrderType.Move: return o.point;
                case OrderType.Takedown:
                case OrderType.PickUp: return o.target != null ? o.target.transform.position : u.transform.position;
                case OrderType.Interact: return o.interactable != null ? o.interactable.InteractPosition : u.transform.position;
                default: return u.transform.position;
            }
        }

        static void DrawCircle(LineRenderer lr, Vector3 c, float r)
        {
            if (r <= 0.01f) { lr.positionCount = 0; return; }
            const int seg = 48;
            lr.positionCount = seg;
            for (int i = 0; i < seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                lr.SetPosition(i, new Vector3(c.x + Mathf.Cos(a) * r, c.y + 0.1f, c.z + Mathf.Sin(a) * r));
            }
        }
    }
}
