using System.Collections.Generic;
using UnityEngine;

namespace IstanbulGolgeleri
{
    public enum HidingKind
    {
        Concealment, // çuval yığını / çalı: içinde çömelen görünmez, bırakılan ceset gizlenir
        Container,   // sandık / dolap: bırakılan ceset gizlenir
        Water        // su kenarı: bırakılan ceset batar
    }

    /// <summary>Saklanma hacmi. Collider tetikleyici olmalı ve "Ignore Raycast" katmanında durmalı.</summary>
    [RequireComponent(typeof(Collider))]
    public class HidingSpot : MonoBehaviour
    {
        public HidingKind kind = HidingKind.Concealment;
        public string label = "Çuval yığını";

        static readonly List<HidingSpot> all = new List<HidingSpot>();
        Collider col;
        public static IReadOnlyList<HidingSpot> All => all;

        void OnEnable() { col = GetComponent<Collider>(); all.Add(this); }
        void OnDisable() { all.Remove(this); }

        public bool Contains(Vector3 p)
        {
            if (col == null) col = GetComponent<Collider>();
            Bounds b = col.bounds;
            b.Expand(new Vector3(0f, 2f, 0f));
            return b.Contains(p);
        }

        public static bool IsInsideConcealment(Vector3 p)
        {
            for (int i = 0; i < all.Count; i++)
                if (all[i].kind == HidingKind.Concealment && all[i].Contains(p)) return true;
            return false;
        }

        public static HidingSpot ConcealmentAt(Vector3 p)
        {
            for (int i = 0; i < all.Count; i++)
                if (all[i].kind == HidingKind.Concealment && all[i].Contains(p)) return all[i];
            return null;
        }

        /// <summary>Nokta bir su kenarı hacmine margin metreden yakın mı? Yakınsa sudaki en yakın noktayı verir.</summary>
        public static bool NearWater(Vector3 p, float margin, out Vector3 waterPoint)
        {
            waterPoint = p;
            float best = float.MaxValue;
            for (int i = 0; i < all.Count; i++)
            {
                var h = all[i];
                if (h.kind != HidingKind.Water) continue;
                if (h.col == null) h.col = h.GetComponent<Collider>();
                Vector3 q = h.col.ClosestPointOnBounds(new Vector3(p.x, h.col.bounds.center.y, p.z));
                q.y = 0f;
                Vector3 d = q - new Vector3(p.x, 0f, p.z);
                if (d.magnitude <= margin && d.magnitude < best) { best = d.magnitude; waterPoint = q; }
            }
            return best < float.MaxValue;
        }

        public static HidingSpot At(Vector3 p)
        {
            for (int i = 0; i < all.Count; i++)
                if (all[i].Contains(p)) return all[i];
            return null;
        }
    }
}
