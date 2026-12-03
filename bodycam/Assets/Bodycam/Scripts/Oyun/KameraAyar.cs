using UnityEngine;
using UnityEngine.Rendering;

// Vücut kamerası efektleri (menü → Ayarlar → Kamera). Varsayılan KAPALI (temiz görüntü); isteyen açar.
//   HAFİF    : hafif balıkgözü, gölgede ince gren, hafif keskinleştirme, kayıt damgası
//   GERÇEKÇİ : belirgin balıkgözü + kenar renk sapması, karanlıkta sensör gürültüsü, kamera keskinleştirmesi, köşe kararması, damga
//   ÖZEL     : kaydırıcılarla
public static class KameraAyar
{
    public static readonly string[] HAZIR = { "KAPALI (TEMİZ)", "HAFİF", "GERÇEKÇİ", "ÖZEL" };
    static readonly float[] LENS = { 0f, 0.35f, 0.8f }, GREN = { 0f, 0.35f, 0.75f }, KESKIN = { 0f, 0.25f, 0.55f }, KARARMA = { 0f, 0.18f, 0.32f };
    public static int Hazir { get => Mathf.Clamp(PlayerPrefs.GetInt("kamhazir", 0), 0, 3); set => PlayerPrefs.SetInt("kamhazir", Mathf.Clamp(value, 0, 3)); }
    static float Al(string k, float[] d) => Hazir < 3 ? d[Hazir] : PlayerPrefs.GetFloat(k, d[2]);
    public static float Lens { get => Al("kamlens", LENS); set { OzeleGec(); PlayerPrefs.SetFloat("kamlens", value); } }
    public static float Gren { get => Al("kamgren", GREN); set { OzeleGec(); PlayerPrefs.SetFloat("kamgren", value); } }
    public static float Keskin { get => Al("kamkeskin", KESKIN); set { OzeleGec(); PlayerPrefs.SetFloat("kamkeskin", value); } }
    public static float Kararma => Hazir < 3 ? KARARMA[Hazir] : 0.12f + Lens * 0.2f;
    public static bool Damga { get => Hazir == 0 ? false : (Hazir < 3 || PlayerPrefs.GetInt("kamdamga", 1) == 1); set { OzeleGec(); PlayerPrefs.SetInt("kamdamga", value ? 1 : 0); } }

    static void OzeleGec()
    {
        if (Hazir == 3) return;
        int h = Hazir;   // şimdiki hazır ayarın değerlerini özel olarak kopyala, sonra özel kipe geç
        PlayerPrefs.SetFloat("kamlens", LENS[h]); PlayerPrefs.SetFloat("kamgren", GREN[h]); PlayerPrefs.SetFloat("kamkeskin", KESKIN[h]); PlayerPrefs.SetInt("kamdamga", h > 0 ? 1 : 0);
        Hazir = 3;
    }

    public static void Uygula()
    {
        var v = System.Array.Find(Object.FindObjectsByType<Volume>(FindObjectsSortMode.None), x => x.isGlobal);
        if (v && v.profile.TryGet<BodycamSikistirma>(out var b))
        {
            bool acik = Lens > 0.001f || Gren > 0.001f || Keskin > 0.001f || Damga;
            b.active = true;
            b.yogunluk.Override(acik ? 1f : 0f); b.lens.Override(Lens); b.parazit.Override(Gren); b.keskinlik.Override(Keskin); b.kararma.Override(Kararma);
            b.bloklanma.Override(0f); b.renkKaymasi.Override(0f);
        }
        var kam = Camera.main; if (!kam) return;
        var d = kam.GetComponent<BodycamArayuz>();
        if (Damga)
        {
            if (!d) d = kam.gameObject.AddComponent<BodycamArayuz>();
            var an = System.DateTime.Now; d.yil = an.Year; d.ay = an.Month; d.gun = an.Day; d.saat = an.Hour; d.dakika = an.Minute; d.saniye = an.Second;
            int t = OyuncuHedef.Ornek ? OyuncuHedef.Ornek.takim : 0;
            d.birim = t == 0 ? "OH BIRIM 4  K-1147" : "SG GRUP 2  K-2291";
            d.olcek = Mathf.Clamp(Mathf.RoundToInt(Screen.height / 360f), 2, 4);
            d.enabled = true; d.Yenile();
        }
        else if (d) d.enabled = false;
    }
}
