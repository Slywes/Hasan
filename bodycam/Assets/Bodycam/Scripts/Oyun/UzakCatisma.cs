using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// <summary>
/// Ufukta süren savaş: köyün dışında (250-700 m) rastgele aralıklarla patlama parıltıları (turuncu, kısa, sonra sönen kızıllık)
/// ve ses hızına göre gecikmeli, boğuk uzak patlama sesi (OyunSes.patlamaUzak); ara sıra uzak makineli tüfek tıkırtısı (OyunSes.uzakAtis).
/// Kum fırtınası şiddetlenince seyrekleşir ve görünmez olur. Ölüm ekranı / duraklatmada durur.
/// </summary>
public class UzakCatisma : MonoBehaviour
{
    public Vector3 merkez = new Vector3(35f, 0f, 5f);
    public float minAra = 5f, maxAra = 14f;
    Light isik; float sonraki;

    void Start()
    {
        var g = new GameObject("UzakParilti"); g.transform.SetParent(transform, false);
        isik = g.AddComponent<Light>(); var hdu = g.AddComponent<HDAdditionalLightData>(); hdu.volumetricDimmer = 0f; hdu.fadeDistance = 2000f;   // sis hacmine katkı yok (pahalı ve uzakta görünmez)
        isik.type = LightType.Point; isik.lightUnit = LightUnit.Lumen; isik.useColorTemperature = true; isik.colorTemperature = 1900f;
        isik.range = 400f; isik.shadows = LightShadows.None; isik.intensity = 0f; isik.enabled = false;
        sonraki = Time.time + Random.Range(3f, 8f);
    }

    void Update()
    {
        if (Time.time < sonraki || VantaOlum.Acik || Time.timeScale <= 0f) return;
        float firtina = KumFirtinasi.Ornek ? KumFirtinasi.Ornek.siddet : 0f;
        sonraki = Time.time + Random.Range(minAra, maxAra) * (1f + firtina * 3f);
        if (firtina > 0.7f) return;
        float a = Random.Range(0f, Mathf.PI * 2f), r = Random.Range(250f, 700f);
        var p = merkez + new Vector3(Mathf.Cos(a) * r, Random.Range(15f, 40f), Mathf.Sin(a) * r);
        StartCoroutine(Parilti(p, r, firtina));
    }

    IEnumerator Parilti(Vector3 p, float r, float firtina)
    {
        isik.transform.position = p; isik.enabled = true;
        float tepe = Random.Range(1.5e7f, 4e7f) * (1f - firtina);
        for (float t = 0; t < 1.6f; t += Time.deltaTime)
        {
            float e = t < 0.08f ? t / 0.08f : Mathf.Exp(-(t - 0.08f) * 3.2f);              // ani parlama, yavaş sönen kızıllık
            isik.intensity = tepe * e; isik.colorTemperature = Mathf.Lerp(2400f, 1500f, t / 1.6f);
            yield return null;
        }
        isik.enabled = false;
        // ses: 343 m/s gecikme, uzaklığa göre kısık
        yield return new WaitForSeconds(r / 343f - 1.6f);
        var s = OyunSes.Ornek; if (!s) yield break;
        var klip = Random.value < 0.75f ? s.patlamaUzak : s.uzakAtis; if (!klip) yield break;
        var g = new GameObject("UzakSes"); g.transform.position = Camera.main ? Camera.main.transform.position + (p - Camera.main.transform.position).normalized * 30f : p;
        var kaynak = g.AddComponent<AudioSource>(); kaynak.clip = klip; kaynak.spatialBlend = 0.7f; kaynak.volume = Mathf.Lerp(0.55f, 0.18f, (r - 250f) / 450f) * (1f - firtina * 0.8f);
        kaynak.pitch = Random.Range(0.82f, 0.95f); kaynak.minDistance = 25f; kaynak.maxDistance = 200f;
        var lp = g.AddComponent<AudioLowPassFilter>(); lp.cutoffFrequency = Mathf.Lerp(1400f, 600f, (r - 250f) / 450f);
        kaynak.Play(); Destroy(g, klip.length + 0.5f);
    }
}
