using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using T = IstanbulGolgeleri.EditorTools.TestMapBuilder;

#pragma warning disable 0649
namespace IstanbulGolgeleri.EditorTools
{
    /// <summary>
    /// v2.0 · Chapter 1 v2 haritasını kurar ("İstanbul Gölgeleri → v2 · 3) ...").
    /// Kaynak: Araclar/harita/ch1v2_uret.py'nin yazdığı iki dosya (önizlemeyle aynı veri):
    ///   Haritalar/Ch1v2/ch1v2_yapilar.json.gz  · ağlar (zemin, sokaklar, binalar, ağaçlar...) ve malzeme listesi
    ///   Haritalar/Ch1v2/ch1v2_yerlesim.json     · eşyalar, ışıklar, siviller, muhafızlar, saklanma yerleri, noktalar
    /// Dokular: Varliklar/Dokular (ambientCG, indirici getirir) + Haritalar/Ch1v2/Dokular (üretilmiş yaprak kümeleri).
    /// Eşyalar: Varliklar/Esyalar (Poly Haven FBX). Malzemeleri URP Lit olarak yeniden kurulur (mor görünmez).
    /// Sahne oynanabilir deneme sürümüdür: ekip, muhafızlar, siviller, saklanma yerleri, çıkış. Hikâye ve karşılaşmalar sonraki adımda taşınır.
    /// </summary>
    public static class Ch1v2Kurucu
    {
        const string Dir = T.Root + "/Haritalar/Ch1v2";
        const string Out = Dir + "/Uretilen";
        const string MatDir = Out + "/Malzemeler";
        const string Doku1 = T.Root + "/Varliklar/Dokular";
        const string Doku2 = Dir + "/Dokular";
        const string Esya = T.Root + "/Varliklar/Esyalar";
        const int IgnoreRaycast = 2;

        [Serializable] class JMat { public string name, tex, set; public float tile = 1f; public float[] tint; public float rough = 0.8f, depth; public bool alpha, water; public float[] emit; public float emit_power = 1f; }
        [Serializable] class JSub { public string mat; public int[] tri; }
        [Serializable] class JMesh { public string name; public bool collide = true, invisible; public float[] v, n, uv; public JSub[] sub; }
        [Serializable] class JData { public int surum; public JMat[] materialList; public JMesh[] meshes; }

        static readonly List<string> missing = new List<string>();
        static readonly Dictionary<string, Material> propMats = new Dictionary<string, Material>();
        static bool night;
        static Saat saat;

        /// <summary>Günün saati: önizlemeyle (onizleme/index.html PRESET) aynı değerler. Güneş yönü Unity koordinatında (x doğu, y yukarı, z kuzey).</summary>
        class Saat
        {
            public string ad, dosya, hdri; public Vector3 sunDir; public Color sun; public float sunI, env, fogD, lamps, windows, expo, temp; public Color fog;
            public Saat(string ad, string dosya, string hdri, Vector3 sd, int sunHex, float sunI, float env, int fogHex, float fogD, float lamps, float windows, float expo, float temp)
            { this.ad = ad; this.dosya = dosya; this.hdri = hdri; sunDir = sd.normalized; sun = HexI(sunHex); this.sunI = sunI; this.env = env; fog = HexI(fogHex); this.fogD = fogD; this.lamps = lamps; this.windows = windows; this.expo = expo; this.temp = temp; }
            public bool Night => lamps >= 0.9f;
        }
        static Color HexI(int h) => new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f);
        static readonly Saat[] Saatler =
        {
            new Saat("Gün doğumu", "Safak", "qwantani_sunrise_puresky", new Vector3(0.95f, 0.13f, -0.28f), 0xff9a5c, 2.7f, 0.7f, 0xe0a888, 0.0032f, 0.35f, 0.45f, 1.0f, 22f),
            new Saat("Sabah", "Sabah", "qwantani_morning_puresky", new Vector3(0.62f, 0.45f, -0.62f), 0xfff0dc, 3.0f, 0.95f, 0xc6d2dc, 0.0022f, 0f, 0.08f, 0.95f, 5f),
            new Saat("Öğle (güneş tepede)", "Ogle", "qwantani_noon_puresky", new Vector3(0.08f, 0.97f, -0.22f), 0xffffff, 3.7f, 1.0f, 0xc0ccd8, 0.0015f, 0f, 0.05f, 0.88f, 0f),
            new Saat("İkindi", "Ikindi", "qwantani_afternoon_puresky", new Vector3(-0.58f, 0.5f, -0.62f), 0xffe2bc, 3.2f, 0.95f, 0xc8ccd0, 0.0018f, 0f, 0.08f, 0.95f, 8f),
            new Saat("Gün batımı", "Gunbatimi", "qwantani_sunset_puresky", new Vector3(-0.95f, 0.1f, -0.22f), 0xff7a3a, 2.9f, 0.62f, 0xd07a50, 0.0028f, 0.55f, 0.65f, 1.0f, 26f),
            new Saat("Akşam (mavi saat)", "Aksam", "qwantani_dusk_2_puresky", new Vector3(-0.9f, 0.06f, 0.1f), 0xff9a62, 0.35f, 0.55f, 0x3c3a4c, 0.0026f, 1.0f, 1.0f, 1.05f, -8f),
            new Saat("Gece (ay ışığı, sokağa çıkma yasağı)", "Gece", "qwantani_night_puresky", new Vector3(0.35f, 0.75f, -0.4f), 0x8fa8ff, 0.45f, 0.22f, 0x0a0f1c, 0.0035f, 1.1f, 1.0f, 1.05f, -20f),
            new Saat("Zifiri karanlık", "Zifiri", "qwantani_night_puresky", new Vector3(0.2f, 0.8f, -0.3f), 0x8090c0, 0.03f, 0.07f, 0x040508, 0.006f, 1.3f, 1.0f, 1.25f, -12f),
        };

        [MenuItem("İstanbul Gölgeleri/v2 · 3) Chapter 1 v2 Haritasını Kur/1 · Gün doğumu", priority = 102)] static void B0() => Build(0);
        [MenuItem("İstanbul Gölgeleri/v2 · 3) Chapter 1 v2 Haritasını Kur/2 · Sabah", priority = 103)] static void B1() => Build(1);
        [MenuItem("İstanbul Gölgeleri/v2 · 3) Chapter 1 v2 Haritasını Kur/3 · Öğle (güneş tepede)", priority = 104)] static void B2() => Build(2);
        [MenuItem("İstanbul Gölgeleri/v2 · 3) Chapter 1 v2 Haritasını Kur/4 · İkindi", priority = 105)] static void B3() => Build(3);
        [MenuItem("İstanbul Gölgeleri/v2 · 3) Chapter 1 v2 Haritasını Kur/5 · Gün batımı", priority = 106)] static void B4() => Build(4);
        [MenuItem("İstanbul Gölgeleri/v2 · 3) Chapter 1 v2 Haritasını Kur/6 · Akşam (mavi saat)", priority = 107)] static void B5() => Build(5);
        [MenuItem("İstanbul Gölgeleri/v2 · 3) Chapter 1 v2 Haritasını Kur/7 · Gece (sokağa çıkma yasağı)", priority = 108)] static void B6() => Build(6);
        [MenuItem("İstanbul Gölgeleri/v2 · 3) Chapter 1 v2 Haritasını Kur/8 · Zifiri karanlık", priority = 109)] static void B7() => Build(7);

        [MenuItem("İstanbul Gölgeleri/v2 · 4) Chapter 1: Güneş Batmadan (oynanabilir)", priority = 120)] static void BuildMission() => Build(1, true);

        static bool mission;
        static readonly float[] Saatler_Saat = { 6.3f, 8.5f, 12.5f, 15.5f, 18.2f, 18.8f, 20.5f, 23.5f };
        static readonly List<Light> createdLights = new List<Light>();
        static Light sunLight;

