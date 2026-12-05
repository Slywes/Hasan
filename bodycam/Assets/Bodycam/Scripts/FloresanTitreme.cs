using UnityEngine;

// Arızalı floresan: rastgele aralıklarla söner, kısa çakmalar yapar, vızıltıyla birlikte ışığı ve tüpün ışımasını değiştirir.
public class FloresanTitreme : MonoBehaviour
{
    public Light isik, sekme; public Renderer tup; public Material acik, kapali;
    float sekmeTemel;
    public float bozukluk = 0.6f;
    float temelYogunluk, sonraki, durumSure; bool yanik = true;

    bool hazir;
    void Start() { Hazirla(); }
    void Hazirla() { if (hazir) return; hazir = true; if (isik) temelYogunluk = isik.intensity; if (sekme) sekmeTemel = sekme.intensity; sonraki = Random.Range(0.5f, 3f); }

    void Update() { Ilerlet(Time.deltaTime); }

    public void Ilerlet(float dt)
    {
        Hazirla();
        sonraki -= dt;
        if (sonraki <= 0)
        {
            yanik = !yanik || Random.value > bozukluk;
            sonraki = yanik ? Random.Range(0.05f, 2.5f) * (1.2f - bozukluk) : Random.Range(0.03f, 0.25f);
            if (isik) isik.intensity = yanik ? temelYogunluk * Random.Range(0.85f, 1f) : temelYogunluk * Random.Range(0f, 0.08f);
            if (tup) tup.sharedMaterial = yanik ? acik : kapali;
            if (sekme && isik) sekme.intensity = sekmeTemel * isik.intensity / Mathf.Max(temelYogunluk, 1e-3f);
        }
    }
}
