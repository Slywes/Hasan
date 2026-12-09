using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// Oyuncunun kendi gövdesi (tam vücut farkındalığı): aşağı bakınca kendi takımının asker modelinin bacakları, kalçası ve teçhizatı görünür.
//  • hıza göre bekle ↔ yürü ↔ koş; çömelince çömelme pozları; yana/geri yürürken bacaklar hareket yönüne döner, gövde önde kalır
//  • Q/E eğilmesinde gövde de yana yatar
//  • baş ve kollar gizli (kollar görüş modelinde); tam gövdenin gölgesi ayrı bir "yalnız gölge" kopyasından düşer (baş dahil)
//  • iki gövde kurulur (Özel Harekât, Silahlı Grup); oyuncunun takımına uyan görünür
public class PolisGovde : MonoBehaviour
{
    public AnimationClip bekleme, yuru, kos, comelBekle, comelYuru;
    public BodycamKontrol kontrol;
    public int takim = -1;                                        // -1: her zaman
    public Vector3 kayma = new Vector3(-0.02f, 0f, -0.14f);      // kamera göğsün önünde; beden biraz geride
    public Transform golge;                                       // aynı modelin yalnız-gölge kopyası
    PlayableGraph graf; AnimationMixerPlayable mix; AnimationClipPlayable[] c = new AnimationClipPlayable[5]; bool kurulu;
    public bool gogusGizle;
    Transform kalca, omurga, gogus, bas, kolS, kolG; Transform[] kemik, golgeKemik;
    Renderer[] gorunum, golgeR;
    float wYuru, wKos, wComel, yonAci, yatma; bool gorunur = true;
    Vector3 oncekiPos;

    void Kur()
    {
        if (kurulu) return; kurulu = true;
        var an = GetComponent<Animator>();
        graf = PlayableGraph.Create("OyuncuGovde"); graf.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        var o = AnimationPlayableOutput.Create(graf, "cikis", an);
        mix = AnimationMixerPlayable.Create(graf, 5);
        var klipler = new[] { bekleme, yuru, kos ? kos : yuru, comelBekle ? comelBekle : bekleme, comelYuru ? comelYuru : yuru };
        for (int i = 0; i < 5; i++) { c[i] = AnimationClipPlayable.Create(graf, klipler[i]); c[i].SetApplyFootIK(true); graf.Connect(c[i], 0, mix, i); }
        o.SetSourcePlayable(mix); graf.Play();
        kalca = an.GetBoneTransform(HumanBodyBones.Hips); omurga = an.GetBoneTransform(HumanBodyBones.Spine);
        gogus = an.GetBoneTransform(HumanBodyBones.UpperChest) ?? an.GetBoneTransform(HumanBodyBones.Chest);
        bas = an.GetBoneTransform(HumanBodyBones.Head); kolS = an.GetBoneTransform(HumanBodyBones.LeftUpperArm); kolG = an.GetBoneTransform(HumanBodyBones.RightUpperArm);
        gorunum = GetComponentsInChildren<Renderer>(true);
        if (golge)
        {
            kemik = GetComponentsInChildren<Transform>(true); golgeKemik = golge.GetComponentsInChildren<Transform>(true);
            if (kemik.Length != golgeKemik.Length) { golgeKemik = null; Debug.LogWarning("Gövde gölgesi kemikleri eşleşmedi"); }
            golgeR = golge.GetComponentsInChildren<Renderer>(true);
        }
        oncekiPos = kontrol ? kontrol.transform.position : transform.position;
    }

    void Update()
    {
        if (!Application.isPlaying || !kontrol) return;
        var o = OyuncuHedef.Ornek;
        bool gor = (takim < 0 || (o && o.takim == takim)) && !(o && o.Olu);
        if (gor != gorunur || !kurulu) { Kur(); gorunur = gor; foreach (var r in gorunum) if (r) r.enabled = gor; if (golgeR != null) foreach (var r in golgeR) if (r) r.enabled = gor; }
        if (!gor) return;
        float dt = Mathf.Max(Time.deltaTime, 1e-4f);
        var k = kontrol.transform;
        var hizV = (k.position - oncekiPos) / dt; hizV.y = 0; oncekiPos = k.position;
        Adim(dt, hizV);
    }

