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
            Vector3[] posterGround = { new Vector3(-30f, 0f, -14f), new Vector3(1.5f, 0f, 0.8f), new Vector3(14.8f, 0f, -9f) };
            for (int i = 0; i < posters.Length; i++)
            {
                var root = new GameObject("Isgal_Bildirisi_" + i); root.transform.SetParent(w); root.transform.position = posters[i];
                var p = T.Box(root.transform, "Kagit", posters[i], new Vector3(i == 2 ? 0.05f : 0.9f, 1.2f, i == 2 ? 0.9f : 0.05f), "Bildiri", new Color(0.88f, 0.84f, 0.72f));
                Object.DestroyImmediate(p.GetComponent<Collider>()); p.isStatic = false;
                var po = root.AddComponent<Poster>(); po.id = "ch1_bildiri_" + i; po.label = "Bildiriyi yırt"; po.useTime = 0.8f; po.visual = p;
                var ip = new GameObject("YirtmaNoktasi").transform; ip.SetParent(root.transform); ip.position = posterGround[i]; po.interactPoint = ip;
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

            BuildTeam(Start, out var haldun, out var leyla, out var hilmi);
            var haldunGo = haldun.gameObject;

            // ---------------- v1.5: imza nesneleri (her biri bir karakterin kapısını açar) ----------------
            BuildTeamProps(w);
            BuildDepth(w); // v1.7: yan hedefler, gizli yollar, olaylar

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
            // v1.5 · üç kişiye göre ek baskı: sokak ortasında eş nöbetçi, Kuledibi'nde dikkatli gözcü, karakol arka sokağında devriye
            var k12 = T.BuildEnemy(en, "k12", false, Trait.Dikkatli, true, new[] { T.RP(-15f, -15.6f, 5f, 270f), T.RP(-15f, -15.6f, 5f, 300f) });
            var k3e = en.Find("Muhafiz_k3") != null ? en.Find("Muhafiz_k3").GetComponent<Enemy>() : null;
            if (k3e != null) { k12.buddyId = "k3"; k3e.buddyId = "k12"; }
            T.BuildEnemy(en, "k13", false, Trait.Dikkatli, true, new[] { RPy(46f, 4f, 31f, 5f, 270f), RPy(46f, 4f, 31f, 5f, 300f) });
            T.BuildEnemy(en, "k14", false, Trait.Merakli, false, new[] { T.RP(-21f, -1f, 3f, 0f), T.RP(-21f, 17f, 4f, 180f) });
            // v1.7 · tutuklu kafesinin bekçisi ve Kuledibi'nde sohbet eden iki nöbetçi (kulak misafiri)
            T.BuildEnemy(en, "k15", false, Trait.Dikkatli, true, new[] { T.RP(8.4f, -22.4f, 5f, 135f), T.RP(8.4f, -22.4f, 5f, 165f) });
            var k16a = T.BuildEnemy(en, "k16a", false, Trait.Tembel, true, new[] { RPy(35.8f, 4f, 46.2f, 6f, 90f), RPy(35.8f, 4f, 46.2f, 6f, 80f) });
            var k16b = T.BuildEnemy(en, "k16b", false, Trait.Normal, true, new[] { RPy(37.6f, 4f, 46.2f, 6f, 270f), RPy(37.6f, 4f, 46.2f, 6f, 250f) });
            k16a.buddyId = "k16b"; k16b.buddyId = "k16a";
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
                new ClosingSequence.Slide { text = "Nuri Baba'nın kahvehanesi, arka oda. Gece yarısı çoktan geçmiş. Üç ıslak, yorgun insan bir mangalın başında.", duration = 4.5f },
                new ClosingSequence.Slide { speaker = "Nuri Baba", text = "Üçünüz de sağ döndünüz. Bu gece bu bile zafer sayılır.", duration = 3.5f },
                new ClosingSequence.Slide { speaker = "Leyla", text = "Damga benim çalıştığım büronun. Müdürü Yüzbaşı Crane. Selim'i o istetmiş.", duration = 4.5f },
                new ClosingSequence.Slide { speaker = "Leyla", text = "Yarın gece Pera Palas'ta balo veriyor. Bütün şehir orada olacak.", duration = 4f },
                new ClosingSequence.Slide { speaker = "Hilmi", text = "Baloya hamal kâhyası girmez, saatçi hiç girmez.", duration = 3.5f },
                new ClosingSequence.Slide { speaker = "Leyla", text = "Hamal girmez. Ama bir hanımefendi ve iki uşağı girer.", duration = 3.8f },
                new ClosingSequence.Slide { speaker = "Haldun", text = "Selim'i oradan alacağız. Ne gerekiyorsa.", duration = 3.5f },
            };

            var dir = sg.AddComponent<Chapter1Director>();
            dir.haldun = haldun; dir.leyla = leyla; dir.hilmi = hilmi; dir.hasanBody = hasan; dir.cart = cartSpot; dir.closing = closing;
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

            var ev3 = sg.AddComponent<Eavesdrop>();
            ev3.sceneId = "ch1_kulak_kule"; ev3.guardA = "k16a"; ev3.guardB = "k16b"; ev3.radius = 10f;
            ev3.lines = new List<StoryLine>
            {
                new StoryLine("", "Yarın gece Pera Palas'ta balo varmış. Subaylar şimdiden üniforma ütületiyor."),
                new StoryLine("", "Bize ne baloda? Biz bu kulenin dibinde donarız."),
                new StoryLine("", "Büroda bir yüzbaşı var, Crane. Herkes ondan korkuyor. Kimin nereye gideceğini o yazıyormuş."),
                new StoryLine("", "Bu şehirde herkesin bir listesi var. Benimki kısa: eve dönmek."),
                new StoryLine("", "Sus. Çavuş geliyor."),
            };

            var intro = sg.AddComponent<IntroSequence>();
            intro.rig = camRig.transform; intro.iso = iso; intro.hud = hud; intro.controller = ctrl;
            var sets = BuildCinemaSets(out var boatRoot, out var boatHaldun, out var boatHilmi, out var gazze, out var gHasan, out var cinemaLights);
            intro.shots = IntroShots(iso, boatRoot, boatHaldun, boatHilmi, gHasan, haldun, leyla, hilmi);
            intro.cinemaLights = cinemaLights;
            intro.hideOnFinish = new[] { gazze, boatHaldun.gameObject, boatHilmi.gameObject };
            intro.ambientBoost = 2.4f;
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


        /// <summary>Üç kişilik ekip (Haldun, Leyla, Hilmi) ve yetenekleri. Chapter 1 gri kutusu ve v2 haritası ortak kullanır.</summary>
        internal static void BuildTeam(Vector3 Start, out PlayerUnit haldun, out PlayerUnit leyla, out PlayerUnit hilmi)
        {
            var haldunGo = T.BuildPlayer("Haldun", "Hamal kâhyası · Eski yüzbaşı", new Color(0.88f, 0.48f, 0.22f), Start, 4, 3.5f, 2.0f, 2.8f, 2, new List<AbilityDef>
            {
                new AbilityDef { name = "Kanca", kind = AbilityKind.MeleeLethal, useTime = 0.7f, noise = 2f, range = 1.25f, worksOnElite = true, description = "Yakın dövüş öldürme. Subayları da indirebilen tek kişi." },
                new AbilityDef { name = "Kapış", kind = AbilityKind.MeleeKnockout, useTime = 1.3f, noise = 1.5f, range = 1.25f, description = "Pehlivan kapışı: boğarak bayıltır. 45 sn sonra ayılır. Subaya işlemez." },
                new AbilityDef { name = "Nara", kind = AbilityKind.Shout, useTime = 0.4f, radius = 9f, cooldown = 6f, description = "Halkadaki muhafızlar sesi araştırmaya gelir. Subay ve sabit nöbetçi sadece başını çevirir." },
                new AbilityDef { name = "Çifte", kind = AbilityKind.Shotgun, useTime = 0.5f, range = 6f, noise = 22f, ammo = 2, description = "Yorgo'nun çiftesi: önündeki 30°'lik koni içinde 6 m'ye kadar herkesi indirir. 2 fişek. Bütün Galata duyar." },
            });
            haldunGo.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            haldun = haldunGo.GetComponent<PlayerUnit>(); haldun.strong = true;
            haldunGo.transform.position = Start + new Vector3(0f, 0f, -0.5f);

            // v1.5: üç kişilik ekip. Leyla iskelede bekliyordu, Hilmi Haldun'la kayıktan çıktı.
            var leylaGo = T.BuildPlayer("Leyla", "Tercüman · Kılık · Hız", new Color(0.7f, 0.42f, 0.85f), Start + new Vector3(0.5f, 0f, 2.4f), 3, 4.0f, 2.4f, 1.8f, 1, new List<AbilityDef>
            {
                new AbilityDef { name = "Şapka İğnesi", kind = AbilityKind.MeleeLethal, useTime = 0.45f, noise = 1.2f, range = 1.25f, description = "Hızlı ve sessiz öldürme (en hızlısı). Subaya işlemez." },
                new AbilityDef { name = "Kloroform", kind = AbilityKind.MeleeKnockout, useTime = 1.0f, noise = 0.8f, range = 1.25f, description = "Sessizce bayıltır. 45 sn sonra ayılır." },
                new AbilityDef { name = "Kolonya", kind = AbilityKind.ThrowBlind, useTime = 0.35f, range = 10f, radius = 3f, cooldown = 10f, description = "Fırlatılır: 3 m içindeki muhafızlar 4,5 sn kör olur. Kör subayı herkes indirebilir." },
                new AbilityDef { name = "Sohbet", kind = AbilityKind.Charm, useTime = 0.5f, range = 1.8f, description = "Sadece kılıktayken: bir muhafızı sohbete tutar, bakışı Leyla'ya kilitlenir ve yerinden ayrılmaz. Diğerleri arkasından geçer. Subay kılığı tanır." },
            });
            leylaGo.transform.rotation = Quaternion.Euler(0f, 185f, 0f);
            leyla = leylaGo.GetComponent<PlayerUnit>(); leyla.canDisguise = true; leyla.canRead = true;
            var hilmiGo = T.BuildPlayer("Hilmi", "Saatçi · Mekanizma · Menzil", new Color(0.25f, 0.72f, 0.66f), Start + new Vector3(1.6f, 0f, -1.0f), 3, 3.0f, 1.8f, 1.6f, 1, new List<AbilityDef>
            {
                new AbilityDef { name = "Mauser", kind = AbilityKind.Rifle, useTime = 0.6f, range = 18f, noise = 9f, cooldown = 2.5f, ammo = 3, description = "Uzaktan öldürür. 3 mermi. Ses duyanları atış yerine çeker. Subay zırhlıdır: ölmez, 4 sn sersemler." },
                new AbilityDef { name = "Çalar Saat", kind = AbilityKind.Clock, useTime = 0.6f, range = 10f, radius = 7f, ammo = 1, description = "Yere kurulur, ayarlanan sürede (3 / 5 / 8 sn, tuşa tekrar bas) çalar: duyanlar oraya gelir. Tek saat: çaldıktan sonra geri al." },
                new AbilityDef { name = "Tel Tuzağı", kind = AbilityKind.Trap, useTime = 1.2f, range = 6f, ammo = 2, description = "Yere tel gerer. Üstünden geçen ilk muhafız takılıp düşer ve sessizce bayılır. 2 tel." },
                new AbilityDef { name = "İlk Yardım", kind = AbilityKind.Heal, useTime = 2.5f, ammo = 3, description = "2,5 m içindeki en yaralı arkadaşı (kendisi dahil) 1 can iyileştirir. 3 sargı." },
            });
            hilmiGo.transform.rotation = Quaternion.Euler(0f, -30f, 0f);
            hilmi = hilmiGo.GetComponent<PlayerUnit>(); hilmi.canPick = true; hilmi.ammoBonus = 1;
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
            T.Body(nuri, "Govde", new Color(0.62f, 0.55f, 0.4f), Mannequin.Preset.Civilian).GetComponent<Mannequin>().actorName = "Nuri Baba";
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

        // ================= v1.5: imza nesneleri =================

        static void BuildTeamProps(Transform w)
        {
            // Kıyafet sepeti (Leyla): iskelenin batısında, B1'in güney köşesinde. Kılıkla K1 ve kapı nöbetçileri sohbete tutulur.
            var basket = T.Box(w, "Kiyafet_Sepeti", new Vector3(-47.4f, 0.35f, -27.2f), new Vector3(0.9f, 0.7f, 0.7f), "Sepet", new Color(0.62f, 0.5f, 0.32f));
            Object.DestroyImmediate(basket.GetComponent<Collider>()); basket.isStatic = false;
            var dc = basket.AddComponent<DisguiseCrate>(); dc.id = "ch1_kiyafet"; dc.label = "Kıyafet sepeti (Leyla: kılık)"; dc.useTime = 1.2f;
            var dip = new GameObject("GiyinmeNoktasi").transform; dip.SetParent(basket.transform, true); dip.position = new Vector3(-47.4f, 0f, -28.3f); dc.interactPoint = dip;

            // Telgraf kutusu (Hilmi): karakolun batı duvarı dışında. Kesilirse çan çalsa da karakoldan takviye çıkmaz.
            var tel = T.Box(w, "Telgraf_Kutusu", new Vector3(-14.45f, 1.4f, 9.5f), new Vector3(0.3f, 0.7f, 0.5f), "Kol", new Color(0.3f, 0.3f, 0.34f));
            Object.DestroyImmediate(tel.GetComponent<Collider>()); tel.isStatic = false;
            var tb = tel.AddComponent<TelegraphBox>(); tb.id = "ch1_telgraf"; tb.label = "Telgraf hattını kes (Hilmi)"; tb.useTime = 2f;
            var tlp = new GameObject("KesmeNoktasi").transform; tlp.SetParent(tel.transform, true); tlp.position = new Vector3(-15.3f, 0f, 9.5f); tb.interactPoint = tlp;
            var wire = tel.AddComponent<LineRenderer>();
            wire.positionCount = 2; wire.widthMultiplier = 0.03f; wire.useWorldSpace = true;
            wire.sharedMaterial = T.Mat("Halat", new Color(0.8f, 0.75f, 0.6f));
            wire.SetPosition(0, new Vector3(-14.45f, 1.75f, 9.5f)); wire.SetPosition(1, new Vector3(-14.45f, 5.5f, 9.5f));

            // Gizli not (Leyla okur): sokak ortasındaki siper sandığında. Yoklamanın ve arka kapının sırrı.
            var note = T.Box(w, "Gizli_Not", new Vector3(-8f, 1.13f, -14.5f), new Vector3(0.35f, 0.04f, 0.45f), "Belge", new Color(0.95f, 0.9f, 0.75f));
            Object.DestroyImmediate(note.GetComponent<Collider>()); note.isStatic = false;
            var sn = note.AddComponent<SecretNote>(); sn.id = "ch1_not"; sn.label = "Fransızca not (Leyla okur)"; sn.useTime = 1.5f;
            sn.content = "\"Liman İdaresi: çavuş her 75 saniyede sayım yapar. Doğu kapısı kilitli, anahtar çavuşta. Sabah ezanında devriyeler ikiye katlanacak.\"";
            sn.readAloud = "Liman'da çavuş her yetmiş beş saniyede sayıyor. Doğu kapısı kilitli. Sabah ezanında devriyeler ikiye katlanacak.";
            var np = new GameObject("OkumaNoktasi").transform; np.SetParent(note.transform, true); np.position = new Vector3(-8f, 0f, -15.6f); sn.interactPoint = np;

            // Sarmaşık (Leyla): Kuledibi düzlüğünün güney istinat duvarı. Merdiven nöbetçilerini atlayıp yukarıdaki gözcüyü arkadan alır.
            T.BuildLadder(w, "Kuledibi_Sarmasigi", new Vector3(14f, 0f, 27.9f), 4f, new Vector3(14f, 0f, 26.8f), new Vector3(14f, 4f, 29.2f), true);

            // İkmal (Hilmi): karakolun arka sokağında mermi, Liman'ın batısında sıhhiye çantası
            T.BuildSupply(w, "Mermi_Sandigi", "ch1_mermi", new Vector3(-22.5f, 0f, 16f), AbilityKind.Rifle, 2, new Color(0.35f, 0.4f, 0.25f));
            T.BuildSupply(w, "Sihhiye_Cantasi", "ch1_sihhiye", new Vector3(8f, 0f, -14f), AbilityKind.Heal, 2, new Color(0.8f, 0.78f, 0.72f));
        }

        // ================= v1.7: içerik derinliği =================

        static void BuildDepth(Transform w)
        {
            Color metal = new Color(0.22f, 0.22f, 0.24f), bars = new Color(0.25f, 0.25f, 0.27f);

            // ---- Tutuklu kafesi (Karaköy, B6'nın doğusu): Hilmi sessizce açar, Haldun omuzlar
            var pen = new GameObject("Tutuklu_Kafesi").transform; pen.SetParent(w); pen.position = new Vector3(12f, 0f, -27f);
            T.Box(pen, "Kafes_Guney", new Vector3(12f, 1.1f, -28.6f), new Vector3(4.2f, 2.2f, 0.12f), "Kafes", bars);
            T.Box(pen, "Kafes_Bati", new Vector3(10f, 1.1f, -27f), new Vector3(0.12f, 2.2f, 3.2f), "Kafes", bars);
            T.Box(pen, "Kafes_Dogu", new Vector3(14f, 1.1f, -27f), new Vector3(0.12f, 2.2f, 3.2f), "Kafes", bars);
            T.Box(pen, "Kafes_Kuzey_B", new Vector3(10.7f, 1.1f, -25.4f), new Vector3(1.4f, 2.2f, 0.12f), "Kafes", bars);
            T.Box(pen, "Kafes_Kuzey_D", new Vector3(13.3f, 1.1f, -25.4f), new Vector3(1.4f, 2.2f, 0.12f), "Kafes", bars);
            for (int i = 0; i < 9; i++) { var b = T.Box(pen, "Parmaklik", new Vector3(10.2f + i * 0.47f, 1.1f, -25.35f), new Vector3(0.04f, 2.2f, 0.04f), "Kafes", metal); Object.DestroyImmediate(b.GetComponent<Collider>()); }
            var doorRoot = new GameObject("Kafes_Kapisi"); doorRoot.transform.SetParent(pen); doorRoot.transform.position = new Vector3(12f, 0f, -25.4f);
            var leaf = T.Box(doorRoot.transform, "Kapi_Kanadi", new Vector3(12f, 1.05f, -25.4f), new Vector3(1.2f, 2.1f, 0.14f), "Kafes", metal);
            leaf.isStatic = false;
            var obs = leaf.AddComponent<NavMeshObstacle>(); obs.carving = true; obs.size = Vector3.one;
            var door = doorRoot.AddComponent<LockedDoor>(); door.id = "ch1_kafes_kapisi"; door.label = "Kafes kapısı (kilitli)"; door.useTime = 2f; door.doorLeaf = leaf.transform;
            var dip = new GameObject("KapiNoktasi").transform; dip.SetParent(doorRoot.transform); dip.position = new Vector3(12f, 0f, -24.3f); door.interactPoint = dip;
            var pp = pen.gameObject.AddComponent<PrisonerPen>();
            pp.door = door; pp.sceneFocus = new Vector3(12f, 0f, -26f);
            pp.prisoners = new[]
            {
                Actor(pen, "Tutuklu_1", "Tutuklu", new Vector3(11f, 0f, -27.6f), 0f, new Color(0.45f, 0.38f, 0.3f), Mannequin.Preset.Civilian, "kneel"),
                Actor(pen, "Tutuklu_2", "Tutuklu Genç", new Vector3(12.1f, 0f, -27.9f), 10f, new Color(0.35f, 0.33f, 0.4f), Mannequin.Preset.Man, "kneel"),
                Actor(pen, "Tutuklu_3", "Tutuklu Kadın", new Vector3(13.1f, 0f, -27.4f), -15f, new Color(0.4f, 0.25f, 0.22f), Mannequin.Preset.Woman, "kneel"),
            };
            pp.fleePath = new[] { new Vector3(12f, 0f, -24.4f), new Vector3(17.5f, 0f, -25.8f), new Vector3(20.5f, 0f, -30.9f) };

            // ---- Lağım (Haldun kapağı kaldırır): Karaköy arka sokağından Liman İdaresi'nin güneybatısına
            var sewerA = Manhole(w, "ch1_lagim_a", new Vector3(-30f, 0f, -1.4f), metal);
            var sewerB = Manhole(w, "ch1_lagim_b", new Vector3(15f, 0f, -15.9f), metal);
            sewerA.destination = sewerB.transform; sewerB.destination = sewerA.transform;
            sewerA.linked = sewerB; sewerB.linked = sewerA;

            // ---- Yorgo'nun kayığı: iskeleden Liman İdaresi'nin arkasına (doğu kapısının yanı) ve geri
            var boatGo = new GameObject("ch1_kayik_git"); boatGo.transform.SetParent(w); boatGo.transform.position = new Vector3(-40.6f, 0f, -37.6f);
            var boatBack = new GameObject("ch1_kayik_don"); boatBack.transform.SetParent(w); boatBack.transform.position = new Vector3(37f, 0f, -17.2f);
            var pGo = boatGo.AddComponent<Passage>(); pGo.id = "ch1_kayik_git"; pGo.startOpen = true; pGo.travelTime = 4f;
            pGo.openLabel = "Yorgo'nun kayığıyla Liman'ın arkasına geç"; pGo.closedLabel = pGo.openLabel; pGo.destination = boatBack.transform; pGo.openNoise = 0f;
            var pBack = boatBack.AddComponent<Passage>(); pBack.id = "ch1_kayik_don"; pBack.startOpen = true; pBack.travelTime = 4f;
            pBack.openLabel = "Kayıkla iskeleye dön"; pBack.closedLabel = pBack.openLabel; pBack.destination = boatGo.transform; pBack.openNoise = 0f;
            var mark = T.Box(boatBack.transform, "Kayik_Yanasma", new Vector3(37f, 0.02f, -17.2f), new Vector3(1.4f, 0.04f, 1.4f), "Ahsap", new Color(0.4f, 0.31f, 0.22f));
            Object.DestroyImmediate(mark.GetComponent<Collider>());

            // ---- İki gizli not daha (Leyla okur)
            Note(w, "ch1_not_crane", new Vector3(29.2f, 0.93f, 0.25f), new Vector3(29.2f, 0f, -1.1f),
                 "\"Bürodan Yüzbaşı Crane'e: Galata'dan alınan genç gazeteci sorgu için Pera'ya. S.B. ile görüşme Perşembe gecesi.\"",
                 "Genç gazeteci sorgu için Pera'ya... Bir de \"S.B. ile görüşme, Perşembe.\" S.B... Olamaz.");
            Note(w, "ch1_not_asker", new Vector3(26f, 5.13f, 35f), new Vector3(26f, 4f, 33.7f),
                 "\"Annecim, burada her gece birilerini götürüyorlar. Ben nöbet tutuyorum, gözlerimi kapatıyorum. Eve dönmek istiyorum.\"",
                 "Bir askerin annesine mektubu. Her gece birilerini götürüyorlarmış, o da gözlerini kapatıyormuş. Onlar da eve dönmek istiyor.");

            // ---- Ortam olayı: oğlunu arayan anne ile sokak ortasındaki nöbetçi
            var mother = Actor(w, "Kadin_Anne", "Kadın", new Vector3(-17.4f, 0f, -17.1f), 57f, new Color(0.3f, 0.22f, 0.25f), Mannequin.Preset.Woman, "");
            var amb = mother.gameObject.AddComponent<AmbientScene>();
            amb.sceneId = "ch1_olay_anne"; amb.radius = 11f;
            amb.beats = new List<AmbientScene.Beat>
            {
                new AmbientScene.Beat { who = "Kadın", display = "Kadın", text = "Efendi, oğlumu gördünüz mü? Dün gece götürdüler..." },
                new AmbientScene.Beat { who = "guard:k12", display = "Nöbetçi", text = "Evine dön, kadın! Sokağa çıkma yasağı var!" },
                new AmbientScene.Beat { who = "Kadın", display = "Kadın", text = "Adı Kemal. On altı yaşında. Ekmek almaya çıkmıştı yalnızca..." },
                new AmbientScene.Beat { who = "guard:k12", display = "Nöbetçi", text = "Bilmiyorum! Liman'da defter var, sabah sor. Şimdi git!" },
                new AmbientScene.Beat { who = "Kadın", display = "Kadın", text = "Defter... Hep bir defter." },
            };
        }

        static Passage Manhole(Transform w, string id, Vector3 pos, Color metal)
        {
            var root = new GameObject(id); root.transform.SetParent(w); root.transform.position = pos;
            var rim = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.DestroyImmediate(rim.GetComponent<Collider>());
            rim.name = "Kapak_Yuvasi"; rim.transform.SetParent(root.transform, false); rim.transform.localScale = new Vector3(1.1f, 0.01f, 1.1f); rim.transform.localPosition = new Vector3(0f, 0.01f, 0f);
            rim.GetComponent<Renderer>().sharedMaterial = T.Mat("Delik", new Color(0.03f, 0.03f, 0.03f));
            var lidRoot = new GameObject("Kapak").transform; lidRoot.SetParent(root.transform, false);
            var lid = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.DestroyImmediate(lid.GetComponent<Collider>());
            lid.name = "Dokum_Kapak"; lid.transform.SetParent(lidRoot, false); lid.transform.localScale = new Vector3(1f, 0.02f, 1f); lid.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            lid.GetComponent<Renderer>().sharedMaterial = T.Mat("Dokum", metal);
            var ps = root.AddComponent<Passage>(); ps.id = id; ps.need = Passage.Need.Strong; ps.lid = lidRoot;
            ps.closedLabel = "Lağım kapağını kaldır (Haldun)"; ps.openLabel = "Lağıma in"; ps.openTime = 1.4f; ps.travelTime = 3f; ps.openNoise = 3f;
            ps.openMessage = "Haldun dökme kapağı kaldırdı: lağım Karaköy'den Liman İdaresi'nin güneyine çıkıyor. Artık herkes geçebilir.";
            return ps;
        }

        static void Note(Transform w, string id, Vector3 pos, Vector3 readPoint, string content, string readAloud)
        {
            var note = T.Box(w, "Gizli_Not_" + id, pos, new Vector3(0.35f, 0.04f, 0.45f), "Belge", new Color(0.95f, 0.9f, 0.75f));
            Object.DestroyImmediate(note.GetComponent<Collider>()); note.isStatic = false;
            var sn = note.AddComponent<SecretNote>(); sn.id = id; sn.label = "Fransızca not (Leyla okur)"; sn.useTime = 1.5f;
            sn.content = content; sn.readAloud = readAloud;
            var np = new GameObject("OkumaNoktasi").transform; np.SetParent(note.transform, true); np.position = readPoint; sn.interactPoint = np;
        }

        // ================= v1.5: sinematik setleri =================

        static readonly Vector3 G = new Vector3(300f, 0f, 300f);          // Gazze 1917 seti, haritadan uzakta
        static readonly Vector3 BoatA = new Vector3(-72f, 0f, -64f);      // Haliç'in ortası
        static readonly Vector3 BoatB = new Vector3(-58f, 0f, -52f);      // konuşma noktası
        static readonly Vector3 BoatC = new Vector3(-43.6f, 0f, -38.2f);  // iskelenin yanı

        static Transform Actor(Transform parent, string name, string actor, Vector3 pos, float yaw, Color clothes, Mannequin.Preset preset, string pose)
        {
            var root = new GameObject(name).transform; root.SetParent(parent, true); root.position = pos; root.rotation = Quaternion.Euler(0f, yaw, 0f);
            var body = T.Body(root, "Govde", clothes, preset);
            var m = body.GetComponent<Mannequin>(); m.actorName = actor; m.fixedPose = pose;
            return root;
        }

        static Light PointLight(Transform parent, string name, Vector3 pos, Color c, float intensity, float range, bool enabled)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.transform.SetParent(parent, true); l.transform.position = pos;
            l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range; l.shadows = LightShadows.Soft; l.enabled = enabled;
            return l;
        }

        static GameObject BuildCinemaSets(out Transform boat, out Transform boatHaldun, out Transform boatHilmi, out GameObject gazze, out Transform gHasan, out Light[] cinemaLights)
        {
            var lights = new List<Light>();
            var sets = new GameObject("Sinema_Setleri").transform;

            // ---- Yorgo'nun kayığı: Haliç'ten iskeleye süzülür. Yorgo kürek çeker, Haldun ile Hilmi oturur. Kayık oyunda iskelede kalır.
            var bt = new GameObject("Yorgo_nun_Kayigi").transform; boat = bt; bt.position = BoatA;
            Vector3 dir = BoatC - BoatA; bt.rotation = Quaternion.LookRotation(new Vector3(dir.x, 0f, dir.z));
            Color wood = new Color(0.33f, 0.22f, 0.14f), dark = new Color(0.22f, 0.15f, 0.1f);
            System.Func<string, Vector3, Vector3, Color, GameObject> part = (n, lp, sz, c) =>
            {
                var g = T.Box(bt, n, bt.TransformPoint(lp), sz, "Ahsap", c);
                g.transform.rotation = bt.rotation; Object.DestroyImmediate(g.GetComponent<Collider>()); g.isStatic = false; return g;
            };
            part("Taban", new Vector3(0f, -1.15f, 0f), new Vector3(1.9f, 0.3f, 5.2f), wood);
            part("Borda_B", new Vector3(-0.95f, -0.85f, 0f), new Vector3(0.12f, 0.5f, 5.2f), dark);
            part("Borda_D", new Vector3(0.95f, -0.85f, 0f), new Vector3(0.12f, 0.5f, 5.2f), dark);
            part("Pruva", new Vector3(0f, -0.85f, 2.65f), new Vector3(1.4f, 0.5f, 0.3f), dark);
            part("Kic", new Vector3(0f, -0.85f, -2.65f), new Vector3(1.9f, 0.5f, 0.12f), dark);
            part("Oturak_1", new Vector3(0f, -0.62f, 1.3f), new Vector3(1.8f, 0.08f, 0.35f), wood);
            part("Oturak_2", new Vector3(0f, -0.62f, 0.1f), new Vector3(1.8f, 0.08f, 0.35f), wood);
            part("Oturak_3", new Vector3(0f, -0.62f, -1.6f), new Vector3(1.8f, 0.08f, 0.35f), wood);
            var oarL = part("Kurek_B", new Vector3(-1.5f, -0.75f, -1.4f), new Vector3(1.8f, 0.06f, 0.12f), wood); oarL.transform.Rotate(0f, 0f, 14f);
            var oarR = part("Kurek_D", new Vector3(1.5f, -0.75f, -1.4f), new Vector3(1.8f, 0.06f, 0.12f), wood); oarR.transform.Rotate(0f, 0f, -14f);
            var lanternBox = part("Kayik_Feneri", new Vector3(0f, -0.35f, 2.45f), new Vector3(0.2f, 0.3f, 0.2f), new Color(1f, 0.8f, 0.45f));
            lanternBox.GetComponent<Renderer>().sharedMaterial = T.Mat("FenerCam", new Color(1f, 0.82f, 0.45f));
            PointLight(bt, "Kayik_Isigi", bt.TransformPoint(new Vector3(0f, 0.2f, 2.3f)), new Color(1f, 0.72f, 0.4f), 2.4f, 7f, true);
            Actor(bt, "Yorgo_Kayikta", "Yorgo", bt.TransformPoint(new Vector3(0f, -0.95f, -1.6f)), bt.eulerAngles.y, new Color(0.25f, 0.28f, 0.36f), Mannequin.Preset.Man, "row");
            boatHilmi = Actor(bt, "Hilmi_Kayikta", "Hilmi", bt.TransformPoint(new Vector3(0f, -0.95f, 0.1f)), bt.eulerAngles.y + 180f, new Color(0.25f, 0.72f, 0.66f), Mannequin.Preset.Hilmi, "sit");
            boatHaldun = Actor(bt, "Haldun_Kayikta", "Haldun", bt.TransformPoint(new Vector3(0f, -0.95f, 1.3f)), bt.eulerAngles.y + 180f, new Color(0.88f, 0.48f, 0.22f), Mannequin.Preset.Haldun, "sit");

            // ---- Gazze, 1917: bir karargâh çadırı. Lamba ışığında harita masası, dışarıda kamp ateşi. Genç Yüzbaşı Haldun haritaya eğilmiş.
            gazze = new GameObject("Set_Gazze_1917");
            var gz = gazze.transform; gz.SetParent(sets);
            Color sand = new Color(0.55f, 0.45f, 0.3f), canvas = new Color(0.62f, 0.56f, 0.42f), khaki = new Color(0.47f, 0.44f, 0.3f);
            var ground = T.Box(gz, "Kum", G + new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 40f), "Kum", sand); Object.DestroyImmediate(ground.GetComponent<Collider>());
            for (int sx = -1; sx <= 1; sx += 2)
            {
                var roof = T.Box(gz, "Cadir_Cati", G + new Vector3(sx * 1.55f, 2.3f, 0.5f), new Vector3(3.4f, 0.06f, 6f), "Kanvas", canvas);
                roof.transform.rotation = Quaternion.Euler(0f, 0f, -sx * 32f); Object.DestroyImmediate(roof.GetComponent<Collider>());
                var wall = T.Box(gz, "Cadir_Yan", G + new Vector3(sx * 2.95f, 0.65f, 0.5f), new Vector3(0.06f, 1.3f, 6f), "Kanvas", canvas * 0.9f); Object.DestroyImmediate(wall.GetComponent<Collider>());
            }
            var back = T.Box(gz, "Cadir_Arka", G + new Vector3(0f, 1.3f, 3.5f), new Vector3(5.9f, 2.6f, 0.06f), "Kanvas", canvas * 0.85f); Object.DestroyImmediate(back.GetComponent<Collider>());
            var pole = T.Box(gz, "Cadir_Diregi", G + new Vector3(0f, 1.6f, -2.45f), new Vector3(0.1f, 3.2f, 0.1f), "Ahsap", wood); Object.DestroyImmediate(pole.GetComponent<Collider>());
            var table = T.Box(gz, "Harita_Masasi", G + new Vector3(0f, 0.42f, 0.6f), new Vector3(2f, 0.84f, 1.2f), "Ahsap", wood); Object.DestroyImmediate(table.GetComponent<Collider>());
            var map = T.Box(gz, "Harita", G + new Vector3(0f, 0.85f, 0.6f), new Vector3(1.6f, 0.01f, 0.95f), "Belge", new Color(0.86f, 0.8f, 0.62f)); Object.DestroyImmediate(map.GetComponent<Collider>());
            var lampG = T.Box(gz, "Masa_Lambasi", G + new Vector3(0.65f, 1.0f, 0.85f), new Vector3(0.14f, 0.28f, 0.14f), "FenerCam", new Color(1f, 0.82f, 0.45f)); Object.DestroyImmediate(lampG.GetComponent<Collider>());
            for (int i = 0; i < 3; i++)
            {
                var c = T.Box(gz, "Cephane_Sandigi", G + new Vector3(-2.2f, 0.3f + i * 0.5f, 2.6f - i * 0.1f), new Vector3(0.9f, 0.5f, 0.6f), "Sandik", new Color(0.4f, 0.36f, 0.22f)); Object.DestroyImmediate(c.GetComponent<Collider>());
            }
            for (int i = 0; i < 3; i++)
            {
                var r = T.Box(gz, "Tufek", G + new Vector3(2.3f, 0.75f, 2.2f + i * 0.25f), new Vector3(0.06f, 1.5f, 0.06f), "Kol", new Color(0.18f, 0.14f, 0.1f));
                r.transform.rotation = Quaternion.Euler(0f, 0f, 12f); Object.DestroyImmediate(r.GetComponent<Collider>());
            }
            var fire = T.Box(gz, "Kamp_Atesi", G + new Vector3(3.5f, 0.15f, -5f), new Vector3(0.7f, 0.3f, 0.7f), "Ates", new Color(1f, 0.45f, 0.15f)); Object.DestroyImmediate(fire.GetComponent<Collider>());
            lights.Add(PointLight(gz, "Lamba_Isigi", G + new Vector3(0.65f, 1.5f, 0.85f), new Color(1f, 0.74f, 0.42f), 3.2f, 8f, false));
            lights.Add(PointLight(gz, "Ates_Isigi", G + new Vector3(3.5f, 0.9f, -5f), new Color(1f, 0.5f, 0.2f), 3f, 10f, false));
            lights.Add(PointLight(gz, "Dolgu_Isigi", G + new Vector3(-3f, 3f, -4f), new Color(0.45f, 0.55f, 0.85f), 1.2f, 14f, false));
            Actor(gz, "Haldun_Gazze", "Yüzbaşı Haldun", G + new Vector3(0f, 0f, 1.5f), 180f, khaki, Mannequin.Preset.Haldun, "lean");
            gHasan = Actor(gz, "Hasan_Gazze", "Çavuş Hasan", G + new Vector3(1.8f, 0f, -4.2f), 0f, new Color(0.52f, 0.46f, 0.32f), Mannequin.Preset.Man, "");
            Actor(gz, "Nobetci_Gazze", "Nöbetçi", G + new Vector3(-2.6f, 0f, -3.4f), 200f, khaki * 0.9f, Mannequin.Preset.Man, "look");

            cinemaLights = lights.ToArray();
            return sets.gameObject;
        }

        static List<IntroSequence.Shot> IntroShots(IsoCamera iso, Transform boat, Transform boatHaldun, Transform boatHilmi, Transform gHasan, PlayerUnit haldun, PlayerUnit leyla, PlayerUnit hilmi)
        {
            Quaternion rot = Quaternion.Euler(iso.pitch, iso.yaw, 0f);
            Vector3 isoPos = Start - rot * Vector3.forward * iso.distance;
            Vector3 fwd = (BoatC - BoatA).normalized; Vector3 side = Vector3.Cross(Vector3.up, fwd);
            var playersHidden = new[] { haldun.model.gameObject, leyla.model.gameObject, hilmi.model.gameObject };
            Vector3 hp = haldun.transform.position, lp = leyla.transform.position, mp = hilmi.transform.position;
            Vector3 trio = (hp + lp + mp) / 3f;
            return new List<IntroSequence.Shot>
            {
                // 1 · Haliç, geniş: kayık karanlıkta süzülür, uzakta Galata'nın ışıkları
                new IntroSequence.Shot { duration = 7f, caption = "17 Mart 1920. Gece. Haliç.", hide = playersHidden, fovFrom = 42f, fovTo = 34f, handheld = 0.15f,
                    from = BoatA + new Vector3(-14f, 9f, -16f), to = BoatA + side * -6f + new Vector3(0f, 3.2f, 0f) + fwd * 6f, lookFrom = BoatA, lookTo = BoatB,
                    track = boat, trackOffset = new Vector3(0f, -0.3f, 0f), mover = boat, moverFrom = BoatA, moverTo = BoatB },
                // 2 · Kayıkta: Yorgo kürek çeker, Hilmi ve Haldun konuşur
                new IntroSequence.Shot { duration = 15f, followMover = true, fovFrom = 32f, fovTo = 30f, handheld = 0.5f,
                    from = BoatB + side * 3.2f + fwd * 1.2f + new Vector3(0f, 0.9f, 0f), to = BoatB + side * 2.4f + fwd * 0.2f + new Vector3(0f, 0.7f, 0f),
                    lookFrom = BoatB + fwd * 0.4f + new Vector3(0f, -0.1f, 0f), lookTo = BoatB + fwd * 0.6f + new Vector3(0f, -0.2f, 0f),
                    mover = boat, moverFrom = BoatB, moverTo = BoatB + fwd * 2.5f,
                    speakers = new[] { "Yorgo", "Hilmi", "Haldun", "Yorgo", "Haldun" },
                    lines = new[] { "Baskından sağ çıkan bir sen, bir de bu saatçi. Allah sizi seviyor.",
                                    "Allah değil, dükkânın sahte duvarı. Otuz yıldır bu geceyi bekliyordu.",
                                    "Hasan'ı köpekler gibi gömmelerine izin vermem. Ve Selim'in nereye götürüldüğünü bilen biri var.",
                                    "Bu gece sokağa çıkma yasağı var, Haldun. Galata askerle dolu.",
                                    "O zaman karanlık bizim." } },
                // 3 · Gazze, 1917: Hasan çadıra girer, haritaya eğilmiş yüzbaşıya rapor verir
                new IntroSequence.Shot { duration = 9f, caption = "Gazze, 1917.", fovFrom = 34f, fovTo = 30f, handheld = 0.4f,
                    from = G + new Vector3(-3.6f, 1.9f, -4.6f), to = G + new Vector3(-2.2f, 1.6f, -2.4f), lookFrom = G + new Vector3(0.6f, 1.1f, -0.6f), lookTo = G + new Vector3(0.4f, 1.2f, 0.6f),
                    moves = new[] { new IntroSequence.ActorMove { actor = gHasan, from = G + new Vector3(1.8f, 0f, -4.2f), to = G + new Vector3(1.1f, 0f, -0.5f), start = 0.2f, end = 2.6f, setYawAfter = true, yawAfter = -32f } },
                    speakers = new[] { "", "Çavuş Hasan", "Yüzbaşı Haldun", "Çavuş Hasan" },
                    lines = new[] { "(Çavuş Hasan tozlu, nefes nefese çadıra girer.)",
                                    "Yüzbaşım, keşif kolu sol kanatta hareket görmüş...",
                                    "Abartıyorlar. Plan değişmiyor.",
                                    "Emredersiniz, Yüzbaşım." } },
                // 4 · Kuruluş çekimi: sudan Galata, kulenin önünde gemi projektörü taranıyor
                new IntroSequence.Shot { duration = 6f, caption = "Galata. Sokağa çıkma yasağı.", fovFrom = 26f, fovTo = 22f, handheld = 0.2f,
                    from = BoatB + fwd * 3f + new Vector3(0f, 0.6f, 0f) - side * 1.5f, to = BoatB + fwd * 6f + new Vector3(0f, 0.9f, 0f) - side * 1.2f,
                    lookFrom = new Vector3(30f, 14f, 42f), lookTo = new Vector3(26f, 10f, 40f), mover = boat, moverFrom = BoatB + fwd * 2.5f, moverTo = BoatB + fwd * 5f },
                // 5 · Karaköy iskelesi: kayık yanaşır, iskelede biri bekliyor (tele, omuz üstü)
                new IntroSequence.Shot { duration = 6f, caption = "Karaköy iskelesi. Biri onları bekliyor.", fovFrom = 24f, fovTo = 27f, handheld = 0.35f, track = boat, trackOffset = new Vector3(0f, -0.2f, 0f),
                    from = lp + new Vector3(1.2f, 2.2f, 2.6f), to = lp + new Vector3(0.6f, 1.9f, 1.6f), lookFrom = BoatC - fwd * 9f, lookTo = BoatC,
                    show = new[] { leyla.model.gameObject }, mover = boat, moverFrom = BoatB + fwd * 5f, moverTo = BoatC },
                // 6 · İskelede üçü: Leyla katılır (çekim / karşı çekim)
                new IntroSequence.Shot { duration = 17f, handheld = 0.45f, hide = new[] { boatHaldun.gameObject, boatHilmi.gameObject }, show = playersHidden,
                    from = trio + new Vector3(-3.6f, 1.7f, 1.6f), to = trio + new Vector3(-2.8f, 1.6f, 0.6f), lookFrom = trio + new Vector3(0f, 1.3f, 0f), lookTo = trio + new Vector3(0.2f, 1.25f, -0.2f),
                    speakers = new[] { "Leyla", "Haldun", "Leyla", "Hilmi", "Haldun" },
                    lines = new[] { "Haldun Bey. Baskını haber veren mektubu ben yazdım.",
                                    "Geç kaldı. Hasan öldü, kardeşim götürüldü.",
                                    "Biliyorum. Bu yüzden buradayım. Sevk defterleri Fransızca tutuluyor, okuyabilen biri lazım size.",
                                    "Bir tercüman, bir saatçi, bir hamal kâhyası. Galata'yı bu mu alacak?",
                                    "Bu gece alacak. Üçümüz." } },
                // 7 · Oyun kamerasına iniş: üçünü kadrajda tutarak yükselir
                new IntroSequence.Shot { duration = 4.5f, fovFrom = 34f, fovTo = 30f, handheld = 0f, from = trio + new Vector3(-6f, 3f, -6f), to = isoPos, lookFrom = trio + new Vector3(0f, 1.2f, 0f), lookTo = Start },
            };
        }
    }
}
