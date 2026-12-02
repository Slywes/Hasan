using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;

// Polisin canı: vurulunca sarsıntı + kenarlarda kırmızı çerçeve; can bitince oyun biter (R ile yeniden).
public class OyuncuCan : MonoBehaviour
{
    public float can = 100f;
    public bool olu;
    float kirmizi;
    Vignette vig; Color vigRenk; float vigYog;

    void Start()
    {
        var v = FindFirstObjectByType<Volume>();
        if (v && v.profile.TryGet(out vig)) { vigRenk = vig.color.value; vigYog = vig.intensity.value; vig.color.overrideState = true; vig.intensity.overrideState = true; }
    }

    public void Hasar(float miktar, Vector3 nereden)
    {
        if (olu) return;
        can -= miktar; kirmizi = 1f;
        var k = GetComponent<BodycamKontrol>(); if (k) k.Sars(7f);
        if (OyunSes.Ornek) { OyunSes.Ornek.Cal(OyunSes.Ornek.isabet, 1f); OyunSes.Ornek.Cal(OyunSes.Ornek.kulak, 0.5f); }
        if (can <= 0) Ol();
    }

    void Ol()
    {
        olu = true;
        var k = GetComponent<BodycamKontrol>(); if (k) k.enabled = false;
        foreach (var s in GetComponentsInChildren<HazirSilah>()) s.enabled = false;
        var y = GetComponent<SilahYonetici>(); if (y) y.enabled = false;
        if (TakimMaci.Ornek) { TakimMaci.Ornek.OyuncuOldu(); if (OyunArayuz.Ornek) OyunArayuz.Ornek.Mesaj("VURULDUN", 2.5f); }
        else if (OyunArayuz.Ornek) OyunArayuz.Ornek.Mesaj("VURULDUN\nYeniden başlamak için R", 999f);
    }

    void Update()
    {
        kirmizi = Mathf.MoveTowards(kirmizi, olu ? 0.9f : (can < 40 ? 0.25f : 0f), Time.deltaTime * (olu ? 0.5f : 0.6f));
        if (vig != null)
        {
            vig.color.value = Color.Lerp(vigRenk, new Color(0.55f, 0f, 0f), Mathf.Clamp01(kirmizi * 1.5f));
            vig.intensity.value = Mathf.Lerp(vigYog, 0.55f, kirmizi);
        }
        if (olu && !TakimMaci.Ornek && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void OnDestroy() { if (vig != null) { vig.color.value = vigRenk; vig.intensity.value = vigYog; } }
}
