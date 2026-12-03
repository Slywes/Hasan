using UnityEngine;

// Kızılötesi dost tanıma: ekip arkadaşının kaskında ve iki omzunda kare IR yamalar. Yalnız gece görüşü gözdeyken parlak görünür
// (yanıp sönmez). İstenirse kask yaması yavaşça çakabilir (yanipSon).
public class IRStrobe : MonoBehaviour
{
    public Asker asker;
    public bool yanipSon;                          // varsayılan kapalı: yamalar sürekli
    public float aralik = 2.5f, cakma = 0.12f;
    Transform kok, kask, solOmuz, sagOmuz; Transform[] yama; Animator an; float faz;

    void Start() { Kur(); faz = Random.value * aralik; }

    public void Kur()
    {
        if (yama != null) return;
        an = GetComponentInChildren<Animator>();
        if (an && an.isHuman)
        {
            kask = an.GetBoneTransform(HumanBodyBones.Head);
            solOmuz = an.GetBoneTransform(HumanBodyBones.LeftUpperArm); sagOmuz = an.GetBoneTransform(HumanBodyBones.RightUpperArm);
        }
        if (!kask && asker) kask = asker.Kafa;
        kok = new GameObject("IRYamalar").transform; kok.SetParent(transform, false);
        yama = new Transform[3];
        for (int i = 0; i < 3; i++)
        {
            var k = GameObject.CreatePrimitive(PrimitiveType.Cube); k.name = "IRYama" + i;
            if (Application.isPlaying) Destroy(k.GetComponent<Collider>()); else DestroyImmediate(k.GetComponent<Collider>());
            k.transform.SetParent(kok, false); k.transform.localScale = i == 0 ? new Vector3(0.045f, 0.006f, 0.045f) : new Vector3(0.006f, 0.05f, 0.05f);
            var r = k.GetComponent<Renderer>(); r.sharedMaterial = GeceGorus.NoktaMalzeme; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            yama[i] = k.transform;
        }
        Goster(false);
    }

    void Goster(bool g) { if (kok.gameObject.activeSelf != g) kok.gameObject.SetActive(g); }

    void Yerlestir()
    {
        var t = transform;
        Vector3 bas = kask ? kask.position : t.position + Vector3.up * 1.6f;
        yama[0].SetPositionAndRotation(bas + t.up * 0.13f - t.forward * 0.03f, Quaternion.LookRotation(t.forward, t.up) * Quaternion.Euler(-20f, 0, 0));   // kask üstü
        Vector3 sol = solOmuz ? solOmuz.position : t.position + Vector3.up * 1.38f - t.right * 0.2f;
        Vector3 sag = sagOmuz ? sagOmuz.position : t.position + Vector3.up * 1.38f + t.right * 0.2f;
        yama[1].SetPositionAndRotation(sol - t.right * 0.07f - t.up * 0.06f, Quaternion.LookRotation(t.forward, t.up));   // sol omuz dışı
        yama[2].SetPositionAndRotation(sag + t.right * 0.07f - t.up * 0.06f, Quaternion.LookRotation(t.forward, t.up));   // sağ omuz dışı
    }

    void LateUpdate()
    {
        if (yama == null) return;
        bool g = GeceGorus.Gorunur && !(asker && asker.Olu);
        Goster(g);
        if (!g) return;
        Yerlestir();
        if (yanipSon) yama[0].gameObject.SetActive(Mathf.Repeat(Time.time + faz, aralik) > cakma);
    }

    /// <summary>Editör vitrini: yamaları göster/gizle.</summary>
    public void Zorla(bool g) { Kur(); Goster(g); if (g) Yerlestir(); }
}
