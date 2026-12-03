using UnityEngine;
using UnityEngine.InputSystem;

// Eşya taşıma (oyuncu): F ile bakılan küçük fizik nesnesini eline alır (kameranın önünde yayla tutulur),
// sol tıkla fırlatır, F ile bırakır. Tutarken silah ateşlenmez. Fırlatılan eşya çarptığını sersemletir, sesi düşmanı meraklandırır.
// Ayrıca oyuncunun takılı bileşenlerini kurar (OyuncuYara) ve sahnedeki serbest eşyaları FizikNesne yapar.
public class Tasima : MonoBehaviour
{
    public static Tasima Ornek;
    public FizikNesne Tutulan { get; private set; }
    public static bool Tasiyor => Ornek && Ornek.Tutulan;
    /// <summary>Bu karede F tuşu taşımada kullanıldı (Etkilesim aynı basışı ikinci kez işlemesin).</summary>
    public static bool FMesgul => Ornek && (Ornek.Tutulan || Ornek.fKare >= Time.frameCount - 1);

    int fKare = -10; float eskiSurtunme, eskiAciSurtunme; bool eskiYercekimi;
    Collider[] oyuncuCarpistiricilar;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Kur()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= Yuklendi;   // alan yeniden yüklenmese de tek abonelik
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += Yuklendi; SahneKur();
    }
    static void Yuklendi(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m) => SahneKur();

    static void SahneKur()
    {
        var can = Object.FindFirstObjectByType<OyuncuCan>();
        if (can)
        {
            if (!can.GetComponent<Tasima>()) can.gameObject.AddComponent<Tasima>();
            if (!can.GetComponent<OyuncuYara>()) can.gameObject.AddComponent<OyuncuYara>();
        }
        FizikNesne.SahneyiTara();
    }

    void Awake() { Ornek = this; oyuncuCarpistiricilar = GetComponentsInChildren<Collider>(); }

    public void Al(FizikNesne f)
    {
        if (!f || !f.Govde || Tutulan) return;
        Tutulan = f; fKare = Time.frameCount; var rb = f.Govde;
        eskiSurtunme = rb.linearDamping; eskiAciSurtunme = rb.angularDamping; eskiYercekimi = rb.useGravity;
        rb.useGravity = false; rb.linearDamping = 8f; rb.angularDamping = 6f;
        foreach (var c in oyuncuCarpistiricilar) foreach (var fc in f.GetComponentsInChildren<Collider>()) if (c && fc) Physics.IgnoreCollision(c, fc, true);
        f.OyuncuDokundu();
        if (OyunSes.Ornek) VurusSes.Havuz3B(VurusSes.Rastgele("carp_karton"), f.Merkez, 0.25f, 1.3f, 1f, 8f);
    }

    /// <summary>Bırak (fırlat: kameranın baktığı yöne hızla).</summary>
    public void Birak(bool firlat)
    {
        var f = Tutulan; if (!f) return;
        Tutulan = null; fKare = Time.frameCount;
        var rb = f.Govde; if (!rb) return;
        rb.useGravity = eskiYercekimi; rb.linearDamping = eskiSurtunme; rb.angularDamping = eskiAciSurtunme;
        var kam = Camera.main;
        if (firlat && kam)
        {
            float hiz = Mathf.Lerp(13f, 5f, Mathf.InverseLerp(1f, 15f, rb.mass));
            var cc = GetComponent<CharacterController>();
            rb.linearVelocity = (kam.transform.forward + Vector3.up * 0.08f).normalized * hiz + (cc ? cc.velocity : Vector3.zero);
            rb.angularVelocity = Random.insideUnitSphere * 6f;
            var oh = GetComponent<OyuncuHedef>(); f.Firlat(oh ? oh.takim : 0, Istatistik.OyuncuAdi);
            var k = GetComponent<BodycamKontrol>(); if (k) k.Sars(1.2f);
            if (OyunSes.Ornek) OyunSes.Ornek.Cal(OyunSes.Ornek.bicakSavur, 0.35f);
        }
        f.OyuncuDokundu();
        StartCoroutine(CarpismaAc(f));
    }

    System.Collections.IEnumerator CarpismaAc(FizikNesne f)
    {
        yield return new WaitForSeconds(0.35f);   // fırlatırken oyuncunun kapsülüne takılmasın
        if (!f) yield break;
        foreach (var c in oyuncuCarpistiricilar) foreach (var fc in f.GetComponentsInChildren<Collider>()) if (c && fc) Physics.IgnoreCollision(c, fc, false);
    }

    void Update()
    {
        var oh = GetComponent<OyuncuHedef>();
        if (Tutulan && ((oh && oh.Olu) || !Tutulan.Govde)) { Birak(false); return; }
        if (!Tutulan || OyunMenu.Acik) return;
        var k = Keyboard.current; var m = Mouse.current;
        if (fKare == Time.frameCount) return;   // aynı basışta alıp bırakma
        if (k != null && k.fKey.wasPressedThisFrame) { Birak(false); return; }
        if (m != null && m.leftButton.wasPressedThisFrame) { Birak(true); return; }
        // çok uzağa takıldıysa (kapıya, masaya sıkıştı) bırak
        var kam = Camera.main; if (kam && Vector3.Distance(Tutulan.Merkez, TutmaNoktasi(kam)) > 1.6f) Birak(false);
    }

    Vector3 TutmaNoktasi(Camera kam) => kam.transform.position + kam.transform.forward * 0.85f - kam.transform.up * 0.18f + kam.transform.right * 0.12f;

    void FixedUpdate()
    {
        if (!Tutulan) return;
        var kam = Camera.main; var rb = Tutulan.Govde; if (!kam || !rb) return;
        var hedef = TutmaNoktasi(kam);
        var hiz = (hedef - Tutulan.Merkez) / Time.fixedDeltaTime * 0.35f;
        rb.linearVelocity = Vector3.ClampMagnitude(hiz, 10f);
        // eşya kameraya bakan yönde hafifçe döner
        var fark = Quaternion.LookRotation(Vector3.ProjectOnPlane(kam.transform.forward, Vector3.up).normalized + Vector3.up * 0.001f) * Quaternion.Inverse(rb.rotation);
        fark.ToAngleAxis(out float aci, out var eksen); if (aci > 180f) aci -= 360f;
        if (Mathf.Abs(aci) > 1f && !float.IsNaN(eksen.x)) rb.angularVelocity = Vector3.ClampMagnitude(eksen * aci * Mathf.Deg2Rad * 4f, 6f);
    }

    GUIStyle stil;
    void OnGUI()
    {
        if (!Tutulan || OyunMenu.Acik) return;
        float w = Screen.width, h = Screen.height;
        stil ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(h / 52f), fontStyle = FontStyle.Bold };
        stil.normal.textColor = new Color(0.95f, 0.95f, 0.92f);
        var r = new Rect(w * 0.33f, h * 0.66f, w * 0.34f, h * 0.04f);
        GUI.color = new Color(0, 0, 0, 0.4f); GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white;
        GUI.Label(r, $"{Tutulan.ad}   [Sol tık] Fırlat   [F] Bırak", stil);
    }
}
