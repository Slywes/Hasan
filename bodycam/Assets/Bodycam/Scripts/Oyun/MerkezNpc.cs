using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

/// <summary>
/// VANTA merkezinde (Pier 9) yaşayan personel: oturan operatör, ayakta konuşan, nöbetçi, koridorda volta atan.
/// Animator Controller gerekmez: klipler Playables karıştırıcısıyla yumuşak geçişle oynatılır.
///  · yol boşsa: klipler arasında 8–16 sn'de bir geçiş (bekleme / etrafa bakma / konuşma …)
///  · yol doluysa: noktalar arasında yürür (kök hareketi yok, transform elle), her noktada bir süre bekler
/// </summary>
[RequireComponent(typeof(Animator))]
public class MerkezNpc : MonoBehaviour
{
    public AnimationClip[] klipler = new AnimationClip[0];
    public AnimationClip yuruKlip;
    public Vector3[] yol = new Vector3[0];
    public float hiz = 1.25f, bekleMin = 4f, bekleMax = 10f, gecis = 0.45f;
    public int tohum;

    PlayableGraph graf; AnimationMixerPlayable mix;
    int aktifGiris; float karisim = 1f, sonrakiDegisim, bekleBitis; int hedef; bool yuruyor;
    System.Random r;

    float R(float a, float b) => a + (float)r.NextDouble() * (b - a);

    void OnEnable()
    {
        r = new System.Random(tohum == 0 ? GetInstanceID() : tohum);
        var an = GetComponent<Animator>(); an.applyRootMotion = false;
        graf = PlayableGraph.Create("MerkezNpc_" + name); graf.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
        mix = AnimationMixerPlayable.Create(graf, 2);
        AnimationPlayableOutput.Create(graf, "cikis", an).SetSourcePlayable(mix);
        aktifGiris = 0; Bagla(0, Sec(), R(0f, 5f)); mix.SetInputWeight(0, 1f); mix.SetInputWeight(1, 0f);
        sonrakiDegisim = Time.time + R(6f, 14f);
        if (yol != null && yol.Length >= 2) { hedef = 1; bekleBitis = Time.time + R(0.5f, bekleMax); }
        graf.Play();
    }

    void OnDisable() { if (graf.IsValid()) graf.Destroy(); }

    AnimationClip Sec() => klipler != null && klipler.Length > 0 ? klipler[r.Next(klipler.Length)] : yuruKlip;

    void Bagla(int giris, AnimationClip c, float baslangic = 0f)
    {
        if (!c) return;
        var eski = mix.GetInput(giris); if (eski.IsValid()) { graf.Disconnect(mix, giris); eski.Destroy(); }
        var p = AnimationClipPlayable.Create(graf, c); p.SetTime(baslangic % Mathf.Max(0.01f, c.length)); p.SetApplyFootIK(true);
        graf.Connect(p, 0, mix, giris);
    }

    void Gec(AnimationClip c)
    {
        if (!c) return;
        var mevcut = mix.GetInput(aktifGiris);
        if (mevcut.IsValid() && ((AnimationClipPlayable)mevcut).GetAnimationClip() == c) return;
        aktifGiris = 1 - aktifGiris; Bagla(aktifGiris, c); karisim = 0f;
    }

    void Update()
    {
        if (!graf.IsValid()) return;
        if (karisim < 1f)
        {
            karisim = Mathf.Min(1f, karisim + Time.deltaTime / gecis);
            mix.SetInputWeight(aktifGiris, karisim); mix.SetInputWeight(1 - aktifGiris, 1f - karisim);
        }
        if (yol != null && yol.Length >= 2) Volta();
        else if (Time.time > sonrakiDegisim && klipler.Length > 1) { Gec(Sec()); sonrakiDegisim = Time.time + R(8f, 16f); }
    }

    void Volta()
    {
        if (!yuruyor)
        {
            if (Time.time < bekleBitis) return;
            yuruyor = true; Gec(yuruKlip);
        }
        var h = yol[hedef]; var d = h - transform.position; d.y = 0;
        if (d.magnitude < 0.15f)
        {
            yuruyor = false; bekleBitis = Time.time + R(bekleMin, bekleMax); hedef = (hedef + 1) % yol.Length;
            if (klipler.Length > 0) Gec(Sec());
            return;
        }
        var yon = Quaternion.LookRotation(d.normalized);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, yon, 220f * Time.deltaTime);
        float hizCarpan = Mathf.Clamp01(1.2f - Quaternion.Angle(transform.rotation, yon) / 90f);
        transform.position = Vector3.MoveTowards(transform.position, new Vector3(h.x, transform.position.y, h.z), hiz * hizCarpan * Time.deltaTime);
    }
}
