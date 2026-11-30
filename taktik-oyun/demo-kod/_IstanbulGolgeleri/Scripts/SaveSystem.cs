using System;
using System.Collections.Generic;
using UnityEngine;

namespace IstanbulGolgeleri
{
    [Serializable]
    public class UnitSave
    {
        public string name;
        public Vector3 pos;
        public float yaw;
        public int hp;
        public bool crouched;
        public List<float> cooldowns = new List<float>();
        public List<int> ammo = new List<int>();
        public List<string> carrying = new List<string>();
        public bool disguised;
        public float clockDelay;
    }

    [Serializable]
    public class EnemySave
    {
        public string id;
        public Vector3 pos;
        public float yaw;
        public int state;
        public int routeIndex;
        public bool arrived;
        public float waitTimer;
        public bool dead, unconscious, hidden, sunk, accident, discovered;
        public float wakeTimer;
        public string carriedBy;
        public float detect;
        public Vector3 lastKnown;
        public Vector3 investigatePoint;
        public float lookTimer;
        public float baseYaw;
        public float blind;
        public bool missed;
        public string relightLamp;
        public float ringTimer;
        public float lookTotal;
        public bool tied;
        public bool saw, staggered;
        public bool buddyMiss, buddySeen;
        public Vector3 buddyLast;
        public string reviveTarget;
    }

    [Serializable]
    public class InteractableSave
    {
        public string id;
        public bool flag;
        public int value = -1;
    }

    [Serializable]
    public class SaveData
    {
        public int version = 2;
        public bool alarm;
        public float alarmTimer;
        public bool alerted;
        public bool hasDocument;
        public float playTime;
        public int alarmCount;
        public int takedownCount;
        public bool bellRung;
        public float rollCallTimer = -1f;
        public uint rngState;
        public bool reinforcementsSpawned;
        public int scriptStep;
        public int kills, knockouts, accidents;
        public bool fAbove, fCharm, fTriple;
        public bool optionalDone;
        public int lampsOut, rollCaught;
        public float dawnLeft = -1f;
        public bool dawnArrived;
        public List<string> playedScenes = new List<string>();
        public Vector3 reinforcementCenter;
        public List<UnitSave> units = new List<UnitSave>();
        public List<EnemySave> enemies = new List<EnemySave>();
        public List<InteractableSave> interactables = new List<InteractableSave>();
        public List<ClockSave> clocks = new List<ClockSave>();
        public List<Vector4> traps = new List<Vector4>(); // x, y, z, yaw
        public List<RuntimeEnemySave> runtimeEnemies = new List<RuntimeEnemySave>();
    }

    [Serializable]
    public class RuntimeEnemySave
    {
        public string id;
        public int trait;
        public List<Vector3> route = new List<Vector3>();
    }

    [Serializable]
    public class ClockSave
    {
        public Vector3 pos;
        public float timer;
        public float radius;
        public bool rung;
    }

