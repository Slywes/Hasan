using System.Collections.Generic;
using UnityEngine;

namespace IstanbulGolgeleri
{
    /// <summary>
    /// Oyuncu girdisi: karakter seçimi (1/2/3), yetenek hedefleme (A/S/D), emir verme,
    /// çok karakterli Plan Modu kuyruğu ve görsel önizlemeler.
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        public Camera cam;
        public IsoCamera isoCamera;

        public PlayerUnit Selected { get; private set; }
        public int TargetingAbility { get; private set; } = -1;
        public Enemy HoverEnemy { get; private set; }
        public Enemy HoverBody { get; private set; }
        public Interactable HoverInteractable { get; private set; }
        public string Hint { get; private set; }
        public bool HintValid { get; private set; }
        public bool ShowHelp { get; set; }
        public bool ShowJournal { get; set; }
        public readonly Dictionary<PlayerUnit, Order> Planned = new Dictionary<PlayerUnit, Order>();
        /// <summary>Haldun'un liderliği: sahadayken her karaktere ikinci (ardışık) bir emir.</summary>
        public readonly Dictionary<PlayerUnit, Order> PlannedSecond = new Dictionary<PlayerUnit, Order>();
        readonly Dictionary<PlayerUnit, Order> followUps = new Dictionary<PlayerUnit, Order>();
        /// <summary>Plan Modu: her planlı emrin "vuruş anına" kadar tahmini süresi (sn). Eşzamanlamayı görmek için.</summary>
        public readonly Dictionary<PlayerUnit, float> PlanEta = new Dictionary<PlayerUnit, float>();
        float etaTimer;

        void UpdatePlanEta()
        {
            etaTimer -= Time.unscaledDeltaTime;
            if (etaTimer > 0f) return;
            etaTimer = 0.25f;
            PlanEta.Clear();
            foreach (var kv in Planned) if (kv.Key != null) PlanEta[kv.Key] = EstimateSeconds(kv.Key, kv.Value);
        }

        // Not: Unity nesneleri alan başlatıcısında oluşturulamaz (sahne yüklenirken hata verir), ilk kullanımda oluşturulur.
        static UnityEngine.AI.NavMeshPath etaPath;

        public static float EstimateSeconds(PlayerUnit u, Order o)
        {
            Vector3 to = PlannedPoint(o, u);
            float reach = 0.2f, act = 0f;
            float speed = u.Crouched ? u.crouchSpeed : (o.run ? u.runSpeed : u.walkSpeed);
            if (o.type == OrderType.Ability && o.ability >= 0 && o.ability < u.abilities.Count)
            {
                var a = u.abilities[o.ability];
                act = a.useTime;
                if (a.kind == AbilityKind.MeleeLethal || a.kind == AbilityKind.MeleeKnockout || a.kind == AbilityKind.Charm) reach = a.range;
                else if (a.kind == AbilityKind.Rifle || a.kind == AbilityKind.Shotgun || a.kind == AbilityKind.Shout || a.kind == AbilityKind.Bahsis) reach = 9999f;
                else reach = a.range;
            }
            else if (o.type == OrderType.Interact && o.interactable != null) { act = o.interactable.UseTimeFor(u); reach = 1.1f; }
            else if (o.type == OrderType.PickUp) { act = 0.5f; reach = 1.4f; }
            float dist = 0f;
            if (etaPath == null) etaPath = new UnityEngine.AI.NavMeshPath();
            if (UnityEngine.AI.NavMesh.CalculatePath(u.transform.position, to, UnityEngine.AI.NavMesh.AllAreas, etaPath) && etaPath.corners.Length > 1)
                for (int i = 1; i < etaPath.corners.Length; i++) dist += Vector3.Distance(etaPath.corners[i - 1], etaPath.corners[i]);
            else dist = Vector3.Distance(u.transform.position, to);
            dist = Mathf.Max(0f, dist - reach);
            return dist / Mathf.Max(0.5f, speed) + act;
        }

