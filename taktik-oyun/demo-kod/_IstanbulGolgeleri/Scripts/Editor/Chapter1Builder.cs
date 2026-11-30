using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using T = IstanbulGolgeleri.EditorTools.TestMapBuilder;

namespace IstanbulGolgeleri.EditorTools
{
    /// <summary>
    /// "İstanbul Gölgeleri → Chapter 1: Galata'nın Gecesi" (gri kutu, v1.0).
    /// Kroki (x doğu, z kuzey):
    ///   Güneybatı: Karaköy iskelesi (başlangıç) → Karaköy sokakları (fenerler, fenerli devriye, asma tabela kazası)
    ///   Orta: Galata karakolu (avlu, subay, çan, takviye kapısı, Hasan'ın naaşı, arka kapıda Nuri Baba'nın el arabası,
    ///         damına merdiven: subayın üstüne atlama)
    ///   Doğu: Liman İdaresi (içeride çavuş yoklama yapar, sevk sayfası masada, doğu duvarında kilitli kapı)
    ///   Kuzey: Yüksekkaldırım merdiveni → Kuledibi düzlüğü (y = 4): Galata Kulesi, projektör, sığınak kapısı (çıkış)
    /// </summary>
    public static class Chapter1Builder
    {
        const string ScenePath = T.Root + "/Scenes/Ch1_Galata.unity";
        static readonly Vector3 Start = new Vector3(-38f, 0f, -36f);

