using UnityEngine;
using UnityEngine.AI;

namespace IstanbulGolgeleri
{
    /// <summary>Atış izi: kısa süre görünen çizgi.</summary>
    public class Tracer : MonoBehaviour
    {
        LineRenderer lr; float t;
        public static void Spawn(Vector3 a, Vector3 b)
        {
            var go = new GameObject("AtisIzi");
            var tr = go.AddComponent<Tracer>();
            tr.lr = go.AddComponent<LineRenderer>();
            tr.lr.positionCount = 2; tr.lr.SetPosition(0, a); tr.lr.SetPosition(1, b);
            tr.lr.widthMultiplier = 0.05f; tr.lr.material = GameManager.LineMaterial;
            tr.lr.startColor = tr.lr.endColor = new Color(1f, 0.92f, 0.6f, 1f);
            tr.lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        void Update()
        {
            t += Time.unscaledDeltaTime / 0.3f;
            Color c = lr.startColor; c.a = 1f - t; lr.startColor = lr.endColor = c;
            if (t >= 1f) Destroy(gameObject);
        }
    }

    /// <summary>
    /// Hilmi'nin çalar saati: kurulduktan sonra süre dolunca çalar ve duyanları o noktaya çeker.
    /// Tek saat vardır: çaldıktan sonra yerde kalır, Hilmi gidip geri almalıdır (kaynak döngüsü).
    /// </summary>
    public class AlarmClock : Interactable
    {
        public float timer;
        public float radius;
        public bool rung;
        Transform visual;

        public override bool CanUse(PlayerUnit u) => u != null && u.HasAbility(AbilityKind.Clock);
        public override void Use(PlayerUnit u)
        {
            u.Refill(AbilityKind.Clock, 1);
            GameManager.Instance.Push(u.displayName + " çalar saati geri aldı.", ToastKind.Good);
            Destroy(gameObject);
        }

        public static AlarmClock Spawn(Vector3 pos, float seconds, float radius)
        {
            var go = new GameObject("CalarSaat");
            go.transform.position = new Vector3(pos.x, 0f, pos.z);
            var c = go.AddComponent<AlarmClock>();
            c.timer = seconds; c.radius = radius; c.id = ""; c.useTime = 0.5f;
            c.label = "Çalar saati geri al (Hilmi)";
            var v = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.Destroy(v.GetComponent<Collider>());
            v.transform.SetParent(go.transform, false);
            v.transform.localScale = new Vector3(0.35f, 0.06f, 0.35f);
            v.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            var r = v.GetComponent<Renderer>();
            r.material = new Material(GameManager.LineMaterial) { color = new Color(0.4f, 0.95f, 0.85f) };
            c.visual = v.transform;
            return c;
        }

        public ClockSave Capture() => new ClockSave { pos = transform.position, timer = timer, radius = radius, rung = rung };

        void Update()
        {
            if (rung) return;
            timer -= Time.deltaTime;
            if (visual != null) visual.localScale = new Vector3(0.35f, 0.06f, 0.35f) * (1f + 0.15f * Mathf.Sin(Time.time * 20f) * (timer < 1.5f ? 1f : 0f));
            if (timer <= 0f)
            {
                rung = true;
                Noise.Emit(transform.position, radius, NoiseKind.Clock);
                GameManager.Instance.Push("Çalar saat çaldı! Hilmi geri almalı.", ToastKind.Info);
                if (visual != null) visual.localScale = new Vector3(0.35f, 0.06f, 0.35f);
            }
        }
    }

    /// <summary>Kilitli kapı: kapalıyken görüşü ve yolu keser, sadece maymuncuğu olan açabilir.</summary>
    public class LockedDoor : Interactable
    {
        public Transform doorLeaf;
        bool open;
        public bool IsLocked => !open;
        public override bool StateFlag { get => open; set => SetOpen(value); }

        public override bool CanUse(PlayerUnit u) => !open && u != null && (u.canPick || u.strong || u.HasAbility(AbilityKind.Lockpick));
        public override string WhyNot(PlayerUnit u) => open || u == null || CanUse(u) ? null : "Kilitli: Hilmi maymuncukla açar, Haldun omuzlar.";
        public override float UseTimeFor(PlayerUnit u) => u != null && (u.canPick || u.HasAbility(AbilityKind.Lockpick)) ? 2f : 0.8f;
        public override void Use(PlayerUnit u)
        {
            if (u != null && !u.canPick && !u.HasAbility(AbilityKind.Lockpick))
            {
                // Haldun omuzlar: hızlı ama gürültülü
                Noise.Emit(transform.position, 10f, NoiseKind.Crash);
                SetOpen(true);
                GameManager.Instance.Push(u.displayName + " kapıyı omuzladı. Gürültü duyuldu!", ToastKind.Warn);
                Barks.Say(u, "bash");
                return;
            }
            Unlock();
            if (u != null) Barks.Say(u, "lockpick");
        }

        public void Unlock()
        {
            if (open) return;
            SetOpen(true);
            GameManager.Instance.Push("Kilit açıldı.", ToastKind.Good);
        }

        void SetOpen(bool v)
        {
            open = v;
            if (doorLeaf == null) return;
            var col = doorLeaf.GetComponent<Collider>(); if (col != null) col.enabled = !v;
            var obs = doorLeaf.GetComponent<NavMeshObstacle>(); if (obs != null) obs.enabled = !v;
            var r = doorLeaf.GetComponent<Renderer>(); if (r != null) r.enabled = !v;
        }

        void Awake() { SetOpen(false); }
    }
}
