using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

// Sahnedeki küçük eşyaları (sandalye, şişe, kutu, kova, koli, tabure, varil ...) fiziksel yapar:
// Rigidbody + FizikNesne (kütle önayarı, malzeme sesi, cam/şişe kırılabilir), dışbükey çarpıştırıcı, statik bayrağı kalkar.
// Büyük/statik yapılara (duvar, zemin, kapı, merdiven, araç ...) dokunmaz. Orta/ağır eşyaya NavMeshObstacle (yalnız dururken oyar):
// pişmiş NavMesh bozulmaz, botlar eşyanın etrafından dolaşır.
// Kullanım (editör kodundan):  FizikKur.FizikselYap(haritaKoku);   menü: Saha Kaydı/Fizik/Seçiliyi fiziksel yap
public static class FizikKur
{
    static readonly string[] HAFIF = { "bottle", "sise", "şişe", "can_", "teneke", "cup", "bardak", "mug", "kupa", "book", "kitap", "phone", "telefon", "box_s", "small", "kucuk",
                                       "plate", "tabak", "jar", "kavanoz", "vase", "vazo", "lamp", "lamba", "keyboard", "klavye", "monitor", "radio", "radyo", "shoe", "ayakkabi", "pot", "tencere", "pan_", "tava", "brick", "tugla", "cone", "koni", "helmet", "kask" };
    static readonly string[] ORTA = { "chair", "sandalye", "stool", "tabure", "bucket", "kova", "box", "kutu", "koli", "carton", "karton", "crate", "kasa", "sandik", "basket", "sepet", "bin", "cop", "trash",
                                      "bag", "canta", "torba", "tire", "lastik", "jerrycan", "bidon", "extinguisher", "yangin", "suitcase", "bavul", "toolbox", "alet", "pallet", "palet", "bench", "bank" };
    static readonly string[] AGIR = { "barrel", "varil", "table", "masa", "desk", "cabinet", "dolap", "shelf", "raf", "sofa", "kanepe", "couch", "fridge", "buzdolabi", "drum", "spool", "makara", "generator", "jenerator" };
    static readonly string[] YASAK = { "wall", "duvar", "floor", "zemin", "ground", "ceiling", "tavan", "door", "kapi", "kapı", "stair", "merdiven", "roof", "cati", "çatı", "window_frame", "column", "kolon", "pillar",
                                       "building", "bina", "terrain", "road", "yol", "track", "rail", "ray_", "platform", "peron", "container", "konteyner", "train", "tren", "vagon", "car_", "araba", "truck", "kamyon",
                                       "fence", "cit", "çit", "sign", "tabela", "pole", "direk", "lamp_post", "nav", "kurtarma", "bolge", "spawn", "dogma" };

    [MenuItem("Saha Kaydı/Fizik/Seçiliyi fiziksel yap")]
    static void Menu() { foreach (var g in Selection.gameObjects) FizikselYap(g); }

    /// <summary>kok altındaki küçük eşyaları dinamik yapar. Dönüş: fiziksel yapılan eşya sayısı.</summary>
    public static int FizikselYap(GameObject kok)
    {
        if (!kok) return 0;
        var secilen = new List<Transform>();
        foreach (var t in kok.GetComponentsInChildren<Transform>(true))
        {
            if (secilen.Any(s => t.IsChildOf(s))) continue;           // üst nesnesi zaten seçildi
            if (Uygun(t, out var agirlik, out var malzeme)) { secilen.Add(t); Uygula(t.gameObject, agirlik, malzeme); }
        }
        if (secilen.Count > 0 && kok.scene.IsValid()) EditorSceneManager.MarkSceneDirty(kok.scene);
        Debug.Log($"FIZIK {kok.name}: {secilen.Count} eşya fiziksel yapıldı" + (secilen.Count > 0 ? " — " + string.Join(", ", secilen.Take(40).Select(s => s.name)) : ""));
        return secilen.Count;
    }

    static Bounds Sinir(Transform t, out bool var)
    {
        var rs = t.GetComponentsInChildren<Renderer>(true); var = rs.Length > 0;
        if (!var) return default; var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
    }

