using UnityEngine;

public enum Malzeme { Beton, Metal, Ahsap, Toprak, Cam, Et, Plastik, Karton }

// Mermi isabetinin yüzeye göre hissi: ses (beton/metal/ahşap/toprak/cam/plastik/karton), parçacık (BodycamEfekt), kalıcı delik,
// cam kırığı, fizik itmesi ve fizik nesnesine hasar (kırılabilir eşyalar kırılır). Oyuncu ve bot mermileri ortak kullanır.
public static class Yuzey
{
    /// <summary>Çarpılan yüzeyin malzemesi: FizikNesne ayarı > canlı > ad/malzeme adı > BodycamEfekt.Tur.</summary>
    public static Malzeme Bul(Collider c)
    {
        if (!c) return Malzeme.Beton;
        var f = c.GetComponentInParent<FizikNesne>(); if (f) return f.malzeme;
        if (c.GetComponentInParent<IVurulabilir>() != null) return Malzeme.Et;
        string ad = " " + c.name.ToLowerInvariant(); var r = c.GetComponent<Renderer>();
        if (r && r.sharedMaterial) ad += " " + r.sharedMaterial.name.ToLowerInvariant();
        // Prolog köyü: kerpiç/sıva/arazi/kum torbası → toz (toprak); taş duvar → beton; paslı demir, araç → metal; eski ahşap → ahşap
        if (Icerir(ad, "pasli", "demir", "arac", "suv", "bearcat", "konvoy", "enkaz", "rim", "jant", "tank", "varil")) return Malzeme.Metal;
        if (Icerir(ad, "eskiahsap", "ahsap", "kapi", "kiris", "lento", "tezgah", "sandik", "crate")) return Malzeme.Ahsap;
        if (Icerir(ad, "kerpic", "siva", "arazi", "patika", "kumtorbasi", "cuval", "kubbe", "tepe", "clay", "plaster", "adobe")) return Malzeme.Toprak;
        if (Icerir(ad, "tasduvar", "taş", "stone", "rock", "boulder")) return Malzeme.Beton;
        if (Icerir(ad, "camur", "mud", "dirt", "toprak", "sand", "grass", "cimen")) return Malzeme.Toprak;
        if (Icerir(ad, "glass", "window", "pencere", " cam", "_cam", "cam_", "bottle", "sise", "şişe", "mirror", "ayna", "vitrin")) return Malzeme.Cam;
        if (Icerir(ad, "plastic", "plastik", "bucket", "kova", "trash", "cop_", "bidon", "cone", "koni")) return Malzeme.Plastik;
        if (Icerir(ad, "cardboard", "karton", "koli", "carton")) return Malzeme.Karton;
        if (Icerir(ad, "ahsap", "ahşap", "parke", "parquet", "floorboard", "laminat", "tahta")) return Malzeme.Ahsap;
        switch (BodycamEfekt.Tur(c)) { case 1: return Malzeme.Metal; case 2: return Malzeme.Ahsap; case 3: return Malzeme.Toprak; default: return Malzeme.Beton; }
    }

    public static bool Icerir(string s, params string[] k) { foreach (var x in k) if (s.Contains(x)) return true; return false; }

    public static string SesOneki(Malzeme m) => m switch
    {
        Malzeme.Metal => "metal", Malzeme.Ahsap => "ahsap", Malzeme.Toprak => "toprak", Malzeme.Cam => "cam",
        Malzeme.Et => "et", Malzeme.Plastik => "carp_plastik", Malzeme.Karton => "carp_karton", _ => "beton",
    };