        [MenuItem("İstanbul Gölgeleri/Chapter 1: Galata'nın Gecesi (gri kutu)", priority = 3)]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            T.EnsureFolder(T.Root, "Scenes");
            T.EnsureFolder(T.Root, "Materials");
            T.mats.Clear();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---------------- Işık: sokağa çıkma yasağı gecesi ----------------
            var moon = new GameObject("Ay Isigi").AddComponent<Light>();
            moon.type = LightType.Directional; moon.color = new Color(0.5f, 0.58f, 0.9f); moon.intensity = 0.32f;
            moon.shadows = LightShadows.Soft; moon.transform.rotation = Quaternion.Euler(55f, 30f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.17f, 0.2f, 0.3f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = new Color(0.07f, 0.09f, 0.15f); RenderSettings.fogDensity = 0.009f;

            Transform w = new GameObject("Dunya").transform;
            Color stone = new Color(0.6f, 0.55f, 0.48f), stone2 = new Color(0.52f, 0.46f, 0.4f), cobble = new Color(0.36f, 0.33f, 0.3f);

            // ---------------- Zemin, su, iskele ----------------
            T.Box(w, "Zemin", new Vector3(0f, -0.5f, -2f), new Vector3(100f, 1f, 60f), "Arnavut", cobble);
            var sea = T.Box(w, "Deniz", new Vector3(0f, -1.3f, -70f), new Vector3(220f, 0.2f, 76f), "Su", new Color(0.06f, 0.13f, 0.23f));
            Object.DestroyImmediate(sea.GetComponent<Collider>());
            T.Box(w, "Karakoy_Iskelesi", new Vector3(-38f, -0.5f, -36f), new Vector3(6f, 1f, 8f), "Zemin", new Color(0.4f, 0.31f, 0.22f));
            T.Hiding(w, "SuKenari", new Vector3(0f, 0.5f, -31.4f), new Vector3(100f, 1f, 1.2f), HidingKind.Water, "Su kenarı");
            T.Hiding(w, "SuKenari_Iskele_B", new Vector3(-41.4f, 0.5f, -36f), new Vector3(0.8f, 1f, 8f), HidingKind.Water, "Su kenarı");
            T.Hiding(w, "SuKenari_Iskele_D", new Vector3(-34.6f, 0.5f, -36f), new Vector3(0.8f, 1f, 8f), HidingKind.Water, "Su kenarı");
            var boat = T.Box(w, "Yorgo_nun_Kayigi", new Vector3(-43f, -0.7f, -38f), new Vector3(2.4f, 1f, 5.5f), "Ahsap", new Color(0.33f, 0.22f, 0.14f));
            Object.DestroyImmediate(boat.GetComponent<Collider>());
            T.Box(w, "Sinir_Bati", new Vector3(-50.3f, 3f, -2f), new Vector3(0.6f, 6f, 60f), "Duvar", stone);
            T.Box(w, "Sinir_Dogu", new Vector3(50.3f, 3f, -2f), new Vector3(0.6f, 6f, 60f), "Duvar", stone);

            // ---------------- Karaköy blokları ----------------
            Block(w, "B1", -44f, -18f, 8f, 14f, 7f, stone);
            Block(w, "B2", -30f, -22f, 10f, 8f, 8f, stone2);
            Block(w, "B3", -30f, -8f, 10f, 10f, 7f, stone);
            Block(w, "B4", -14f, -22f, 10f, 8f, 9f, stone2);
            Block(w, "B5", -14f, -8f, 10f, 10f, 6f, stone);
            Block(w, "B6", 2f, -24f, 10f, 8f, 7f, stone2);
            Block(w, "B7", -30f, 8f, 12f, 14f, 8f, stone2);
            Block(w, "B9", 10f, -8f, 8f, 10f, 6f, stone); // Liman İdaresi'nin batısında, kapıya giden sokağı daraltır

            // ---------------- Karakol ----------------
            BuildKarakol(w, out var cartSpot);

            // ---------------- Liman İdaresi ----------------
            BuildLiman(w);

            // ---------------- Yüksekkaldırım ve Kuledibi ----------------
            var ramp = T.Box(w, "Yuksekkaldirim_Merdiveni", new Vector3(30f, 2f, 20.25f), new Vector3(4f, 0.4f, 17f), "Duvar", new Color(0.55f, 0.52f, 0.48f));
            ramp.transform.rotation = Quaternion.Euler(-13.6f, 0f, 0f);
            GreyboxKit.Building(w, "Merdiven_Bati_Evler", new Vector3(24.5f, 0f, 20.5f), new Vector3(5f, 8f, 16f), stone2, 2);
            GreyboxKit.Building(w, "Merdiven_Dogu_Evler", new Vector3(35.5f, 0f, 20.5f), new Vector3(5f, 8f, 16f), stone, 3);
            T.Box(w, "Kuledibi_Duzlugu", new Vector3(30f, 2f, 39f), new Vector3(44f, 4f, 22f), "Arnavut", cobble);
            var tower = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tower.name = "Galata_Kulesi"; tower.transform.SetParent(w);
            tower.transform.position = new Vector3(30f, 4f + 12f, 42f); tower.transform.localScale = new Vector3(5f, 12f, 5f);
            tower.GetComponent<Renderer>().sharedMaterial = T.Mat("Kule", new Color(0.58f, 0.54f, 0.5f));
            var cone = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(cone.GetComponent<Collider>());
            cone.name = "Kule_Kulah"; cone.transform.SetParent(tower.transform, false);
            cone.transform.localPosition = new Vector3(0f, 1.1f, 0f); cone.transform.localScale = new Vector3(1.15f, 0.12f, 1.15f);
            cone.GetComponent<Renderer>().sharedMaterial = T.Mat("Cati", new Color(0.3f, 0.32f, 0.36f));
            // kemer altları (saklanma) ve sığınak
            Arcade(w, "Kemer_Alti_1", new Vector3(16f, 4f, 33f), new Vector3(3f, 1f, 2f));
            Arcade(w, "Kemer_Alti_2", new Vector3(44f, 4f, 40f), new Vector3(2f, 1f, 3f));
            Arcade(w, "Kemer_Alti_3", new Vector3(22f, 4f, 46f), new Vector3(3f, 1f, 2f));
            CrateAt(w, "Kuledibi_Sandik_1", new Vector3(26f, 4f, 35f), 1.1f);
            CrateAt(w, "Kuledibi_Sandik_2", new Vector3(36f, 4f, 44.5f), 1.1f);
            CrateAt(w, "Kuledibi_Sandik_3", new Vector3(14f, 4f, 37f), 1.1f);
            GreyboxKit.Building(w, "Siginak_Ev", new Vector3(12f, 4f, 51.5f), new Vector3(10f, 6.4f, 3f), stone2, 0, true, false);
            var exit = new GameObject("Siginak_Cikis"); exit.transform.SetParent(w);
            exit.transform.position = new Vector3(12f, 4.5f, 48.4f); exit.layer = Vision.IgnoreRaycastLayer;
            var ec = exit.AddComponent<BoxCollider>(); ec.isTrigger = true; ec.size = new Vector3(3f, 1f, 2.4f);
            exit.AddComponent<ExitZone>();
            var em = T.Box(exit.transform, "Cikis_Isareti", new Vector3(12f, 4.02f, 48.4f), new Vector3(3f, 0.04f, 2.4f), "Cikis", new Color(0.35f, 0.75f, 0.4f));
            Object.DestroyImmediate(em.GetComponent<Collider>());
            BuildSearchlight(w);

            // ---------------- Fenerler (ışık adaları) ----------------
            Vector3[] lamps = { new Vector3(-36f, 0f, -29.5f), new Vector3(-36.8f, 0f, -15f), new Vector3(-22.6f, 0f, -20f), new Vector3(-22.6f, 0f, -9.5f),
                                new Vector3(-6.6f, 0f, -16f), new Vector3(-7f, 0f, -1f), new Vector3(13.6f, 0f, -1.4f), new Vector3(15f, 0f, 9f),
                                new Vector3(27.6f, 4f, 30.6f), new Vector3(18f, 4f, 45.4f) };
            for (int i = 0; i < lamps.Length; i++) T.Lamp(w, "Fener_" + i, "ch1_fener_" + i, lamps[i], new Vector3(0.9f, 0f, 0.5f));

            // ---------------- Saklanma, siper ----------------
            T.Sacks(w, "Cuval_Iskele", new Vector3(-41.2f, 0f, -28.5f));
            T.Sacks(w, "Cuval_Iskele_2", new Vector3(-38.6f, 0f, -26.8f));
            T.Sacks(w, "Cuval_Rihtim_Dogu", new Vector3(-30.5f, 0f, -27.6f));
            T.Sacks(w, "Cuval_Kapi", new Vector3(-12.6f, 0f, -1.4f));
            T.Sacks(w, "Cuval_Sokak", new Vector3(-28.6f, 0f, -15.6f));
            T.Sacks(w, "Cuval_Guney", new Vector3(-8f, 0f, -28.8f));
            T.Sacks(w, "Cuval_Meydan", new Vector3(-17.2f, 0f, -1.2f));
            T.Sacks(w, "Cuval_Rihtim", new Vector3(10f, 0f, 6f));
            foreach (var c in new[] { new Vector3(-34f, 0f, -27f), new Vector3(-24f, 0f, -16.8f), new Vector3(-8f, 0f, -14.5f), new Vector3(-2f, 0f, -2f), new Vector3(8f, 0f, 1.5f), new Vector3(20f, 0f, 8f), new Vector3(26f, 0f, 10.5f) })
                T.Crate(w, "Siper", c, 1.1f);
            T.Hiding(w, "Bos_Varil_Rihtim", new Vector3(17.5f, 0.5f, 10.5f), new Vector3(1f, 1f, 1f), HidingKind.Container, "Boş varil");
            HangingSign(w, new Vector3(-22f, 4.8f, -15.5f), new Vector3(-19.4f, 0.6f, -14f), new Vector3(-20.2f, 0f, -14f));

            // ---------------- Bildiriler (çevresel anlatım) ----------------
            Vector3[] posters = { new Vector3(-30f, 1.8f, -13.05f), new Vector3(1.5f, 1.6f, 1.72f), new Vector3(15.75f, 1.8f, -9f) };
            for (int i = 0; i < posters.Length; i++)
            {
                var p = T.Box(w, "Isgal_Bildirisi_" + i, posters[i], new Vector3(i == 2 ? 0.05f : 0.9f, 1.2f, i == 2 ? 0.9f : 0.05f), "Bildiri", new Color(0.88f, 0.84f, 0.72f));
                Object.DestroyImmediate(p.GetComponent<Collider>());
            }

            // ---------------- Yönetici ----------------
            var gm = new GameObject("GameManager").AddComponent<GameManager>();
            gm.navBoundsCenter = new Vector3(0f, 4f, 8f);
            gm.navBoundsSize = new Vector3(110f, 20f, 92f);
            gm.objectiveText = "Galata'ya gir: Liman İdaresi'ndeki sevk defterinden tutuklananların sayfasını al.";
            gm.rollCallInterval = 75f; gm.shoutRadius = 15f;
            gm.dawnSeconds = 780f; // 13 dakika: sabah ezanında devriyeler ikiye katlanır
            gm.useBadges = true; gm.badgeSet = "ch1";
            gm.victoryTitle = "Chapter 1 Tamamlandı";
            gm.victoryBody = "\"Galata'nın Gecesi\" · Sırada: Chapter 2 \"Pera'da Bir Gece\"\nR: baştan başla";

            var haldunGo = T.BuildPlayer("Haldun", "Hamal kâhyası · Eski yüzbaşı", new Color(0.88f, 0.48f, 0.22f), Start, 4, 3.5f, 2.0f, 2.8f, 2, new List<AbilityDef>
            {
                new AbilityDef { name = "Kanca", kind = AbilityKind.MeleeLethal, useTime = 0.7f, noise = 2f, range = 1.25f, worksOnElite = true, description = "Yakın dövüş öldürme. Subayları da indirebilen tek kişi." },
                new AbilityDef { name = "Kapış", kind = AbilityKind.MeleeKnockout, useTime = 1.3f, noise = 1.5f, range = 1.25f, description = "Pehlivan kapışı: boğarak bayıltır. 45 sn sonra ayılır. Subaya işlemez." },
                new AbilityDef { name = "Nara", kind = AbilityKind.Shout, useTime = 0.4f, radius = 9f, cooldown = 6f, description = "Halkadaki muhafızlar sesi araştırmaya gelir. Subay ve sabit nöbetçi sadece başını çevirir." },
                new AbilityDef { name = "Çifte", kind = AbilityKind.Shotgun, useTime = 0.5f, range = 6f, noise = 22f, ammo = 2, description = "Yorgo'nun çiftesi: önündeki 30°'lik koni içinde 6 m'ye kadar herkesi indirir. 2 fişek. Bütün Galata duyar." },
            });
            haldunGo.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            var haldun = haldunGo.GetComponent<PlayerUnit>(); haldun.strong = true;

            // ---------------- Muhafızlar: 6 tasarlanmış karşılaşma (v1.2) ----------------
            // Her karşılaşma farklı bir aletle çözülen küçük bir bulmaca. Zorluk iskeleden Kuledibi'ne artar.
            var en = new GameObject("Muhafizlar").transform;

            // K1 · İskele ikilisi (kolay, yoldaş kuralını öğretir): sırtı dönük tembel nöbetçi + balık tutan eşi.
            // Eşi 4 sn denize, 4 sn nöbetçiye bakar: denize bakarken indir ve sakla, yoksa eşi kaybolduğunu fark eder.
            var k1 = T.BuildEnemy(en, "k1", false, Trait.Tembel, true, new[] { T.RP(-36.5f, -29f, 5f, 0f), T.RP(-36.5f, -29f, 5f, 15f) });
            var k1b = T.BuildEnemy(en, "k1b", false, Trait.Normal, true, new[] { T.RP(-32.8f, -30.4f, 4f, 180f), T.RP(-32.8f, -30.4f, 4f, 275f) });
            k1.buddyId = "k1b"; k1b.buddyId = "k1";

            // K2 · Fenerin penceresi: fenerli devriye döngüsü + fenerin dibinde sokağa bakan nöbetçi (eşler).
            // Devriye uzak köşedeyken karanlık pencere açılır. Asma tabela devriyenin yolunun üstünde.
            var k2 = T.BuildEnemy(en, "k2", false, Trait.Normal, false, new[] { T.RP(-37.5f, -28.5f, 2f, 0f), T.RP(-37.5f, -15.5f, 2f, 90f), T.RP(-22f, -15.5f, 2f, 180f), T.RP(-22f, -28.5f, 2f, 270f) });
            T.GiveLantern(k2);
            var k4 = T.BuildEnemy(en, "k4", false, Trait.Dikkatli, false, new[] { T.RP(-22.5f, -9f, 5f, 180f), T.RP(-22.5f, -9f, 4f, 200f) });
            k2.buddyId = "k4"; k4.buddyId = "k2";
            T.BuildEnemy(en, "k3", false, Trait.Merakli, false, new[] { T.RP(-6f, -29f, 2f, 0f), T.RP(-6f, -1.5f, 3f, 180f) });

            // K3 · Göz göze kapı: karakol kapısının iki yanında birbirine bakan iki nöbetçi (eşler, sese birlikte gelirler).
            // Çözümler: batı ara sokaktan sundurma merdivenine dolaş · meydandaki çuvaldan naraya çekip birini pusuya düşür, ötekini eşini aramaya gelince al · çifte (gürültülü).
            var k5a = T.BuildEnemy(en, "k5a", false, Trait.Normal, false, new[] { T.RP(-6.2f, 0.6f, 6f, 90f), T.RP(-6.2f, 0.6f, 6f, 120f) });
            var k5b = T.BuildEnemy(en, "k5b", false, Trait.Dikkatli, false, new[] { T.RP(-1.8f, 0.6f, 6f, 270f), T.RP(-1.8f, 0.6f, 6f, 240f) });
            k5a.buddyId = "k5b"; k5b.buddyId = "k5a";

            // K4 · Avlu üçgeni: subay + avlu devriyesi + binanın kapısında avluya bakan nöbetçi (devriyeyle eş).
            // Subaya sundurma damından atla (devriye doğu uçtayken) · yığını devriyenin üstüne devir · eşi onu aramaya gelince al.
            T.BuildEnemy(en, "s1", true, Trait.Normal, false, new[] { T.RP(-8f, 7.5f, 4f, 180f), T.RP(-8f, 7.5f, 4f, 205f) });
            var k6 = T.BuildEnemy(en, "k6", false, Trait.Korkak, false, new[] { T.RP(-6f, 4.5f, 2f, 90f), T.RP(4f, 4.5f, 2f, 270f) });
            var k6b = T.BuildEnemy(en, "k6b", false, Trait.Normal, true, new[] { T.RP(-4f, 10.6f, 5f, 180f), T.RP(-4f, 10.6f, 5f, 165f) });
            k6.buddyId = "k6b"; k6b.buddyId = "k6";

            // K5 · Liman yoklaması: çavuş içeride dolaşır ve 75 sn'de bir sayım yapar. İki iç nöbetçi birbirini gözler.
            // Önce çavuşu indirirsen yoklama biter ama onu iki nöbetçi de görebilir: sıra seçimi bulmacası.
            var c1 = T.BuildEnemy(en, "c1", false, Trait.Dikkatli, false, new[] { T.RP(20f, -12f, 3f, 90f), T.RP(31f, -2f, 4f, 0f), T.RP(31f, -12f, 3f, 270f) });
            c1.rollCaller = true; c1.typeName = "Nöbetçi çavuş";
            var k8a = T.BuildEnemy(en, "k8a", false, Trait.Normal, true, new[] { T.RP(22.5f, -10.5f, 5f, 0f), T.RP(22.5f, -10.5f, 5f, 20f) });
            var k8b = T.BuildEnemy(en, "k8b", false, Trait.Merakli, true, new[] { T.RP(22.5f, -0.6f, 5f, 180f), T.RP(22.5f, -0.6f, 5f, 160f) });
            k8a.buddyId = "k8b"; k8b.buddyId = "k8a";
            T.BuildEnemy(en, "k7", false, Trait.Normal, true, new[] { T.RP(14.8f, -5f, 5f, 270f), T.RP(14.8f, -5f, 5f, 250f) });

            // K6 · Kuledibi: merdivenin dibinde sırtı dönük nöbetçi, tepede bir aşağıya bir kuleye bakan nöbetçi
            // (4 sn'lik pencerede son 6 m'yi çömelerek çık), projektör, fenerli devriye, sığınak yolunda cesur nöbetçi.
            T.BuildEnemy(en, "k9", false, Trait.Tembel, true, new[] { T.RP(30f, 12.6f, 5f, 0f), T.RP(30f, 12.6f, 5f, 15f) });
            T.BuildEnemy(en, "k9b", false, Trait.Normal, true, new[] { RPy(30f, 4f, 30.6f, 4f, 180f), RPy(30f, 4f, 30.6f, 4f, 90f) });
            var k10 = T.BuildEnemy(en, "k10", false, Trait.Normal, false, new[] { RPy(19f, 4f, 33.5f, 2f, 90f), RPy(41f, 4f, 33.5f, 2f, 0f), RPy(41f, 4f, 47.5f, 2f, 270f), RPy(22f, 4f, 47.5f, 2f, 180f) });
            T.GiveLantern(k10);
            T.BuildEnemy(en, "k11", false, Trait.Cesur, true, new[] { RPy(17f, 4f, 40f, 5f, 90f), RPy(17f, 4f, 40f, 5f, 120f) });
            var hasan = T.BuildEnemy(en, "hasan", false, Trait.Normal, false, new[] { T.RP(-6f, 9.5f, 1f, 90f) });
            hasan.startDead = true; hasan.typeName = "Çavuş Hasan";
            var hm = hasan.model != null ? hasan.model.GetComponent<Mannequin>() : null;
            if (hm != null) { hm.preset = Mannequin.Preset.Civilian; hm.clothes = new Color(0.5f, 0.42f, 0.3f); hm.clothes2 = new Color(0.3f, 0.26f, 0.2f); }

            // ---------------- Kamera, kontrol, arayüz ----------------
            var camRig = new GameObject("Kamera");
            var camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera"; camGo.transform.SetParent(camRig.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.03f, 0.04f, 0.08f);
            cam.nearClipPlane = 0.3f; cam.farClipPlane = 400f; cam.fieldOfView = 30f;
            camGo.AddComponent<AudioListener>();
            var iso = camRig.AddComponent<IsoCamera>(); iso.cam = cam; iso.focusTarget = haldun.transform; iso.enabled = false;
            var ctrlGo = new GameObject("Oyuncu_Kontrol");
            var ctrl = ctrlGo.AddComponent<PlayerController>(); ctrl.cam = cam; ctrl.isoCamera = iso; ctrl.enabled = false;
            var hud = ctrlGo.AddComponent<HUD>(); hud.controller = ctrl; hud.demoHints = true; hud.skipIntroCards = true;

            // ---------------- Senaryo ----------------
            var sg = new GameObject("Ch1_Senaryo");
            var closing = sg.AddComponent<ClosingSequence>();
            closing.rig = camRig.transform; closing.iso = iso; closing.hud = hud; closing.controller = ctrl;
            closing.orbitCenter = new Vector3(30f, 4f, 40f); closing.orbitRadius = 28f; closing.orbitHeight = 22f; closing.returnToHud = true;
            closing.slides = new List<ClosingSequence.Slide>
            {
                new ClosingSequence.Slide { text = "Nuri Baba'nın kahvehanesi, arka oda. Gece yarısı çoktan geçmiş.", duration = 3.8f },
                new ClosingSequence.Slide { text = "Haldun yırtık sayfaya bakar. Fransızca. Satırlar boyunca isimler, tarihler, sevk yerleri.", duration = 4.5f },
                new ClosingSequence.Slide { speaker = "Nuri Baba", text = "Frenkçe. Ben de okuyamam.", duration = 3f },
                new ClosingSequence.Slide { text = "Haldun sayfada tek bir şeyi tanır: Selim'in adını değil, bir damgayı. \"Bureau de Liaison Civile — Péra\".", duration = 5f },
                new ClosingSequence.Slide { speaker = "Haldun", text = "Mektubu yazan kadın. Onu bulmam lazım.", duration = 3.5f },
                new ClosingSequence.Slide { speaker = "Nuri Baba", text = "Pera'daki tercüman hanım. Adı Leyla. Dikkat et, Haldun... Dili bıçaktan keskindir.", duration = 5f },
            };

            var dir = sg.AddComponent<Chapter1Director>();
            dir.haldun = haldun; dir.hasanBody = hasan; dir.cart = cartSpot; dir.closing = closing;
            dir.posters = new[] { new Vector3(-30f, 0f, -14f), new Vector3(1.5f, 0f, 0.8f), new Vector3(14.8f, 0f, -9f) };
            dir.posterLines = new[] { "(\"Sokağa çıkma yasağı. Yasağa uymayanlar kurşuna dizilecektir.\" Bir gecede şehrin sahibi değişti.)",
                                      "(Bildirinin altına biri kömürle yazmış: \"Bu şehir uyumaz.\")",
                                      "(\"İstanbul geçici olarak işgal edilmiştir.\" Geçici... Hasan da geçici diyordu.)" };
            dir.extraPatrolSpawn = new Vector3(15f, 0f, -3f);
            dir.extraPatrolA = new[] { new Vector3(12f, 0f, 8f), new Vector3(26f, 0f, 8f) };
            dir.extraPatrolB = new[] { new Vector3(-2f, 0f, -1f), new Vector3(14f, 0f, -1f) };
            dir.dawnPatrolA = new[] { new Vector3(-37.5f, 0f, -22f), new Vector3(-6f, 0f, -22f) };
            dir.dawnPatrolB = new[] { new Vector3(-22f, 0f, -1f), new Vector3(10f, 0f, -1f) };
            dir.dawnPatrolC = new[] { new Vector3(12f, 0f, 9f), new Vector3(40f, 0f, 9f) };
            dir.dawnPatrolD = new[] { new Vector3(20f, 4f, 30.5f), new Vector3(44f, 4f, 30.5f) };
            dir.karakolCenter = new Vector3(-4f, 0f, 8f); dir.limanCenter = new Vector3(25f, 0f, -5f); dir.plateauCenter = new Vector3(30f, 4f, 40f);

            // Kulak misafiri sahneleri (oyun durmaz, ipucu ve hikâye taşır)
            var ev1 = sg.AddComponent<Eavesdrop>();
            ev1.sceneId = "ch1_kulak_kapi"; ev1.guardA = "k5a"; ev1.guardB = "k5b"; ev1.radius = 11f;
            ev1.lines = new List<StoryLine>
            {
                new StoryLine("", "Sabah avludaki cesetleri toplu mezara götürecekler."),
                new StoryLine("", "Aralarında bir Türk çavuş da var. Rıhtımda kâhyaymış, defterleri yakmaya çalışmış."),
                new StoryLine("", "Akrabaları gelip sorarsa?"),
                new StoryLine("", "Kim gelecek? Sokağa çıkma yasağı var. Arka kapıda bir ihtiyar el arabasıyla dolanıp duruyor, çöpçü diye bıraktık."),
                new StoryLine("", "Subay duymasın. Kapıdan ayrılırsak ikimizi de sürer."),
            };
            var ev2 = sg.AddComponent<Eavesdrop>();
            ev2.sceneId = "ch1_kulak_liman"; ev2.guardA = "k8a"; ev2.guardB = "k8b"; ev2.radius = 10f;
            ev2.lines = new List<StoryLine>
            {
                new StoryLine("", "Çavuş yine sayıyor. Her dakika bir. Biri eksik çıksa bütün gece aranırız."),
                new StoryLine("", "Defterde kimler var biliyor musun? Galata'dan toplananlar."),
                new StoryLine("", "Bir de çocuk var. Gazeteci. Mektup taşırken yakalamışlar."),
                new StoryLine("", "Onu buraya değil, Pera'ya yollamışlar. İrtibat bürosuna."),
                new StoryLine("", "Pera mı? Orada kimin işi olur ki onunla..."),
            };

            var intro = sg.AddComponent<IntroSequence>();
            intro.rig = camRig.transform; intro.iso = iso; intro.hud = hud; intro.controller = ctrl;
            intro.shots = IntroShots(iso);
            intro.director = null;
            var starter = sg.AddComponent<Chapter1Starter>();
            starter.intro = intro; starter.director = dir;
            camRig.transform.position = intro.shots[0].from;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            T.AddToBuildSettings(ScenePath);
            Selection.activeGameObject = haldunGo;
            EditorUtility.DisplayDialog("İstanbul Gölgeleri",
                "Chapter 1 \"Galata'nın Gecesi\" gri kutusu kuruldu:\n" + ScenePath + "\n\nPlay: kısa açılış (\"Kâhya Odası\", Space ile geçilir), sonra bölüm. Kontroller F1'de.", "Tamam");
        }

