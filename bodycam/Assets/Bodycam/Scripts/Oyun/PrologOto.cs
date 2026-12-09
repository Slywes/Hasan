using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// <summary>
/// Prolog otomatik oynanış (yalnız editör testi, PlayerPrefs "prologoto"=1).
/// Sanal klavye/fare oyunun kendi kontrollerini sürer: aşamaya göre hedefe NavMesh yoluyla yürür, görünen düşmana nişan alıp ateş eder,
/// köylüye bakıp bağırır (F), bodrumda rehinelere ulaşır, konvoya ve helikoptere gider. Oyuncu ölmez.
/// Mantık kipi: kamera kapalı, hızlı; her aşama değişimi + takılma "PROLOGOTO" satırı olarak loglanır, sonunda özet.
/// Video kipi (PlayerPrefs "prologoto_video"=1): oyun zamanı 24 fps sabit adım, her kare (HUD dahil) Logs/prologvideo/kare_*.jpg.
/// </summary>
public class PrologOto : MonoBehaviour
{
    public static bool Calisiyor;
    const int FPS = 24, W = 1280, H = 720;
    bool video; float sinir, t; string klasor = "Logs/prologvideo";
    Keyboard kb; Mouse ms; RenderTexture rt; Texture2D tex; int kare;
    PrologAkisi akis; Transform o; Camera kam;
    int sonFaz = -1, takilmaSay; Vector3? sonKareKonum; float yT, yOnce; float durumT, gorunmezT; Vector3? dolas; float fazT, takilT; Vector3 sonKonum; int yolI; Vector3[] yol; Vector3 yolHedef; float yolT;
    Asker dusman; float taramaT, atesSure; bool fBasildi;
    readonly System.Text.StringBuilder ozet = new System.Text.StringBuilder();