        public bool LeaderPresent { get { var gm = GameManager.Instance; if (gm == null) return false; foreach (var p in gm.Players) if (p != null && p.leader && !p.IsDead && !p.aiControlled) return true; return false; } }

        /// <summary>H basılıyken: etkileşimli nesneler, saklanma yerleri ve muhafızlar vurgulanır.</summary>
        public bool HighlightHeld { get; private set; }
        /// <summary>Q basılıyken: göz işareti (fare altındaki noktayı kim görüyor).</summary>
        public bool EyeActive { get; private set; }
        public Vector3 EyePoint { get; private set; }
        public struct EyeHit { public Enemy enemy; public bool crouched; }
        public readonly List<EyeHit> EyeHits = new List<EyeHit>();
        /// <summary>Hedeflenen yeteneğin ses / etki halkası (HUD duyacak muhafızları işaretler).</summary>
        public Vector3 PreviewCenter { get; private set; }
        public float PreviewRadius { get; private set; }
        readonly List<LineRenderer> eyeLines = new List<LineRenderer>();
        LineRenderer eyeRing;

        Vector3 mouseGround;
        bool mouseOnGround;
        LineRenderer pathLine, circle, rangeCircle, targetRing;
        readonly List<LineRenderer> planLines = new List<LineRenderer>();
        readonly List<LineRenderer> selectionRings = new List<LineRenderer>();
        float lastSelectTime; PlayerUnit lastSelectUnit;

        AbilityDef TargetDef => Selected != null && TargetingAbility >= 0 && TargetingAbility < Selected.abilities.Count ? Selected.abilities[TargetingAbility] : null;

        void Start()
        {
            if (cam == null) cam = Camera.main;
            pathLine = MakeLine("YolOnizleme", 0.06f, new Color(1f, 0.6f, 0.25f, 0.8f), false);
            circle = MakeLine("EtkiHalkasi", 0.07f, new Color(0.45f, 0.7f, 1f, 0.9f), true);
            rangeCircle = MakeLine("MenzilHalkasi", 0.04f, new Color(1f, 1f, 1f, 0.35f), true);
            targetRing = MakeLine("HedefHalkasi", 0.09f, new Color(0.5f, 1f, 0.55f, 1f), true);
            eyeRing = MakeLine("GozHalkasi", 0.08f, new Color(1f, 1f, 1f, 0.9f), true);
            var gm = GameManager.Instance;
            if (gm != null) foreach (var p in gm.Players) if (p != null && p.selectable) { Select(p, false); break; }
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

        public void Select(PlayerUnit u, bool bark = true)
        {
            if (u == null || u.IsDead || !u.selectable) return;
            bool doubleTap = u == lastSelectUnit && Time.unscaledTime - lastSelectTime < 0.35f;
            lastSelectUnit = u; lastSelectTime = Time.unscaledTime;
            if (doubleTap && isoCamera != null) isoCamera.FocusOn(u.transform.position);
            if (Selected != u && bark) Barks.Say(u, "select");
            Selected = u;
            TargetingAbility = -1;
            if (isoCamera != null) isoCamera.focusTarget = u.transform;
        }

        public void SelectIndex(int i)
        {
            var gm = GameManager.Instance;
            if (gm == null || i < 0 || i >= gm.Players.Count) return;
            Select(gm.Players[i]);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            if (PauseMenu.Open || Flow.Loading) return;

            if (gm.GameOver || gm.Victory)
            {
                if (GameInput.Down(GKey.F9) || GameInput.Down(GKey.L)) gm.QuickLoad();
                if (GameInput.Down(GKey.R)) gm.Restart();
                ClearPreviews();
                return;
            }

            if (Selected == null || Selected.IsDead)
            {
                foreach (var p in gm.Players) if (p != null && !p.IsDead && p.selectable) { Select(p, false); break; }
                if (Selected == null) return;
            }

            UpdateFollowUps();
            UpdatePlanEta();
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
                float d = Mathf.Min(DistanceToRay(ray, it.transform.position), DistanceToRay(ray, it.InteractPosition + Vector3.up * 0.5f));
                if (d < bi) { bi = d; HoverInteractable = it; }
            }
            VisionCone.Highlighted = HoverEnemy;
        }

