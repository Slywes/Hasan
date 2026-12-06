using UnityEngine;
using T = IstanbulGolgeleri.EditorTools.TestMapBuilder;

namespace IstanbulGolgeleri.EditorTools
{
    /// <summary>
    /// Kaplamasız ama birebir ölçülü yapı kiti (v1.1). Düz kutular yerine okunabilir mimari:
    /// katlara göre pencereler, zemin katta kapı, kat silmeleri, eğimli çatı, baca, Osmanlı cumbası.
    /// Çarpışma sadece ana gövdede (NavMesh ve görüş için). Süslemelerin çarpıştırıcısı yok, statik birleştirmeye uygun.
    /// Ölçüler: kat yüksekliği 3,1 m, pencere 0,9 × 1,35 m, kapı 1,3 × 2,3 m, pencere aralığı 2,4 m.
    /// </summary>
    public static class GreyboxKit
    {
        public const float FloorH = 3.1f;
        static readonly Color WinC = new Color(0.1f, 0.11f, 0.14f);
        static readonly Color DoorC = new Color(0.24f, 0.16f, 0.1f);
        static readonly Color RoofC = new Color(0.46f, 0.25f, 0.18f);

        /// <param name="groundCenter">taban merkezi (y = zemin)</param>
        /// <param name="size">genişlik (x), yükseklik, derinlik (z)</param>
        /// <param name="doorSide">0 güney, 1 kuzey, 2 doğu, 3 batı, -1 kapı yok</param>
        public static GameObject Building(Transform parent, string name, Vector3 groundCenter, Vector3 size, Color wall, int doorSide = 0, bool roof = true, bool cumba = true)
        {
            var main = T.Box(parent, name, new Vector3(groundCenter.x, groundCenter.y + size.y * 0.5f, groundCenter.z), size, "Bina_" + Key(wall), wall);
            Transform d = new GameObject(name + "_Detay").transform;
            d.SetParent(parent);
            Color trim = wall * 0.82f; trim.a = 1f;
            int floors = Mathf.Max(1, Mathf.FloorToInt((size.y + 0.4f) / FloorH));
            float x0 = groundCenter.x, z0 = groundCenter.z, y0 = groundCenter.y;

            // kat silmeleri ve saçak
            for (int f = 1; f <= floors; f++)
            {
                float y = f == floors ? y0 + size.y - 0.1f : y0 + f * FloorH;
                Deco(d, "Silme", new Vector3(x0, y, z0), new Vector3(size.x + 0.24f, f == floors ? 0.26f : 0.16f, size.z + 0.24f), trim, "Silme_" + Key(trim));
            }
            // pencereler ve kapı: dört cephe
            for (int side = 0; side < 4; side++)
            {
                bool alongX = side < 2;
                float len = alongX ? size.x : size.z;
                int n = Mathf.Max(1, Mathf.FloorToInt((len - 1.2f) / 2.4f));
                float start = -(n - 1) * 1.2f;
                for (int f = 0; f < floors; f++)
                {
                    for (int i = 0; i < n; i++)
                    {
                        float a = start + i * 2.4f;
                        bool door = f == 0 && side == doorSide && i == n / 2;
                        float wy = door ? y0 + 1.15f : y0 + f * FloorH + 1.75f;
                        Vector3 pos, sc;
                        float off = 0.04f;
                        switch (side)
                        {
                            case 0: pos = new Vector3(x0 + a, wy, z0 - size.z * 0.5f - off); sc = door ? new Vector3(1.3f, 2.3f, 0.08f) : new Vector3(0.9f, 1.35f, 0.08f); break;
                            case 1: pos = new Vector3(x0 + a, wy, z0 + size.z * 0.5f + off); sc = door ? new Vector3(1.3f, 2.3f, 0.08f) : new Vector3(0.9f, 1.35f, 0.08f); break;
                            case 2: pos = new Vector3(x0 + size.x * 0.5f + off, wy, z0 + a); sc = door ? new Vector3(0.08f, 2.3f, 1.3f) : new Vector3(0.08f, 1.35f, 0.9f); break;
                            default: pos = new Vector3(x0 - size.x * 0.5f - off, wy, z0 + a); sc = door ? new Vector3(0.08f, 2.3f, 1.3f) : new Vector3(0.08f, 1.35f, 0.9f); break;
                        }
                        if (f == 0 && !door && wy < y0 + 1f) continue;
                        Deco(d, door ? "Kapi" : "Pencere", pos, sc, door ? DoorC : WinC, door ? "Kapi_Detay" : "Pencere");
                    }
                }
            }
            // cumba: kapı cephesinde, ikinci katta dışa taşan kapalı balkon
            if (cumba && floors >= 2 && doorSide >= 0)
            {
                float cy = y0 + FloorH + FloorH * 0.5f + 0.1f;
                Vector3 cpos; Vector3 csz;
                switch (doorSide)
                {
                    case 0: cpos = new Vector3(x0, cy, z0 - size.z * 0.5f - 0.38f); csz = new Vector3(2.8f, 2.5f, 0.75f); break;
                    case 1: cpos = new Vector3(x0, cy, z0 + size.z * 0.5f + 0.38f); csz = new Vector3(2.8f, 2.5f, 0.75f); break;
                    case 2: cpos = new Vector3(x0 + size.x * 0.5f + 0.38f, cy, z0); csz = new Vector3(0.75f, 2.5f, 2.8f); break;
                    default: cpos = new Vector3(x0 - size.x * 0.5f - 0.38f, cy, z0); csz = new Vector3(0.75f, 2.5f, 2.8f); break;
                }
                Deco(d, "Cumba", cpos, csz, trim, "Silme_" + Key(trim));
                Deco(d, "Cumba_Pencere", cpos + (doorSide == 0 ? Vector3.back : doorSide == 1 ? Vector3.forward : doorSide == 2 ? Vector3.right : Vector3.left) * 0.4f,
                     doorSide < 2 ? new Vector3(2.2f, 1.2f, 0.05f) : new Vector3(0.05f, 1.2f, 2.2f), WinC, "Pencere");
            }
            // çatı: uzun kenar boyunca beşik çatı
            if (roof)
            {
                float top = y0 + size.y;
                const float pitch = 28f;
                bool ridgeX = size.x >= size.z;
                float half = (ridgeX ? size.z : size.x) * 0.5f + 0.25f;
                float slope = half / Mathf.Cos(pitch * Mathf.Deg2Rad) + 0.1f;
                float rise = half * Mathf.Tan(pitch * Mathf.Deg2Rad);
                float lenR = (ridgeX ? size.x : size.z) + 0.5f;
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 p = ridgeX ? new Vector3(x0, top + rise * 0.5f, z0 + s * half * 0.5f) : new Vector3(x0 + s * half * 0.5f, top + rise * 0.5f, z0);
                    var plane = Deco(d, "Cati", p, ridgeX ? new Vector3(lenR, 0.16f, slope) : new Vector3(slope, 0.16f, lenR), RoofC, "Cati_Kiremit");
                    plane.transform.rotation = ridgeX ? Quaternion.Euler(s < 0 ? -pitch : pitch, 0f, 0f) : Quaternion.Euler(0f, 0f, s < 0 ? pitch : -pitch);
                }
                // alınlıklar (üçgen yerine basamaklı iki kutu)
                for (int e = -1; e <= 1; e += 2)
                {
                    float ex = ridgeX ? x0 + e * size.x * 0.5f : x0, ez = ridgeX ? z0 : z0 + e * size.z * 0.5f;
                    Deco(d, "Alinlik", new Vector3(ex, top + rise * 0.25f, ez), ridgeX ? new Vector3(0.2f, rise * 0.5f, half * 1.4f) : new Vector3(half * 1.4f, rise * 0.5f, 0.2f), wall, "Bina_" + Key(wall));
                    Deco(d, "Alinlik", new Vector3(ex, top + rise * 0.7f, ez), ridgeX ? new Vector3(0.2f, rise * 0.4f, half * 0.6f) : new Vector3(half * 0.6f, rise * 0.4f, 0.2f), wall, "Bina_" + Key(wall));
                }
                Deco(d, "Baca", new Vector3(x0 + (ridgeX ? size.x * 0.25f : half * 0.4f), top + rise + 0.3f, z0 + (ridgeX ? half * 0.35f : size.z * 0.25f)), new Vector3(0.5f, 1.2f, 0.5f), trim, "Silme_" + Key(trim));
            }
            return main;
        }

        static GameObject Deco(Transform parent, string name, Vector3 pos, Vector3 size, Color c, string matKey)
        {
            var go = T.Box(parent, name, pos, size, matKey, c);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.isStatic = true;
            return go;
        }

        static string Key(Color c) => ((int)(c.r * 255)).ToString("X2") + ((int)(c.g * 255)).ToString("X2") + ((int)(c.b * 255)).ToString("X2");
    }
}