    static bool Uygun(Transform t, out FizikNesne.Agirlik agirlik, out Malzeme malzeme)
    {
        agirlik = FizikNesne.Agirlik.Hafif; malzeme = Malzeme.Ahsap;
        var g = t.gameObject;
        if (g.GetComponentInParent<Rigidbody>() || g.GetComponentInParent<FizikNesne>() || g.GetComponentInChildren<Rigidbody>(true)) return false;
        if (g.GetComponentInParent<IVurulabilir>() != null || g.GetComponentInParent<Kapi>() || g.GetComponentInParent<Animator>() || (g.GetComponent<Light>() && !g.GetComponent<Renderer>())) return false;
        if (g.GetComponentInChildren<Terrain>(true) || g.GetComponentInParent<Camera>() || g.GetComponentInParent<IEtkilesim>() != null) return false;
        var b = Sinir(t, out bool var); if (!var) return false;
        string ad = (" " + t.name + " " + MalzemeAdi(t)).ToLowerInvariant();
        if (Yuzey.Icerir(ad, YASAK)) return false;
        float enBuyuk = Mathf.Max(b.size.x, b.size.y, b.size.z), hacim = b.size.x * b.size.y * b.size.z;
        bool hafif = Yuzey.Icerir(ad, HAFIF), orta = Yuzey.Icerir(ad, ORTA), agir = Yuzey.Icerir(ad, AGIR);
        if (hafif || orta || agir)
        {
            if (enBuyuk > 2.4f) return false;                          // adı tutsa da büyük yapı (ör. "box" adlı oda)
            agirlik = agir ? FizikNesne.Agirlik.Agir : (orta ? FizikNesne.Agirlik.Orta : FizikNesne.Agirlik.Hafif);
            if (!agir && hacim < 0.02f) agirlik = FizikNesne.Agirlik.Hafif;
        }
        else
        {   // adsız küçük parça: yalnız gerçekten küçükse ve tek başına bir eşyaysa (alt nesnesiz ya da az alt nesneli)
            if (enBuyuk > 0.7f || hacim > 0.12f || enBuyuk < 0.05f || t.childCount > 6) return false;
            if (t.parent == null) return false;
            agirlik = hacim < 0.02f ? FizikNesne.Agirlik.Hafif : FizikNesne.Agirlik.Orta;
        }
        // malzeme
        if (Yuzey.Icerir(ad, "glass", "bottle", "sise", "şişe", "jar", "kavanoz", "vase", "vazo", "cup", "bardak", " cam", "_cam", "window")) malzeme = Malzeme.Cam;
        else if (Yuzey.Icerir(ad, "metal", "barrel", "varil", "can_", "teneke", "extinguisher", "yangin", "toolbox", "steel", "iron", "pot", "tencere", "pan_", "tava", "drum", "helmet", "kask", "jerrycan", "bidon_metal")) malzeme = Malzeme.Metal;
        else if (Yuzey.Icerir(ad, "plastic", "plastik", "bucket", "kova", "bin", "cop", "trash", "cone", "koni", "bidon", "keyboard", "klavye", "monitor", "phone", "telefon")) malzeme = Malzeme.Plastik;
        else if (Yuzey.Icerir(ad, "cardboard", "karton", "koli", "carton", "box", "kutu", "book", "kitap", "bag", "canta", "torba")) malzeme = Malzeme.Karton;
        else if (Yuzey.Icerir(ad, "brick", "tugla", "stone", "concrete", "beton")) malzeme = Malzeme.Beton;
        return true;
    }

    static string MalzemeAdi(Transform t) { var r = t.GetComponentInChildren<Renderer>(true); return r && r.sharedMaterial ? r.sharedMaterial.name : ""; }

    static void Uygula(GameObject g, FizikNesne.Agirlik agirlik, Malzeme malzeme)
    {
        Undo.RegisterFullObjectHierarchyUndo(g, "Fiziksel yap");
        foreach (var t in g.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);   // statik toplu çizim eşyayı dondurmasın
        var b = Sinir(g.transform, out _);
        // çarpıştırıcı: varsa dışbükey yap, yoksa sınır kutusu
        var mcs = g.GetComponentsInChildren<MeshCollider>(true);
        foreach (var mc in mcs) mc.convex = true;
        if (!g.GetComponentInChildren<Collider>(true))
        {
            var bc = Undo.AddComponent<BoxCollider>(g);
            bc.center = g.transform.InverseTransformPoint(b.center);
            var s = g.transform.InverseTransformVector(b.size); bc.size = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
        }
        var rb = Undo.AddComponent<Rigidbody>(g);
        float hacim = b.size.x * b.size.y * b.size.z;
        rb.mass = agirlik switch { FizikNesne.Agirlik.Hafif => Mathf.Clamp(hacim * 400f, 0.2f, 3f), FizikNesne.Agirlik.Orta => Mathf.Clamp(hacim * 120f, 3f, 14f), _ => Mathf.Clamp(hacim * 150f, 20f, 120f) };
        rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        rb.linearDamping = 0.05f; rb.angularDamping = 0.2f;
        var f = Undo.AddComponent<FizikNesne>(g);
        f.agirlik = agirlik; f.malzeme = malzeme; f.kirilabilir = malzeme == Malzeme.Cam; f.tasinabilir = rb.mass <= 15f;
        f.dayanim = malzeme == Malzeme.Cam ? 10f : (agirlik == FizikNesne.Agirlik.Agir ? 400f : 60f);
        if (agirlik != FizikNesne.Agirlik.Hafif && !g.GetComponent<NavMeshObstacle>())
        {
            var o = Undo.AddComponent<NavMeshObstacle>(g); o.shape = NavMeshObstacleShape.Box;
            o.center = g.transform.InverseTransformPoint(b.center);
            var s = g.transform.InverseTransformVector(b.size); o.size = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
            o.carving = true; o.carveOnlyStationary = true;
        }
        g.transform.position += Vector3.up * 0.005f;   // zemine gömülü başlamasın
    }
}
