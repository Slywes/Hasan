using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// "Gerçek beden": aşağı bakınca polisin kendi bacakları ve ayakları görünür; hıza göre bekleme ↔ yürüme (UAL, humanoid).
// Üst gövde (göğüs kamerasının olduğu yer) küçültülerek gizlenir; yalnız kalça ve bacaklar kalır.
public class PolisGovde : MonoBehaviour
{
    public AnimationClip bekleme, yuru;
    public BodycamKontrol kontrol;
    public Vector3 kayma = new Vector3(-0.02f, 0f, -0.07f);     // kamera göğsün önünde; beden biraz geride
    PlayableGraph graf; AnimationMixerPlayable mix; AnimationClipPlayable cYuru; bool kurulu;
    Transform ust; float wYuru;

    void Kur()
    {
        if (kurulu) return; kurulu = true;
        var an = GetComponent<Animator>();
        graf = PlayableGraph.Create("PolisGovde"); graf.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        var o = AnimationPlayableOutput.Create(graf, "cikis", an);
        mix = AnimationMixerPlayable.Create(graf, 2);
        var cB = AnimationClipPlayable.Create(graf, bekleme); cYuru = AnimationClipPlayable.Create(graf, yuru);
        cB.SetApplyFootIK(true); cYuru.SetApplyFootIK(true);
        graf.Connect(cB, 0, mix, 0); graf.Connect(cYuru, 0, mix, 1);
        o.SetSourcePlayable(mix); graf.Play();
        foreach (var t in GetComponentsInChildren<Transform>()) if (t.name == "Bip01 Spine2") ust = t;
    }

    void Update() { if (Application.isPlaying && kontrol) Adim(Time.deltaTime, kontrol.Hareket * kontrol.yuruyus); }

    public void Adim(float dt, float hiz)
    {
        Kur();
        var k = kontrol.transform;
        transform.SetPositionAndRotation(k.position + k.rotation * kayma, k.rotation);
        wYuru = Mathf.MoveTowards(wYuru, Mathf.Clamp01(hiz / 1.2f), dt * 3f);
        mix.SetInputWeight(0, 1 - wYuru); mix.SetInputWeight(1, wYuru);
        cYuru.SetSpeed(Mathf.Lerp(0.6f, 1.35f, Mathf.Clamp01(hiz / 1.8f)));
        graf.Evaluate(dt);
        if (ust) ust.localScale = Vector3.one * 0.001f;
    }

    void OnDestroy() { if (kurulu) graf.Destroy(); }
}
