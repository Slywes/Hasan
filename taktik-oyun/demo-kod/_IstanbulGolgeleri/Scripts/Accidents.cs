using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace IstanbulGolgeleri
{
    /// <summary>
    /// Varil yığını: takoz çekilince variller bir doğrultuda yuvarlanır, yolundaki muhafızları "kaza" olarak ezer.
    /// Doğru anı beklemek gerekir: devriye şeridi geçerken çekilmeli.
    /// </summary>
    public class RollingBarrels : Interactable
    {
        public Transform[] barrels;
        public Vector3 rollDirection = Vector3.back;
        public float rollLength = 9f;
        public float rollTime = 1.4f;
        public float laneWidth = 1.5f;

        bool rolled;
        Vector3[] startPos;
        Quaternion[] startRot;
        PlayerUnit user;

        public override bool StateFlag { get => rolled; set => SetRolled(value); }
        public override bool CanUse(PlayerUnit u) => !rolled;

        void Awake()
        {
            if (barrels == null) barrels = new Transform[0];
            startPos = new Vector3[barrels.Length];
            startRot = new Quaternion[barrels.Length];
            for (int i = 0; i < barrels.Length; i++) { startPos[i] = barrels[i].position; startRot[i] = barrels[i].rotation; }
        }

        public override void Use(PlayerUnit u)
        {
            if (rolled) return;
            rolled = true;
            user = u;
            label = "Variller (yuvarlandı)";
            StartCoroutine(Roll());
        }

        IEnumerator Roll()
        {
            Vector3 dir = rollDirection; dir.y = 0f; dir.Normalize();
            Vector3 origin = transform.position;
            Noise.Emit(origin, 5f, NoiseKind.Crash, true);
            var victims = new List<Enemy>();
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / rollTime;
                float dist = Mathf.Clamp01(t) * rollLength;
                for (int i = 0; i < barrels.Length; i++)
                {
                    float lag = i * 0.6f;
                    float d = Mathf.Max(0f, dist - lag);
                    barrels[i].position = startPos[i] + dir * d;
                    barrels[i].rotation = startRot[i] * Quaternion.AngleAxis(d * 70f, Vector3.Cross(Vector3.up, dir));
                }
                // ön cephe: en öndeki varilin bulunduğu çizgi
                Vector3 front = origin + dir * dist;
                foreach (var e in GameManager.Instance.Enemies)
                {
                    if (e == null || e.IsDown || victims.Contains(e)) continue;
                    Vector3 rel = e.transform.position - origin; rel.y = 0f;
                    float along = Vector3.Dot(rel, dir);
                    float side = Mathf.Abs(Vector3.Dot(rel, Vector3.Cross(Vector3.up, dir)));
                    if (side <= laneWidth * 0.5f && along >= 0f && along <= dist + 0.4f && along >= dist - 1.6f)
                    {
                        victims.Add(e);
                        e.Kill(true);
                        GameManager.Instance.TakedownCount++;
                    }
                }
                yield return null;
            }
            Noise.Emit(origin + dir * rollLength, 6f, NoiseKind.Crash, true);
            if (victims.Count > 0)
            {
                GameManager.Instance.Push(victims.Count == 1 ? "Kaza: variller bir muhafızı ezdi." : "Kaza: variller " + victims.Count + " muhafızı ezdi.", ToastKind.Good);
                if (user != null) Barks.Say(user, "accident", true);
            }
        }

        void SetRolled(bool r)
        {
            rolled = r;
            StopAllCoroutines();
            Vector3 dir = rollDirection; dir.y = 0f; dir.Normalize();
            for (int i = 0; i < barrels.Length; i++)
            {
                barrels[i].position = r ? startPos[i] + dir * Mathf.Max(0f, rollLength - i * 0.6f) : startPos[i];
                barrels[i].rotation = startRot[i];
            }
            label = r ? "Variller (yuvarlandı)" : "Varil takozunu çek (kaza)";
        }
    }

    /// <summary>
    /// Gevşetilebilen iskele tahtası (tuzak kazası). Kurulduktan sonra üstüne basan ilk muhafız suya düşer ve kaybolur.
    /// Ceset kalmaz (alarm yok) ama yoklamada eksik sayılır.
    /// </summary>
    public class TrapPlank : Interactable
    {
        public Transform plank;
        public float triggerRadius = 0.8f;

        bool armed, sprung;
        Vector3 plankRest;
        Quaternion plankRestRot;
        PlayerUnit user;

        public bool Armed => armed && !sprung;
        public override bool StateFlag { get => armed; set => SetArmed(value, false); }
        /// <summary>0: sağlam, 1: kurulu, 2: kırıldı (muhafız düştü).</summary>
        public override int StateValue { get => sprung ? 2 : armed ? 1 : 0; set => SetArmed(value >= 1, value == 2); }
        public override bool CanUse(PlayerUnit u) => !armed;

        void Awake()
        {
            if (plank != null) { plankRest = plank.position; plankRestRot = plank.rotation; }
        }

        public override void Use(PlayerUnit u)
        {
            if (armed) return;
            user = u;
            SetArmed(true, false);
            Noise.Emit(InteractPosition, 2f, NoiseKind.Scuffle, true);
            GameManager.Instance.Push("İskele tahtası gevşetildi. Üstüne basan ilk muhafız suya düşecek.", ToastKind.Good);
        }

        void Update()
        {
            if (!armed || sprung) return;
            var gm = GameManager.Instance;
            if (gm == null) return;
            foreach (var e in gm.Enemies)
            {
                if (e == null || e.IsDown) continue;
                Vector3 d = e.transform.position - transform.position; d.y = 0f;
                if (d.magnitude > triggerRadius) continue;
                sprung = true;
                e.FallIntoWater();
                gm.TakedownCount++;
                Noise.Emit(transform.position, 6f, NoiseKind.Crash, true);
                gm.Push("Kaza: muhafız çürük tahtadan suya düştü.", ToastKind.Good);
                if (user != null) Barks.Say(user, "accident", true);
                if (plank != null) plank.gameObject.SetActive(false);
                label = "Kırık tahta";
                break;
            }
        }

        void SetArmed(bool a, bool isSprung)
        {
            armed = a;
            sprung = isSprung;
            if (plank != null)
            {
                plank.gameObject.SetActive(!sprung);
                plank.position = plankRest + (a ? new Vector3(0f, -0.04f, 0f) : Vector3.zero);
                plank.rotation = a ? plankRestRot * Quaternion.Euler(0f, 0f, 4f) : plankRestRot;
            }
            label = sprung ? "Kırık tahta" : a ? "Gevşek tahta (kurulu)" : "İskele tahtasını gevşet (tuzak)";
        }
    }
}
