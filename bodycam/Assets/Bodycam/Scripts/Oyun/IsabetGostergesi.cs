using UnityEngine;

// İsabet geri bildirimi (oyuncu):
//  • isabet işareti: ekran ortasında kısa "x" (gövde beyaz, kafa sarı, etkisiz/yaralı turuncu, öldürme kırmızı ve büyük, vurunca açılır)
//    + tık sesleri (ayarlardan kapatılabilir) + uzaktaki isabette de duyulan kısa tok "et" onayı
//  • vurulma yönü: ateşin geldiği yöne bakan kırmızı yay (hasara göre kalın ve uzun ömürlü)
//  • mermi vızıltısı + ses hızını aşan merminin çatlaması (yakından geçen düşman mermisi), görüntü sarsılır (Bot.Ates çağırır)
public class IsabetGostergesi : MonoBehaviour
{
    public static IsabetGostergesi Ornek;
    public static bool Acik { get => PlayerPrefs.GetInt("isabetgosterge", 1) == 1; set => PlayerPrefs.SetInt("isabetgosterge", value ? 1 : 0); }
    float isaretT, isaretBas; int isaretTur;    // 0 gövde, 1 kafa, 2 öldürme, 3 etkisiz (yaralı, yerde)
    readonly System.Collections.Generic.List<(Vector3 kaynak, float t, float guc)> yonler = new System.Collections.Generic.List<(Vector3, float, float)>();
    Texture2D yay, carpi;
    float vizT;

    void Awake() { Ornek = this; }

    /// <summary>Oyuncunun mermisi bir hedefe değdi.</summary>
    public static void Isabet(IVurulabilir hedef, Vector3 nokta)
    {
        if (!Ornek) return;
        int tur = 0;
        if (hedef is Asker a) { if (a.Yarali) tur = 3; else if (a.Olu) tur = 2; else if (a.SonUzuv == Asker.Uzuv.Kafa) tur = 1; }
        else if (hedef is Rehine r && r.Olu) tur = 2;
        int oncelik(int t) => t == 2 ? 3 : (t == 3 ? 2 : t);
        if (Ornek.isaretT <= 0 || oncelik(tur) >= oncelik(Ornek.isaretTur)) Ornek.isaretTur = tur;
        Ornek.isaretT = Ornek.isaretBas = tur == 2 ? 0.5f : (tur == 3 ? 0.4f : 0.24f);
        var s = OyunSes.Ornek; if (!s) return;
        // isabet onayı: uzaktaki hedefte de duyulan kısa, boğuk et darbesi (3B ses ayrıca Asker'den gelir)
        var kam = Camera.main; float m = kam ? Vector3.Distance(kam.transform.position, nokta) : 10f;
        if (Time.time - Ornek.etT > 0.05f) { Ornek.etT = Time.time; s.CalPerde(VurusSes.Rastgele(tur == 1 || (tur == 2 && Istatistik.KafaVurusu) ? "kafa" : "et"), Mathf.Lerp(0.12f, 0.4f, Mathf.InverseLerp(30f, 6f, m)), Random.Range(0.7f, 0.82f)); }
        if (!Acik) return;
        if (tur == 2) s.Cal(s.oldurmeTik, 0.55f); else if (tur == 1) s.Cal(s.kafaTik, 0.5f); else if (tur == 3) s.Cal(s.oldurmeTik, 0.35f); else s.Cal(s.isabetTik, 0.4f);
    }
    float etT;

    /// <summary>Oyuncu vuruldu: kaynak dünyadaki ateş yeri.</summary>
    public static void Vuruldu(Vector3 kaynak) => Vuruldu(kaynak, 20f);
    public static void Vuruldu(Vector3 kaynak, float hasar) { if (Ornek) { Ornek.yonler.Add((kaynak, Time.time, Mathf.Clamp01(hasar / 35f))); if (Ornek.yonler.Count > 6) Ornek.yonler.RemoveAt(0); } }

    /// <summary>Düşman mermisi kameranın yanından geçti (en yakın nokta, uzaklık): vızıltı + çatlama (ses hızını aşan mermi).</summary>
    public static void Vizilti(Vector3 p, float uzaklik)
    {
        if (!Ornek || Time.time - Ornek.vizT < 0.07f) return; Ornek.vizT = Time.time;
        var s = OyunSes.Ornek; float yakin = Mathf.Clamp01(1f - uzaklik / 1.6f);
        if (s && s.vizilti != null && s.vizilti.Length > 0) s.Cal3B(s.vizilti[Random.Range(0, s.vizilti.Length)], p, Mathf.Lerp(0.35f, 0.9f, yakin), Random.Range(0.9f, 1.15f), 0.5f, 8f);
        if (s) { var c = VurusSes.Rastgele("crack"); if (c) s.CalPerde(c, Mathf.Lerp(0.25f, 0.75f, yakin), Random.Range(0.92f, 1.12f)); }
        var k = OyuncuHedef.Ornek ? OyuncuHedef.Ornek.GetComponent<BodycamKontrol>() : null; if (k) k.Sars(Mathf.Lerp(0.4f, 1.8f, yakin));
        if (OyuncuYara.Ornek && uzaklik < 0.7f) OyuncuYara.Ornek.Sagirlas(0.25f);   // kulağın dibinden geçen mermi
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
            float a = Mathf.Clamp01(isaretT / 0.12f), boy = h * (isaretTur == 2 ? 0.022f : (isaretTur == 3 ? 0.019f : 0.016f)), kal = Mathf.Max(2f, h * (isaretTur == 2 ? 0.003f : 0.0022f));
            float acilma = 1f - Mathf.Clamp01((isaretBas - isaretT) / 0.08f);   // vuruş anında dışa açılıp yerine oturur
            float ara = h * (0.006f + acilma * 0.006f);
            var renk = isaretTur == 2 ? new Color(1f, 0.25f, 0.2f, a) : (isaretTur == 1 ? new Color(1f, 0.85f, 0.35f, a) : (isaretTur == 3 ? new Color(1f, 0.55f, 0.15f, a) : new Color(1, 1, 1, a * 0.9f)));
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
            float omur = 1.2f + yonler[i].guc * 1.2f, yas = Time.time - yonler[i].t; if (yas > omur) { yonler.RemoveAt(i); continue; }
            var d = yonler[i].kaynak - kam.transform.position; d = Vector3.ProjectOnPlane(d, Vector3.up);
            var f = Vector3.ProjectOnPlane(kam.transform.forward, Vector3.up);
            float aci = Vector3.SignedAngle(f, d, Vector3.up);          // 0: önde, 90: sağda
            float g = yonler[i].guc, yaricap = h * 0.17f, gen = h * (0.16f + g * 0.1f), yuk = h * (0.06f + g * 0.04f);
            GUI.matrix = e; GUIUtility.RotateAroundPivot(aci, merkez);
            GUI.color = new Color(1, 1, 1, Mathf.Clamp01((omur - yas) / 0.6f) * (0.7f + g * 0.3f));
            GUI.DrawTexture(new Rect(merkez.x - gen / 2, merkez.y - yaricap - yuk / 2, gen, yuk), yay);
        }
        GUI.matrix = e; GUI.color = Color.white;
    }
}