    /// <summary>
    /// Hızlı kayıt: dünyanın anlık görüntüsü JSON olarak alınır ve geri yüklenir.
    /// İleride oyun sonu tekrarı için olay kaydı da buraya eklenecek.
    /// </summary>
    public static class SaveSystem
    {
        public static string Capture(GameManager gm)
        {
            var d = new SaveData
            {
                alarm = gm.AlarmActive, alarmTimer = gm.AlarmTimer, alerted = gm.Alerted, hasDocument = gm.HasDocument,
                playTime = gm.PlayTime, alarmCount = gm.AlarmCount, takedownCount = gm.TakedownCount,
                bellRung = gm.BellRung, rollCallTimer = gm.RollCallTimer, rngState = GameRandom.State, scriptStep = gm.ScriptStep,
                kills = gm.Kills, knockouts = gm.Knockouts, accidents = gm.Accidents, fAbove = gm.FlagOfficerFromAbove, fCharm = gm.FlagCharmTakedown, fTriple = gm.FlagTriple,
                optionalDone = gm.OptionalDone, lampsOut = gm.LampsOut, rollCaught = gm.RollCallCaught, dawnLeft = gm.DawnLeft, dawnArrived = gm.DawnArrived, playedScenes = new List<string>(gm.PlayedScenes),
                reinforcementsSpawned = gm.Reinforcements != null && gm.Reinforcements.Spawned,
                reinforcementCenter = gm.Reinforcements != null ? gm.Reinforcements.Center : Vector3.zero
            };
            foreach (var p in gm.Players) if (p != null) d.units.Add(p.Capture());
            foreach (var e in gm.Enemies) if (e != null) d.enemies.Add(e.Capture());
            foreach (var c in UnityEngine.Object.FindObjectsByType<AlarmClock>(FindObjectsSortMode.None)) d.clocks.Add(c.Capture());
            foreach (var kv in EnemyFactory.Tracked)
            {
                if (kv.Value == null) continue;
                var rs = new RuntimeEnemySave { id = kv.Key, trait = (int)kv.Value.trait };
                foreach (var rp in kv.Value.route) rs.route.Add(rp.position);
                d.runtimeEnemies.Add(rs);
            }
            foreach (var t in UnityEngine.Object.FindObjectsByType<TripWire>(FindObjectsSortMode.None)) d.traps.Add(new Vector4(t.transform.position.x, t.transform.position.y, t.transform.position.z, t.transform.eulerAngles.y));
            foreach (var it in UnityEngine.Object.FindObjectsByType<Interactable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (!string.IsNullOrEmpty(it.id) && !(it is AlarmClock)) d.interactables.Add(new InteractableSave { id = it.id, flag = it.StateFlag, value = it.StateValue });
            return JsonUtility.ToJson(d);
        }

        public static void Restore(GameManager gm, string json)
        {
            SaveData d = JsonUtility.FromJson<SaveData>(json);
            if (d == null) return;
            gm.ApplyGlobalState(d.alarm, d.alarmTimer, d.alerted, d.hasDocument, d.playTime, d.alarmCount, d.takedownCount);
            gm.ApplyGuardState(d.bellRung, d.rollCallTimer);
            gm.ScriptStep = d.scriptStep;
            gm.ApplyStats(d.kills, d.knockouts, d.accidents, d.fAbove, d.fCharm, d.fTriple);
            gm.OptionalDone = d.optionalDone; gm.LampsOut = d.lampsOut; gm.RollCallCaught = d.rollCaught;
            gm.ApplyDawn(d.dawnLeft, d.dawnArrived);
            gm.PlayedScenes.Clear(); foreach (var ps in d.playedScenes) gm.PlayedScenes.Add(ps);
            if (d.rngState != 0) GameRandom.State = d.rngState;

            // Fenerler muhafızlardan önce (feneri yakmaya giden muhafız feneri sahiplenir)
            var items0 = UnityEngine.Object.FindObjectsByType<Interactable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var s in d.interactables)
                foreach (var it in items0)
                    if (it.id == s.id) { if (s.value >= 0) it.StateValue = s.value; else it.StateFlag = s.flag; break; }

            // Takviye: kayıtta varsa yeniden üret, yoksa kaldır (muhafız listesi doğru olsun)
            if (gm.Reinforcements != null)
            {
                if (d.reinforcementsSpawned && !gm.Reinforcements.Spawned) gm.Reinforcements.Spawn(d.reinforcementCenter, false);
                else if (!d.reinforcementsSpawned && gm.Reinforcements.Spawned) gm.Reinforcements.Despawn();
            }

            // Senaryonun ürettiği muhafızlar: kayıtta olmayanları kaldır, olup da sahnede olmayanları üret
            var keep = new HashSet<string>();
            foreach (var r in d.runtimeEnemies) keep.Add(r.id);
            var drop = new List<string>();
            foreach (var kv in EnemyFactory.Tracked) if (!keep.Contains(kv.Key)) { if (kv.Value != null) UnityEngine.Object.Destroy(kv.Value.gameObject); drop.Add(kv.Key); }
            foreach (var id in drop) EnemyFactory.Tracked.Remove(id);
            foreach (var r in d.runtimeEnemies)
            {
                if (EnemyFactory.Tracked.TryGetValue(r.id, out var ex) && ex != null) continue;
                var route = new List<RoutePoint>();
                foreach (var p in r.route) route.Add(new RoutePoint { position = p, wait = 2f });
                EnemyFactory.Create(r.id, r.route.Count > 0 ? r.route[0] : Vector3.zero, (Trait)r.trait, route);
            }

            // Önce muhafızlar (taşınan cesetler oyuncuya sonra bağlanır)
            var enemies = UnityEngine.Object.FindObjectsByType<Enemy>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var s in d.enemies)
                foreach (var e in enemies)
                    if (e.id == s.id) { e.Restore(s); break; }

            foreach (var s in d.units)
            {
                var p = gm.FindPlayer(s.name);
                if (p != null) p.Restore(s, gm);
            }

            foreach (var c in UnityEngine.Object.FindObjectsByType<AlarmClock>(FindObjectsSortMode.None)) UnityEngine.Object.Destroy(c.gameObject);
            foreach (var c in d.clocks) { var ac = AlarmClock.Spawn(c.pos, c.timer, c.radius); ac.rung = c.rung; }
            foreach (var t in UnityEngine.Object.FindObjectsByType<TripWire>(FindObjectsSortMode.None)) UnityEngine.Object.Destroy(t.gameObject);
            foreach (var t in d.traps) TripWire.Spawn(new Vector3(t.x, t.y, t.z), t.w);

        }
    }
}
