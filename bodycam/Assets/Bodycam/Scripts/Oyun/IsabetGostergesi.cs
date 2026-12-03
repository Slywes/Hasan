using UnityEngine;

// İsabet geri bildirimi (oyuncu):
//  • isabet işareti: ekran ortasında kısa "x" (gövde beyaz, kafa sarı, öldürme kırmızı ve büyük) + tık sesleri (ayarlardan kapatılabilir)
//  • vurulma yönü: ateşin geldiği yöne bakan kırmızı yay (1,6 sn'de söner)
//  • mermi vızıltısı ve baskı: yanından geçen düşman mermisi vızıldar, görüntü hafif sarsılır (Bot.Ates çağırır)
public class IsabetGostergesi : MonoBehaviour
{
    public static IsabetGostergesi Ornek;
    public static bool Acik { get => PlayerPrefs.GetInt("isabetgosterge", 1) == 1; set => PlayerPrefs.SetInt("isabetgosterge", value ? 1 : 0); }
    float isaretT; int isaretTur;               // 0 gövde, 1 kafa, 2 öldürme
    readonly System.Collections.Generic.List<(Vector3 kaynak, float t)> yonler = new System.Collections.Generic.List<(Vector3, float)>();
    Texture2D yay, carpi;
    float vizT;

    void Awake() { Ornek = this; }

    /// <summary>Oyuncunun mermisi bir hedefe değdi.</summary>
    public static void Isabet(IVurulabilir hedef, Vector3 nokta)
    {
        if (!Ornek) return;
        int tur = 0;
        if (hedef is Asker a) { if (a.Olu) tur = 2; else if (a.SonUzuv == Asker.Uzuv.Kafa) tur = 1; }
        else if (hedef is Rehine r && r.Olu) tur = 2;
        if (Ornek.isaretT <= 0 || tur >= Ornek.isaretTur) Ornek.isaretTur = tur;
        Ornek.isaretT = tur == 2 ? 0.45f : 0.22f;
        var s = OyunSes.Ornek; if (!s || !Acik) return;
        if (tur == 2) s.Cal(s.oldurmeTik, 0.55f); else if (tur == 1) s.Cal(s.kafaTik, 0.5f); else s.Cal(s.isabetTik, 0.4f);
    }

    /// <summary>Oyuncu vuruldu: kaynak dünyadaki ateş yeri.</summary>
    public static void Vuruldu(Vector3 kaynak) { if (Ornek) { Ornek.yonler.Add((kaynak, Time.time)); if (Ornek.yonler.Count > 6) Ornek.yonler.RemoveAt(0); } }

    /// <summary>Düşman mermisi kameranın yanından geçti (en yakın nokta, uzaklık).</summary>
    public static void Vizilti(Vector3 p, float uzaklik)
    {
        if (!Ornek || Time.time - Ornek.vizT < 0.07f) return; Ornek.vizT = Time.time;
        var s = OyunSes.Ornek;
        if (s && s.vizilti != null && s.vizilti.Length > 0) s.Cal3B(s.vizilti[Random.Range(0, s.vizilti.Length)], p, Mathf.Lerp(0.9f, 0.35f, uzaklik / 1.6f), Random.Range(0.9f, 1.15f), 0.5f, 8f);
        var k = OyuncuHedef.Ornek ? OyuncuHedef.Ornek.GetComponent<BodycamKontrol>() : null; if (k) k.Sars(Mathf.Lerp(1.6f, 0.4f, uzaklik / 1.6f));
    }

    void Update() { isaretT -= Time.deltaTime; }

    static Texture2D YayDokusu()
    {
        // ekran ortasından dışa doğru 60° genişliğinde, kenarları yumuşak kırmızı yay (128×64)
        int W = 128, H = 48; var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
        {
            float u = (x + 0.5f) / W * 2 - 1, v = (y + 0.5f) / H;
            float yan = Mathf.Clamp01(1f - Mathf.Abs(u) * 1.05f); yan = yan * yan * (3 - 2 * yan);
            float kal = Mathf.Clamp01(1f - Mathf.Abs(v - 0.5f) * 2.2f);
            t.SetPixel(x, y, new Color(0.85f, 0.08f, 0.05f, yan * kal));
        }
        t.Apply(); return t;
    }

    void OnGUI()
    {
        float w = Screen.width, h = Screen.height; var merkez = new Vector2(w / 2, h / 2);
        if (Acik && isaretT > 0)
        {
            float a = Mathf.Clamp01(isaretT / 0.12f), boy = h * (isaretTur == 2 ? 0.022f : 0.016f), kal = Mathf.Max(2f, h * 0.0022f), ara = h * 0.006f;
            var renk = isaretTur == 2 ? new Color(1f, 0.25f, 0.2f, a) : (isaretTur == 1 ? new Color(1f, 0.85f, 0.35f, a) : new Color(1, 1, 1, a * 0.9f));
            var eski = GUI.matrix; GUI.color = renk;
            for (int i = 0; i < 4; i++)
            {
                GUI.matrix = eski; GUIUtility.RotateAroundPivot(45f + 90f * i, merkez);
                GUI.DrawTexture(new Rect(merkez.x + ara, merkez.y - kal / 2, boy, kal), Texture2D.whiteTexture);
            }
            GUI.matrix = eski; GUI.color = Color.white;
        }
        if (yonler.Count == 0) return;
        if (!yay) yay = YayDokusu();
        var kam = Camera.main; if (!kam) return;
        var e = GUI.matrix;
        for (int i = yonler.Count - 1; i >= 0; i--)
        {
            float yas = Time.time - yonler[i].t; if (yas > 1.6f) { yonler.RemoveAt(i); continue; }
            var d = yonler[i].kaynak - kam.transform.position; d = Vector3.ProjectOnPlane(d, Vector3.up);
            var f = Vector3.ProjectOnPlane(kam.transform.forward, Vector3.up);
            float aci = Vector3.SignedAngle(f, d, Vector3.up);          // 0: önde, 90: sağda
            float yaricap = h * 0.17f, gen = h * 0.2f, yuk = h * 0.075f;
            GUI.matrix = e; GUIUtility.RotateAroundPivot(aci, merkez);
            GUI.color = new Color(1, 1, 1, Mathf.Clamp01((1.6f - yas) / 0.6f) * 0.85f);
            GUI.DrawTexture(new Rect(merkez.x - gen / 2, merkez.y - yaricap - yuk / 2, gen, yuk), yay);
        }
        GUI.matrix = e; GUI.color = Color.white;
    }
}