        // ================= Parçalar =================

        static RoutePoint RPy(float x, float y, float z, float wait, float yaw) => new RoutePoint { position = new Vector3(x, y, z), wait = wait, lookYaw = yaw };

        static void Block(Transform w, string name, float cx, float cz, float sx, float sz, float h, Color c)
        {
            // kapı en yakın sokağa bakar
            int door = name == "B1" ? 2 : name == "B2" || name == "B4" ? 1 : name == "B3" || name == "B5" ? 0 : name == "B6" ? 1 : name == "B7" ? 2 : 3;
            GreyboxKit.Building(w, "Blok_" + name, new Vector3(cx, 0f, cz), new Vector3(sx, h, sz), c, door);
        }

        static void CrateAt(Transform w, string name, Vector3 p, float h)
        {
            T.Box(w, name, new Vector3(p.x, p.y + h * 0.5f, p.z), new Vector3(1.2f, h, 1.2f), "Sandik", new Color(0.58f, 0.42f, 0.26f));
        }

        static void Arcade(Transform w, string name, Vector3 p, Vector3 size)
        {
            T.Hiding(w, name, new Vector3(p.x, p.y + 0.5f, p.z), size, HidingKind.Concealment, "Kemer altı");
            var roof = T.Box(w, name + "_Kemer", new Vector3(p.x, p.y + 2.6f, p.z), new Vector3(size.x + 0.4f, 0.3f, size.z + 0.4f), "Duvar2", new Color(0.5f, 0.45f, 0.4f));
            Object.DestroyImmediate(roof.GetComponent<Collider>());
            for (int sx = -1; sx <= 1; sx += 2)
            {
                var col = T.Box(w, name + "_Ayak", new Vector3(p.x + sx * size.x * 0.5f, p.y + 1.3f, p.z - size.z * 0.5f), new Vector3(0.25f, 2.6f, 0.25f), "Duvar2", new Color(0.5f, 0.45f, 0.4f));
                Object.DestroyImmediate(col.GetComponent<Collider>());
            }
        }

