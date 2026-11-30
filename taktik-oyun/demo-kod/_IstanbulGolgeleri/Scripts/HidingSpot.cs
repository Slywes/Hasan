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

        public static HidingSpot At(Vector3 p)
        {
            for (int i = 0; i < all.Count; i++)
                if (all[i].Contains(p)) return all[i];
            return null;
        }
    }
}
