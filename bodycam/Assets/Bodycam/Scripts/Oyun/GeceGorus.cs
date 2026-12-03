using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

// Gece görüş gözlüğü (N): yeşil fosfor (ayarlardan beyaz fosfor), ışık yükseltme, tüp çerçevesi (yuvarlak kararma), yoğun gren,
// parlak ışıkta beyazlama. Açıkken kaskın kızılötesi aydınlatıcısı (geniş, yumuşak ışık) çalışır; flaş patlaması çok daha uzun kör eder.
// Yalnız gözlük takılı haritalarda (baskın) kullanılabilir: GeceGorus.Takili.
public class GeceGorus : MonoBehaviour
{
    public static GeceGorus Ornek;
    public static bool Takili;                    // görev gözlüğü veriyor mu
    public static bool BeyazFosfor { get => PlayerPrefs.GetInt("beyazfosfor", 0) == 1; set => PlayerPrefs.SetInt("beyazfosfor", value ? 1 : 0); }
    public bool Acik { get; private set; }
    Light ir; float gecis; BodycamSikistirma efekt; float eskiYog;

    void Awake() { Ornek = this; }

    void Start()
    {
        var kam = Camera.main; if (!kam) return;
        ir = new GameObject("KizilotesiAydinlatici").AddComponent<Light>(); ir.transform.SetParent(kam.transform, false); ir.transform.localPosition = new Vector3(0.05f, 0.08f, 0.05f);
        ir.gameObject.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>();
        ir.type = LightType.Spot; ir.lightUnit = LightUnit.Lumen; ir.intensity = 900; ir.spotAngle = 95; ir.innerSpotAngle = 40; ir.range = 22; ir.color = new Color(0.9f, 0.95f, 1f); ir.shadows = LightShadows.None; ir.enabled = false;
        var v = System.Array.Find(FindObjectsByType<Volume>(FindObjectsSortMode.None), x => x.isGlobal);
        if (v) v.profile.TryGet(out efekt);
    }

    void Update()
    {
        var k = Keyboard.current;
        if (Takili && k != null && k.nKey.wasPressedThisFrame && !OyunMenu.Acik && !(OyuncuHedef.Ornek && OyuncuHedef.Ornek.Olu)) Degistir();
        if (!Takili && Acik) Degistir();
        gecis = Mathf.MoveTowards(gecis, Acik ? 1f : 0f, Time.deltaTime * 3.5f);   // açılırken ~0,3 sn parlaklık oturur
        if (efekt != null)
        {
            efekt.gece.Override(gecis); efekt.geceBeyaz.Override(BeyazFosfor ? 1f : 0f);
            if (gecis > 0.001f) efekt.yogunluk.Override(1f);
            else if (efekt.yogunluk.value > 0 && !KameraEfektiAcik()) efekt.yogunluk.Override(0f);
        }
        if (ir) ir.enabled = gecis > 0.5f;
    }

    static bool KameraEfektiAcik() => KameraAyar.Lens > 0.001f || KameraAyar.Gren > 0.001f || KameraAyar.Keskin > 0.001f || KameraAyar.Damga;

    public void Degistir()
    {
        Acik = !Acik;
        var s = OyunSes.Ornek; if (s) s.Cal(Acik ? s.geceAc : s.geceKapa, 0.6f);
    }
}