        static void BuildKarakol(Transform w, out HidingSpot cartSpot)
        {
            var root = new GameObject("Galata_Karakolu").transform; root.SetParent(w);
            Color wc = new Color(0.66f, 0.6f, 0.52f);
            float h = 3f, t = 0.5f;
            T.Box(root, "Avlu_Guney_B", new Vector3(-9.75f, h / 2f, 2f), new Vector3(8.5f, h, t), "Duvar", wc);
            T.Box(root, "Avlu_Guney_D", new Vector3(1.75f, h / 2f, 2f), new Vector3(8.5f, h, t), "Duvar", wc);
            T.Box(root, "Avlu_Bati_G", new Vector3(-14f, h / 2f, 6.5f), new Vector3(t, h, 9f), "Duvar", wc);
            T.Box(root, "Avlu_Bati_K", new Vector3(-14f, h / 2f, 14.5f), new Vector3(t, h, 3f), "Duvar", wc);
            T.Box(root, "Avlu_Dogu", new Vector3(6f, h / 2f, 9f), new Vector3(t, h, 14f), "Duvar", wc);
            T.Box(root, "Avlu_Kuzey", new Vector3(-4f, h / 2f, 16f), new Vector3(20f, h, t), "Duvar", wc);
            GreyboxKit.Building(root, "Karakol_Binasi", new Vector3(-4f, 0f, 13.75f), new Vector3(16f, 6.2f, 4.5f), new Color(0.58f, 0.5f, 0.42f), 0, true, false);
            T.Box(root, "Sundurma", new Vector3(-12f, 1.5f, 4f), new Vector3(4f, 3f, 4f), "Ahsap", new Color(0.36f, 0.26f, 0.18f));
            // sundurmanın damına dışarıdan merdiven: subayın üstüne atlamak için
            T.BuildLadder(root, "Sundurma_Merdiveni", new Vector3(-14.4f, 0f, 4f), 3f, new Vector3(-15.1f, 0f, 4f), new Vector3(-12.2f, 3f, 4.3f), false);
            // avludaki cesetler (Hasan'ın yanında)
            foreach (float x in new[] { -8.2f, -3.8f })
            {
                var b = T.Box(root, "Ceset", new Vector3(x, 0.25f, 9.5f), new Vector3(0.7f, 0.5f, 1.8f), "Ceset", new Color(0.35f, 0.32f, 0.28f));
                Object.DestroyImmediate(b.GetComponent<Collider>());
            }
            // avluda devrilebilir yığın: devriyenin şeridine güneye devrilir (Haldun)
            var sr = new GameObject("Avlu_Yigin").transform; sr.SetParent(root); sr.position = new Vector3(2f, 0f, 8.2f);
            var stack = T.Box(sr, "Yigin", new Vector3(2f, 1.2f, 8.2f), new Vector3(1.6f, 2.4f, 1.6f), "SandikYigini", new Color(0.45f, 0.33f, 0.22f));
            Object.DestroyImmediate(stack.GetComponent<Collider>()); stack.isStatic = false;
            var ts = sr.gameObject.AddComponent<TopplingStack>();
            ts.id = "ch1_yigin"; ts.label = "Yığını devir (Haldun · kaza)"; ts.useTime = 1f; ts.stack = stack.transform;
            ts.fallDirection = Vector3.back; ts.fallLength = 3.6f; ts.laneWidth = 1.8f;
            var tip = new GameObject("ItmeNoktasi").transform; tip.SetParent(sr); tip.position = new Vector3(2f, 0f, 9.5f); ts.interactPoint = tip;
            // çan ve takviye kapısı
            BuildBell(root, new Vector3(4.6f, 0f, 3.6f));
            var rp = new GameObject("Karakol_Takviye"); rp.transform.SetParent(root); rp.transform.position = new Vector3(-4f, 0f, 10.8f);
            var r = rp.AddComponent<ReinforcementPoint>(); r.count = 3; r.label = "Karakol";
            // arka kapıda Nuri Baba'nın el arabası
            var cartVis = T.Box(w, "El_Arabasi", new Vector3(-16.6f, 0.45f, 12f), new Vector3(1.4f, 0.5f, 2f), "Ahsap", new Color(0.4f, 0.3f, 0.2f));
            Object.DestroyImmediate(cartVis.GetComponent<Collider>());
            var spot = T.Hiding(w, "Nuri_Baba_El_Arabasi", new Vector3(-16.6f, 0.5f, 12f), new Vector3(2f, 1f, 2.4f), HidingKind.Container, "Nuri Baba'nın el arabası");
            cartSpot = spot.GetComponent<HidingSpot>();
            var nuri = new GameObject("Nuri_Baba").transform; nuri.SetParent(w); nuri.position = new Vector3(-18.2f, 0f, 12.6f); nuri.rotation = Quaternion.Euler(0f, 90f, 0f);
            T.Body(nuri, "Govde", new Color(0.62f, 0.55f, 0.4f), Mannequin.Preset.Civilian);
        }