    void Awake()
    {
        if (PlayerPrefs.GetInt("prologoto", 0) != 1) { enabled = false; return; }
        video = PlayerPrefs.GetInt("prologoto_video", 0) == 1;
        sinir = PlayerPrefs.GetFloat("prologoto_sure", video ? 240f : 1200f);
        PlayerPrefs.DeleteKey("prologoto"); PlayerPrefs.DeleteKey("prologoto_video"); PlayerPrefs.DeleteKey("prologoto_sure"); PlayerPrefs.Save();
        Asker.OlduOlay += a => Log($"oldu {a.name} takım={a.takim} vuran={a.SonVuranTakim} konum={a.transform.position:F1}");   // kim, kimin elinden
        Calisiyor = true;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        kb = InputSystem.AddDevice<Keyboard>("OtoKlavye"); ms = InputSystem.AddDevice<Mouse>("OtoFare"); kb.MakeCurrent(); ms.MakeCurrent();
        if (video) Time.captureFramerate = FPS;        // video: oyun zamanı sabit adımla (yazılımsal GPU yavaş olsa da akıcı)
        // mantık kipi: gerçek zaman (replikler gerçek saniyeyle bekler; sabit adım oyun zamanını kat kat hızlandırıyordu)
        if (video)
        {
            if (Directory.Exists(klasor)) Directory.Delete(klasor, true); Directory.CreateDirectory(klasor);
            rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32); tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        }
        Debug.Log($"PROLOGOTO basladi video={video} sinir={sinir}");
    }

    IEnumerator Start()
    {
        yield return null;
        akis = PrologAkisi.Ornek; var k = FindFirstObjectByType<BodycamKontrol>(); o = k ? k.transform : null; kam = Camera.main;
        var can = FindFirstObjectByType<OyuncuCan>(); if (can) can.YenidenDog(9999f);
        if (!video && kam) kam.cullingMask = 0;           // mantık kipi: çizim yok, hızlı (kamera açık kalır: Camera.main gerekli)
        sonKonum = o ? o.position : Vector3.zero;
    }

    void LateUpdate()
    {
        if (!video || !o) return;
        var k = Camera.main; if (!k) return;
        var eski = k.targetTexture; k.targetTexture = rt; k.Render(); k.targetTexture = eski;
        var on = RenderTexture.active; RenderTexture.active = rt;
        if (VantaHUD.Ornek) { GL.PushMatrix(); GL.LoadPixelMatrix(0, W, H, 0); VantaHUD.Ornek.Ciz(W, H); GL.PopMatrix(); }
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(); RenderTexture.active = on;
        File.WriteAllBytes(Path.Combine(klasor, $"kare_{kare:00000}.jpg"), tex.EncodeToJPG(90)); kare++;
        if (kare % 96 == 0) Debug.Log($"PROLOGOTO kare={kare} t={t:F1} faz={(akis ? akis.Faz : -1)}");
    }

    void Log(string m) { var s = $"PROLOGOTO t={t:F1} {m}"; Debug.Log(s); ozet.AppendLine(s); }

    /// <summary>Aşamaya göre gidilecek nokta (null: yerinde kal, etrafı tara).</summary>
    Vector3? Hedef(int faz)
    {
        switch (faz)
        {
            case 1: return akis.kapiNokta;
            case 2: return akis.kapiNokta;                                 // Marcus'un işaretini bekle
            case 3: return EnYakin(akis.milisPazar) ?? akis.pazarBakis;
            case 4: return akis.pazarBakis;
            case 5: return akis.koylu && akis.koylu.isActiveAndEnabled ? akis.koylu.transform.position : akis.sokakNokta;
            case 6: case 7: return akis.koylu && akis.koylu.isActiveAndEnabled && (akis.koylu.transform.position - o.position).magnitude > 6f ? akis.koylu.transform.position : (Vector3?)null;
            case 8: return akis.avluNokta;                                 // aşama avluya varınca ilerler; çatıdaki milisleri görünce vurur
            case 9: return akis.merdivenNokta;
            case 10: return EnYakin(akis.milisBodrum) ?? akis.rehineNokta;
            case 11: return null;
            case 12: return akis.konvoyNokta;
            default: return EnYakin(akis.milisTakviye) ?? (akis.patlama && akis.patlama.enabled ? akis.patlama.transform.position : akis.heliNokta);
        }
    }

    void Durum(int faz)
    {
        var g = faz <= 4 ? akis.milisPazar : faz <= 7 ? akis.milisSokak : faz <= 9 ? akis.milisAvlu : faz <= 11 ? akis.milisBodrum : akis.milisTakviye;
        var sb = new System.Text.StringBuilder($"durum faz={faz} oyuncu={o.position:F1} marcus={(akis.marcus ? akis.marcus.position.ToString("F1") : "-")} |");
        if (g != null) foreach (var a in g)
        {
            if (!a) continue; var b = a.GetComponent<Bot>(); var kp = (Camera.main ? Camera.main.transform.position : o.position + Vector3.up * 1.6f);
            var gp = a.Gogus ? a.Gogus.position : a.transform.position + Vector3.up * 1.3f;
            bool gor = !Physics.Linecast(kp, gp, out var hh, ~0, QueryTriggerInteraction.Ignore) || hh.collider.transform.IsChildOf(a.transform);
            sb.Append($" {a.name}: olu={a.Olu} aktif={a.gameObject.activeInHierarchy} pusu={(b ? b.pusu : false)} bot={(b ? b.enabled : false)} mesafe={(a.transform.position - o.position).magnitude:F1} gorus={gor} konum={a.transform.position:F1};");
        }
        Log(sb.ToString());
    }

    Vector3? EnYakin(Asker[] g)
    {
        if (g == null) return null; Asker en = null; float d = 1e9f;
        foreach (var a in g) if (a && a.gameObject.activeInHierarchy && !a.Olu) { float m = (a.transform.position - o.position).sqrMagnitude; if (m < d) { d = m; en = a; } }
        if (!en) return null;
        var p = en.transform.position;
        // çatıdaki düşman: yol çatıya yetişmez → binanın dibindeki zemine git (oradan yukarı nişan alınır)
        if (p.y - o.position.y > 2f && NavMesh.SamplePosition(new Vector3(p.x, o.position.y, p.z), out var zh, 8f, NavMesh.AllAreas)) p = zh.position;
        return p;
    }

    void Update()
    {
        t += Time.deltaTime;
        if (!o || !akis) return;
        if (!kam) kam = Camera.main;
        var kt = kam ? kam.transform : o;
        int faz = akis.Faz;
        if (faz != sonFaz) { Log($"faz {sonFaz} → {faz} konum={o.position:F1}"); sonFaz = faz; fazT = 0; yol = null; takilmaSay = 0; }
        fazT += Time.deltaTime;
        if (sonKareKonum.HasValue && (o.position - sonKareKonum.Value).magnitude > 1.5f)   // tek karede >1,5 m: ışınlanma/fırlatılma (çatıya çıkma nedeni?)
        {
            var ccS = o.GetComponent<CharacterController>(); var sb3 = new System.Text.StringBuilder();
            if (ccS) foreach (var c in Physics.OverlapCapsule(sonKareKonum.Value + Vector3.up * ccS.radius, sonKareKonum.Value + Vector3.up * (ccS.height - ccS.radius), ccS.radius + 0.05f, ~0, QueryTriggerInteraction.Ignore))
                if (c != ccS && !c.transform.IsChildOf(o)) sb3.Append(Yol(c.transform)).Append(' ');
            string alt = Physics.Raycast(o.position + Vector3.up * 0.3f, Vector3.down, out var ah, 3f, ~0, QueryTriggerInteraction.Ignore) ? $"{Yol(ah.collider.transform)}@{ah.distance:F2}" : "-";
            var bk = o.GetComponent<BodycamKontrol>();
            Log($"SICRAMA {sonKareKonum.Value:F1} → {o.position:F1} faz={faz} dt={Time.deltaTime:F3} cc={(ccS ? ccS.enabled : false)} asma={(bk ? bk.EngelAsiyor : false)} altında={alt} içinde={sb3}");
        }
        sonKareKonum = o.position;
        if ((yT -= Time.deltaTime) <= 0f) { if (Mathf.Abs(o.position.y - yOnce) > 1.0f) Log($"YUKSEKLIK {yOnce:F1} → {o.position.y:F1} konum={o.position:F1} faz={faz}"); yOnce = o.position.y; yT = 1f; }
        if (akis.Bitti) { Bitir("PROLOG BITTI"); return; }
        if (t > sinir) { Bitir($"SURE DOLDU faz={faz}"); return; }
        if (fazT > 70f && faz != 11)
        {
            var hd = Hedef(faz); string yb = yol == null ? "yol yok" : $"yol {yol.Length} köşe, sıradaki {yolI}={yol[Mathf.Min(yolI, yol.Length - 1)]:F1}";
            bool ayak = NavMesh.SamplePosition(o.position, out var an, 3f, NavMesh.AllAreas), hdf = hd.HasValue && NavMesh.SamplePosition(hd.Value, out var bn, 6f, NavMesh.AllAreas);
            var pth = new NavMeshPath(); string st = ayak && hdf ? (NavMesh.CalculatePath(an.position, NavMesh.SamplePosition(hd.Value, out var cn, 6f, NavMesh.AllAreas) ? cn.position : hd.Value, NavMesh.AllAreas, pth) ? pth.status.ToString() : "hesaplanamadı") : "örnek yok";
            // önündeki engel: sıradaki yol köşesine doğru kapsül taraması (ne takıyor?)
            string engel = "yok"; var cc = o.GetComponent<CharacterController>();
            if (cc && yol != null) { var ileri = yol[Mathf.Min(yolI, yol.Length - 1)] - o.position; ileri.y = 0;
                if (ileri.sqrMagnitude > 0.01f) { var alt = o.position + cc.center + Vector3.up * (-cc.height * 0.5f + cc.radius); var ust = alt + Vector3.up * (cc.height - 2 * cc.radius);
                    var hs = Physics.CapsuleCastAll(alt, ust, cc.radius * 0.95f, ileri.normalized, 1.5f, ~0, QueryTriggerInteraction.Ignore); var sb2 = new System.Text.StringBuilder();
                    foreach (var h in hs) if (h.collider != cc && !h.collider.transform.IsChildOf(o)) sb2.Append($"{Yol(h.collider.transform)}@{h.distance:F2}(n.y={h.normal.y:F2}) ");
                    if (sb2.Length > 0) engel = sb2.ToString(); } }
            TakilmaKaresi($"takildi_{(int)t:000}_faz{faz}");
            Log($"TAKILDI faz={faz} {fazT:F0} sn konum={o.position:F1} hedef={hd} {yb} navAyak={ayak} navHedef={hdf} yolDurum={st} dusman={(dusman ? dusman.name : "-")} engel={engel}"); fazT = 0;
            // aynı fazda ikinci takılma: testin sonuna gidebilmek için hedefe doğru en yakın yol noktasına ışınla (BULGU olarak kayda geçer, gizlenmez)
            if (++takilmaSay >= 2 && hd.HasValue && hdf)
            {
                var hedefN = NavMesh.SamplePosition(hd.Value, out var hn, 6f, NavMesh.AllAreas) ? hn.position : hd.Value;
                var yeni = hedefN; var pth2 = new NavMeshPath();
                if (ayak && NavMesh.CalculatePath(an.position, hedefN, NavMesh.AllAreas, pth2) && pth2.corners.Length > 0) yeni = hedefN;   // doğrudan hedefe (bir köşe ileri ışınlamak aynı yerde yeniden takılıyordu)
                var cc2 = o.GetComponent<CharacterController>(); if (cc2) cc2.enabled = false; o.position = yeni + Vector3.up * 0.1f; if (cc2) cc2.enabled = true;
                Log($"BULGU ışınlandı faz={faz} {an.position:F1} → {yeni:F1} (gerçek oyuncu burada takılabilir mi? bakılacak)"); takilmaSay = 0; yol = null;
            }
        }

        durumT += Time.deltaTime;
        if (durumT > 30f) { durumT = 0; Durum(faz); }

        // düşman taraması
        taramaT -= Time.deltaTime;
        if (taramaT <= 0)
        {
            taramaT = 0.25f; dusman = null; float enIyi = 1e9f;
            foreach (var a in Bot.Hepsi)
            {
                if (!a || !a.Asker || a.Asker.Olu || a.Asker.takim == 0 || !a.gameObject.activeInHierarchy || a.pusu) continue;
                var hp = (a.Asker.Gogus ? a.Asker.Gogus.position : a.transform.position + Vector3.up * 1.3f); var yon = hp - kt.position; float m = yon.magnitude;
                if (m > 35f) continue;
                if (Physics.Raycast(kt.position, yon / m, out var h, m, ~0, QueryTriggerInteraction.Ignore) && !h.collider.transform.IsChildOf(a.transform)) continue;
                if (m < enIyi) { enIyi = m; dusman = a.Asker; }
            }
        }

        var tuslar = new System.Collections.Generic.List<Key>(); bool sag = false, sol = false;
        float hedefYaw = o.eulerAngles.y, hedefEgim = 4f;
        if (dusman)   // pusudaki milisler taramaya girmez: erken ateş yok
        {
            var hp = dusman.Gogus ? dusman.Gogus.position : dusman.transform.position + Vector3.up * 1.25f; var yon = hp - kt.position;
            hedefYaw = Mathf.Atan2(yon.x, yon.z) * Mathf.Rad2Deg; hedefEgim = -Mathf.Atan2(yon.y, new Vector2(yon.x, yon.z).magnitude) * Mathf.Rad2Deg;
            sag = true;
            float hata = Mathf.Abs(Mathf.DeltaAngle(kt.eulerAngles.y, hedefYaw)) + Mathf.Abs(Mathf.DeltaAngle(kt.eulerAngles.x, hedefEgim));
            atesSure = hata < 3f ? atesSure + Time.deltaTime : 0f;
            if (atesSure > 0.2f) sol = (Time.frameCount / 3) % 4 != 3;
            var s = FindFirstObjectByType<SilahYonetici>(); if (s && s.Aktif && s.Aktif.mermi == 0) tuslar.Add(Key.R);
        }
        else
        {
            atesSure = 0;
            // köylü: yüzüne bak, bağır
            if ((faz == 6 || (faz == 5 && (akis.koylu ? (akis.koylu.transform.position - o.position).magnitude : 99f) < 8f)) && akis.koylu && akis.koylu.isActiveAndEnabled && (akis.koylu.transform.position - o.position).magnitude < 12f)   // faz 5: önce 10 m'ye yaklaş (sahne tetiklensin)
            {
                var yon = akis.koylu.transform.position + Vector3.up * 1.4f - kt.position;
                hedefYaw = Mathf.Atan2(yon.x, yon.z) * Mathf.Rad2Deg; hedefEgim = -Mathf.Atan2(yon.y, new Vector2(yon.x, yon.z).magnitude) * Mathf.Rad2Deg;
                bool bak = Mathf.Abs(Mathf.DeltaAngle(kt.eulerAngles.y, hedefYaw)) < 4f;
                if (bak && Etkilesim.Ornek && Etkilesim.Ornek.BagirHedefi && !fBasildi) { tuslar.Add(Key.F); fBasildi = true; Log("bagir (F)"); }
                else if (fBasildi && Time.frameCount % 40 == 0) fBasildi = false;
            }
            else
            {
                var h = Hedef(faz);
                // hedef düşmansa ve 10 sn'dir görünmüyorsa: etrafından dolaşacak bir NavMesh noktası seç (siper arkasını gör)
                gorunmezT = dusman ? 0f : gorunmezT + Time.deltaTime;
                var grup = faz == 3 ? akis.milisPazar : faz == 10 ? akis.milisBodrum : faz >= 13 ? akis.milisTakviye : null;
                bool dusmanHedef = grup != null && EnYakin(grup).HasValue;   // hedef gerçekten canlı bir düşmansa dolaş (hepsi ölünce eski dolaşma noktasında takılıyordu)
                if (!dusmanHedef) dolas = null;
                if (dusmanHedef && h.HasValue && gorunmezT > 10f && (h.Value - o.position).magnitude < 32f)   // çatıdaki milis: yol yetişmez, etrafında görüş noktası ara
                {
                    if (!dolas.HasValue || (dolas.Value - o.position).magnitude < 1.2f)
                    {
                        float ac = Random.Range(0f, Mathf.PI * 2f); var aday = h.Value + new Vector3(Mathf.Cos(ac), 0, Mathf.Sin(ac)) * Random.Range(4f, 12f);
                        dolas = NavMesh.SamplePosition(aday, out var nh, 3f, NavMesh.AllAreas) && Mathf.Abs(nh.position.y - h.Value.y) < 1.5f ? nh.position : (Vector3?)null;   // aynı katta (bodrumdaki düşman için avlu seçiliyordu)
                        if (dolas.HasValue) Log($"dolaş → {dolas.Value:F1}");
                    }
                    if (dolas.HasValue) h = dolas;
                }
                else if (gorunmezT == 0f) dolas = null;
                if (h.HasValue)
                {
                    var nokta = YolNoktasi(h.Value);
                    var fark = nokta - o.position; fark.y = 0;
                    if (fark.magnitude > 0.3f)   // köşe atlama eşiği (0,5) bundan büyük olmalı: yoksa 0,5–0,6 m'de ne yürür ne köşe değiştirir
                    {
                        hedefYaw = Mathf.Atan2(fark.x, fark.z) * Mathf.Rad2Deg;
                        if (Mathf.Abs(Mathf.DeltaAngle(o.eulerAngles.y, hedefYaw)) < 45f) { tuslar.Add(Key.W); if (faz >= 12) tuslar.Add(Key.LeftShift); }
                    }
                }
                else hedefYaw = o.eulerAngles.y + 25f * Mathf.Sin(t * 0.5f);
                // önündeki kapalı kapıyı aç (oyuncu F ile açar; otomatik oyuncu doğrudan)
                foreach (var kp in Kapi.Hepsi)
                    if (kp && !kp.Acik && (kp.Orta - kt.position).magnitude < 2.2f) { kp.Ac(o.position, 95f, 200f); Log($"kapı açıldı {kp.name}"); }
                // takılma: 6 sn neredeyse hiç ilerlemediyse yeni yol + yana adım
                takilT += Time.deltaTime;
                if (takilT > 6f) { if ((o.position - sonKonum).magnitude < 0.8f && h.HasValue) { yol = null; tuslar.Add((int)t % 2 == 0 ? Key.A : Key.D); tuslar.Add(Key.Space); } takilT = 0; sonKonum = o.position; }
            }
        }
        float hy = Mathf.DeltaAngle(kt.eulerAngles.y, hedefYaw), he = Mathf.DeltaAngle(kt.eulerAngles.x, hedefEgim);
        float kazanc = dusman ? 0.35f : 0.22f;
        var fare = new Vector2(Mathf.Clamp(hy * 11f * kazanc, -90f, 90f), Mathf.Clamp(-he * 11f * kazanc, -60f, 60f));
        InputSystem.QueueStateEvent(kb, new KeyboardState(tuslar.ToArray()));
        InputSystem.QueueStateEvent(ms, new MouseState { delta = fare }.WithButton(MouseButton.Right, sag).WithButton(MouseButton.Left, sol));
    }

    /// <summary>Hedefe NavMesh yolunun sıradaki köşesi (yol 2 sn'de bir ya da hedef değişince yenilenir).</summary>
    /// <summary>Hedefin yol ağı izdüşümü: önce dar yarıçap, aynı kat (bodrumdaki düşman için 6 m'lik arama üstteki avluyu buluyordu).</summary>
    static bool AyniKat(Vector3 hedef, out NavMeshHit h)
    {
        foreach (float r in new[] { 1f, 2.5f, 6f })
            if (NavMesh.SamplePosition(hedef, out h, r, NavMesh.AllAreas) && Mathf.Abs(h.position.y - hedef.y) < 1.6f) return true;
        return NavMesh.SamplePosition(hedef, out h, 6f, NavMesh.AllAreas);
    }

    int kareSayi;
    /// <summary>Takılınca ana kameranın gördüğünü kaydet (Logs/prologoto/*.png; en fazla 8): neye takıldığını görmek için.</summary>
    void TakilmaKaresi(string ad)
    {
        var bk = FindFirstObjectByType<BodycamKontrol>(); var k = bk && bk.kamera ? bk.kamera.GetComponent<Camera>() : Camera.main;   // oyuncunun kamerası (Camera.main sinematik olabilir)
        if (!k || kareSayi >= 8) return; kareSayi++;
        int w = 960, h = 540; var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32); var eski = k.targetTexture;
        k.targetTexture = rt; for (int i = 0; i < 6; i++) k.Render(); k.targetTexture = eski;
        var on = RenderTexture.active; RenderTexture.active = rt; var tx = new Texture2D(w, h, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, w, h), 0, 0); tx.Apply();
        RenderTexture.active = on; RenderTexture.ReleaseTemporary(rt);
        var kl = System.IO.Path.Combine(Application.dataPath, "../Logs/prologoto"); System.IO.Directory.CreateDirectory(kl);
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(kl, ad + ".png"), tx.EncodeToPNG()); Destroy(tx);
        Log($"kare {ad}.png");
    }

    Vector3 YolNoktasi(Vector3 hedef)
    {
        yolT -= Time.deltaTime;
        if (yol == null || yolT <= 0 || (hedef - yolHedef).sqrMagnitude > 4f)
        {
            yolT = 2f; yolHedef = hedef; yol = null; yolI = 1;
            if (NavMesh.SamplePosition(o.position, out var a, 3f, NavMesh.AllAreas) && AyniKat(hedef, out var b))
            {
                var p = new NavMeshPath();
                if (NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, p) && p.corners.Length > 1) yol = p.corners;
            }
        }
        if (yol == null) return hedef;
        while (yolI < yol.Length - 1 && Vector3.Distance(new Vector3(yol[yolI].x, 0, yol[yolI].z), new Vector3(o.position.x, 0, o.position.z)) < 0.5f) yolI++;   // 0,9 m'de köşe atlanıyordu: dar merdiven ağzında duvar ucunu kesip takılıyordu
        return yol[Mathf.Min(yolI, yol.Length - 1)];
    }

    static string Yol(Transform t) { var s = t.name; while (t.parent && s.Length < 120) { t = t.parent; s = t.name + "/" + s; } return s; }

    bool bitti;
    void Bitir(string neden)
    {
        if (bitti) return; bitti = true;
        Log($"BITIS: {neden} kare={kare}");
        Directory.CreateDirectory("Logs"); File.WriteAllText("Logs/prologoto_ozet.txt", ozet.ToString());
#if UNITY_EDITOR
        UnityEditor.EditorApplication.Exit(0);
#endif
    }
}
