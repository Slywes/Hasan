using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Polis baskını görev akışı: brifing → (giriş sinematiği) → baskın → karne.
// Şüpheli ve siviller her oyunda farklı: sayı aralığı, doğma noktaları havuzu, arketip ve kişilik rastgele.
// Görev biter: bütün şüpheliler tutuklandı ya da etkisiz, bütün siviller güvencede (kelepçeli) ya da öldü → 4 sn sonra karne.
// Oyuncu ölürse görev başarısız. Takım: oyuncuyu izleyen 3 SWAT botu (Bot.Gorev.Takip).
public class BaskinGorevi : MonoBehaviour
{
    public static BaskinGorevi Ornek;
    [Header("Görev")]
    public string baslik = "SEDİR SOKAK · GECE BASKINI", yer = "Sedir Sokak No. 14, bitişik garajlı iki katlı ev", saat = "03:40";
    [TextArea] public string istihbarat = "Evde uyuşturucu üretimi ve satışı yapıldığı, en az 3 silahlı kişinin bulunduğu bildirildi. İçeride sivil olabilir. Herkesi canlı gözaltına alın.";
    public Vector2Int supheliAralik = new Vector2Int(3, 5), sivilAralik = new Vector2Int(2, 3);
    [Header("Sahne")]
    public Transform[] supheliNoktalari, sivilNoktalari, delilNoktalari;
    public GameObject[] supheliSablonlari, sivilSablonlari, delilSablonlari;
    public GameObject polisSablonu; public Transform[] ekipNoktalari;
    public Transform oyuncuBaslangic;
    public bool gece = true;

    public enum Faz { Brifing, Baskin, Bitti }
    public Faz SuFaz { get; private set; } = Faz.Brifing;
    readonly List<Uyum> supheliler = new List<Uyum>(), siviller = new List<Uyum>();
    readonly List<Bot> ekip = new List<Bot>();
    float bitisT = -1, gecen; bool basarisiz;
    GUIStyle b1, b2, b3, b4;

    void Awake() { Ornek = this; GeceGorus.Takili = gece; Bot.Aktif = false; }

    public void Brifing() { SuFaz = Faz.Brifing; BodycamKontrol.Duraklatildi = true; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }

    public void Basla()
    {
        SuFaz = Faz.Baskin; BodycamKontrol.Duraklatildi = false; Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        var oh = OyuncuHedef.Ornek; if (oh) { oh.takim = 0; foreach (var s in oh.GetComponentsInChildren<HazirSilah>(true)) s.takim = 0; }
        if (oyuncuBaslangic && oh)
        {
            var cc = oh.GetComponent<CharacterController>(); if (cc) cc.enabled = false;
            oh.transform.SetPositionAndRotation(oyuncuBaslangic.position, oyuncuBaslangic.rotation); if (cc) cc.enabled = true;
        }
        var rnd = new System.Random();
        // şüpheliler
        int ns = rnd.Next(supheliAralik.x, supheliAralik.y + 1);
        foreach (var p in Karistir(supheliNoktalari, rnd).Take(ns))
        {
            var s = Instantiate(supheliSablonlari[rnd.Next(supheliSablonlari.Length)], p.position, p.rotation); s.SetActive(true); s.name = "Supheli_" + supheliler.Count;
            var d = s.GetComponent<SupheliDavranis>(); if (d) d.arketip = (SupheliDavranis.Arketip)rnd.Next(5);
            var u = s.GetComponent<Uyum>(); if (u) { u.ad = Ad(rnd, true); supheliler.Add(u); }
            var a = s.GetComponent<Asker>(); if (a) a.ad = u ? u.ad : a.ad;
            var sb = s.GetComponent<Bot>(); if (sb) sb.GorevVer(Bot.Gorev.Tut, p.position, p.position + p.forward * 5f);   // yerinde bekler; görünce/duyunca tepki verir
        }
        // siviller
        int nc = rnd.Next(sivilAralik.x, sivilAralik.y + 1);
        foreach (var p in Karistir(sivilNoktalari, rnd).Take(nc))
        {
            var c = Instantiate(sivilSablonlari[rnd.Next(sivilSablonlari.Length)], p.position, p.rotation);
            var sv = c.GetComponent<Sivil>(); if (sv) sv.tip = (Sivil.Tip)rnd.Next(5);
            c.SetActive(true); c.name = "Sivil_" + siviller.Count;
            var u = c.GetComponent<Uyum>(); if (u) { u.ad = Ad(rnd, false); siviller.Add(u); }
        }
        // deliller (her nokta için %60)
        int nd = 0;
        if (delilNoktalari != null && delilSablonlari != null && delilSablonlari.Length > 0)
            foreach (var p in delilNoktalari) if (rnd.NextDouble() < 0.6) { var e = Instantiate(delilSablonlari[rnd.Next(delilSablonlari.Length)], p.position, p.rotation); e.SetActive(true); nd++; }
        // ekip
        if (polisSablonu && ekipNoktalari != null)
            for (int i = 0; i < ekipNoktalari.Length; i++)
            {
                var g = Instantiate(polisSablonu, ekipNoktalari[i].position, ekipNoktalari[i].rotation); g.SetActive(true);
                var bt = g.GetComponent<Bot>(); var a = g.GetComponent<Asker>();
                if (a) { a.takim = 0; a.ad = new[] { "Kartal", "Doğan", "Atmaca" }[i % 3]; }
                if (bt) { bt.GorevVer(Bot.Gorev.Takip, Vector3.zero, Vector3.zero); bt.takipSira = i; ekip.Add(bt); }
            }
        GorevKarne.Sifirla(supheliler.Count, siviller.Count, nd, ekip.Count + 1);
        Istatistik.Sifirla(); Istatistik.Al(Istatistik.OyuncuAdi, 0, true);
        Bot.Aktif = true; Bot.Baskin = true; Bot.CanliBaslangic = Time.time;
        if (OyunSes.Ornek) OyunSes.Ornek.Cal(OyunSes.Ornek.telsiz, 0.5f);
        if (Telsiz.Ornek) Telsiz.Ornek.Merkez("merkez_basla");
    }

    static IEnumerable<Transform> Karistir(Transform[] d, System.Random r) => (d ?? new Transform[0]).Where(x => x).OrderBy(_ => r.Next());
    static readonly string[] ERKEK = { "Murat", "Cengiz", "Tayfun", "Serkan", "Volkan", "Erdal", "Kenan", "Tuncay", "Levent", "Ufuk" }, KADIN = { "Derya", "Sibel", "Hülya", "Nermin", "Esra", "Gülay" };
    static string Ad(System.Random r, bool supheli) => supheli ? ERKEK[r.Next(ERKEK.Length)] + " (şüpheli)" : (r.NextDouble() < 0.5 ? KADIN[r.Next(KADIN.Length)] : ERKEK[r.Next(ERKEK.Length)]) + " (sivil)";

    void Update()
    {
        if (SuFaz == Faz.Brifing)
        {
            var k = Keyboard.current;
            if (k != null && (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) && !OyunMenu.Acik) Basla();
            return;
        }
        if (SuFaz != Faz.Baskin) return;
        gecen += Time.deltaTime;
        var oh = OyuncuHedef.Ornek;
        if (oh && oh.Olu && bitisT < 0) { basarisiz = true; bitisT = 3f; GorevKarne.Olay(GorevKarne.Tur.PolisOldu, null); }
        bool supheliBitti = supheliler.All(u => !u || u.hal == Uyum.Hal.Kelepceli || u.hal == Uyum.Hal.Etkisiz);
        bool sivilBitti = siviller.All(u => !u || u.hal == Uyum.Hal.Kelepceli || u.hal == Uyum.Hal.Etkisiz);
        if (supheliBitti && sivilBitti && bitisT < 0 && gecen > 5f)
        {
            bitisT = 4f;
            foreach (var u in siviller) if (u && u.hal == Uyum.Hal.Kelepceli) GorevKarne.Olay(GorevKarne.Tur.SivilKurtarildi, u);
            if (OyunArayuz.Ornek) OyunArayuz.Ornek.Mesaj("BÖLGE GÜVENLİ · GÖREV TAMAMLANDI", 4f);
            if (Telsiz.Ornek) Telsiz.Ornek.Merkez("merkez_tamam");
        }
        if (bitisT >= 0) { bitisT -= Time.deltaTime; if (bitisT <= 0) { SuFaz = Faz.Bitti; Bot.Aktif = false; BodycamKontrol.Duraklatildi = true; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; } }
    }