        static void BuildBell(Transform root, Vector3 c)
        {
            var b = new GameObject("Karakol_Cani").transform; b.SetParent(root); b.position = c;
            Color wood = new Color(0.3f, 0.21f, 0.14f);
            T.Box(b, "Direk_B", c + new Vector3(-0.6f, 1.4f, 0f), new Vector3(0.2f, 2.8f, 0.2f), "Ahsap", wood);
            T.Box(b, "Direk_D", c + new Vector3(0.6f, 1.4f, 0f), new Vector3(0.2f, 2.8f, 0.2f), "Ahsap", wood);
            var bar = T.Box(b, "Kiris", c + new Vector3(0f, 2.85f, 0f), new Vector3(1.6f, 0.2f, 0.25f), "Ahsap", wood);
            Object.DestroyImmediate(bar.GetComponent<Collider>());
            var pivot = new GameObject("Can_Mafsal").transform; pivot.SetParent(b); pivot.position = c + new Vector3(0f, 2.7f, 0f);
            var bell = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(bell.GetComponent<Collider>());
            bell.transform.SetParent(pivot, false); bell.transform.localPosition = new Vector3(0f, -0.4f, 0f); bell.transform.localScale = new Vector3(0.6f, 0.7f, 0.6f);
            bell.GetComponent<Renderer>().sharedMaterial = T.Mat("Bronz", new Color(0.72f, 0.5f, 0.2f));
            var ropeGo = new GameObject("Can_Ipi"); ropeGo.transform.SetParent(b);
            var rope = ropeGo.AddComponent<LineRenderer>();
            rope.positionCount = 2; rope.widthMultiplier = 0.05f; rope.useWorldSpace = true;
            rope.sharedMaterial = T.Mat("Halat", new Color(0.8f, 0.75f, 0.6f));
            rope.SetPosition(0, c + new Vector3(0f, 2.2f, 0f)); rope.SetPosition(1, c + new Vector3(-0.5f, 0.9f, 0f));
            var ab = b.gameObject.AddComponent<AlarmBell>();
            ab.id = "karakol_cani"; ab.label = "Çanın ipini kes (sabotaj)"; ab.useTime = 1.5f; ab.bellVisual = pivot; ab.rope = rope;
            var ip = new GameObject("CanNoktasi").transform; ip.SetParent(b); ip.position = c + new Vector3(-1.1f, 0f, 0f);
            ab.interactPoint = ip;
        }