        static float DistanceToRay(Ray r, Vector3 p) => Vector3.Cross(r.direction, p - r.origin).magnitude;

        void HandleMouse(GameManager gm)
        {
            if (GameInput.RightDown)
            {
                if (TargetingAbility >= 0) TargetingAbility = -1;
                else if (gm.PlanMode) { if (!PlannedSecond.Remove(Selected)) Planned.Remove(Selected); }
                return;
            }
            if (!GameInput.LeftDown) return;
            var hud = FindHud();
            if (hud != null && hud.IsMouseOverHud(GameInput.MousePosition)) return;

            var def = TargetDef;
            if (def != null)
            {
                Order o = Order.Use(TargetingAbility, HoverEnemy, mouseGround, HoverInteractable);
                o.carryAfter = GameInput.Held(GKey.LeftCtrl);
                string err = Selected.CanUse(TargetingAbility, HoverEnemy, mouseGround, HoverInteractable);
                if (err != null) { gm.Push(err, ToastKind.Warn); return; }
                Give(o);
                TargetingAbility = -1;
                return;
            }

            if (HoverInteractable != null)
            {
                if (HoverInteractable.CanUse(Selected)) { Give(Order.InteractWith(HoverInteractable)); return; }
                string why = HoverInteractable.WhyNot(Selected);
                if (why != null) { gm.Push(why, ToastKind.Warn); return; }
            }
            if (HoverBody != null && HoverBody.CarriedBy == null) { Give(Order.PickUpBody(HoverBody)); return; }
            if (mouseOnGround) Give(Order.MoveTo(mouseGround, GameInput.Held(GKey.LeftShift)));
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
            bool shift = GameInput.Held(GKey.LeftShift);
            GKey[] digits = { GKey.Alpha1, GKey.Alpha2, GKey.Alpha3 };
            for (int d = 0; d < digits.Length; d++)
            {
                if (!GameInput.Down(digits[d])) continue;
                if (shift && d < gm.Players.Count) ExecutePlan(gm, gm.Players[d]); // Shift + 1/2/3: sadece o karakterin planı
                else SelectIndex(d);
            }
            if (GameInput.Down(GKey.A)) BeginAbility(0);
            if (GameInput.Down(GKey.S)) BeginAbility(1);
            if (GameInput.Down(GKey.D)) BeginAbility(2);
            if (GameInput.Down(GKey.F)) BeginAbility(3);
            if (GameInput.Down(GKey.B)) BeginAbility(4);
            HighlightHeld = GameInput.Held(GKey.H);
            EyeActive = GameInput.Held(GKey.Q);
            if (GameInput.Down(GKey.Backspace) && Planned.Count > 0) { Planned.Clear(); PlannedSecond.Clear(); gm.Push("Bütün planlar silindi.", ToastKind.Info); }
            if (GameInput.Down(GKey.F8)) gm.StartReplayCheck();
            gm.FastForward = GameInput.Held(GKey.N) && !gm.PlanMode;
            if (GameInput.Down(GKey.F2)) { Difficulty.Cycle(); gm.Push("Zorluk: " + Difficulty.Describe() + " (Can ve mermi farkı R ile yeniden başlatınca geçerli.)", ToastKind.Info); }
            if (GameInput.Down(GKey.C)) Selected.ToggleCrouch();
            if (GameInput.Down(GKey.E)) CarryKey();
            if (GameInput.Down(GKey.Space)) TogglePlan(gm);
            if (GameInput.Down(GKey.F5) || GameInput.Down(GKey.K)) gm.QuickSave();
            if (GameInput.Down(GKey.F9) || GameInput.Down(GKey.L)) { Planned.Clear(); TargetingAbility = -1; gm.QuickLoad(); }
            if (GameInput.Down(GKey.V)) { VisionCone.ShowAll = !VisionCone.ShowAll; gm.Push(VisionCone.ShowAll ? "Tüm koniler açık" : "Sadece fare altındaki koni", ToastKind.Info); }
            if (GameInput.Down(GKey.F1)) { ShowHelp = !ShowHelp; if (ShowHelp) ShowJournal = false; }
            if (GameInput.Down(GKey.J)) { ShowJournal = !ShowJournal; if (ShowJournal) { ShowHelp = false; InfoCards.HasNewInJournal = false; } }
            if (GameInput.Down(GKey.I)) { InfoCards.ToggleEnabled(); gm.Push(InfoCards.Enabled ? "Bilgi kartları açık" : "Bilgi kartları kapalı (J: bilgi defteri)", ToastKind.Info); }
            if (GameInput.Down(GKey.Enter)) { if (Planned.Count > 0) ExecuteAll(gm); else InfoCards.Dismiss(); }
            if (GameInput.Down(GKey.T)) TieKey();
            if (GameInput.Down(GKey.Escape) || GameInput.Down(GKey.P))
            {
                // önce açık olanı kapat; kapatacak bir şey yoksa duraklat (v1.6)
                bool any = TargetingAbility >= 0 || ShowHelp || ShowJournal || InfoCards.Current != null;
                if (any) { TargetingAbility = -1; ShowHelp = false; ShowJournal = false; InfoCards.Dismiss(); }
                else PauseMenu.Toggle();
            }
            if (GameInput.Down(GKey.Tab))
            {
                int i = gm.Players.IndexOf(Selected);
                for (int k = 1; k <= gm.Players.Count; k++)
                {
                    var p = gm.Players[(i + k) % gm.Players.Count];
                    if (p != null && !p.IsDead && p.selectable) { Select(p); break; }
                }
            }
        }