    /// <summary>Senaryo kaydı (SekansKayit) için: ileri doğru verilen hızla.</summary>
    public void Adim(float dt, float hiz) => Adim(dt, kontrol.transform.forward * hiz);

    public void Adim(float dt, Vector3 hizDunya)
    {
        Kur();
        var k = kontrol.transform;
        transform.SetPositionAndRotation(k.position + k.rotation * kayma, k.rotation);
        float hiz = hizDunya.magnitude;
        var yerel = k.InverseTransformDirection(hizDunya);
        bool geri = yerel.z < -0.3f && hiz > 0.4f;
        // bacakların yönü: hareket yönü (geri giderken ters), ±70°
        float hedefAci = hiz > 0.4f ? Mathf.Clamp(Mathf.Atan2(yerel.x, geri ? -yerel.z : yerel.z) * Mathf.Rad2Deg, -70f, 70f) : 0f;
        yonAci = Mathf.LerpAngle(yonAci, hedefAci, 1f - Mathf.Exp(-dt * 8f));
        wComel = Mathf.MoveTowards(wComel, kontrol.ComelOran > 0.5f ? 1f : 0f, dt * 4f);
        wYuru = Mathf.MoveTowards(wYuru, Mathf.Clamp01(hiz / 1.3f), dt * 4f);
        wKos = Mathf.MoveTowards(wKos, Mathf.Clamp01((hiz - kontrol.yuruyus) / (kontrol.kosu - kontrol.yuruyus)), dt * 3f);
        float ayakta = 1f - wComel;
        float wBek = (1 - wYuru), wY = wYuru * (1 - wKos), wK = wYuru * wKos;
        mix.SetInputWeight(0, wBek * ayakta); mix.SetInputWeight(1, wY * ayakta); mix.SetInputWeight(2, wK * ayakta);
        mix.SetInputWeight(3, (1 - wYuru) * wComel); mix.SetInputWeight(4, wYuru * wComel);
        float yon = geri ? -1f : 1f;
        c[1].SetSpeed(yon * Mathf.Clamp(hiz / 1.45f, 0.6f, 1.6f)); c[2].SetSpeed(yon * Mathf.Clamp(hiz / 3.6f, 0.8f, 1.3f)); c[4].SetSpeed(yon * Mathf.Clamp(hiz / 1.1f, 0.6f, 1.5f));
        graf.Evaluate(dt);
        // kalça hareket yönüne, gövde öne (karşı dönüş); eğilmede gövde yana yatar
        yatma = Mathf.Lerp(yatma, kontrol.Yatma, 1f - Mathf.Exp(-dt * 10f));
        if (kalca) kalca.rotation = Quaternion.AngleAxis(yonAci, Vector3.up) * kalca.rotation;
        if (omurga) omurga.rotation = Quaternion.AngleAxis(-yonAci * 0.6f, Vector3.up) * Quaternion.AngleAxis(-yatma * 9f, k.forward) * omurga.rotation;
        if (gogus) gogus.rotation = Quaternion.AngleAxis(-yonAci * 0.4f, Vector3.up) * Quaternion.AngleAxis(-yatma * 6f, k.forward) * gogus.rotation;
        // gölge kopyası: aynı poz (ölçek hariç), baş ve kollar görünür
        if (golge && golgeKemik != null)
        {
            golge.SetPositionAndRotation(transform.position, transform.rotation);
            for (int i = 1; i < kemik.Length; i++) { golgeKemik[i].localPosition = kemik[i].localPosition; golgeKemik[i].localRotation = kemik[i].localRotation; }
        }
        // görünen gövde: baş ve kollar gizli (kollar görüş modelinde; baş kameranın hemen arkasında)
        if (bas) bas.localScale = Vector3.one * 0.001f;
        if (kolS) kolS.localScale = Vector3.one * 0.001f;
        if (kolG) kolG.localScale = Vector3.one * 0.001f;
        // göğüs kamerası yeleğin içinde kalır: zırhlı modellerde göğüs (yelek cepleri, şarjörler) de gizlenir, aşağı bakınca bel ve bacaklar görünür
        if (gogusGizle && gogus) gogus.localScale = Vector3.one * 0.001f;
    }

    void OnDestroy() { if (kurulu) graf.Destroy(); }
}