    /// <summary>Canlı olmayan yüzeye mermi isabeti. itme: dürtü (N·s). oyuncu: oyuncunun mermisi mi (fizik nesnesi gürültüsü botlara gider).</summary>
    public static void Isabet(RaycastHit h, Vector3 yon, float itme, bool oyuncu, Material yedekIz = null)
    {
        if (!Application.isPlaying || !h.collider || h.collider.GetComponentInParent<Supheli>()) return;
        var m = Bul(h.collider);
        var ef = BodycamEfekt.Ornek;
        // görsel
        if (m == Malzeme.Cam) CamKirigi(h.point, h.normal, yon, Random.Range(5, 9), MalzemeAl(h.collider));
        else if (ef) { if (m == Malzeme.Plastik || m == Malzeme.Karton) ef.Vurus(h.point, h.normal); else ef.Vurus(h.point, h.normal, h.collider); }
        // sıva/ahşap: belirgin toz bulutu ve uçuşan parçalar; kapalı mekânda birkaç atıştan sonra oda tozla dolar
        if (ef && (m == Malzeme.Beton || m == Malzeme.Ahsap || m == Malzeme.Karton)) ef.Vurus(h.point, h.normal);
        if (m != Malzeme.Metal && m != Malzeme.Cam) TozBirak(h.point + h.normal * 0.45f);
        if (ef && ef.delik) ef.Delik(h);
        else if (yedekIz)
        {
            var iz = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.Destroy(iz.GetComponent<Collider>());
            iz.transform.position = h.point + h.normal * 0.002f; iz.transform.rotation = Quaternion.LookRotation(-h.normal);
            iz.transform.localScale = Vector3.one * 0.03f; iz.GetComponent<Renderer>().sharedMaterial = yedekIz; iz.transform.SetParent(h.collider.transform, true);
        }
        // ses: yakın isabet tok ve net, uzaktaki boğuk (havuz duvar arkasını boğar)
        var c = VurusSes.Rastgele(SesOneki(m));
        if (c) VurusSes.Havuz3B(c, h.point, m == Malzeme.Cam ? 0.8f : 0.9f, Random.Range(0.9f, 1.1f), 1.2f, 32f);
        if (m == Malzeme.Metal && OyunSes.Ornek && OyunSes.Ornek.sekme != null && OyunSes.Ornek.sekme.Length > 0 && Random.value < 0.35f)   // metalde ara sıra sekme çınlaması
            VurusSes.Havuz3B(OyunSes.Ornek.sekme[Random.Range(0, OyunSes.Ornek.sekme.Length)], h.point, 0.35f, Random.Range(1.3f, 1.6f), 1.2f, 25f);
        // fizik: fizik nesnesi hasar alır / kırılır; diğer rijit gövdeler itilir
        var f = h.collider.GetComponentInParent<FizikNesne>();
        if (f) f.MermiIsabet(h, yon, itme, oyuncu);
        else if (h.rigidbody && !h.rigidbody.isKinematic) h.rigidbody.AddForceAtPosition(yon * itme, h.point, ForceMode.Impulse);
    }

    static readonly System.Collections.Generic.Queue<float> tozlar = new System.Collections.Generic.Queue<float>();
    static int tozSayac;
    /// <summary>Asılı kalan toz: kapalı mekânda her ikinci isabette büyük, yavaş, uzun ömürlü bulut (en çok 14 aynı anda; gece görüşünde görünür).</summary>
    static void TozBirak(Vector3 p)
    {
        var ef = BodycamEfekt.Ornek; if (!ef || OyunSes.Kapalilik < 0.4f) return;
        while (tozlar.Count > 0 && Time.time - tozlar.Peek() > 13f) tozlar.Dequeue();
        if (tozlar.Count >= 14 || (++tozSayac & 1) == 1) return;
        ef.SisBulutu(p + Random.insideUnitSphere * 0.3f, Random.Range(9f, 13f));
        tozlar.Enqueue(Time.time);
    }

    static Material MalzemeAl(Collider c) { var r = c.GetComponentInParent<Renderer>(); return r ? r.sharedMaterial : null; }

    /// <summary>Cam parçaları: ince, dönerek düşen kırıklar (kaynağın malzemesiyle).</summary>
    public static void CamKirigi(Vector3 p, Vector3 n, Vector3 yon, int adet, Material mat, float boy = 0.03f)
    {
        if (!Application.isPlaying) return;
        for (int i = 0; i < adet; i++)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = "CamKirigi";
            g.transform.position = p + Random.insideUnitSphere * boy; g.transform.rotation = Random.rotation;
            g.transform.localScale = new Vector3(Random.Range(0.4f, 1f), Random.Range(0.4f, 1f), 0.06f) * boy * Random.Range(0.6f, 1.6f);
            var r = g.GetComponent<Renderer>(); if (mat) r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var rb = g.AddComponent<Rigidbody>(); rb.mass = 0.02f; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            rb.linearVelocity = (yon * 0.6f + n * 0.5f + Random.insideUnitSphere * 0.7f).normalized * Random.Range(1f, 3.5f);
            rb.angularVelocity = Random.insideUnitSphere * 20f;
            Object.Destroy(g, Random.Range(4f, 7f));
        }
    }
}