        static void BuildLiman(Transform w)
        {
            var root = new GameObject("Liman_Idaresi").transform; root.SetParent(w);
            Color wc = new Color(0.7f, 0.65f, 0.56f);
            float h = 6f, t = 0.4f;
            T.Box(root, "Guney", new Vector3(25f, h / 2f, -14f), new Vector3(18f, h, t), "Duvar", wc);
            T.Box(root, "Kuzey", new Vector3(25f, h / 2f, 4f), new Vector3(18f, h, t), "Duvar", wc);
            T.Box(root, "Bati_G", new Vector3(16f, h / 2f, -10.25f), new Vector3(t, h, 7.5f), "Duvar", wc);
            T.Box(root, "Bati_K", new Vector3(16f, h / 2f, 0.25f), new Vector3(t, h, 7.5f), "Duvar", wc);
            var lintel = T.Box(root, "Bati_Kapi_Ustu", new Vector3(16f, h - 1.6f, -5f), new Vector3(t, 3.2f, 3f), "Duvar", wc);
            T.Box(root, "Dogu_G", new Vector3(34f, h / 2f, -12.5f), new Vector3(t, h, 3f), "Duvar", wc);
            T.Box(root, "Dogu_K", new Vector3(34f, h / 2f, -2.5f), new Vector3(t, h, 13f), "Duvar", wc);
            T.Box(root, "Dogu_Kapi_Ustu", new Vector3(34f, h - 1.6f, -10f), new Vector3(t, 3.2f, 2f), "Duvar", wc);
            // doğu duvarında kilitli kapı: Haldun omuzlar (gürültülü)
            var doorRoot = new GameObject("Liman_Arka_Kapi"); doorRoot.transform.SetParent(root); doorRoot.transform.position = new Vector3(34f, 0f, -10f);
            var leaf = T.Box(doorRoot.transform, "Kapi_Kanadi", new Vector3(34f, 1.4f, -10f), new Vector3(0.25f, 2.8f, 2f), "Kapi", new Color(0.32f, 0.2f, 0.12f));
            leaf.isStatic = false;
            var obs = leaf.AddComponent<NavMeshObstacle>(); obs.carving = true; obs.size = Vector3.one;
            var door = doorRoot.AddComponent<LockedDoor>(); door.id = "liman_arka_kapi"; door.label = "Kilitli kapı"; door.useTime = 2f; door.doorLeaf = leaf.transform;
            var dip = new GameObject("KapiNoktasi").transform; dip.SetParent(doorRoot.transform); dip.position = new Vector3(35.2f, 0f, -10f); door.interactPoint = dip;
            var roof = T.Box(root, "Cati", new Vector3(25f, h + 0.2f, -5f), new Vector3(18.6f, 0.4f, 18.6f), "Cati", new Color(0.5f, 0.24f, 0.17f));
            Object.DestroyImmediate(roof.GetComponent<Collider>());
            // iç
            T.Box(root, "Masa", new Vector3(30f, 0.45f, 0f), new Vector3(2f, 0.9f, 1f), "Ahsap", new Color(0.36f, 0.26f, 0.18f));
            T.Crate(root, "Ic_Sandik_1", new Vector3(22f, 0f, -6f), 1.1f);
            T.Crate(root, "Ic_Sandik_2", new Vector3(26f, 0f, -11f), 2.4f, 1.6f);
            T.Crate(root, "Ic_Sandik_3", new Vector3(20f, 0f, 0f), 1.1f);
            var cont = T.Hiding(root, "Bos_Sandik", new Vector3(18f, 0.5f, 2.6f), new Vector3(1.2f, 1f, 1.2f), HidingKind.Container, "Boş sandık");
            var page = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(page.GetComponent<Collider>());
            page.name = "Sevk_Defteri"; page.transform.SetParent(root);
            page.transform.position = new Vector3(30f, 1.05f, 0f); page.transform.localScale = new Vector3(0.45f, 0.08f, 0.6f);
            page.GetComponent<Renderer>().sharedMaterial = T.Mat("Belge", new Color(0.95f, 0.85f, 0.4f));
            var item = page.AddComponent<ObjectiveItem>();
            item.id = "ch1_sevk_sayfasi"; item.label = "Sevk defterinden sayfayı yırt"; item.useTime = 1f;
            item.pickupMessage = "sevk defterinden tutuklananların sayfasını yırttı!";
            item.objectiveAfter = "Sayfa sende. Yüksekkaldırım'dan Kuledibi'ne çık ve sığınağa ulaş.";
            var ip = new GameObject("AlmaNoktasi").transform; ip.SetParent(page.transform, true); ip.position = new Vector3(30f, 0f, -1.1f); item.interactPoint = ip;
            var lamp = new GameObject("Masa_Lambasi").AddComponent<Light>();
            lamp.transform.SetParent(root); lamp.transform.position = new Vector3(30f, 2.2f, 0f);
            lamp.type = LightType.Point; lamp.range = 6f; lamp.intensity = 2.2f; lamp.color = new Color(1f, 0.75f, 0.45f);
            var cut = root.gameObject.AddComponent<RoofCutaway>();
            cut.roofRenderers = new[] { roof.GetComponent<Renderer>(), lintel.GetComponent<Renderer>() };
            cut.interiorCenter = new Vector3(25f, 3f, -5f); cut.interiorSize = new Vector3(17.6f, 6f, 17.6f);
        }