        static void Build(int which, bool asMission = false)
        {
            mission = asMission;
            createdLights.Clear();
            saat = Saatler[which];
            night = saat.Night;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string gz = Dir + "/ch1v2_yapilar.json.gz", yer = Dir + "/ch1v2_yerlesim.json";
            if (!File.Exists(gz) || !File.Exists(yer)) { EditorUtility.DisplayDialog("Ch1 v2", "Harita verisi bulunamadı:\n" + gz + "\n" + yer, "Tamam"); return; }
            missing.Clear(); propMats.Clear();
            try
            {
                EditorUtility.DisplayProgressBar("Ch1 v2", "Harita verisi okunuyor (büyük dosya, biraz sürer)...", 0.02f);
                JData data;
                using (var fs = File.OpenRead(gz)) using (var z = new GZipStream(fs, CompressionMode.Decompress)) using (var r = new StreamReader(z, Encoding.UTF8))
                    data = JsonUtility.FromJson<JData>(r.ReadToEnd());
                var place = (Dictionary<string, object>)MiniJson.Parse(File.ReadAllText(yer, Encoding.UTF8));

                if (AssetDatabase.IsValidFolder(Out)) AssetDatabase.DeleteAsset(Out);
                AssetDatabase.CreateFolder(Dir, "Uretilen"); AssetDatabase.CreateFolder(Out, "Malzemeler");
                T.EnsureFolder(T.Root, "Scenes"); T.EnsureFolder(T.Root, "Materials");     // T.Mat (lağım ağzı, küfe, çıkış işareti) buraya yazar

                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                Lighting();

                // ---- malzemeler
                var mats = new Dictionary<string, Material>();
                for (int i = 0; i < data.materialList.Length; i++)
                {
                    var jm = data.materialList[i];
                    EditorUtility.DisplayProgressBar("Ch1 v2", "Malzeme: " + jm.name, 0.05f + 0.1f * i / data.materialList.Length);
                    mats[jm.name] = MakeMaterial(jm);
                }

                // ---- ağlar
                var world = new GameObject("Harita_v2").transform;
                for (int i = 0; i < data.meshes.Length; i++)
                {
                    var jm = data.meshes[i];
                    EditorUtility.DisplayProgressBar("Ch1 v2", "Ağ: " + jm.name, 0.15f + 0.45f * i / data.meshes.Length);
                    BuildMesh(world, jm, i, mats);
                }

                // ---- eşyalar, ışıklar
                ReadableProps();
                var props = new GameObject("Esyalar").transform;
                var plist = (List<object>)place["props"];
                for (int i = 0; i < plist.Count; i++)
                {
                    if (i % 20 == 0) EditorUtility.DisplayProgressBar("Ch1 v2", "Eşyalar", 0.6f + 0.15f * i / plist.Count);
                    var p = (List<object>)plist[i];
                    PlaceProp(props, S(p[0]), F(p[1]), F(p[2]), F(p[3]), F(p[4]), F(p[5]));
                }
                var lights = new GameObject("Isiklar").transform;
                int fenerNo = 0;
                foreach (List<object> l in (List<object>)place["lights"])
                {
                    var L = new GameObject("Isik_" + S(l[0])).AddComponent<Light>();
                    L.transform.SetParent(lights); L.transform.position = new Vector3(F(l[1]), F(l[2]), F(l[3]));
                    // sokak feneri (direkli, 13 m menzil): söndürülebilir ışık adası. Görevde saate bağlı: gündüz sönük, akşam yanar.
                    if (S(l[0]) == "nokta" && F(l[6]) >= 12f && (mission || saat.lamps > 0.01f))
                    {
                        var lampGo = new GameObject("Sokak_Feneri_" + fenerNo);
                        lampGo.transform.SetParent(lights); lampGo.transform.position = L.transform.position - new Vector3(0f, 3.6f, 0f);
                        L.transform.SetParent(lampGo.transform, true);
                        var lamp = lampGo.AddComponent<Lamp>();
                        lamp.id = "v2_fener_" + fenerNo; lamp.lightSource = L; lamp.radius = 5.5f; lamp.saateBagli = mission; lamp.label = "Feneri söndür";
                        fenerNo++;
                    }
                    L.type = LightType.Point; L.color = Hex(S(l[4])); L.range = F(l[6]);
                    L.intensity = (S(l[0]) == "ates" ? 3.2f : 2.4f) * F(l[5]); L.shadows = LightShadows.None;
                    L.intensity *= Mathf.Max(saat.lamps, 0.6f);
                    L.enabled = saat.lamps > 0.01f || S(l[0]) == "ates";
                    if (mission) { L.intensity = (S(l[0]) == "ates" ? 3.2f : 2.4f) * F(l[5]); L.name = S(l[0]) == "ates" ? "Isik_ates" : "Isik_fener"; }
                    createdLights.Add(L);
                }

                // ---- çatı yolları: sarmaşık (Leyla), merdiven, damdan dama kalas, bitişik damlarda korkuluk
                Climbs(world, place);

                // ---- lağım şebekesi: haritadaki dökme kapaklar halka olarak bağlı (kahvehane → Liman arkası → Karakol arkası → kahvehane)
                Sewers(props, place);

                // ---- yaşayan şehir: araçlar yolları boyunca, martılar, vapur dumanı
                var vroot = new GameObject("Araclar").transform;
                if (place.TryGetValue("araclar", out var al) && al is List<object> alist)
                    foreach (Dictionary<string, object> v in alist)
                    {
                        if (!vehicles.TryGetValue(S(v["ag"]), out var vgo)) continue;
                        vgo.transform.SetParent(vroot, true);
                        var a = vgo.AddComponent<Arac>();
                        foreach (List<object> p in (List<object>)v["yol"]) a.yol.Add(new Vector3(F(p[0]), F(p[1]), F(p[2])));
                        a.hiz = F(v["hiz"]); a.dongu = S(v["kip"]) == "dongu"; a.t0 = F(v["t0"]); a.salinim = F(v["salinim"]);
                        a.ciftYon = vgo.name.Contains("Tramvay"); if (a.ciftYon) a.zil = "zil"; a.bekleme = vgo.name.Contains("Tramvay") ? 8f : vgo.name.Contains("Vapur") ? 0f : 4f;
                        if (vgo.name.Contains("Vapur")) Smoke(vgo.transform, new Vector3(-1f, 11.6f, 0f), 2.4f);
                    }
                vehicles.Clear();
                var gulls = new GameObject("Martilar"); gulls.transform.position = new Vector3(0f, 0f, -46f);
                gulls.AddComponent<MartiSurusu>();
                // hamal küfeleri (Haldun): rıhtımdaki yük yığınlarının önünde
                if (place.TryGetValue("kufeler", out var kfv) && kfv is List<object> kfl)
                    for (int ki = 0; ki < kfl.Count; ki++)
                    {
                        var kp = (List<object>)kfl[ki];
                        var kgo = T.Box(world, "Hamal_Kufesi_" + ki, new Vector3(F(kp[0]), F(kp[1]) + 0.3f, F(kp[2])), new Vector3(0.55f, 0.6f, 0.34f), "Kufe", new Color(0.45f, 0.32f, 0.18f));
                        UnityEngine.Object.DestroyImmediate(kgo.GetComponent<Collider>()); kgo.isStatic = false;
                        var hk = kgo.AddComponent<HamalKufesi>(); hk.id = "v2_kufe_" + ki;
                    }
                // güvercin sürüleri: teras damlar ve meydanlar (yaklaşınca havalanır, muhafızlar bakar)
                if (place.TryGetValue("guvercinler", out var gvv) && gvv is List<object> gl)
                    foreach (List<object> g in gl)
                    {
                        var flock = new GameObject("Guvercinler"); flock.transform.SetParent(gulls.transform.parent, false);
                        flock.transform.position = new Vector3(F(g[0]), F(g[1]) + 0.06f, F(g[2]));
                        flock.AddComponent<GuvercinSurusu>();
                    }
                // şehrin sesi: dalga, martı, kalabalık, gramofon, nal, vapur düdüğü, ezan ve çan (gerçek kayıtlar)
                var ses = new GameObject("Sehir_Sesleri").AddComponent<SehirSesleri>();
                ses.mescit = Nokta(world, "Bina_Mescit", "Ses_Mescit", 8f); ses.kilise = Nokta(world, "Bina_Kilise", "Ses_Kilise", 10f);
                if (place.TryGetValue("gorev", out var gv) && gv is Dictionary<string, object> gd && gd.TryGetValue("kahvehane", out var kv) && kv is List<object> kl)
                { var kt = new GameObject("Ses_Kahvehane").transform; kt.SetParent(ses.transform); kt.position = new Vector3(F(kl[0]), F(kl[1]), F(kl[2])); ses.kahvehane = kt; }

                // ---- saklanma yerleri
                var hides = new GameObject("Saklanma").transform;
                int hi = 0;
                foreach (List<object> h in (List<object>)place["saklanma"])
                {
                    var kind = (HidingKind)Enum.Parse(typeof(HidingKind), S(h[0]));
                    var hgo = T.Hiding(hides, "Saklanma_" + (hi++), new Vector3(F(h[1]), F(h[2]), F(h[3])), new Vector3(F(h[4]), F(h[5]), F(h[6])), kind, S(h[7]));
                    if (h.Count > 8 && h[8] is bool dark && dark) hgo.GetComponent<HidingSpot>().yalnizKaranlik = true;     // kapı oyuğu: gece gölgesi
                }

                // ---- ekip, muhafızlar, siviller
                EditorUtility.DisplayProgressBar("Ch1 v2", "Ekip, muhafızlar, siviller", 0.8f);
                var pts = (Dictionary<string, object>)place["noktalar"];
                var st = (List<object>)pts["baslangic"];
                Chapter1Builder.BuildTeam(new Vector3(F(st[0]), F(st[1]), F(st[2])), out var haldun, out var leyla, out var hilmi);
                // v2.0 şehir yeteneği: Hilmi'nin bahşişi (gündüz, sivillerle)
                hilmi.abilities.Add(new AbilityDef { name = "Bahşiş", kind = AbilityKind.Bahsis, useTime = 1.2f, radius = 10f, ammo = 3,
                    description = "Gündüz: 4 m içindeki boştaki bir sivile mecidiye verir. Sivil seçtiğin muhafızın yanına gider ve 10 sn lafa tutar: bakışı sivilde, yerinden ayrılmaz. 3 sikke." });
                BuildGuards((List<object>)place["muhafizlar"]);
                BuildCivilians((List<object>)place["siviller"]);

                // ---- çıkış: Sığınak evinin kapısı
                var ex = (List<object>)pts["cikis"];
                var exit = new GameObject("Siginak_Cikis"); exit.layer = IgnoreRaycast;
                exit.transform.position = new Vector3(F(ex[0]), F(ex[1]) + 0.5f, F(ex[2]));
                var ec = exit.AddComponent<BoxCollider>(); ec.isTrigger = true; ec.size = new Vector3(3f, 1.2f, 2.4f);
                exit.AddComponent<ExitZone>();
                var mark = GameObject.CreatePrimitive(PrimitiveType.Cube);
                UnityEngine.Object.DestroyImmediate(mark.GetComponent<Collider>());
                mark.name = "Cikis_Isareti"; mark.transform.SetParent(exit.transform, false);
                mark.transform.localPosition = new Vector3(0f, -0.46f, 0f); mark.transform.localScale = new Vector3(3f, 0.04f, 2.4f);
                mark.GetComponent<Renderer>().sharedMaterial = T.Mat("Cikis", new Color(0.35f, 0.75f, 0.4f));

                // ---- yönetici, kamera, kontrol, arayüz
                var gm = new GameObject("GameManager").AddComponent<GameManager>();
                var nc = (List<object>)pts["nav_merkez"]; var ns = (List<object>)pts["nav_boyut"];
                gm.navBoundsCenter = new Vector3(F(nc[0]), F(nc[1]), F(nc[2])); gm.navBoundsSize = new Vector3(F(ns[0]), F(ns[1]), F(ns[2]));
                gm.objectiveText = "Galata'yı geç: Karaköy iskelesinden Kuledibi'ndeki Sığınak evine ulaş. (v2 haritası · deneme)";
                gm.victoryTitle = "Galata geçildi"; gm.victoryBody = "v2 haritası deneme sürümü · R: baştan başla";

                var camRig = new GameObject("Kamera");
                var camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera"; camGo.transform.SetParent(camRig.transform, false);
                var cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.backgroundColor = new Color(0.03f, 0.04f, 0.08f);
                cam.nearClipPlane = 0.3f; cam.farClipPlane = 700f; cam.fieldOfView = 30f;
                camGo.AddComponent<AudioListener>();
                var iso = camRig.AddComponent<IsoCamera>(); iso.cam = cam; iso.focusTarget = haldun.transform; iso.maxDistance = 60f;
                camRig.transform.position = haldun.transform.position;
                var ctrlGo = new GameObject("Oyuncu_Kontrol");
                var ctrl = ctrlGo.AddComponent<PlayerController>(); ctrl.cam = cam; ctrl.isoCamera = iso;
                var hud = ctrlGo.AddComponent<HUD>(); hud.controller = ctrl; hud.demoHints = true; hud.skipIntroCards = true;
                camGo.AddComponent<KameraSaydam>().cam = cam;     // kamerayla ekip arasına giren bina saydamlaşır
                Kalite.CameraData(camGo);
                Kalite.PostFx(Out, saat.expo, saat.temp, saat.Night, saat.ad.StartsWith("Zifiri"));
                Kalite.PipelineSettings();
                var probe = new GameObject("Yansima_Sondasi").AddComponent<ReflectionProbe>();
                probe.transform.position = new Vector3(0f, 12f, 0f); probe.size = new Vector3(320f, 90f, 320f);
                probe.mode = ReflectionProbeMode.Realtime; probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
                probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce; probe.resolution = 256; probe.intensity = Mathf.Clamp(saat.env, 0.2f, 1.2f);

                if (mission) BuildMissionParts(place, mats, haldun, leyla, hilmi, camRig.transform, iso, hud, ctrl, probe);
                string scenePath = mission ? T.Root + "/Scenes/Ch1v2_GunesBatmadan.unity" : T.Root + "/Scenes/Ch1v2_Galata_" + saat.dosya + ".unity";
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene, scenePath);
                T.AddToBuildSettings(scenePath);
                Selection.activeGameObject = haldun.gameObject;
                EditorUtility.ClearProgressBar();
                string warn = missing.Count > 0 ? "\n\nBulunamayan dokular/eşyalar (önce v2 · 1) Varlıkları İndir):\n" + string.Join(", ", missing.GetRange(0, Mathf.Min(12, missing.Count))) : "";
                EditorUtility.DisplayDialog("İstanbul Gölgeleri", (mission ? "Chapter 1 \"Güneş Batmadan\" kuruldu:\n" : "Chapter 1 v2 haritası kuruldu (" + saat.ad + "):\n") + scenePath +
                    "\n\nPlay: ekip Karaköy iskelesinde. Hedef: Kuledibi'ndeki Sığınak evinin kapısı." + warn, "Tamam");
            }
            catch (Exception e)
            {
                EditorUtility.ClearProgressBar();
                Debug.LogException(e);
                EditorUtility.DisplayDialog("Ch1 v2", "Kurulum hatası: " + e.Message + "\nAyrıntı Console'da.", "Tamam");
            }
        }

        // ================= Işık =================
        static void Lighting()
        {
            var sun = new GameObject(night ? "Ay_Isigi" : "Gunes").AddComponent<Light>();
            sunLight = sun;
            sun.type = LightType.Directional; sun.shadows = LightShadows.Soft;
            sun.shadowResolution = UnityEngine.Rendering.LightShadowResolution.VeryHigh;
            sun.shadowStrength = night ? 0.7f : 0.92f; sun.shadowNormalBias = 0.3f;
            sun.color = saat.sun; sun.intensity = saat.sunI * 0.42f;
            sun.transform.rotation = Quaternion.LookRotation(-saat.sunDir);     // ışık güneşten zemine
            // gökyüzü: Poly Haven HDRI (yoksa yordamsal gökyüzü); ortam ışığı ve yansıma gökyüzünden
            var sky = SkyFor(saat);
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Skybox; RenderSettings.ambientIntensity = Mathf.Clamp(saat.env, 0.15f, 1.3f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox; RenderSettings.reflectionIntensity = Mathf.Clamp(saat.env, 0.2f, 1f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = saat.fog; RenderSettings.fogDensity = saat.fogD;
            RenderSettings.sun = sun;
            DynamicGI.UpdateEnvironment();
        }

        /// <summary>Saatin gökyüzü malzemesi: Poly Haven HDRI (Skybox/Panoramic), yoksa yordamsal gökyüzü.</summary>
        static Material SkyFor(Saat st)
        {
            string path = Out + "/Gokyuzu_" + st.dosya + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            string hdr = T.Root + "/Varliklar/Gokyuzu/" + st.hdri + ".hdr";
            Material sky = null;
            if (File.Exists(hdr))
            {
                var ti = AssetImporter.GetAtPath(hdr) as TextureImporter;
                if (ti != null && (ti.maxTextureSize < 2048 || ti.mipmapEnabled == false)) { ti.maxTextureSize = 2048; ti.mipmapEnabled = true; ti.wrapModeU = TextureWrapMode.Repeat; ti.wrapModeV = TextureWrapMode.Clamp; ti.SaveAndReimport(); }
                var tex = AssetDatabase.LoadAssetAtPath<Texture>(hdr);
                var sh = Shader.Find("Skybox/Panoramic");
                if (tex != null && sh != null) { sky = new Material(sh); sky.SetTexture("_MainTex", tex); sky.SetFloat("_Mapping", 1f); sky.SetFloat("_ImageType", 0f); sky.SetFloat("_Exposure", st.env); }
            }
            else if (!missing.Contains("gökyüzü " + st.hdri)) missing.Add("gökyüzü " + st.hdri);
            if (sky == null) { sky = new Material(Shader.Find("Skybox/Procedural")); sky.SetFloat("_Exposure", st.Night ? 0.15f : 1.1f); sky.SetFloat("_AtmosphereThickness", 1.1f); }
            AssetDatabase.CreateAsset(sky, path);
            return sky;
        }

        // ================= Görev: Chapter 1 "Güneş Batmadan" =================
        static Vector3 V3(object o) { var l = (List<object>)o; return new Vector3(F(l[0]), F(l[1]), F(l[2])); }

        static void BuildMissionParts(Dictionary<string, object> place, Dictionary<string, Material> mats, PlayerUnit haldun, PlayerUnit leyla, PlayerUnit hilmi,
                                      Transform rig, IsoCamera iso, HUD hud, PlayerController ctrl, ReflectionProbe probe)
        {
            var g = (Dictionary<string, object>)place["gorev"];
            var pts = (Dictionary<string, object>)place["noktalar"];
            var root = new GameObject("Gorev_GunesBatmadan").transform;

            // gün saati: sekiz anahtar (önizlemeyle aynı), sabah 08:30'dan başlar
            var gs = root.gameObject.AddComponent<GunSaati>();
            gs.gunes = sunLight; gs.saat = 8.5f; gs.hiz = 0.2f; gs.yasakSaati = 18.3f; gs.sonda = probe;
            gs.lambalar = new List<Light>(createdLights);
            if (mats.TryGetValue("CamIsik", out var win)) gs.pencere = win;
            gs.pencereTaban = new Color(1f, 0.68f, 0.32f) * 1.6f;
            for (int i = 0; i < Saatler.Length; i++)
            {
                var st = Saatler[i];
                gs.anahtarlar.Add(new GunSaati.Anahtar
                {
                    ad = st.ad, saat = Saatler_Saat[i], gunesYonu = st.sunDir, gunes = st.sun, gunesGucu = st.sunI * 0.42f,
                    ortam = Mathf.Clamp(st.env, 0.15f, 1.3f), sis = st.fog, sisYogunluk = st.fogD, lambalar = st.lamps, pencereler = st.windows, gokyuzu = SkyFor(st),
                });
            }

            Physics.SyncTransforms();
            // yasak bölgeler: kırmızı zemin çizgisi
            var lineMat = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color"));
            lineMat.SetColor("_BaseColor", new Color(0.85f, 0.12f, 0.08f)); lineMat.color = new Color(0.85f, 0.12f, 0.08f);
            AssetDatabase.CreateAsset(lineMat, Out + "/YasakCizgi.mat");
            foreach (Dictionary<string, object> z in (List<object>)g["yasak_bolgeler"])
            {
                var go = new GameObject("Yasak_" + S(z["ad"])); go.transform.SetParent(root, false);
                var yb = go.AddComponent<YasakBolge>(); yb.ad = S(z["ad"]);
                yb.hamalSerbest = yb.ad.StartsWith("Kontrol");     // hamal küfesiyle gündüz kontrol noktasından geçilir (idare binasına hamal girmez)
                var lr = go.AddComponent<LineRenderer>(); lr.loop = true; lr.widthMultiplier = 0.14f; lr.sharedMaterial = lineMat;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var poly = (List<object>)z["cokgen"]; var ptsL = new List<Vector3>();
                foreach (List<object> q in poly)
                {
                    var v = new Vector2(F(q[0]), F(q[1])); yb.cokgen.Add(v);
                    float y = 0f; if (Physics.Raycast(new Vector3(v.x, 60f, v.y), Vector3.down, out var hit, 120f)) y = hit.point.y;
                    ptsL.Add(new Vector3(v.x, y + 0.08f, v.y));
                }
                lr.positionCount = ptsL.Count; lr.SetPositions(ptsL.ToArray());
            }

            // Hasan'ın naaşı (karakol avlusu), Nuri Baba ve el arabası (karakolun batı kapısı)
            var en = new GameObject("Gorev_Muhafizlar").transform; en.SetParent(root, false);
            var h = (List<object>)g["hasan"];
            var hasan = T.BuildEnemy(en, "hasan", false, Trait.Normal, true, new[] { new RoutePoint { position = new Vector3(F(h[0]), F(h[1]), F(h[2])), wait = 1f, lookYaw = F(h[3]) } });
            hasan.startDead = true; hasan.typeName = "Çavuş Hasan";
            var hm = hasan.model != null ? hasan.model.GetComponent<Mannequin>() : null;
            if (hm != null) { hm.preset = Mannequin.Preset.Civilian; hm.actorName = "Hasan"; hm.clothes = new Color(0.5f, 0.42f, 0.3f); }
            Vector3 cartPos = V3(g["araba"]);
            var cartGo = T.Hiding(root, "Nuri_Baba_El_Arabasi", cartPos + Vector3.up * 0.5f, new Vector3(2f, 1f, 2.4f), HidingKind.Container, "Nuri Baba'nın el arabası");
            var cartVis = T.Box(cartGo.transform.parent, "El_Arabasi_Kasa", cartPos + new Vector3(0f, 0.75f, 0f), new Vector3(1.2f, 0.5f, 2f), "Ahsap", new Color(0.4f, 0.3f, 0.2f));
            UnityEngine.Object.DestroyImmediate(cartVis.GetComponent<Collider>());
            var n = (List<object>)g["nuri"];
            var nuri = new GameObject("Nuri_Baba"); nuri.transform.SetParent(root, false); nuri.layer = IgnoreRaycast;
            nuri.transform.position = new Vector3(F(n[0]), F(n[1]), F(n[2])); nuri.transform.rotation = Quaternion.Euler(0f, F(n[3]), 0f);
            var ns = nuri.AddComponent<Sivil>(); ns.rol = "Yasli"; ns.etkinlik = "bekle"; ns.ev = nuri.transform.position;

            // sevk defteri (Liman İdaresi'ndeki masa)
            Vector3 dp = V3(pts["sevk_defteri"]);
            var page = GameObject.CreatePrimitive(PrimitiveType.Cube);
            UnityEngine.Object.DestroyImmediate(page.GetComponent<Collider>());
            page.name = "Sevk_Defteri"; page.transform.SetParent(root, false);
            page.transform.position = dp + Vector3.up * 0.2f; page.transform.localScale = new Vector3(0.45f, 0.08f, 0.6f);
            page.GetComponent<Renderer>().sharedMaterial = T.Mat("Belge", new Color(0.95f, 0.85f, 0.4f));
            var item = page.AddComponent<ObjectiveItem>();
            item.id = "ch1v2_sevk_sayfasi"; item.label = "Sevk defterinden sayfayı yırt"; item.useTime = 1f;
            item.pickupMessage = "sevk defterinden tutuklananların sayfasını yırttı!";
            item.objectiveAfter = "Sayfa sende. Güneş batıyor: Kuledibi'ndeki Sığınak evine ulaş.";
            var ip = new GameObject("AlmaNoktasi").transform; ip.SetParent(page.transform, true); ip.position = new Vector3(dp.x, dp.y - 0.8f, dp.z - 1.0f); item.interactPoint = ip;

            // kapanış: Nuri Baba'nın kahvehanesi
            var closing = root.gameObject.AddComponent<ClosingSequence>();
            Vector3 kule = V3(g["kule"]);
            closing.rig = rig; closing.iso = iso; closing.hud = hud; closing.controller = ctrl;
            closing.orbitCenter = kule; closing.orbitRadius = 28f; closing.orbitHeight = 22f; closing.returnToHud = true;
            closing.slides = new List<ClosingSequence.Slide>
            {
                new ClosingSequence.Slide { text = "Nuri Baba'nın kahvehanesi, arka oda. Dışarıda yasak; içeride bir mangal ve üç yorgun insan.", duration = 4.5f },
                new ClosingSequence.Slide { speaker = "Nuri Baba", text = "Güneş batmadan girdiniz, gece çıktınız. Bu şehirde bu bile zafer sayılır.", duration = 4f },
                new ClosingSequence.Slide { speaker = "Leyla", text = "Damga benim çalıştığım büronun. Müdürü Yüzbaşı Crane. Selim'i o istetmiş.", duration = 4.5f },
                new ClosingSequence.Slide { speaker = "Leyla", text = "Yarın gece Pera Palas'ta balo veriyor. Bütün şehir orada olacak.", duration = 4f },
                new ClosingSequence.Slide { speaker = "Hilmi", text = "Baloya hamal kâhyası girmez, saatçi hiç girmez.", duration = 3.5f },
                new ClosingSequence.Slide { speaker = "Leyla", text = "Hamal girmez. Ama bir hanımefendi ve iki uşağı girer.", duration = 3.8f },
                new ClosingSequence.Slide { speaker = "Haldun", text = "Selim'i oradan alacağız. Ne gerekiyorsa.", duration = 3.5f },
            };

            // yönetici
            var dir = root.gameObject.AddComponent<GunesBatmadan>();
            dir.haldun = haldun; dir.leyla = leyla; dir.hilmi = hilmi; dir.hasanBody = hasan; dir.cart = cartGo.GetComponent<HidingSpot>(); dir.closing = closing;
            var st0 = (List<object>)pts["baslangic"]; dir.baslangic = new Vector3(F(st0[0]), F(st0[1]), F(st0[2]));
            dir.kahvehane = V3(g["kahvehane"]); dir.kule = kule;
            dir.karakolCenter = hasan.transform.position; dir.limanCenter = dp;
            foreach (List<object> r in (List<object>)g["yasak_devriyeleri"])
            {
                var rota = new GunesBatmadan.Rota();
                foreach (List<object> q in r) rota.noktalar.Add(new Vector3(F(q[0]), F(q[1]), F(q[2])));
                dir.yasakDevriyeleri.Add(rota);
            }
            var gm = UnityEngine.Object.FindFirstObjectByType<GameManager>();
            if (gm != null)
            {
                gm.objectiveText = "Pazar kalabalığına karış, meydandaki kahvehaneye git.";
                gm.victoryTitle = "Chapter 1 Tamamlandı"; gm.victoryBody = "\"Güneş Batmadan\" · Sırada: Chapter 2 \"Pera'da Bir Gece\"\nR: baştan başla";
                gm.useBadges = true; gm.badgeSet = "ch1";
            }
        }

        // ================= Malzemeler =================
        static string TexDir(string tex)
        {
            foreach (var root in new[] { Doku1, Doku2 })
                if (File.Exists(root + "/" + tex + "/" + tex + "_1K-JPG_Color.jpg")) return root + "/" + tex;
            return null;
        }

        static Texture2D LoadTex(string path, bool normal)
        {
            if (!File.Exists(path)) return null;
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null)
            {
                bool dirty = false;
                if (normal && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; dirty = true; }
                if (ti.maxTextureSize > 1024) { ti.maxTextureSize = 1024; dirty = true; }
                if (ti.anisoLevel < 4) { ti.anisoLevel = 4; dirty = true; }
                if (dirty) ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Renk + ayrı opaklık dokusunu tek RGBA PNG'de birleştirir (URP Lit alfa kırpmayı temel dokunun alfasından okur).</summary>
        static Texture2D Combine(string colorPath, string opacityPath, string outPath)
        {
            if (!File.Exists(colorPath) || !File.Exists(opacityPath)) return null;
            if (!File.Exists(outPath))
            {
                var c = new Texture2D(2, 2, TextureFormat.RGBA32, false); c.LoadImage(File.ReadAllBytes(colorPath));
                var o = new Texture2D(2, 2, TextureFormat.RGBA32, false); o.LoadImage(File.ReadAllBytes(opacityPath));
                if (o.width != c.width || o.height != c.height) { var rt = RenderTexture.GetTemporary(c.width, c.height); Graphics.Blit(o, rt); var prev = RenderTexture.active; RenderTexture.active = rt; o = new Texture2D(c.width, c.height, TextureFormat.RGBA32, false); o.ReadPixels(new Rect(0, 0, c.width, c.height), 0, 0); o.Apply(); RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt); }
                var cp = c.GetPixels32(); var op = o.GetPixels32();
                for (int i = 0; i < cp.Length; i++) cp[i].a = op[i].r;
                c.SetPixels32(cp); c.Apply();
                File.WriteAllBytes(outPath, c.EncodeToPNG());
                AssetDatabase.ImportAsset(outPath);
                var ti = AssetImporter.GetAtPath(outPath) as TextureImporter;
                if (ti != null) { ti.alphaSource = TextureImporterAlphaSource.FromInput; ti.alphaIsTransparency = true; ti.maxTextureSize = 1024; ti.SaveAndReimport(); }
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(outPath);
        }

        static Material NewLit(string path)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(sh);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static void SetAlphaClip(Material m, bool twoSided)
        {
            m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.5f); m.EnableKeyword("_ALPHATEST_ON");
            if (twoSided) { m.SetFloat("_Cull", 0f); m.doubleSidedGI = true; }
        }

        /// <summary>Pürüzlülük dokusundan URP metal-parlaklık dokusu (R = 0 metal, A = 1 − pürüzlülük).</summary>
        static Texture2D SmoothnessMap(string roughPath, string outPath)
        {
            if (!File.Exists(roughPath)) return null;
            if (!File.Exists(outPath))
            {
                var r = new Texture2D(2, 2, TextureFormat.RGBA32, false); r.LoadImage(File.ReadAllBytes(roughPath));
                var px = r.GetPixels32();
                for (int i = 0; i < px.Length; i++) { byte a = (byte)(255 - px[i].g); px[i] = new Color32(0, 0, 0, a); }
                var o = new Texture2D(r.width, r.height, TextureFormat.RGBA32, false); o.SetPixels32(px); o.Apply();
                File.WriteAllBytes(outPath, o.EncodeToPNG());
                AssetDatabase.ImportAsset(outPath);
                var ti = AssetImporter.GetAtPath(outPath) as TextureImporter;
                if (ti != null) { ti.sRGBTexture = false; ti.alphaSource = TextureImporterAlphaSource.FromInput; ti.maxTextureSize = 2048; ti.SaveAndReimport(); }
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(outPath);
        }

        static Texture2D LoadPh(string path, bool normal, bool linear = false)
        {
            if (!File.Exists(path)) return null;
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null)
            {
                bool dirty = false;
                if (normal && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; dirty = true; }
                if (linear && ti.sRGBTexture) { ti.sRGBTexture = false; dirty = true; }
                if (ti.maxTextureSize != 2048) { ti.maxTextureSize = 2048; dirty = true; }
                if (ti.anisoLevel < 8) { ti.anisoLevel = 8; dirty = true; }
                if (dirty) ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material MakeMaterial(JMat j)
        {
            var m = NewLit(MatDir + "/" + j.name + ".mat");
            Color tint = j.tint != null && j.tint.Length >= 3 ? new Color(j.tint[0], j.tint[1], j.tint[2]) : Color.white;
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Smoothness", Mathf.Clamp01((1f - j.rough) * 0.7f)); m.SetFloat("_Metallic", 0f);
            if (j.set == "ph" && !string.IsNullOrEmpty(j.tex))
            {
                // Poly Haven 2K PBR: renk, normal, ortam gölgesi, yükseklik (paralaks), pürüzlülük → parlaklık
                string d = Doku1 + "/" + j.tex, b = d + "/" + j.tex + "_";
                var col = LoadPh(b + "diff_2k.jpg", false);
                if (col == null) missing.Add(j.tex);
                else
                {
                    m.SetTexture("_BaseMap", col);
                    var nrm = LoadPh(b + "nor_gl_2k.jpg", true);
                    if (nrm != null) { m.SetTexture("_BumpMap", nrm); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale", 1.15f); }
                    var ao = LoadPh(b + "ao_2k.jpg", false, true);
                    if (ao != null) { m.SetTexture("_OcclusionMap", ao); m.SetFloat("_OcclusionStrength", 1f); m.EnableKeyword("_OCCLUSIONMAP"); }
                    var disp = LoadPh(b + "disp_2k.jpg", false, true);
                    if (disp != null && j.depth > 0f) { m.SetTexture("_ParallaxMap", disp); m.SetFloat("_Parallax", Mathf.Clamp(j.depth / Mathf.Max(0.3f, j.tile), 0.005f, 0.08f)); m.EnableKeyword("_PARALLAXMAP"); }
                    var ms = SmoothnessMap(b + "rough_2k.jpg", d + "/" + j.tex + "_MS.png");
                    if (ms != null) { m.SetTexture("_MetallicGlossMap", ms); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Smoothness", 1f); m.SetFloat("_GlossMapScale", 1f); }
                }
            }
            else if (!string.IsNullOrEmpty(j.tex))
            {
                string d = TexDir(j.tex);
                if (d == null) missing.Add(j.tex);
                else
                {
                    string b = d + "/" + j.tex + "_1K-JPG_";
                    Texture2D col = j.alpha ? Combine(b + "Color.jpg", b + "Opacity.jpg", d + "/" + j.tex + "_RGBA.png") : null;
                    if (col == null) col = LoadTex(b + "Color.jpg", false);
                    m.SetTexture("_BaseMap", col);
                    var nrm = LoadTex(b + "NormalGL.jpg", true);
                    if (nrm != null) { m.SetTexture("_BumpMap", nrm); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale", 1f); }
                }
            }
            if (j.alpha) SetAlphaClip(m, true);
            if (j.emit != null && j.emit.Length >= 3)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", new Color(j.emit[0], j.emit[1], j.emit[2]) * j.emit_power * Mathf.Max(0.05f, saat.windows) * 1.6f);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            if (j.water) { m.SetColor("_BaseColor", night ? new Color(0.04f, 0.08f, 0.12f) : new Color(0.12f, 0.26f, 0.32f)); m.SetFloat("_Smoothness", 0.93f); m.SetFloat("_Metallic", 0.15f); }
            EditorUtility.SetDirty(m);
            return m;
        }

        // ================= Ağlar =================
        static readonly Dictionary<string, GameObject> vehicles = new Dictionary<string, GameObject>();

        static void BuildMesh(Transform world, JMesh jm, int k, Dictionary<string, Material> mats)
        {
            int n = jm.v.Length / 3;
            if (n == 0 || jm.sub == null || jm.sub.Length == 0) return;
            bool arac = jm.name.StartsWith("Arac_");
            var mesh = new Mesh { name = jm.name };
            if (n > 65000) mesh.indexFormat = IndexFormat.UInt32;
            var V = new Vector3[n]; var N = new Vector3[n]; var U = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                V[i] = new Vector3(jm.v[i * 3], jm.v[i * 3 + 1], jm.v[i * 3 + 2]);
                N[i] = new Vector3(jm.n[i * 3], jm.n[i * 3 + 1], jm.n[i * 3 + 2]);
                U[i] = new Vector2(jm.uv[i * 2], jm.uv[i * 2 + 1]);
            }
            mesh.vertices = V; mesh.normals = N; mesh.uv = U;
            mesh.subMeshCount = jm.sub.Length;
            var ms = new Material[jm.sub.Length];
            for (int s = 0; s < jm.sub.Length; s++)
            {
                mesh.SetTriangles(jm.sub[s].tri, s, false);
                ms[s] = mats.TryGetValue(jm.sub[s].mat, out var m) ? m : null;
            }
            mesh.RecalculateBounds();
            if (!jm.invisible) mesh.RecalculateTangents();
            string safe = jm.name.Replace("/", "_").Replace(" ", "_");
            AssetDatabase.CreateAsset(mesh, Out + "/Ag_" + k.ToString("000") + "_" + safe + ".asset");

            var go = new GameObject(jm.name);
            go.transform.SetParent(world, false);
            if (!jm.invisible)
            {
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = ms;
                bool noShadow = jm.name.StartsWith("Deniz") || jm.name.StartsWith("Tarihi") || jm.name.StartsWith("Zemin_Lekeleri");
                r.shadowCastingMode = noShadow ? ShadowCastingMode.Off : ShadowCastingMode.On;
            }
            if (arac) { go.layer = IgnoreRaycast; vehicles[jm.name] = go; return; }     // araç: hareketli, NavMesh'e pişmez
            if (jm.collide || jm.invisible)
            {
                var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = mesh;
                // zemin yüzeyi: "yüksekte mi" (görünmezlik, yukarıdan saldırı) buna göre ölçülür; yokuş yüksek sayılmaz
                string zn = jm.name;
                if (zn == "Arazi" || zn == "Sokaklar" || zn == "Meydanlar" || zn == "Rihtim" || zn.StartsWith("Iskele") || zn.EndsWith("_Avlu") || zn.EndsWith("_Temel") || zn == "Bahceler")
                    go.AddComponent<ZeminYuzeyi>();
            }
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
        }

        // ================= Eşyalar =================
        static readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();

        static GameObject PropPrefab(string a)
        {
            if (prefabs.TryGetValue(a, out var p)) return p;
            string dir = Esya + "/" + a;
            p = null;
            if (AssetDatabase.IsValidFolder(dir))
                foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { dir }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(g);
                    if (path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)) { p = AssetDatabase.LoadAssetAtPath<GameObject>(path); break; }
                }
            if (p == null) missing.Add(a);
            prefabs[a] = p;
            return p;
        }

        /// <summary>Bir bina ağının sınır kutusu ortasında (üstünde) boş nokta: ses kaynağı için.</summary>
        static Transform Nokta(Transform world, string mesh, string ad, float up)
        {
            var go = world.Find(mesh);
            var r = go != null ? go.GetComponent<Renderer>() : null;
            if (r == null) return null;
            var t = new GameObject(ad).transform; t.SetParent(world, false); t.position = r.bounds.center + Vector3.up * up;
            return t;
        }

        /// <summary>Harita üreticisinin çatı yolları (yerlesim → tirmanma): her biri iki uçlu tırmanma noktası.</summary>
        static void Climbs(Transform world, Dictionary<string, object> place)
        {
            if (!place.TryGetValue("tirmanma", out var tv) || !(tv is List<object> list)) return;
            var root = new GameObject("Cati_Yollari").transform; root.SetParent(world, false);
            int i = 0;
            foreach (Dictionary<string, object> c in list)
            {
                string tur = S(c["tur"]);
                var a = (List<object>)c["a"]; var b = (List<object>)c["b"];
                Vector3 pa = new Vector3(F(a[0]), F(a[1]), F(a[2])), pb = new Vector3(F(b[0]), F(b[1]), F(b[2]));
                bool avlu = c.TryGetValue("avlu", out var av) && av is bool ab && ab;
                float h = Mathf.Abs(pb.y - pa.y);
                var g = new GameObject("Tirmanma_" + i + "_" + tur).transform; g.SetParent(root, false); g.position = pa;
                var A = new GameObject("Alt").transform; A.SetParent(g, false); A.position = pa;
                var B = new GameObject("Ust").transform; B.SetParent(g, false); B.position = pb;
                var up = A.gameObject.AddComponent<Climbable>(); var dn = B.gameObject.AddComponent<Climbable>();
                up.destination = B; dn.destination = A; up.interactPoint = A; dn.interactPoint = B;
                up.id = "v2_tir_" + i + "_a"; dn.id = "v2_tir_" + i + "_b";
                switch (tur)
                {
                    case "sarmasik":
                        up.climbersOnly = dn.climbersOnly = true; up.ses = dn.ses = "ip";
                        up.label = "Sarmaşığa tırman (Leyla)"; dn.label = "Sarmaşıktan in (Leyla)";
                        up.useTime = 1.2f + h * 0.12f; dn.useTime = 1f + h * 0.08f; break;
                    case "merdiven":
                        up.label = avlu ? "Merdivenden dama çık" : "Merdivenden çık"; dn.label = avlu ? "Merdivenden avluya in" : "Merdivenden in";
                        up.ses = dn.ses = "adim_ahsap";
                        up.useTime = 0.8f + h * 0.1f; dn.useTime = 0.7f + h * 0.08f; break;
                    case "kalas":
                        up.label = dn.label = "Kalastan karşı dama geç"; up.useTime = dn.useTime = 1.5f; up.ses = dn.ses = "gicirti"; break;
                    default:
                        up.label = dn.label = "Korkuluğu aşıp yan dama geç"; up.useTime = dn.useTime = 0.8f; break;
                }
                i++;
            }
        }

        /// <summary>
        /// Lağım kapakları geçit olur. Haldun kapağı kaldırır (gürültülü), sonra herkes iner; çıkılan ucun kapağı da açılır (içeriden itilir).
        /// Kapaklar en yakın görev yerine göre adlanır ve görev akışı yönünde halka kurar.
        /// </summary>
        static void Sewers(Transform props, Dictionary<string, object> place)
        {
            var holes = new List<Transform>();
            foreach (Transform t in props) if (t.name == "water_manhole_cover") holes.Add(t);
            if (holes.Count < 2) return;
            var g = place.TryGetValue("gorev", out var go) ? go as Dictionary<string, object> : null;
            var pts = (Dictionary<string, object>)place["noktalar"];
            Func<List<object>, Vector3> V = l => new Vector3(F(l[0]), F(l[1]), F(l[2]));
            var refs = new List<KeyValuePair<string, Vector3>>();
            if (g != null && g.ContainsKey("kahvehane")) refs.Add(new KeyValuePair<string, Vector3>("Kahvehane", V((List<object>)g["kahvehane"])));
            if (pts.ContainsKey("sevk_defteri")) refs.Add(new KeyValuePair<string, Vector3>("Liman arkası", V((List<object>)pts["sevk_defteri"])));
            if (g != null && g.ContainsKey("hasan")) refs.Add(new KeyValuePair<string, Vector3>("Karakol arkası", V((List<object>)g["hasan"])));
            // her kapağa en yakın görev yeri; halka sırası görev sırasıdır
            var named = new List<KeyValuePair<int, Transform>>(); var names = new Dictionary<Transform, string>();
            foreach (var h in holes)
            {
                int bi = refs.Count; float bd = float.MaxValue;
                for (int i = 0; i < refs.Count; i++) { float d = Vector3.Distance(refs[i].Value, h.position); if (d < bd) { bd = d; bi = i; } }
                names[h] = bi < refs.Count ? refs[bi].Key : "Lağım " + (named.Count + 1);
                named.Add(new KeyValuePair<int, Transform>(bi, h));
            }
            named.Sort((a, b) => a.Key.CompareTo(b.Key));
            var black = T.Mat("Delik", new Color(0.02f, 0.02f, 0.02f));
            var ring = new List<Passage>();
            foreach (var kv in named)
            {
                var h = kv.Value;
                var hole = GameObject.CreatePrimitive(PrimitiveType.Cylinder); UnityEngine.Object.DestroyImmediate(hole.GetComponent<Collider>());
                hole.name = "Lagim_Agzi"; hole.transform.SetParent(h, false); hole.transform.localPosition = new Vector3(0f, 0.005f, 0f); hole.transform.localScale = new Vector3(0.62f, 0.004f, 0.62f);
                hole.GetComponent<Renderer>().sharedMaterial = black;
                var ps = h.gameObject.AddComponent<Passage>();
                ps.id = "v2_lagim_" + ring.Count; ps.need = Passage.Need.Strong;
                ps.lid = h.childCount > 0 ? h.GetChild(0) : null;          // Poly Haven kapak ağı kenara kayar
                ps.openTime = 1.4f; ps.travelTime = 5f; ps.openNoise = 3f;
                ps.closedLabel = "Lağım kapağını kaldır (Haldun)";
                ring.Add(ps);
            }
            string route = string.Join(" → ", named.ConvertAll(kv => names[kv.Value])) + " → " + names[named[0].Value];
            for (int i = 0; i < ring.Count; i++)
            {
                var next = ring[(i + 1) % ring.Count];
                ring[i].destination = next.transform; ring[i].linked = next;
                ring[i].openLabel = "Lağıma in → " + names[next.transform];
                ring[i].openMessage = "Haldun dökme kapağı kaldırdı. Lağım şebekesi: " + route + ". Açık kapaktan herkes inebilir; çıktığın kapak içeriden itilir.";
            }
        }

        /// <summary>
        /// Daha önce indirilmiş eşya modellerini okunabilir yap (Read/Write). Yol ağı (NavMesh) çalışma anında pişerken
        /// eşyaların ağını okur; okunamayan ağ editörde uyarı basar, oyun sürümünde engel olmaz. Yalnız kapalı olanlar yeniden içe aktarılır.
        /// </summary>
        static void ReadableProps()
        {
            if (!AssetDatabase.IsValidFolder(Esya)) return;
            var fix = new List<ModelImporter>();
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Esya }))
                if (AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) is ModelImporter mi && !mi.isReadable) fix.Add(mi);
            if (fix.Count == 0) return;
            EditorUtility.DisplayProgressBar("Ch1 v2", "Eşya modelleri okunabilir yapılıyor (" + fix.Count + ")", 0.6f);
            AssetDatabase.StartAssetEditing();
            try { foreach (var mi in fix) { mi.isReadable = true; mi.SaveAndReimport(); } }
            finally { AssetDatabase.StopAssetEditing(); }
            Debug.Log("[Ch1v2] " + fix.Count + " eşya modeli okunabilir yapıldı (NavMesh için).");
        }

        static void PlaceProp(Transform parent, string a, float x, float y, float z, float rot, float sc)
        {
            var pf = PropPrefab(a);
            if (pf == null) return;
            // tutucu: konum/dönüş/ölçek; FBX kökünün kendi eksen düzeltmesi (Blender -90°) korunur
            var holder = new GameObject(a).transform;
            holder.SetParent(parent, false);
            holder.position = new Vector3(x, y, z); holder.rotation = Quaternion.Euler(0f, rot, 0f); holder.localScale = Vector3.one * sc;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(pf, holder);
            FixPropMaterials(inst, a);
            bool cover = a.Contains("crate") || a.Contains("barrel") || a.Contains("cannon") || a.Contains("Table") || a.Contains("bench") || a.Contains("fire_pit") || a.Contains("boulder") || a.Contains("pier") || a.Contains("ship");
            if (cover)
                foreach (var mf in inst.GetComponentsInChildren<MeshFilter>())
                    if (mf.sharedMesh != null && mf.GetComponent<Collider>() == null) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            if (a.Contains("lamp") || a.Contains("lantern")) inst.layer = 0;
        }

        /// <summary>Poly Haven eşyalarına URP Lit malzeme: textures klasöründen diff (+opacity), nor_gl. Malzeme adına en uygun doku seti seçilir.</summary>
        static void FixPropMaterials(GameObject inst, string a)
        {
            string tdir = Esya + "/" + a + "/textures";
            if (!AssetDatabase.IsValidFolder(tdir)) return;
            var files = Directory.GetFiles(tdir);
            foreach (var r in inst.GetComponentsInChildren<Renderer>())
            {
                var src = r.sharedMaterials; var dst = new Material[src.Length];
                for (int i = 0; i < src.Length; i++)
                {
                    string mname = src[i] != null ? src[i].name.ToLowerInvariant() : a.ToLowerInvariant();
                    string diff = null;
                    foreach (var f in files)
                    {
                        string fn = Path.GetFileName(f).ToLowerInvariant();
                        if (!fn.Contains("_diff_") || fn.EndsWith(".meta")) continue;
                        if (diff == null) diff = f;
                        string prefix = fn.Substring(0, fn.IndexOf("_diff_"));
                        if (mname.StartsWith(prefix) || prefix.StartsWith(mname)) { diff = f; break; }
                    }
                    if (diff == null) { dst[i] = src[i]; continue; }
                    string pre = Path.GetFileName(diff); pre = pre.Substring(0, pre.ToLowerInvariant().IndexOf("_diff_"));
                    if (!propMats.TryGetValue(pre, out var m))
                    {
                        m = NewLit(MatDir + "/Esya_" + pre + ".mat");
                        string diffA = diff.Replace('\\', '/');
                        string opa = null, nor = null;
                        foreach (var f in files)
                        {
                            string fn = Path.GetFileName(f);
                            if (fn.EndsWith(".meta") || !fn.StartsWith(pre)) continue;
                            if (fn.Contains("_opacity_")) opa = f.Replace('\\', '/');
                            if (fn.Contains("_nor_gl_")) nor = f.Replace('\\', '/');
                        }
                        Texture2D col = opa != null ? Combine(diffA, opa, tdir + "/" + pre + "_RGBA.png") : null;
                        if (col == null) col = LoadTex(diffA, false);
                        m.SetTexture("_BaseMap", col); m.SetColor("_BaseColor", Color.white);
                        m.SetFloat("_Smoothness", 0.25f); m.SetFloat("_Metallic", 0f);
                        if (nor != null) { var nt = LoadTex(nor, true); if (nt != null) { m.SetTexture("_BumpMap", nt); m.EnableKeyword("_NORMALMAP"); } }
                        if (opa != null) SetAlphaClip(m, true);
                        EditorUtility.SetDirty(m);
                        propMats[pre] = m;
                    }
                    dst[i] = m;
                }
                r.sharedMaterials = dst;
            }
        }

        /// <summary>Baca dumanı: yavaş yükselen, rüzgârla sürüklenen, büyüyüp sönen gri parçacıklar.</summary>
        static void Smoke(Transform parent, Vector3 local, float size)
        {
            var go = new GameObject("Duman"); go.transform.SetParent(parent, false); go.transform.localPosition = local;
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main; main.startLifetime = 9f; main.startSpeed = 1.4f; main.startSize = size; main.maxParticles = 120;
            main.startColor = new Color(0.32f, 0.31f, 0.3f, 0.55f); main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 5f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 8f; sh.radius = 0.5f;
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World; vel.x = new ParticleSystem.MinMaxCurve(1.6f); vel.y = new ParticleSystem.MinMaxCurve(0.4f); vel.z = new ParticleSystem.MinMaxCurve(0.5f);
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 3.2f));
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(new Color(0.3f, 0.3f, 0.3f), 0f), new GradientColorKey(new Color(0.55f, 0.55f, 0.55f), 1f) },
                                          new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.55f, 0.12f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            var sh2 = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh2 != null)
            {
                var m = new Material(sh2); m.SetFloat("_Surface", 1f); m.SetColor("_BaseColor", Color.white);
                var tex = AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd"); if (tex != null) m.SetTexture("_BaseMap", tex);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3000;
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0f);
                AssetDatabase.CreateAsset(m, Out + "/Duman_" + parent.name + ".mat");
                r.sharedMaterial = m;
            }
        }

        // ================= Muhafızlar ve siviller =================
        static void BuildGuards(List<object> list)
        {
            var en = new GameObject("Muhafizlar").transform;
            Trait[] traits = { Trait.Normal, Trait.Dikkatli, Trait.Tembel, Trait.Normal, Trait.Merakli, Trait.Cesur, Trait.Normal, Trait.Dikkatli };
            for (int i = 0; i < list.Count; i++)
            {
                var g = (List<object>)list[i];
                string durum = S(g[5]);
                var rl = (List<object>)g[6];
                var rps = new RoutePoint[rl.Count];
                for (int k = 0; k < rl.Count; k++)
                {
                    var r = (List<object>)rl[k];
                    rps[k] = new RoutePoint { position = new Vector3(F(r[0]), F(r[1]), F(r[2])), wait = F(r[3]), lookYaw = F(r[4]) };
                }
                bool elite = i == 3;                                     // karakol avlusundaki subay
                var e = T.BuildEnemy(en, "v2_" + i, elite, traits[i % traits.Length], durum == "nobet" || durum == "cati", rps);
                if (night && durum == "devriye") T.GiveLantern(e);
                if (durum == "cati") { e.fovOverride = 60f; e.rangeOverride = 20f; e.typeName = "Çatı nöbetçisi"; e.trait = Trait.Dikkatli; }   // damdan uzağı görür, dar açı
            }
        }

        static void BuildCivilians(List<object> list)
        {
            var root = new GameObject("Siviller").transform;
            var groupCount = new Dictionary<int, int>();
            for (int i = 0; i < list.Count; i++)
            {
                var c = (List<object>)list[i];
                var go = new GameObject("Sivil_" + i + "_" + S(c[5]));
                go.transform.SetParent(root, false);
                go.transform.position = new Vector3(F(c[1]), F(c[2]), F(c[3]));
                go.transform.rotation = Quaternion.Euler(0f, F(c[4]), 0f);
                go.layer = IgnoreRaycast;
                var s = go.AddComponent<Sivil>();
                s.rol = S(c[0]); s.etkinlik = S(c[5]); s.grup = (int)F(c[6]);
                if (s.grup != 0) { groupCount.TryGetValue(s.grup, out int nn); s.sira = nn; groupCount[s.grup] = nn + 1; }
                if (c.Count > 7 && c[7] is List<object> path)
                    foreach (List<object> p in path) s.yol.Add(new Vector3(F(p[0]), F(p[1]), F(p[2])));
            }
        }

        // ================= Yardımcılar =================
        static float F(object o) => o is double d ? (float)d : o is long l ? l : o is int i ? i : o is bool b ? (b ? 1f : 0f) : 0f;
        static string S(object o) => o as string ?? "";
        static Color Hex(string h)
        {
            if (h.Length < 6) return Color.white;
            return new Color(int.Parse(h.Substring(0, 2), NumberStyles.HexNumber) / 255f, int.Parse(h.Substring(2, 2), NumberStyles.HexNumber) / 255f, int.Parse(h.Substring(4, 2), NumberStyles.HexNumber) / 255f);
        }
    }

    /// <summary>Küçük JSON ayrıştırıcı (yerleşim dosyası karışık dizi içerir; JsonUtility okuyamaz). Sözlük, liste, double, string, bool, null.</summary>
    static class MiniJson
    {
        public static object Parse(string s) { int i = 0; return Value(s, ref i); }

        static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

        static object Value(string s, ref int i)
        {
            Ws(s, ref i);
            char c = s[i];
            if (c == '{')
            {
                var d = new Dictionary<string, object>(); i++;
                Ws(s, ref i); if (s[i] == '}') { i++; return d; }
                while (true)
                {
                    Ws(s, ref i); string k = Str(s, ref i); Ws(s, ref i); i++; // ':'
                    d[k] = Value(s, ref i); Ws(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    i++; return d;                                              // '}'
                }
            }
            if (c == '[')
            {
                var l = new List<object>(); i++;
                Ws(s, ref i); if (s[i] == ']') { i++; return l; }
                while (true)
                {
                    l.Add(Value(s, ref i)); Ws(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    i++; return l;                                              // ']'
                }
            }
            if (c == '"') return Str(s, ref i);
            if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; return true; }
            if (s.Length - i >= 5 && string.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; return false; }
            if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; return null; }
            int st = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            return double.Parse(s.Substring(st, i - st), CultureInfo.InvariantCulture);
        }

        static string Str(string s, ref int i)
        {
            var sb = new StringBuilder(); i++;
            while (s[i] != '"')
            {
                if (s[i] == '\\')
                {
                    i++;
                    char e = s[i];
                    if (e == 'u') { sb.Append((char)Convert.ToInt32(s.Substring(i + 1, 4), 16)); i += 4; }
                    else sb.Append(e == 'n' ? '\n' : e == 't' ? '\t' : e == 'r' ? '\r' : e == 'b' ? '\b' : e == 'f' ? '\f' : e);
                }
                else sb.Append(s[i]);
                i++;
            }
            i++;
            return sb.ToString();
        }
    }
}
