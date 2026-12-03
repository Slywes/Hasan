using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

// Raunt kipleri (bomba, rehine): raunt akışı, ekonomi ve satın alma, ölünce izleme, botlara görev dağıtımı.
public partial class TakimMaci
{
    // ---------- ekonomi ----------
    int para, kayipSeri; bool kit;
    public int ParaMiktari => para;
    public bool OyuncuKit => kit;
    string paraYazi = ""; float paraYaziT;
    public void Para(int miktar, string neden)
    {
        para = Mathf.Clamp(para + miktar, 0, 16000);
        paraYazi = (miktar >= 0 ? "+" : "") + miktar + "  " + neden; paraYaziT = 2.5f;
    }

    // ---------- raunt akışı ----------
    int hedefBolge;                                   // bu raunt saldıranların hedeflediği bomba bölgesi

    void RauntKur()
    {
        Raunt++; SuFaz = Faz.Hazirlik; fazT = HAZIRLIK; kalan = RAUNT_SURE; canliGecen = 0;
        CancelInvoke(nameof(IzlemeyeGec)); IzlemeyiBirak(); sinyalKaybi = -1; alimAcik = false;
        // eski askerler, cesetler, düşen silahlar
        for (int t = 0; t < 2; t++)
        {
            var dizi = t == 0 ? takim0 : takim1; var sd = t == 0 ? sab0 : sab1;
            for (int i = 0; i < dizi.Length; i++)
            {
                if (sd[i] == null) continue;                                       // oyuncunun yeri
                if (dizi[i]) Destroy(dizi[i].gameObject);
                var p = (t == 0 ? dogma0 : dogma1)[Mathf.Min(i, (t == 0 ? dogma0 : dogma1).Length - 1)];
                var g = Instantiate(sd[i], p, Quaternion.Euler(0, t == 0 ? yon0 : yon1, 0), sd[i].transform.parent);
                g.name = sd[i].name.Replace("_Sablon", ""); g.SetActive(true);
                var a = g.GetComponent<Asker>(); a.oldu += RauntOldu; dizi[i] = a;
            }
        }
        foreach (var rb in FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
            if (rb && rb.transform.parent == null && rb.name.StartsWith("Tufek_")) Destroy(rb.gameObject);
        foreach (var f in FindObjectsByType<FirlatilanNesne>(FindObjectsSortMode.None)) if (f) Destroy(f.gameObject);
        // oyuncu
        var dz = oyuncuTakim == 0 ? dogma0 : dogma1;
        Isinlan(dz[dz.Length - 1], oyuncuTakim == 0 ? yon0 : yon1);
        var can = oyuncu.GetComponent<OyuncuCan>(); var sy = oyuncu.GetComponent<SilahYonetici>();
        if (oyuncuOncekiRauntOldu)
        {
            if (sy) sy.Sifirla(false);
            if (can) { can.zirh = 0; can.kask = false; }
            kit = false; if (Firlatma.Ornek) Firlatma.Ornek.Sifirla();
        }
        if (can) can.YenidenDog(0f);
        if (sy) { foreach (var s in sy.silahlar) if (s) s.mermi = s.sarjorKapasite; int b = sy.Birincil; sy.AnindaSec(b >= 0 ? b : 1); }
        oyuncuOncekiRauntOldu = false;
        // hedefler
        hedefBolge = Random.Range(0, Mathf.Max(1, bombaBolge.Length));
        if (SecilenMod == Mod.Bomba && bomba)
        {
            bomba.gameObject.SetActive(true); bomba.CozenBot = null;
            var saldiranlar = (SALDIRAN_BOMBA == 0 ? takim0 : takim1).Where(a => a).ToArray();
            if (oyuncuTakim == SALDIRAN_BOMBA && (Random.value < 0.5f || saldiranlar.Length == 0)) bomba.OyuncuyaVer();
            else bomba.BotaVer(saldiranlar[Random.Range(0, saldiranlar.Length)]);
        }
        if (SecilenMod == Mod.Rehine && rehineSablon)
        {
            if (SuRehine) Destroy(SuRehine.gameObject);
            var p = rehineNokta[Random.Range(0, rehineNokta.Length)];
            var g = Instantiate(rehineSablon, p, Quaternion.Euler(0, Random.Range(0, 360f), 0)); g.name = "Rehine"; g.SetActive(true);
            SuRehine = g.GetComponent<Rehine>();
        }
        Bot.Aktif = false; Kilitle(true);
        GorevDagit();
        string hedef = SecilenMod == Mod.Bomba ? (oyuncuTakim == SALDIRAN_BOMBA ? "Bombayı A ya da B bölgesine kur" : "A ve B bölgelerini savun")
                                               : (oyuncuTakim == SALDIRAN_REHINE ? "Rehineyi bul, kurtarma bölgesine götür" : "Rehineyi elinde tut");
        Duyur($"RAUNT {Raunt}   ·   {AD[oyuncuTakim]}\n{hedef}", 4f);
        if (OyunSes.Ornek) OyunSes.Ornek.Cal(OyunSes.Ornek.telsiz, 0.4f);
    }

    void Kilitle(bool k)
    {
        HareketKilitli = k; AtesKilitli = k;
        var kontrol = oyuncu.GetComponent<BodycamKontrol>(); if (kontrol) kontrol.YurumeAktif = !k;
        HazirSilah.AtesYasak = k;
    }

    int CanliSay(int t)
    {
        int n = (t == 0 ? takim0 : takim1).Count(a => a && a.gameObject.activeInHierarchy && !a.Olu);
        if (oyuncuTakim == t && OyuncuHedef.Ornek && !OyuncuHedef.Ornek.Olu) n++;
        return n;
    }

    void RauntGuncelle()
    {
        float dt = Time.deltaTime;
        paraYaziT -= dt;
        var kb = Keyboard.current;
        if (kb != null && kb.bKey.wasPressedThisFrame && !OyunMenu.Acik) { if (alimAcik) AlimKapat(); else if (AlimYapilabilir) AlimAc(); }
        if (alimAcik && (!AlimYapilabilir || OyunMenu.Acik || (kb != null && kb.escapeKey.wasPressedThisFrame))) AlimKapat();
        if (SuFaz == Faz.Hazirlik)
        {
            fazT -= dt;
            if (fazT <= 0)
            {
                SuFaz = Faz.Canli; Bot.Aktif = true; Kilitle(false); if (alimAcik) { }
                Duyur("BAŞLA", 1.2f); if (OyunSes.Ornek) OyunSes.Ornek.Cal(OyunSes.Ornek.telsizAtes ? OyunSes.Ornek.telsizAtes : OyunSes.Ornek.telsiz, 0.5f);
            }
            return;
        }
        if (SuFaz == Faz.Bitis)
        {
            fazT -= dt;
            if (fazT <= 0)
            {
                if (skor0 >= RauntHedef || skor1 >= RauntHedef) { MacBitir(); return; }
                RauntKur();
            }
            return;
        }
        // canlı
        canliGecen += dt;
        bool kurulu = SecilenMod == Mod.Bomba && bomba && bomba.hal == Bomba.Hal.Kuruldu;
        if (!kurulu) kalan -= dt; else kalan = bomba.Kalan;
        int c0 = CanliSay(0), c1 = CanliSay(1);
        if (SecilenMod == Mod.Bomba)
        {
            if (kurulu) { if (c0 == 0) RauntBitir(1, "ÖZEL HAREKÂT ETKİSİZ"); }
            else if (bomba && bomba.hal == Bomba.Hal.Tasiniyor || bomba && bomba.hal == Bomba.Hal.Yerde)
            {
                if (c1 == 0) RauntBitir(0, "SİLAHLI GRUP ETKİSİZ");
                else if (c0 == 0) RauntBitir(1, "ÖZEL HAREKÂT ETKİSİZ");
                else if (kalan <= 0) RauntBitir(0, "SÜRE DOLDU · BOMBA KURULAMADI");
            }
        }
        else if (SecilenMod == Mod.Rehine)
        {
            var r = SuRehine;
            if (r && !r.Olu && r.hal != Rehine.Hal.Kurtarildi && KurtarmaIcinde(r.transform.position))
            {
                r.Kurtar();
                if (r.Kurtarici == oyuncu.transform || oyuncuTakim == SALDIRAN_REHINE && Vector3.Distance(oyuncu.transform.position, r.transform.position) < 6f) Para(1000, "rehine kurtarıldı");
                RauntBitir(SALDIRAN_REHINE, "REHİNE KURTARILDI");
            }
            else if (c1 == 0) RauntBitir(0, "SİLAHLI GRUP ETKİSİZ");
            else if (c0 == 0) RauntBitir(1, "ÖZEL HAREKÂT ETKİSİZ");
            else if (kalan <= 0) RauntBitir(1, "SÜRE DOLDU · REHİNE KURTARILAMADI");
        }
        // görevler: rehine/bomba durumu değiştikçe yeniden dağıt
        gorevT -= dt; if (gorevT <= 0) { gorevT = 1.5f; GorevGuncelle(); }
    }

    public bool KurtarmaIcinde(Vector3 p) { var d = p - kurtarmaMerkez; return Mathf.Abs(d.x) < kurtarmaBoyut.x / 2 && Mathf.Abs(d.z) < kurtarmaBoyut.z / 2 && Mathf.Abs(d.y) < kurtarmaBoyut.y / 2; }

    /// <summary>Oyuncu bir bomba bölgesinde mi: bölge indeksi (0 A, 1 B) ya da -1.</summary>
    public int BolgeBul(Vector3 p)
    {
        for (int i = 0; i < bombaBolge.Length; i++) { var d = p - bombaBolge[i]; if (new Vector2(d.x, d.z).magnitude < bolgeYaricap && Mathf.Abs(d.y) < 2.5f) return i; }
        return -1;
    }

    public static readonly List<string> RauntSonuclari = new List<string>();
    void RauntBitir(int kazanan, string neden)
    {
        if (SuFaz == Faz.Bitis) return;
        RauntSonuclari.Add($"R{Raunt}:{(kazanan == 0 ? "OH" : "SG")} {neden} ({canliGecen:F0} sn)");
        Debug.Log($"RAUNT {Raunt} bitti kazanan={kazanan} neden={neden} sure={canliGecen:F0}");
        SuFaz = Faz.Bitis; fazT = BITIS; Bot.Aktif = false; AlimKapat();
        if (kazanan == 0) skor0++; else skor1++;
        bool kazandik = kazanan == oyuncuTakim;
        if (kazandik) { Para(3250, "raunt kazanıldı"); kayipSeri = 0; }
        else { Para(1400 + 500 * Mathf.Min(kayipSeri, 4), "raunt kaybedildi"); kayipSeri++; }
        if (SecilenMod == Mod.Bomba && !kazandik && oyuncuTakim == SALDIRAN_BOMBA && bomba && bomba.hal == Bomba.Hal.Cozuldu) Para(800, "bomba kurulmuştu");
        Duyur($"{AD[kazanan]} RAUNDU KAZANDI\n<size={Mathf.RoundToInt(Screen.height / 60f)}>{neden}   ·   {skor0} – {skor1}</size>", BITIS - 0.5f);
        if (OyunSes.Ornek) OyunSes.Ornek.Cal(kazandik ? OyunSes.Ornek.telsizAtes : OyunSes.Ornek.telsiz, 0.7f);
        if (OyuncuHedef.Ornek && !OyuncuHedef.Ornek.Olu) oyuncuOncekiRauntOldu = false;
    }

    void MacBitir()
    {
        bitti = true; bitisT = 9f; Bot.Aktif = false; Kilitle(true);
        int kazanan = skor0 > skor1 ? 0 : 1;
        Duyur($"MAÇI {AD[kazanan]} KAZANDI\n{skor0} – {skor1}\n" + MacXp(kazanan == oyuncuTakim), 9f);
    }

    void RauntOldu(Asker a, int vuran)
    {
        if (SuFaz != Faz.Canli) return;
        if (Istatistik.Akis.Count > 0)
        {
            var son = Istatistik.Akis[Istatistik.Akis.Count - 1];
            if (son.katil == Istatistik.OyuncuAdi && a.takim != oyuncuTakim)
            {
                var sy = oyuncu.GetComponent<SilahYonetici>(); var s = sy ? sy.Aktif : null;
                int ek = s && s.yakin ? 1500 : (s && s.sacma > 1 ? 900 : 300);
                Para(ek, s && s.yakin ? "bıçakla öldürme" : "öldürme");
            }
        }
        if (izlenen == a) Invoke(nameof(SonrakiniIzle), 1.2f);
        gorevT = 0;
    }

    void BombaKuruldu(Bomba b) { kalan = b.Kalan; Duyur($"BOMBA KURULDU · {(b.Bolge == 0 ? "A" : "B")} BÖLGESİ", 3f); gorevT = 0; }
    void BombaCozuldu(Bomba b) { if (SuFaz == Faz.Canli) RauntBitir(0, "BOMBA ÇÖZÜLDÜ"); }
    void BombaPatladi(Bomba b) { if (SuFaz == Faz.Canli) RauntBitir(1, "BOMBA PATLADI"); }
    void RehineOldu(Rehine r, int vuran) { if (SuFaz == Faz.Canli) RauntBitir(vuran == 0 ? 1 : 0, "REHİNE ÖLDÜ"); }

    // ---------- satın alma ----------
    bool alimAcik;
    public bool AlimAcik => alimAcik;
    bool AlimYapilabilir
    {
        get
        {
            if (!RauntKipi || bitti || !OyuncuHedef.Ornek || OyuncuHedef.Ornek.Olu) return false;
            if (SuFaz == Faz.Hazirlik) return true;
            if (SuFaz != Faz.Canli || canliGecen > ALIM_SURE) return false;
            var dz = oyuncuTakim == 0 ? dogma0 : dogma1; var p = oyuncu.transform.position;
            return dz.Any(d => Vector3.Distance(d, p) < 10f);
        }
    }
    void AlimAc() { alimAcik = true; BodycamKontrol.Duraklatildi = true; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
    void AlimKapat()
    {
        if (!alimAcik) return; alimAcik = false;
        if (!OyunMenu.Acik) { BodycamKontrol.Duraklatildi = false; Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
    }

    struct Urun { public string ad, aciklama; public int fiyat; public System.Func<bool> uygun; public System.Action al; }
    Urun[] urunler;
    Urun[] Urunler()
    {
        if (urunler != null) return urunler;
        var sy = oyuncu.GetComponent<SilahYonetici>(); var can = oyuncu.GetComponent<OyuncuCan>();
        urunler = new[]
        {
            new Urun { ad = "TÜFEK (M4)", aciklama = "30 mermi · isabetli, dengeli", fiyat = 3100, uygun = () => sy && sy.Birincil != 0, al = () => sy.Ver(0) },
            new Urun { ad = "AK-74", aciklama = "30 mermi · güçlü, sert tepme", fiyat = 2700, uygun = () => sy && sy.Birincil != 3, al = () => sy.Ver(3) },
            new Urun { ad = "KRISS VECTOR", aciklama = "30 mermi · çok hızlı ateş · holo", fiyat = 2500, uygun = () => sy && sy.silahlar.Length > 5 && sy.silahlar[5] && sy.Birincil != 5, al = () => sy.Ver(5) },
            new Urun { ad = "MP5", aciklama = "30 mermi · kontrollü, sessiz", fiyat = 2100, uygun = () => sy && sy.silahlar.Length > 6 && sy.silahlar[6] && sy.Birincil != 6, al = () => sy.Ver(6) },
            new Urun { ad = "POMPALI", aciklama = "7 fişek · yakın mesafe", fiyat = 1200, uygun = () => sy && sy.Birincil != 2, al = () => sy.Ver(2) },
            new Urun { ad = "ZIRH + KASK", aciklama = "gövde hasarının yarısını emer", fiyat = 1000, uygun = () => can && (can.zirh < 99f || !can.kask), al = () => { can.zirh = 100; can.kask = true; } },
            new Urun { ad = "FLAŞ BOMBASI", aciklama = "kör eder, sağır eder · en çok 2", fiyat = 200, uygun = () => Firlatma.Ornek && Firlatma.Ornek.Alabilir(Firlatma.Tur.Flas), al = () => Firlatma.Ornek.Ekle(Firlatma.Tur.Flas) },
            new Urun { ad = "SİS BOMBASI", aciklama = "görüşü 15 sn keser", fiyat = 300, uygun = () => Firlatma.Ornek && Firlatma.Ornek.Alabilir(Firlatma.Tur.Sis), al = () => Firlatma.Ornek.Ekle(Firlatma.Tur.Sis) },
            new Urun { ad = "EL BOMBASI", aciklama = "parça tesirli · siper arkasını temizler", fiyat = 300, uygun = () => Firlatma.Ornek && Firlatma.Ornek.Alabilir(Firlatma.Tur.ElBombasi), al = () => Firlatma.Ornek.Ekle(Firlatma.Tur.ElBombasi) },
            new Urun { ad = "ÇÖZME KİTİ", aciklama = "bombayı 4 sn'de çöz", fiyat = 400, uygun = () => SecilenMod == Mod.Bomba && oyuncuTakim != SALDIRAN_BOMBA && !kit, al = () => kit = true },
        };
        return urunler;
    }

    GUIStyle aBaslik, aSatir, aKucuk;
    void SatinAlmaPaneli(float w, float h)
    {
        if (aBaslik == null)
        {
            aBaslik = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(h / 34f), fontStyle = FontStyle.Bold }; aBaslik.normal.textColor = Color.white;
            aSatir = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(h / 44f), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(16, 16, 4, 4) };
            aKucuk = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(h / 64f), alignment = TextAnchor.MiddleRight }; aKucuk.normal.textColor = new Color(0.75f, 0.75f, 0.72f);
        }
        float pw = w * 0.42f, ph = h * 0.66f, px = w * 0.06f, py = h * 0.17f;
        GUI.color = new Color(0.02f, 0.022f, 0.026f, 0.9f); GUI.DrawTexture(new Rect(px, py, pw, ph), Texture2D.whiteTexture);
        GUI.color = new Color(0.95f, 0.62f, 0.22f); GUI.DrawTexture(new Rect(px, py, 4, ph), Texture2D.whiteTexture); GUI.color = Color.white;
        GUI.Label(new Rect(px + 24, py + h * 0.015f, pw, h * 0.05f), "TEÇHİZAT", aBaslik);
        var pr = new GUIStyle(aBaslik) { alignment = TextAnchor.MiddleRight }; pr.normal.textColor = new Color(0.6f, 0.95f, 0.55f);
        GUI.Label(new Rect(px, py + h * 0.015f, pw - 24, h * 0.05f), $"PARA {para}", pr);
        float y = py + h * 0.08f, sh = h * Mathf.Min(0.058f, 0.52f / Mathf.Max(1, Urunler().Length));
        foreach (var u in Urunler())
        {
            bool uygun = u.uygun(), yeter = para >= u.fiyat;
            GUI.enabled = uygun && yeter;
            if (GUI.Button(new Rect(px + 20, y, pw - 40, sh - 6), $"{u.ad}", aSatir)) { para -= u.fiyat; u.al(); if (OyunSes.Ornek) OyunSes.Ornek.Cal(OyunSes.Ornek.sarjor, 0.4f); }
            GUI.enabled = true;
            var fs = new GUIStyle(aKucuk); fs.normal.textColor = !uygun ? new Color(0.45f, 0.45f, 0.45f) : (yeter ? new Color(0.6f, 0.95f, 0.55f) : new Color(0.95f, 0.45f, 0.4f));
            GUI.Label(new Rect(px + 20, y, pw - 60, sh - 6), $"{u.aciklama}     {(uygun ? u.fiyat.ToString() : "VAR")}", fs);
            y += sh;
        }
        var alt = new GUIStyle(aKucuk) { alignment = TextAnchor.MiddleCenter };
        string kalanAlim = SuFaz == Faz.Hazirlik ? $"{fazT + ALIM_SURE:F0}" : $"{ALIM_SURE - canliGecen:F0}";
        GUI.Label(new Rect(px, py + ph - h * 0.05f, pw, h * 0.04f), $"B / Esc: kapat   ·   alım süresi {kalanAlim} sn   ·   ölünce birincil silah ve teçhizat kaybedilir", alt);
    }