        /// <summary>Yetenek tuşu: hedef gerekiyorsa hedefleme moduna girer, kendi üstüne kullanılan yetenekte ikinci basış onaylar.</summary>
        public void BeginAbility(int i)
        {
            if (Selected == null || i < 0 || i >= Selected.abilities.Count) return;
            var a = Selected.abilities[i];
            if (a.Target == AbilityTarget.Self)
            {
                if (TargetingAbility == i)
                {
                    string err = Selected.CanUse(i, null, Selected.transform.position, null);
                    if (err != null) GameManager.Instance.Push(err, ToastKind.Warn);
                    else Give(Order.Use(i, null, Selected.transform.position, null));
                    TargetingAbility = -1;
                }
                else TargetingAbility = i;
                return;
            }
            if (TargetingAbility == i && a.kind == AbilityKind.Clock)
            {
                // Hilmi'nin ayarlı saati: tuşa tekrar basmak süreyi değiştirir
                Selected.CycleClockDelay();
                GameManager.Instance.Push("Çalar saat: " + Selected.clockDelay + " sn", ToastKind.Info);
                return;
            }
            TargetingAbility = TargetingAbility == i ? -1 : i;
        }

        public void CarryKey()
        {
            if (Selected == null) return;
            if (Selected.Carrying.Count > 0 && (HoverBody == null || Selected.Carrying.Count >= Selected.carryCapacity)) { Selected.DropAll(); return; }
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

        /// <summary>Liderlik: ilk emrini bitiren karaktere ikinci emri ver.</summary>
        void UpdateFollowUps()
        {
            if (followUps.Count == 0) return;
            var done = new List<PlayerUnit>();
            foreach (var kv in followUps)
            {
                var u = kv.Key;
                if (u == null || u.IsDead) { done.Add(u); continue; }
                if (u.InAction || u.CurrentOrder.type != OrderType.None) continue;
                u.Issue(kv.Value);
                done.Add(u);
            }
            foreach (var u in done) followUps.Remove(u);
        }

        /// <summary>T: fare altındaki ya da en yakın (8 m) baygın muhafızı bağla.</summary>
        public void TieKey()
        {
            if (Selected == null) return;
            Enemy target = HoverBody != null && HoverBody.IsUnconscious && !HoverBody.Tied && HoverBody.CarriedBy == null ? HoverBody : null;
            if (target == null)
            {
                float bd = 8f;
                foreach (var e in GameManager.Instance.Enemies)
                {
                    if (e == null || !e.IsDown || !e.IsUnconscious || e.Tied || e.CarriedBy != null) continue;
                    float d = Vector3.Distance(e.transform.position, Selected.transform.position);
                    if (d < bd) { bd = d; target = e; }
                }
            }
            if (target == null) { GameManager.Instance.Push("Yakında bağlanacak baygın muhafız yok.", ToastKind.Warn); return; }
            if (Selected.Carrying.Count > 0) { GameManager.Instance.Push("Ceset taşırken bağlayamazsın.", ToastKind.Warn); return; }
            Give(Order.TieUpBody(target));
        }

        /// <summary>
        /// Space: Plan Modu'nu aç / kapat. Kapatınca plan SAKLANIR, zaman akar; doğru anda Enter ile hepsi,
        /// Shift + 1/2/3 ile tek karakter uygulanır. Backspace bütün planları siler (Desperados III düzeni).
        /// </summary>
        public void TogglePlan(GameManager gm)
        {
            if (!gm.PlanMode) { gm.SetPlanMode(true); TargetingAbility = -1; return; }
            gm.SetPlanMode(false);
            if (Planned.Count > 0) gm.Push("Plan hazır: " + Planned.Count + " emir bekliyor. Enter: hepsini uygula · Shift + 1/2/3: tek karakter.", ToastKind.Info);
        }

        public void ExecuteAll(GameManager gm)
        {
            if (gm.PlanMode) gm.SetPlanMode(false);
            int n = 0;
            foreach (var kv in Planned) if (kv.Key != null && !kv.Key.IsDead) { kv.Key.Issue(kv.Value); n++; Order s2; if (PlannedSecond.TryGetValue(kv.Key, out s2)) followUps[kv.Key] = s2; }
            Planned.Clear(); PlannedSecond.Clear();
            if (n > 1) gm.Push(n + " emir aynı anda uygulandı.", ToastKind.Good);
        }

        public void ExecutePlan(GameManager gm, PlayerUnit u)
        {
            Order o;
            if (u == null || !Planned.TryGetValue(u, out o)) { gm.Push((u != null ? u.displayName : "Karakter") + " için plan yok.", ToastKind.Warn); return; }
            Planned.Remove(u);
            Order s2; if (PlannedSecond.TryGetValue(u, out s2)) { followUps[u] = s2; PlannedSecond.Remove(u); }
            if (gm.PlanMode) gm.SetPlanMode(false);
            u.Issue(o);
        }

        void Give(Order o)
        {
            var gm = GameManager.Instance;
            if (gm.PlanMode)
            {
                if (Planned.ContainsKey(Selected) && LeaderPresent && !PlannedSecond.ContainsKey(Selected))
                {
                    PlannedSecond[Selected] = o;
                    gm.Push(Selected.displayName + ": 2. emir eklendi (Haldun'un liderliği). İlk emir bitince başlar.", ToastKind.Info);
                    return;
                }
                PlannedSecond.Remove(Selected);
                Planned[Selected] = o;
                gm.Push(Selected.displayName + ": plana eklendi (" + Planned.Count + " emir). Space: planı kapat · Enter: uygula.", ToastKind.Info);
                return;
            }
            Planned.Remove(Selected); PlannedSecond.Remove(Selected); followUps.Remove(Selected); // doğrudan emir bekleyen planı iptal eder
            Selected.Issue(o);
        }

        // ---------------- İpucu ----------------
        void UpdateHint(GameManager gm)
        {
            HintValid = true;
            var def = TargetDef;
            if (def != null)
            {
                string err = Selected.CanUse(TargetingAbility, HoverEnemy, mouseGround, HoverInteractable);
                switch (def.Target)
                {
                    case AbilityTarget.Enemy:
                        if (HoverEnemy == null) { Hint = def.name + ": bir muhafıza tıkla · Sağ tık: iptal"; HintValid = true; }
                        else
                        {
                            HintValid = err == null;
                            string ctx = "";
                            if (def.kind == AbilityKind.MeleeLethal || def.kind == AbilityKind.MeleeKnockout)
                            {
                                var c = Selected.PreviewContext(def, HoverEnemy);
                                ctx = " · " + PlayerUnit.ContextName(c) + " · " + (def.useTime * PlayerUnit.ContextTime(c)).ToString("0.0") + " sn · ses " + (def.noise * PlayerUnit.ContextNoise(c)).ToString("0.0") + " m" + (GameInput.Held(GKey.LeftCtrl) ? " · indir + omuzla" : " · Ctrl: indir + omuzla");
                            }
                            else if (def.kind == AbilityKind.Rifle)
                                ctx = " · " + Vector3.Distance(Selected.transform.position, HoverEnemy.transform.position).ToString("0") + " / " + def.range.ToString("0") + " m · ses " + def.noise.ToString("0") + " m";
                            Hint = err ?? def.name + ": " + HoverEnemy.DisplayName + ctx + " · tıkla";
                        }
                        break;
                    case AbilityTarget.Point:
                        float d = Vector3.Distance(Selected.transform.position, mouseGround);
                        HintValid = err == null;
                        string extraP = def.kind == AbilityKind.Clock ? " (" + Selected.clockDelay + " sn · tuşa tekrar bas: süre)" : def.kind == AbilityKind.Shotgun ? ": önündeki 30°'lik koni, " + def.range + " m · ÇOK GÜRÜLTÜLÜ" : "";
                        Hint = err ?? def.name + extraP + (def.kind == AbilityKind.Shotgun ? " · yöne tıkla" : d > def.range ? ": menzile kadar yürüyecek" : ": yere tıkla");
                        break;
                    case AbilityTarget.Interactable:
                        HintValid = HoverInteractable is LockedDoor && err == null;
                        Hint = HintValid ? def.name + ": kapıya tıkla" : def.name + ": kilitli bir kapı seç";
                        break;
                    default:
                        HintValid = err == null;
                        Hint = err ?? (def.kind == AbilityKind.Heal ? def.name + ": yakındaki en yaralı arkadaşı sarar · onaylamak için tekrar bas"
                                                                    : def.name + ": halkadaki muhafızlar sese gelir · onaylamak için tekrar bas");
                        break;
                }
                return;
            }
            if (gm.PlanMode) Hint = "PLAN MODU: her karaktere bir emir ver (1/2/3 ile geç) · Enter: hepsini uygula · Space: planı saklayıp çık · Sağ tık: emri sil";
            else if (EyeActive) Hint = "GÖZ: kırmızı çizgi çömelmişi de görür, sarı çizgi sadece ayaktakini görür";
            else if (Planned.Count > 0 && HoverInteractable == null && HoverBody == null) Hint = "Plan hazır (" + Planned.Count + " emir) · Enter: hepsini uygula · Shift + 1/2/3: tek karakter · Backspace: sil";
            else if (HoverInteractable != null && HoverInteractable.CanUse(Selected)) Hint = HoverInteractable.label + " · tıkla";
            else if (HoverInteractable != null && HoverInteractable.WhyNot(Selected) != null) { Hint = HoverInteractable.label + " · " + HoverInteractable.WhyNot(Selected); HintValid = false; }
            else if (HoverBody != null) Hint = (HoverBody.IsDead ? "Ceset" : HoverBody.Tied ? "Bağlı muhafız" : "Baygın muhafız") + " · tıkla: taşı" + (HoverBody.IsUnconscious && !HoverBody.Tied ? " · T: bağla" : "");
            else Hint = null;
        }

        // ---------------- Önizlemeler ----------------
        void ClearPreviews()
        {
            pathLine.positionCount = 0; circle.positionCount = 0; rangeCircle.positionCount = 0; targetRing.positionCount = 0;
            if (eyeRing != null) eyeRing.positionCount = 0;
            foreach (var l in eyeLines) l.positionCount = 0;
            foreach (var l in planLines) l.positionCount = 0;
            foreach (var l in selectionRings) l.positionCount = 0;
        }

        void UpdatePreviews(GameManager gm)
        {
            var ag = Selected.Agent;
            if (ag != null && ag.enabled && ag.hasPath && ag.path.corners.Length > 1)
            {
                var c = ag.path.corners;
                pathLine.positionCount = c.Length;
                for (int i = 0; i < c.Length; i++) pathLine.SetPosition(i, c[i] + Vector3.up * 0.1f);
            }
            else pathLine.positionCount = 0;

            // etki ve menzil halkaları
            var def = TargetDef;
            float r = 0f, rr = 0f; Vector3 center = Vector3.zero;
            if (def != null)
            {
                switch (def.kind)
                {
                    case AbilityKind.Shout: r = def.radius; center = Selected.transform.position; break;
                    case AbilityKind.ThrowBlind:
                    case AbilityKind.Glance:
                    case AbilityKind.Clock: r = def.radius; center = mouseGround; rr = def.range; break;
                    case AbilityKind.Sling: rr = def.range; break;
                    case AbilityKind.Shotgun: rr = def.range; r = def.noise; center = Selected.transform.position; break;
                    case AbilityKind.Trap: rr = def.range; break;
                    case AbilityKind.Charm: if (HoverEnemy != null) DrawCircle(targetRing, HoverEnemy.transform.position, 0.7f); break;
                    case AbilityKind.Bahsis: r = 4f; center = Selected.transform.position; if (HoverEnemy != null) DrawCircle(targetRing, HoverEnemy.transform.position, 0.7f); break;   // 4 m: bahşiş verilecek sivil
                    case AbilityKind.Rifle: rr = def.range; if (HoverEnemy != null) { r = def.noise; center = Selected.transform.position; } break;
                    case AbilityKind.MeleeLethal:
                    case AbilityKind.MeleeKnockout: if (HoverEnemy != null) { r = def.noise; center = HoverEnemy.transform.position; } break;
                }
            }
            PreviewCenter = center; PreviewRadius = r;
            DrawCircle(circle, center, r);
            DrawCircle(rangeCircle, Selected.transform.position, rr);
            if (HoverEnemy != null && def != null && def.Target == AbilityTarget.Enemy) DrawCircle(targetRing, HoverEnemy.transform.position, 0.7f);
            else targetRing.positionCount = 0;

            UpdateEye(gm);

            // her karakter için seçim halkası (seçili olan kalın)
            int n = 0;
            foreach (var p in gm.Players)
            {
                if (p == null || p.IsDead) continue;
                while (selectionRings.Count <= n) selectionRings.Add(MakeLine("KarakterHalkasi", 0.07f, Color.white, true));
                var lr = selectionRings[n++];
                Color c = p.color; c.a = p == Selected ? 1f : 0.45f;
                lr.startColor = lr.endColor = c;
                lr.widthMultiplier = p == Selected ? 0.1f : 0.05f;
                DrawCircle(lr, p.transform.position, 0.6f);
            }
            for (int i = n; i < selectionRings.Count; i++) selectionRings[i].positionCount = 0;

            // plan çizgileri
            n = 0;
            foreach (var kv in Planned)
            {
                if (kv.Key == null) continue;
                while (planLines.Count <= n) planLines.Add(MakeLine("PlanCizgisi", 0.1f, Color.white, false));
                Vector3 to = PlannedPoint(kv.Value, kv.Key);
                var lr = planLines[n++];
                Color c = kv.Key.color; c.a = 0.95f; lr.startColor = lr.endColor = c;
                lr.positionCount = 2;
                lr.SetPosition(0, kv.Key.transform.position + Vector3.up * 0.15f);
                lr.SetPosition(1, to + Vector3.up * 0.15f);
                Order s2;
                if (PlannedSecond.TryGetValue(kv.Key, out s2))
                {
                    while (planLines.Count <= n) planLines.Add(MakeLine("PlanCizgisi", 0.1f, Color.white, false));
                    var l2 = planLines[n++];
                    Color c2 = kv.Key.color; c2.a = 0.5f; l2.startColor = l2.endColor = c2;
                    l2.positionCount = 2;
                    l2.SetPosition(0, to + Vector3.up * 0.15f);
                    l2.SetPosition(1, PlannedPoint(s2, kv.Key) + Vector3.up * 0.15f);
                }
            }
            for (int i = n; i < planLines.Count; i++) planLines[i].positionCount = 0;
        }

        /// <summary>Göz işareti: fare altındaki noktayı gören muhafızlara çizgi çeker (tek koni kuralı: her muhafız aynı kurallarla görür).</summary>
        void UpdateEye(GameManager gm)
        {
            EyeHits.Clear();
            int n = 0;
            if (EyeActive && mouseOnGround)
            {
                EyePoint = mouseGround;
                bool lit = Lamp.IsLitAt(mouseGround);
                foreach (var e in gm.Enemies)
                {
                    if (e == null || e.IsDown || e.IsVulnerable) continue;
                    bool standing = Vision.CanSee(e, mouseGround, false, false, lit);
                    if (!standing) continue;
                    bool crouched = Vision.CanSee(e, mouseGround, true, false, lit);
                    EyeHits.Add(new EyeHit { enemy = e, crouched = crouched });
                    while (eyeLines.Count <= n) eyeLines.Add(MakeLine("GozCizgisi", 0.06f, Color.white, false));
                    var lr = eyeLines[n++];
                    Color c = crouched ? new Color(1f, 0.3f, 0.25f, 0.95f) : new Color(1f, 0.85f, 0.3f, 0.95f);
                    lr.startColor = lr.endColor = c;
                    lr.positionCount = 2;
                    lr.SetPosition(0, e.transform.position + Vector3.up * Vision.EyeHeight);
                    lr.SetPosition(1, mouseGround + Vector3.up * 0.15f);
                }
                Color rc = EyeHits.Count == 0 ? new Color(0.5f, 1f, 0.55f, 0.95f) : new Color(1f, 0.5f, 0.4f, 0.95f);
                eyeRing.startColor = eyeRing.endColor = rc;
                DrawCircle(eyeRing, mouseGround, 0.5f);
            }
            else eyeRing.positionCount = 0;
            for (int i = n; i < eyeLines.Count; i++) eyeLines[i].positionCount = 0;
        }

        public static Vector3 PlannedPoint(Order o, PlayerUnit u)
        {
            switch (o.type)
            {
                case OrderType.Move: return o.point;
                case OrderType.PickUp: return o.target != null ? o.target.transform.position : u.transform.position;
                case OrderType.Interact: return o.interactable != null ? o.interactable.InteractPosition : u.transform.position;
                case OrderType.Ability:
                    if (o.target != null) return o.target.transform.position;
                    if (o.interactable != null) return o.interactable.InteractPosition;
                    return o.point;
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
