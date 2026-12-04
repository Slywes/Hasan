using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pier 9 statik ekran görüntülerine hareket: harita ekranları yavaşça kayar/yaklaşır (operatör haritada geziniyor),
/// veri/kayıt ekranları aşağıdan yukarı akar, panolar hafifçe titreşir (ekran yenileme). Malzemeler kopyalanır, asıllar bozulmaz.
/// </summary>
public class EkranAkis : MonoBehaviour
{
    public enum Tur { Harita, Veri, Pano }
    [System.Serializable] public class Ekran { public Renderer r; public int malzeme; public Tur tur; }
    public List<Ekran> ekranlar = new List<Ekran>();

    class Durum { public Material m; public string[] doku; public Tur tur; public float faz; public Color isima; bool var; public bool IsimaVar => var; public void Isima(bool v) => var = v; }
    readonly List<Durum> d = new List<Durum>();

    void Start()
    {
        int i = 0;
        foreach (var e in ekranlar)
        {
            if (!e.r) continue;
            var ms = e.r.materials; if (e.malzeme >= ms.Length) continue;
            var m = ms[e.malzeme]; var adlar = new List<string>();
            foreach (var p in m.GetTexturePropertyNames()) if (m.GetTexture(p)) adlar.Add(p);
            var s = new Durum { m = m, doku = adlar.ToArray(), tur = e.tur, faz = i++ * 1.37f };
            if (m.HasProperty("_EmissiveColor")) { s.isima = m.GetColor("_EmissiveColor"); s.Isima(true); }
            d.Add(s);
        }
    }

    void Update()
    {
        float t = Time.time;
        foreach (var s in d)
        {
            Vector2 olcek = Vector2.one, kay = Vector2.zero;
            switch (s.tur)
            {
                case Tur.Harita:   // yavaş gezinme + hafif yaklaşma
                    float z = 0.86f + 0.04f * Mathf.Sin(t * 0.05f + s.faz);
                    olcek = new Vector2(z, z);
                    kay = new Vector2((1 - z) * (0.5f + 0.45f * Mathf.Sin(t * 0.07f + s.faz)), (1 - z) * (0.5f + 0.45f * Mathf.Cos(t * 0.055f + s.faz)));
                    break;
                case Tur.Veri:     // kayan kayıt satırları
                    kay = new Vector2(0, -(t * 0.025f + s.faz) % 1f);
                    break;
                case Tur.Pano:     // durağan; yalnız ışıma titreşimi
                    break;
            }
            foreach (var p in s.doku) { s.m.SetTextureScale(p, olcek); s.m.SetTextureOffset(p, kay); }
            if (s.IsimaVar) s.m.SetColor("_EmissiveColor", s.isima * (0.94f + 0.06f * Mathf.PerlinNoise(t * 3f, s.faz)));
        }
    }
}