    void Stiller()
    {
        if (b1 != null) return; float h = Screen.height;
        b1 = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(h / 22f), fontStyle = FontStyle.Bold, richText = true }; b1.normal.textColor = Color.white;
        b2 = new GUIStyle(b1) { fontSize = Mathf.RoundToInt(h / 44f), fontStyle = FontStyle.Normal, wordWrap = true }; b2.normal.textColor = new Color(0.85f, 0.85f, 0.82f);
        b3 = new GUIStyle(b2) { fontSize = Mathf.RoundToInt(h / 55f) };
        b4 = new GUIStyle(b1) { fontSize = Mathf.RoundToInt(h / 6f), alignment = TextAnchor.MiddleCenter };
    }

    void OnGUI()
    {
        if (OyunMenu.Acik) return;
        Stiller(); float w = Screen.width, h = Screen.height;
        if (SuFaz == Faz.Brifing)
        {
            GUI.color = new Color(0.02f, 0.025f, 0.03f, 0.93f); GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture); GUI.color = Color.white;
            float x = w * 0.1f, y = h * 0.1f;
            GUI.Label(new Rect(x, y, w * 0.8f, h * 0.08f), "<color=#F2A040>BRİFİNG</color>  ·  " + baslik, b1); y += h * 0.1f;
            GUI.Label(new Rect(x, y, w * 0.8f, h * 0.05f), $"Yer: {yer}   ·   Saat: {saat}   ·   {(gece ? "Gece, karanlık: gece görüşü N" : "Gündüz")}", b2); y += h * 0.07f;
            GUI.Label(new Rect(x, y, w * 0.6f, h * 0.18f), istihbarat, b2); y += h * 0.2f;
            GUI.Label(new Rect(x, y, w * 0.8f, h * 0.3f),
                $"Tahmini şüpheli: {supheliAralik.x}–{supheliAralik.y}   ·   Olası sivil: {sivilAralik.x}–{sivilAralik.y}\n\n" +
                "Angajman kuralları: ateş etmeden önce bağır (F). Polise ya da sivile silah doğrultan tehdit sayılır. Teslim olana ateş etme.\n" +
                "Teslim olanı kelepçele (F basılı), sonra merkeze bildir (F). Düşen silahları delil olarak topla.\n" +
                "Tutuklama öldürmekten çok daha değerlidir. Not: S · A+ · A · B · C (geçer) · D · F", b3);
            GUI.Label(new Rect(x, h * 0.85f, w * 0.8f, h * 0.06f), "<color=#F2A040>Enter</color>  baskını başlat", b2);
            return;
        }
        if (SuFaz == Faz.Baskin && Keyboard.current != null && Keyboard.current.tabKey.isPressed)
        {
            GUI.color = new Color(0, 0, 0, 0.75f); GUI.DrawTexture(new Rect(w * 0.25f, h * 0.2f, w * 0.5f, h * 0.45f), Texture2D.whiteTexture); GUI.color = Color.white;
            int tut = supheliler.Count(u => u && u.hal == Uyum.Hal.Kelepceli), etk = supheliler.Count(u => u && u.hal == Uyum.Hal.Etkisiz), gv = siviller.Count(u => u && u.hal == Uyum.Hal.Kelepceli);
            GUI.Label(new Rect(w * 0.28f, h * 0.22f, w * 0.45f, h * 0.4f),
                $"<b>{baslik}</b>\n\nŞüpheliler: {tut} tutuklandı · {etk} etkisiz · {supheliler.Count - tut - etk} serbest\nSiviller: {gv} güvencede · {siviller.Count(u => u && u.hal == Uyum.Hal.Etkisiz)} öldü · {siviller.Count - gv} bekliyor\n" +
                $"Bildirilen: {Uyum.Hepsi.Count(u => u.Raporlandi)}   ·   Delil: {GorevKarne.Olaylar.Count(o => o.tur == GorevKarne.Tur.Delil)}\nSüre: {(int)(gecen / 60):00}:{(int)(gecen % 60):00}   ·   Puan: {GorevKarne.Puan}", b2);
        }
        if (SuFaz == Faz.Bitti) Karne(w, h);
    }

    void Karne(float w, float h)
    {
        GUI.color = new Color(0.02f, 0.025f, 0.03f, 0.95f); GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture); GUI.color = Color.white;
        string not = basarisiz ? "F" : GorevKarne.Not;
        string renk = not == "S" || not.StartsWith("A") ? "#9BE58A" : (not == "B" || not == "C" ? "#F2D16B" : "#F27A6B");
        GUI.Label(new Rect(w * 0.06f, h * 0.06f, w * 0.6f, h * 0.08f), basarisiz ? "<color=#F27A6B>GÖREV BAŞARISIZ</color>" : (GorevKarne.Gecti ? "GÖREV TAMAMLANDI" : "<color=#F2D16B>GÖREV TAMAMLANDI · YETERSİZ</color>"), b1);
        GUI.Label(new Rect(w * 0.62f, h * 0.05f, w * 0.32f, h * 0.3f), $"<color={renk}>{not}</color>", b4);
        GUI.Label(new Rect(w * 0.62f, h * 0.33f, w * 0.32f, h * 0.05f), $"{GorevKarne.Puan} / {GorevKarne.EnYuksek} puan  ·  {(int)(gecen / 60):00}:{(int)(gecen % 60):00}", new GUIStyle(b2) { alignment = TextAnchor.MiddleCenter });
        float y = h * 0.17f;
        foreach (var grup in GorevKarne.Olaylar.Where(o => o.puan != 0).GroupBy(o => o.tur))
        {
            int top = grup.Sum(o => o.puan); string r = top >= 0 ? "#9BE58A" : "#F27A6B";
            GUI.Label(new Rect(w * 0.06f, y, w * 0.5f, h * 0.04f), $"{GorevKarne.AD[grup.Key]}  ×{grup.Count()}", b2);
            GUI.Label(new Rect(w * 0.46f, y, w * 0.1f, h * 0.04f), $"<color={r}>{(top > 0 ? "+" : "")}{top}</color>", new GUIStyle(b2) { alignment = TextAnchor.MiddleRight });
            y += h * 0.045f;
        }
        if (!GorevKarne.Olaylar.Any(o => o.tur == GorevKarne.Tur.PolisOldu)) { GUI.Label(new Rect(w * 0.06f, y, w * 0.5f, h * 0.04f), "Polis kaybı yok", b2); GUI.Label(new Rect(w * 0.46f, y, w * 0.1f, h * 0.04f), "<color=#9BE58A>+50</color>", new GUIStyle(b2) { alignment = TextAnchor.MiddleRight }); }
        if (GUI.Button(new Rect(w * 0.62f, h * 0.72f, w * 0.15f, h * 0.07f), "TEKRAR")) { OyunMenu.MacSuruyor = true; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
        if (GUI.Button(new Rect(w * 0.79f, h * 0.72f, w * 0.15f, h * 0.07f), "ANA MENÜ")) { OyunMenu.MacSuruyor = false; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
    }
}
