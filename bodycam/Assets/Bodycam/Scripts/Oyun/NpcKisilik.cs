using UnityEngine;

// NPC kişiliği: her sivil/şüpheli için farklı animasyon seti ve davranış parametreleri (editörde NpcKurucu tohumla doldurur).
//  • setler: rol başına birden çok klip varyantı (korku bekleme 3–4 çeşit, saklanma, kaçış, yalvarma, öfke, oturma, yaralı…)
//  • kişi bu varyantlardan birini seçer (tohum), arada başka varyanta geçer; hız ve faz kişiye özel
//  • tepki gecikmesi, titreme, ifade yoğunluğu/asimetri, eller havada / diz çökme stili, ağlama eğilimi, başlangıç etkinliği
public class NpcKisilik : MonoBehaviour
{
    public enum Etkinlik { Bekle, Konus, Oturma, Uyu, Telefon, Sigara, Volta, Rastgele, Cay }
    public int tohum;
    public Sivil.RolKlip[] setler = new Sivil.RolKlip[0];
    [Header("Zaman")]
    [Range(0.7f, 1.3f)] public float hiz = 1f;                 // animasyon hızı çarpanı
    [Range(0f, 1.5f)] public float tepkiGecikmesi = 0.35f;     // sesi duyunca tepkiye kadar (sn)
    [Header("Beden")]
    [Range(0f, 1f)] public float titreme = 0.5f;               // korkuda el/kol titremesi
    [Range(0, 2)] public int elStili;                          // 0 avuçlar yukarıda, 1 dirsek kırık "ateş etme", 2 asimetrik (bir el yüksekte)
    [Range(0, 2)] public int dizStili;                         // 0 dik diz çökme, 1 topuklara oturma, 2 tek diz (çekingen)
    [Range(0f, 1f)] public float basEgme = 0.5f;               // teslimde başını eğme
    [Range(0f, 1f)] public float cesaret = 0.5f;               // düşükse çabuk siner, yüksekse direnir
    [Range(0f, 1f)] public float aglamaEgilimi = 0.3f;
    [Header("Yüz")]
    [Range(0.6f, 1.4f)] public float ifadeYogunlugu = 1f;
    [Range(-0.4f, 0.4f)] public float asimetri;
    [Range(0.6f, 1.5f)] public float kirpmaHizi = 1f;
    [Range(-1f, 1f)] public float dinlenmeYuzu;                // −1 somurtkan … +1 güler yüzlü
    [Header("Ses")]
    [Range(0.8f, 1.25f)] public float perde = 1f;
    [Header("Başlangıç")]
    public Etkinlik baslangic = Etkinlik.Rastgele;
    public Transform telefon, sigara, cay;                     // el donanımları (NpcKurucu ekler, kapalı)

    /// <summary>Tohumdan rastgele kişilik değerleri.</summary>
    public void Rastgele(int t, bool supheli)
    {
        tohum = t; var r = new System.Random(t * 7919 + 13);
        float R() => (float)r.NextDouble();
        hiz = 0.88f + R() * 0.24f; tepkiGecikmesi = 0.12f + R() * (supheli ? 0.4f : 0.8f);
        titreme = supheli ? 0.2f + R() * 0.5f : 0.45f + R() * 0.55f; float es = R(); elStili = es < 0.6f ? 1 : (es < 0.8f ? 0 : 2);   // çoğunluk "kale direği" (kollar yana açık, avuçlar öne) dizStili = r.Next(3); basEgme = R();
        cesaret = supheli ? 0.4f + R() * 0.6f : R() * 0.7f; aglamaEgilimi = supheli ? R() * 0.25f : R() * 0.9f;
        ifadeYogunlugu = 0.8f + R() * 0.4f; asimetri = (R() - 0.5f) * 0.5f; kirpmaHizi = 0.75f + R() * 0.6f; dinlenmeYuzu = (R() - 0.5f) * 1.4f;
        perde = 0.9f + R() * 0.22f;
    }

    /// <summary>Bu rol için kişinin seçtiği klip (varyant: 0 kendi seçimi, 1+ diğerleri sırayla).</summary>
    public AnimationClip Klip(Sivil.Rol rol, int varyant = 0)
    {
        foreach (var s in setler)
        {
            if (s.rol != rol || s.klipler == null || s.klipler.Length == 0) continue;
            int i = (Mathf.Abs(tohum * 31 + (int)rol * 7) + varyant) % s.klipler.Length;
            return s.klipler[i];
        }
        return null;
    }
    public int VaryantSayisi(Sivil.Rol rol) { foreach (var s in setler) if (s.rol == rol && s.klipler != null) return s.klipler.Length; return 0; }
    public string KlipAdi(Sivil.Rol rol, int varyant = 0) { var c = Klip(rol, varyant); return c ? c.name : null; }
}