    // ---------- ölünce izleme: takım arkadaşının vücut kamerası ----------
    Asker izlenen; Transform kamEbeveyn; Vector3 kamYerel; Quaternion kamYerelDon; Quaternion izDon;

    void IzlemeyeGec() { if (!RauntKipi || SuFaz == Faz.Hazirlik) return; SonrakiniIzle(); }

    void SonrakiniIzle()
    {
        var takim = (oyuncuTakim == 0 ? takim0 : takim1).Where(a => a && !a.Olu && a.gameObject.activeInHierarchy).ToList();
        if (takim.Count == 0) { izlenen = null; return; }
        int i = izlenen ? (takim.IndexOf(izlenen) + 1) % takim.Count : 0;
        if (!izlenen && kam) { kamEbeveyn = kam.transform.parent; kamYerel = kam.transform.localPosition; kamYerelDon = kam.transform.localRotation; kam.transform.SetParent(null, true); }
        izlenen = takim[i]; izDon = izlenen.transform.rotation;
        foreach (var s in oyuncu.GetComponentsInChildren<HazirSilah>(true)) s.gameObject.SetActive(false);
        sinyalKaybi = -1;
    }

    void IzlemeyiBirak()
    {
        if (kamEbeveyn && kam) { kam.transform.SetParent(kamEbeveyn, false); kam.transform.localPosition = kamYerel; kam.transform.localRotation = kamYerelDon; }
        kamEbeveyn = null; izlenen = null;
    }