        static void HangingSign(Transform w, Vector3 signPos, Vector3 leverPos, Vector3 pullPoint)
        {
            var root = new GameObject("Asma_Tabela").transform; root.SetParent(w);
            var ropeTop = new GameObject("Halat_Ucu").transform; ropeTop.SetParent(root); ropeTop.position = signPos + Vector3.up * 2f;
            var bar = T.Box(root, "Tabela_Kolu", new Vector3(signPos.x + 1.6f, signPos.y + 2f, signPos.z), new Vector3(3.6f, 0.15f, 0.15f), "Celik", new Color(0.2f, 0.22f, 0.26f));
            Object.DestroyImmediate(bar.GetComponent<Collider>());
            var sign = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sign.name = "Agir_Tabela"; sign.transform.SetParent(root);
            sign.transform.localScale = new Vector3(1.8f, 1.1f, 0.25f); sign.transform.position = signPos;
            sign.GetComponent<Renderer>().sharedMaterial = T.Mat("Tabela", new Color(0.45f, 0.3f, 0.18f));
            sign.GetComponent<Collider>().enabled = false;
            var obs = sign.AddComponent<NavMeshObstacle>(); obs.carving = true; obs.size = Vector3.one; obs.enabled = false;
            var lever = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            lever.name = "Tabela_Ipi"; lever.transform.SetParent(root);
            lever.transform.position = leverPos; lever.transform.localScale = new Vector3(0.15f, 0.5f, 0.15f);
            lever.GetComponent<Renderer>().sharedMaterial = T.Mat("Kol", new Color(0.8f, 0.2f, 0.15f));
            Object.DestroyImmediate(lever.GetComponent<Collider>());
            var rope = lever.AddComponent<LineRenderer>();
            rope.positionCount = 2; rope.widthMultiplier = 0.04f; rope.useWorldSpace = true;
            rope.sharedMaterial = T.Mat("Halat", new Color(0.8f, 0.75f, 0.6f));
            rope.SetPosition(0, ropeTop.position); rope.SetPosition(1, signPos + Vector3.up * 0.55f);
            var hc = lever.AddComponent<HangingCrate>();
            hc.id = "ch1_tabela"; hc.label = "Tabelanın ipini çöz (kaza)"; hc.useTime = 0.8f; hc.killRadius = 1.4f;
            hc.crate = sign.transform; hc.rope = rope; hc.ropeTop = ropeTop;
            var ip = new GameObject("CozmeNoktasi").transform; ip.SetParent(root); ip.position = pullPoint; hc.interactPoint = ip;
            var mark = T.Box(root, "Kaza_Isareti", new Vector3(signPos.x, 0.015f, signPos.z), new Vector3(1.8f, 0.02f, 1.2f), "KazaIsareti", new Color(0.85f, 0.35f, 0.2f));
            Object.DestroyImmediate(mark.GetComponent<Collider>());
        }

        static void BuildSearchlight(Transform w)
        {
            var root = new GameObject("Gemi_Projektoru"); root.transform.SetParent(w);
            var sl = root.AddComponent<Searchlight>();
            sl.center = new Vector3(30f, 4f, 39f); sl.radiusX = 11f; sl.radiusZ = 5.5f; sl.period = 22f; sl.beamRadius = 3.2f;
            var lightGo = new GameObject("Projektor_Isigi"); lightGo.transform.SetParent(root.transform);
            lightGo.transform.position = new Vector3(30f, 30f, 10f);
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Spot; l.range = 60f; l.spotAngle = 12f; l.intensity = 6f; l.color = new Color(0.85f, 0.92f, 1f); l.shadows = LightShadows.None;
            sl.spot = l;
            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(disc.GetComponent<Collider>());
            disc.name = "Projektor_Halkasi"; disc.transform.SetParent(root.transform);
            disc.transform.localScale = new Vector3(6.4f, 0.01f, 6.4f); disc.transform.position = sl.center;
            var m = new Material(Shader.Find("Sprites/Default")) { color = new Color(0.85f, 0.92f, 1f, 0.22f) };
            AssetDatabase.CreateAsset(m, T.Root + "/Materials/Projektor.mat");
            disc.GetComponent<Renderer>().sharedMaterial = m;
            disc.layer = Vision.IgnoreRaycastLayer;
            sl.disc = disc.transform;
        }

        static List<IntroSequence.Shot> IntroShots(IsoCamera iso)
        {
            Quaternion rot = Quaternion.Euler(iso.pitch, iso.yaw, 0f);
            Vector3 isoPos = Start - rot * Vector3.forward * iso.distance;
            return new List<IntroSequence.Shot>
            {
                new IntroSequence.Shot { black = true, duration = 3.5f, caption = "17 Mart 1920. Gece. Haliç'in bir köşesinde, Yorgo'nun kayığı.", from = Start + new Vector3(-6f, 6f, -12f), to = Start + new Vector3(-6f, 6f, -12f), lookFrom = Start, lookTo = Start },
                new IntroSequence.Shot { black = true, duration = 9f, from = Start + new Vector3(-6f, 6f, -12f), to = Start + new Vector3(-6f, 6f, -12f), lookFrom = Start, lookTo = Start,
                    speakers = new[] { "", "Haldun", "Yorgo", "Haldun" },
                    lines = new[] { "(Haldun ıslak, titriyor. Yorgo bir şişe rakı uzatır. Haldun almaz.)", "Hasan'ı köpekler gibi gömmelerine izin vermem. Ve Selim'in nereye götürüldüğünü bilen biri var.", "Bu gece sokağa çıkma yasağı var, Haldun. Galata askerle dolu.", "O zaman karanlık bizim." } },
                new IntroSequence.Shot { black = true, duration = 6f, caption = "Gazze, 1917.", from = Start, to = Start, lookFrom = Start + Vector3.forward, lookTo = Start + Vector3.forward,
                    speakers = new[] { "Çavuş Hasan", "Yüzbaşı Haldun" }, lines = new[] { "Yüzbaşım, keşif kolu sol kanatta hareket görmüş...", "Abartıyorlar. Plan değişmiyor." } },
                new IntroSequence.Shot { duration = 4.5f, from = Start + new Vector3(-8f, 3f, -10f), to = isoPos, lookFrom = Start + new Vector3(0f, 1.2f, 0f), lookTo = Start },
            };
        }
    }
}