    void LateUpdate()
    {
        if (!izlenen || !kam) return;
        if (izlenen.Olu || !izlenen.gameObject.activeInHierarchy) return;
        var m = Mouse.current; if (m != null && m.leftButton.wasPressedThisFrame && !OyunMenu.Acik) SonrakiniIzle();
        // göğüs kamerası: üst göğüs + biraz önde; bakış nişan noktasına (nişan alırken) ya da gövde yönüne, yumuşak
        var gog = izlenen.Gogus ? izlenen.Gogus : izlenen.transform;
        var p = gog.position + izlenen.transform.forward * 0.16f + Vector3.up * 0.06f;
        var hedefDon = izlenen.nisanAgirlik > 0.4f ? Quaternion.LookRotation(izlenen.nisanNoktasi - p) : izlenen.transform.rotation * Quaternion.Euler(6f, 0, 0);
        izDon = Quaternion.Slerp(izDon, hedefDon, 1f - Mathf.Exp(-Time.deltaTime * 7f));
        kam.transform.SetPositionAndRotation(p, izDon * Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 7f) * 0.6f));
    }

    // ---------- botlara görev ----------
    float gorevT;
    Vector3 SaldiranDogma(int saldiran) => (saldiran == 0 ? dogma0 : dogma1)[0];

    static Vector3 YolAgina(Vector3 p, float r = 2.5f) => NavMesh.SamplePosition(p, out var h, r, ~0) ? h.position : p;

    /// <summary>Bir merkezin çevresinde i. tutma noktası (tehdit yönüne bakan yayda, yol ağında).</summary>
    Vector3 TutmaNoktasi(Vector3 merkez, int i, int n, float yaricap, Vector3 tehdit)
    {
        var y = tehdit - merkez; y.y = 0; float taban = Mathf.Atan2(y.x, y.z) * Mathf.Rad2Deg;
        float aci = taban + (n <= 1 ? 0 : Mathf.Lerp(-70f, 70f, i / (float)(n - 1))) + 180f + Random.Range(-15f, 15f);   // tehdidin TERS yanında, merkeze göre
        var p = merkez + Quaternion.Euler(0, aci, 0) * Vector3.forward * yaricap * Random.Range(0.6f, 1f);
        return YolAgina(p, 3f);
    }

    void GorevDagit() { gorevT = 0; GorevGuncelle(true); }

    void GorevGuncelle(bool bastan = false)
    {
        if (!RauntKipi || SuFaz == Faz.Bitis) return;
        if (SecilenMod == Mod.Bomba) BombaGorevleri(bastan); else RehineGorevleri(bastan);
    }

    void BombaGorevleri(bool bastan)
    {
        var sal = SALDIRAN_BOMBA == 0 ? takim0 : takim1; var sav = SALDIRAN_BOMBA == 0 ? takim1 : takim0;
        var salDogma = SaldiranDogma(SALDIRAN_BOMBA); var savDogma = SaldiranDogma(1 - SALDIRAN_BOMBA);
        var hedef = bombaBolge[Mathf.Clamp(hedefBolge, 0, bombaBolge.Length - 1)];
        var canliSal = sal.Where(a => a && !a.Olu).Select(a => a.GetComponent<Bot>()).Where(b => b).ToList();
        var canliSav = sav.Where(a => a && !a.Olu).Select(a => a.GetComponent<Bot>()).Where(b => b).ToList();
        if (bomba.hal == Bomba.Hal.Kuruldu)
        {
            var bp = bomba.transform.position;
            // saldıranlar: bombayı korur
            for (int i = 0; i < canliSal.Count; i++) if (bastan || canliSal[i].gorev != Bot.Gorev.Tut || Vector3.Distance(canliSal[i].gorevNokta, bp) > 12f)
                canliSal[i].GorevVer(Bot.Gorev.Tut, TutmaNoktasi(bp, i, canliSal.Count, 7f, savDogma), savDogma);
            // savunanlar: en yakını çözer, diğerleri yaklaşır
            if (canliSav.Count > 0)
            {
                var cozen = canliSav.OrderBy(b => Vector3.Distance(b.transform.position, bp)).First();
                bool oyuncuCozuyor = bomba.OyuncuCozuyor;
                foreach (var b in canliSav)
                {
                    if (b == cozen && !oyuncuCozuyor) { if (b.gorev != Bot.Gorev.Coz) b.GorevVer(Bot.Gorev.Coz, YolAgina(bp, 1.5f), bp); }
                    else if (b.gorev != Bot.Gorev.Git || Vector3.Distance(b.gorevNokta, bp) > 10f) b.GorevVer(Bot.Gorev.Git, TutmaNoktasi(bp, canliSav.IndexOf(b), canliSav.Count, 6f, salDogma), bp);
                }
            }
            return;
        }
        // bomba yerde: en yakın saldıran alır
        if (bomba.hal == Bomba.Hal.Yerde && canliSal.Count > 0 && !(oyuncuTakim == SALDIRAN_BOMBA && OyuncuHedef.Ornek && !OyuncuHedef.Ornek.Olu && Vector3.Distance(oyuncu.transform.position, bomba.transform.position) < 8f))
        {
            var alan = canliSal.OrderBy(b => Vector3.Distance(b.transform.position, bomba.transform.position)).First();
            if (alan.gorev != Bot.Gorev.BombaAl) alan.GorevVer(Bot.Gorev.BombaAl, YolAgina(bomba.transform.position, 1.5f), hedef);
        }
        // saldıranlar: taşıyan kurmaya, diğerleri hedef bölgeye (biri öbür bölgeyi yoklar)
        for (int i = 0; i < canliSal.Count; i++)
        {
            var b = canliSal[i]; var a = b.GetComponent<Asker>();
            if (bomba.hal == Bomba.Hal.Tasiniyor && bomba.TasiyanBot == a) { if (b.gorev != Bot.Gorev.Kur) b.GorevVer(Bot.Gorev.Kur, TutmaNoktasi(hedef, 0, 1, 1.8f, salDogma), savDogma, b.rota); continue; }
            if (b.gorev == Bot.Gorev.BombaAl) continue;
            if (bastan)
            {
                bool yoklayici = i == canliSal.Count - 1 && bombaBolge.Length > 1;
                var bolge = yoklayici ? bombaBolge[1 - hedefBolge] : hedef;
                b.GorevVer(Bot.Gorev.Git, TutmaNoktasi(bolge, i, canliSal.Count, 5f, savDogma), savDogma, b.rota);
            }
        }
        // savunanlar: iki bölgeye bölünür; oyuncunun takımındaysa oyuncunun gitmediği bölgeye ağırlık
        if (bastan)
            for (int i = 0; i < canliSav.Count; i++)
            {
                int bolge = i % Mathf.Max(1, bombaBolge.Length);
                canliSav[i].GorevVer(Bot.Gorev.Tut, TutmaNoktasi(bombaBolge[bolge], i / 2, 2, 5.5f, salDogma), salDogma);
            }
    }

    void RehineGorevleri(bool bastan)
    {
        var sal = SALDIRAN_REHINE == 0 ? takim0 : takim1; var sav = SALDIRAN_REHINE == 0 ? takim1 : takim0;
        var salDogma = SaldiranDogma(SALDIRAN_REHINE);
        var r = SuRehine; if (!r) return;
        var rp = r.transform.position;
        var canliSal = sal.Where(a => a && !a.Olu).Select(a => a.GetComponent<Bot>()).Where(b => b).ToList();
        var canliSav = sav.Where(a => a && !a.Olu).Select(a => a.GetComponent<Bot>()).Where(b => b).ToList();
        bool goturuluyor = r.hal == Rehine.Hal.Takip && r.Kurtarici;
        var goturen = goturuluyor ? r.Kurtarici.GetComponent<Bot>() : null;
        // saldıranlar
        for (int i = 0; i < canliSal.Count; i++)
        {
            var b = canliSal[i];
            if (b == goturen) { if (b.gorev != Bot.Gorev.Goturme) b.GorevVer(Bot.Gorev.Goturme, YolAgina(kurtarmaMerkez), kurtarmaMerkez); continue; }
            if (goturuluyor)
            {   // götürene eşlik: rehinenin çevresinde, kurtarma bölgesine doğru
                if (bastan || b.gorev != Bot.Gorev.Git || Vector3.Distance(b.gorevNokta, rp) > 9f) b.GorevVer(Bot.Gorev.Git, TutmaNoktasi(rp, i, canliSal.Count, 4f, kurtarmaMerkez), rp);
                continue;
            }
            if (r.hal == Rehine.Hal.Bekliyor)
            {
                // ilk ikisi rehineye, diğerleri çevreyi tutar
                if (i < 2) { if (b.gorev != Bot.Gorev.RehineAl || bastan) b.GorevVer(Bot.Gorev.RehineAl, YolAgina(rp, 1.5f), rp, i == 0 ? b.rota : null); }
                else if (bastan || b.gorev != Bot.Gorev.Git) b.GorevVer(Bot.Gorev.Git, TutmaNoktasi(rp, i, canliSal.Count, 8f, salDogma), rp, b.rota);
            }
        }
        // savunanlar: rehinenin çevresi + öne çıkan iki kişi
        if (bastan || goturuluyor)
            for (int i = 0; i < canliSav.Count; i++)
            {
                var b = canliSav[i];
                if (goturuluyor) { if (b.gorev != Bot.Gorev.Git || Vector3.Distance(b.gorevNokta, rp) > 8f) b.GorevVer(Bot.Gorev.Git, YolAgina(rp + (rp - kurtarmaMerkez).normalized * -3f, 4f), rp); }
                else if (i < 3) b.GorevVer(Bot.Gorev.Tut, TutmaNoktasi(rp, i, 3, 5.5f, salDogma), salDogma);
                else b.GorevVer(Bot.Gorev.Tut, TutmaNoktasi(Vector3.Lerp(rp, salDogma, 0.35f), i - 3, 2, 4f, salDogma), salDogma);
            }
    }

    // ---------- raunt arayüzü ----------
    GUIStyle rBuyuk, rOrta, rKucuk;
    void RauntArayuz(float w, float h)
    {
        if (rBuyuk == null)
        {
            rBuyuk = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(h / 30f), fontStyle = FontStyle.Bold, richText = true }; rBuyuk.normal.textColor = Color.white;
            rOrta = new GUIStyle(rBuyuk) { fontSize = Mathf.RoundToInt(h / 50f) };
            rKucuk = new GUIStyle(rBuyuk) { fontSize = Mathf.RoundToInt(h / 70f), fontStyle = FontStyle.Normal };
        }
        // üst şerit: skor, süre, yaşayanlar
        float bw = w * 0.36f, bx = (w - bw) / 2, by = h * 0.012f;
        GUI.color = new Color(0, 0, 0, 0.5f); GUI.DrawTexture(new Rect(bx, by, bw, h * 0.075f), Texture2D.whiteTexture); GUI.color = Color.white;
        bool kurulu = SecilenMod == Mod.Bomba && bomba && bomba.hal == Bomba.Hal.Kuruldu;
        string sure = SuFaz == Faz.Hazirlik ? $"{Mathf.CeilToInt(fazT)}" : (kurulu ? "<color=#FF5544>BOMBA</color>" : $"{(int)(Mathf.Max(0, kalan) / 60)}:{(int)(Mathf.Max(0, kalan) % 60):00}");
        GUI.Label(new Rect(bx, by, bw, h * 0.045f), $"<color=#73B8FF>{skor0}</color>     {sure}     <color=#FF8C6B>{skor1}</color>", rOrta);
        for (int t = 0; t < 2; t++)
        {
            int toplam = (t == 0 ? takim0 : takim1).Length, canli = CanliSay(t);
            for (int i = 0; i < toplam; i++)
            {
                float x = t == 0 ? bx + bw * 0.06f + i * h * 0.022f : bx + bw * 0.94f - (i + 1) * h * 0.022f;
                GUI.color = i < canli ? TR[t] : new Color(1, 1, 1, 0.15f); GUI.DrawTexture(new Rect(x, by + h * 0.05f, h * 0.016f, h * 0.016f), Texture2D.whiteTexture);
            }
        }
        GUI.color = Color.white;
        GUI.Label(new Rect(bx, by + h * 0.044f, bw, h * 0.03f), $"RAUNT {Raunt}  ·  {MOD_AD[(int)SecilenMod]}", rKucuk);
        // hazırlık
        if (SuFaz == Faz.Hazirlik)
            GUI.Label(new Rect(0, h * 0.70f, w, h * 0.05f), alimAcik ? "" : $"HAZIRLIK  {Mathf.CeilToInt(fazT)}   ·   <color=#F2A040>B</color>: teçhizat al", rOrta);
        else if (SuFaz == Faz.Canli && AlimYapilabilir && !alimAcik && canliGecen < ALIM_SURE)
            GUI.Label(new Rect(0, h * 0.95f, w, h * 0.03f), $"B: teçhizat al ({ALIM_SURE - canliGecen:F0} sn)", rKucuk);
        // görev satırı
        string gorev = "";
        if (SecilenMod == Mod.Bomba && bomba)
        {
            if (kurulu) gorev = (Mathf.Repeat(Time.time, 0.8f) < 0.5f ? "<color=#FF5544>●</color> " : "   ") + $"BOMBA KURULDU · {(bomba.Bolge == 0 ? "A" : "B")} BÖLGESİ";
            else if (bomba.Oyuncuda) gorev = BolgeBul(oyuncu.transform.position) >= 0 ? "<color=#F2A040>BÖLGEDESİN · F basılı tut: kur</color>" : "BOMBA SENDE";
            else if (bomba.hal == Bomba.Hal.Yerde) gorev = oyuncuTakim == SALDIRAN_BOMBA ? "BOMBA YERDE" : "";
        }
        else if (SecilenMod == Mod.Rehine && SuRehine)
        {
            var r = SuRehine;
            if (r.Olu) gorev = "REHİNE ÖLDÜ";
            else if (r.hal == Rehine.Hal.Takip) gorev = r.Kurtarici == oyuncu.transform ? "REHİNE SENİ TAKİP EDİYOR" : "REHİNE GÖTÜRÜLÜYOR";
        }
        if (gorev != "") GUI.Label(new Rect(bx, by + h * 0.08f, bw, h * 0.03f), gorev, rKucuk);
        // para (sol alt) ve son kazanç
        if (OyuncuHedef.Ornek && !OyuncuHedef.Ornek.Olu)
        {
            var sol = new GUIStyle(rOrta) { alignment = TextAnchor.MiddleLeft };
            GUI.Label(new Rect(w * 0.02f, h * 0.90f, w * 0.3f, h * 0.04f), $"<color=#9BE58A>{para}</color>", sol);
            if (paraYaziT > 0) { GUI.color = new Color(1, 1, 1, Mathf.Clamp01(paraYaziT)); GUI.Label(new Rect(w * 0.02f, h * 0.865f, w * 0.4f, h * 0.03f), paraYazi, new GUIStyle(rKucuk) { alignment = TextAnchor.MiddleLeft }); GUI.color = Color.white; }
            var can = oyuncu.GetComponent<OyuncuCan>();
            if (can && can.zirh > 0) GUI.Label(new Rect(w * 0.02f, h * 0.935f, w * 0.3f, h * 0.03f), $"ZIRH {can.zirh:F0}{(can.kask ? " · KASK" : "")}", new GUIStyle(rKucuk) { alignment = TextAnchor.MiddleLeft });
        }
        // izleme
        if (izlenen && OyuncuHedef.Ornek && OyuncuHedef.Ornek.Olu)
        {
            GUI.color = new Color(0, 0, 0, 0.45f); GUI.DrawTexture(new Rect(w * 0.35f, h * 0.88f, w * 0.3f, h * 0.06f), Texture2D.whiteTexture); GUI.color = Color.white;
            GUI.Label(new Rect(w * 0.35f, h * 0.88f, w * 0.3f, h * 0.035f), $"İZLENİYOR · {izlenen.ad}", rOrta);
            GUI.Label(new Rect(w * 0.35f, h * 0.912f, w * 0.3f, h * 0.025f), "sol tık: sonraki takım arkadaşı", rKucuk);
        }
    }
}
