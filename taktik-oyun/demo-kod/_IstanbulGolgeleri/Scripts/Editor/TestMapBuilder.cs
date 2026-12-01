using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace IstanbulGolgeleri.EditorTools
{
    /// <summary>
    /// "İstanbul Gölgeleri → Rıhtım Testi Haritasını Kur" menüsü.
    /// Gri kutu test haritasını sıfırdan kurar: rıhtım, depo (çatı kesmeli), sandıklar, çuval yığınları,
    /// su kenarı, söndürülebilir fenerler, alarm çanı, vinçte asılı sandık, kişilikli 6 muhafız, üç karakter, kamera, yönetici ve arayüz.
    /// </summary>
    public static class TestMapBuilder
    {
        internal const string Root = "Assets/_IstanbulGolgeleri";
        const string ScenePath = Root + "/Scenes/RihtimTesti.unity";
        const int IgnoreRaycast = 2;

        internal static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

        [MenuItem("İstanbul Gölgeleri/Rıhtım Testi Haritasını Kur", priority = 1)]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EnsureFolder(Root, "Scenes");
            EnsureFolder(Root, "Materials");
            mats.Clear();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---------------- Işık ve atmosfer ----------------
            var sun = new GameObject("Ay Isigi").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(0.62f, 0.7f, 1f);
            sun.intensity = 0.45f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.22f, 0.25f, 0.36f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = new Color(0.1f, 0.12f, 0.2f);
            RenderSettings.fogDensity = 0.008f;

            Transform world = new GameObject("Dunya").transform;

            // ---------------- Zemin ve su ----------------
            Box(world, "Rihtim_Zemin", new Vector3(0f, -0.5f, 0f), new Vector3(60f, 1f, 40f), "Zemin", new Color(0.42f, 0.32f, 0.22f));
            Box(world, "Iskele", new Vector3(8f, -0.5f, 26f), new Vector3(6f, 1f, 12f), "Zemin", new Color(0.42f, 0.32f, 0.22f));
            var water = Box(world, "Deniz", new Vector3(0f, -1.3f, 20f), new Vector3(160f, 0.2f, 120f), "Su", new Color(0.08f, 0.17f, 0.27f));
            Object.DestroyImmediate(water.GetComponent<Collider>());
            water.transform.position = new Vector3(0f, -1.3f, 40f);

            // su kenarı saklanma hacimleri (ceset buraya bırakılırsa batar)
            Hiding(world, "SuKenari_Kuzey_Bati", new Vector3(-17.5f, 0.5f, 19.4f), new Vector3(25f, 1f, 1.2f), HidingKind.Water, "Su kenarı");
            Hiding(world, "SuKenari_Kuzey_Dogu", new Vector3(21.5f, 0.5f, 19.4f), new Vector3(17f, 1f, 1.2f), HidingKind.Water, "Su kenarı");
            Hiding(world, "SuKenari_Iskele_Bati", new Vector3(5.4f, 0.5f, 26f), new Vector3(0.8f, 1f, 12f), HidingKind.Water, "Su kenarı");
            Hiding(world, "SuKenari_Iskele_Dogu", new Vector3(10.6f, 0.5f, 26f), new Vector3(0.8f, 1f, 12f), HidingKind.Water, "Su kenarı");

            // ---------------- Binalar ----------------
            BuildWarehouse(world);
            // Gümrük ve han düz damlı kalır: merdivenle çıkılır, çatı nişancısı hanın damında durur
            GreyboxKit.Building(world, "Gumruk_Binasi", new Vector3(9f, 0f, -14f), new Vector3(10f, 6f, 8f), new Color(0.72f, 0.66f, 0.56f), 1, false, true);
            GreyboxKit.Building(world, "Han", new Vector3(23f, 0f, -13f), new Vector3(10f, 5f, 10f), new Color(0.62f, 0.52f, 0.44f), -1, false, false);
            Box(world, "Kulube", new Vector3(-24f, 1.5f, 14f), new Vector3(4f, 3f, 4f), "Ahsap", new Color(0.36f, 0.26f, 0.18f));

            // ---------------- Sandıklar (alçak siper 1.1 m, yüksek yığın 2.4 m) ----------------
            Vector3[] lowCrates =
            {
                new Vector3(-5f, 0f, -1f), new Vector3(-3.6f, 0f, -1f), new Vector3(6f, 0f, 4f), new Vector3(7.4f, 0f, 4f),
                new Vector3(13f, 0f, 0f), new Vector3(-12f, 0f, 8f), new Vector3(-12f, 0f, 9.4f), new Vector3(1f, 0f, 10f),
                new Vector3(18f, 0f, 9f), new Vector3(-20f, 0f, 2f), new Vector3(24f, 0f, 2f), new Vector3(-1f, 0f, -6f),
                new Vector3(11f, 0f, 22f), new Vector3(5.8f, 0f, 29f)
            };
            int ci = 0;
            foreach (var p in lowCrates) Crate(world, "Sandik_" + (ci++), p, 1.1f);
            Vector3[] tallStacks = { new Vector3(-8f, 0f, 12f), new Vector3(16f, 0f, 12f), new Vector3(3f, 0f, -3f), new Vector3(-16f, 0f, -2f), new Vector3(20f, 0f, -4f) };
            foreach (var p in tallStacks) Crate(world, "SandikYigini_" + (ci++), p, 2.4f, 1.6f);

            // ---------------- Çuval yığınları (gizlenme) ----------------
            Sacks(world, "Cuval_1", new Vector3(-22f, 0f, 6f));
            Sacks(world, "Cuval_2", new Vector3(-2f, 0f, 14f));
            Sacks(world, "Cuval_3", new Vector3(14f, 0f, 6f));
            Sacks(world, "Cuval_4", new Vector3(-6f, 0f, -12f));
            Sacks(world, "Cuval_5", new Vector3(26f, 0f, 14f));
            Sacks(world, "Cuval_6", new Vector3(12.6f, 0f, 17.2f)); // vinç kolunun yanında: kaza için pusu yeri

            // ---------------- Fenerler ----------------
            Vector3[] lamps = { new Vector3(-18f, 0f, 16f), new Vector3(-4f, 0f, 16f), new Vector3(12f, 0f, 16f), new Vector3(8f, 0f, 30f), new Vector3(-14f, 0f, -5f), new Vector3(9f, 0f, -9.3f), new Vector3(24f, 0f, -7.3f) };
            // Duvara yakın fenerlerin söndürme noktası duvardan uzak tarafta
            Vector3[] lampUse = { new Vector3(0.9f, 0f, -0.6f), new Vector3(0.9f, 0f, -0.6f), new Vector3(-0.9f, 0f, -0.6f), new Vector3(-0.9f, 0f, 0f), new Vector3(0.9f, 0f, 0.4f), new Vector3(-1.4f, 0f, 0.6f), new Vector3(0f, 0f, 0.9f) };
            for (int li = 0; li < lamps.Length; li++) Lamp(world, "Fener_" + li, "fener_" + li, lamps[li], lampUse[li]);

            // ---------------- Alarm çanı (gümrük binasının batısı) ----------------
            BuildBell(world);

            // ---------------- Vinç ve asılı sandık (çevresel kaza) ----------------
            BuildCrane(world);

            // ---------------- v0.4 kazaları: varil yığını ve iskele tuzağı ----------------
            BuildBarrels(world);
            BuildTrapPlank(world);

            // ---------------- v0.6: dikey katman, ikmal, takviye ----------------
            BuildLadder(world, "Gumruk_Merdiveni", new Vector3(14.15f, 0f, -14f), 6f, new Vector3(14.9f, 0f, -14f), new Vector3(13.2f, 6f, -14f), false);
            BuildLadder(world, "Han_Merdiveni", new Vector3(17.85f, 0f, -12f), 5f, new Vector3(17.1f, 0f, -12f), new Vector3(18.8f, 5f, -12f), false);
            BuildLadder(world, "Kulube_Sarmasigi", new Vector3(-24f, 0f, 11.85f), 3f, new Vector3(-24f, 0f, 11.1f), new Vector3(-24f, 3f, 12.8f), true);
            BuildSupply(world, "Mermi_Sandigi", "mermi_sandigi", new Vector3(-23.3f, 0f, -10f), AbilityKind.Rifle, 2, new Color(0.3f, 0.36f, 0.22f));
            BuildSupply(world, "Sihhiye_Cantasi", "sihhiye_cantasi", new Vector3(-27.2f, 0f, 13f), AbilityKind.Heal, 3, new Color(0.85f, 0.85f, 0.8f));
            BuildBarracks(world);

            // ---------------- Kayık ve çıkış ----------------
            var boat = Box(world, "Yorgo'nun_Kayigi", new Vector3(13f, -0.7f, 30f), new Vector3(2.6f, 1f, 6f), "Ahsap", new Color(0.33f, 0.22f, 0.14f));
            Object.DestroyImmediate(boat.GetComponent<Collider>());
            var exit = new GameObject("Cikis_Bolgesi");
            exit.transform.SetParent(world);
            exit.transform.position = new Vector3(9.5f, 0.5f, 30.5f);
            exit.layer = IgnoreRaycast;
            var ec = exit.AddComponent<BoxCollider>(); ec.isTrigger = true; ec.size = new Vector3(3f, 1f, 3f);
            exit.AddComponent<ExitZone>();
            var exitMark = Box(exit.transform, "Cikis_Isareti", new Vector3(9.5f, 0.02f, 30.5f), new Vector3(3f, 0.04f, 3f), "Cikis", new Color(0.35f, 0.75f, 0.4f));
            Object.DestroyImmediate(exitMark.GetComponent<Collider>());

            // ---------------- Yönetici, kamera, arayüz ----------------
            var gmGo = new GameObject("GameManager");
            var gm = gmGo.AddComponent<GameManager>();
            gm.navBoundsCenter = new Vector3(0f, 2f, 6f);
            gm.navBoundsSize = new Vector3(70f, 14f, 60f);
            gm.objectiveText = "Depodaki sevk defterini al ve üç kişi birlikte iskeledeki kayığa ulaşın.";
            gm.rollCallInterval = 100f;
            gm.shoutRadius = 15f;
            gm.useBadges = true;

            // ---------------- Karakterler: her birinin kendine özgü imzası var (v0.8) ----------------
            var player = BuildPlayer("Haldun", "Güç · Liderlik", new Color(0.88f, 0.48f, 0.22f), new Vector3(-26f, 0f, 9f), 4, 3.5f, 2.0f, 2.8f, 2, new List<AbilityDef>
            {
                new AbilityDef { name = "Kanca", kind = AbilityKind.MeleeLethal, useTime = 0.7f, noise = 2f, range = 1.25f, worksOnElite = true, description = "Yakın dövüş öldürme. Subayları da indirebilen tek kişi." },
                new AbilityDef { name = "Kapış", kind = AbilityKind.MeleeKnockout, useTime = 1.3f, noise = 1.5f, range = 1.25f, description = "Pehlivan kapışı: boğarak bayıltır. 45 sn sonra ayılır. Subaya işlemez." },
                new AbilityDef { name = "Nara", kind = AbilityKind.Shout, useTime = 0.4f, radius = 9f, cooldown = 6f, description = "Halkadaki muhafızlar sesi araştırmaya gelir. Subay ve sabit nöbetçi sadece başını çevirir." },
                new AbilityDef { name = "Çifte", kind = AbilityKind.Shotgun, useTime = 0.5f, range = 6f, noise = 22f, ammo = 2, description = "Kısa namlulu çifte: önündeki 30°'lik koni içinde 6 m'ye kadar herkesi indirir (subay sersemler). 2 fişek. Bütün liman duyar: son çare." },
            });
            var ph = player.GetComponent<PlayerUnit>(); ph.leader = true; ph.strong = true;
            var leylaGo = BuildPlayer("Leyla", "Sosyal · Hız", new Color(0.7f, 0.42f, 0.85f), new Vector3(-27.2f, 0f, 7.4f), 3, 4.0f, 2.4f, 1.8f, 1, new List<AbilityDef>
            {
                new AbilityDef { name = "Şapka İğnesi", kind = AbilityKind.MeleeLethal, useTime = 0.45f, noise = 1.2f, range = 1.25f, description = "Hızlı ve sessiz öldürme (en hızlısı). Subaya işlemez." },
                new AbilityDef { name = "Kloroform", kind = AbilityKind.MeleeKnockout, useTime = 1.0f, noise = 0.8f, range = 1.25f, description = "Sessizce bayıltır. 45 sn sonra ayılır." },
                new AbilityDef { name = "Kolonya", kind = AbilityKind.ThrowBlind, useTime = 0.35f, range = 10f, radius = 3f, cooldown = 10f, description = "Fırlatılır: 3 m içindeki muhafızlar 4,5 sn kör olur. Kör subayı herkes indirebilir." },
                new AbilityDef { name = "Sohbet", kind = AbilityKind.Charm, useTime = 0.5f, range = 1.8f, description = "Sadece kılıktayken: bir muhafızı sohbete tutar, bakışı Leyla'ya kilitlenir ve yerinden ayrılmaz. Diğerleri arkasından geçer. Uzaklaşınca biter. Subay kılığı tanır." },
            });
            var pl = leylaGo.GetComponent<PlayerUnit>(); pl.canDisguise = true; pl.canRead = true;
            var hilmiGo = BuildPlayer("Hilmi", "Mekanizma · Menzil", new Color(0.25f, 0.72f, 0.66f), new Vector3(-27.6f, 0f, 10.8f), 3, 3.0f, 1.8f, 1.6f, 1, new List<AbilityDef>
            {
                new AbilityDef { name = "Mauser", kind = AbilityKind.Rifle, useTime = 0.6f, range = 18f, noise = 9f, cooldown = 2.5f, ammo = 3, description = "Uzaktan öldürür. 3 mermi. Ses duyanları atış yerine çeker. Subay zırhlıdır: ölmez, 4 sn sersemler." },
                new AbilityDef { name = "Çalar Saat", kind = AbilityKind.Clock, useTime = 0.6f, range = 10f, radius = 7f, ammo = 1, description = "Yere kurulur, ayarlanan sürede (3 / 5 / 8 sn, tuşa tekrar bas) çalar: duyanlar oraya gelir. Tek saat: çaldıktan sonra geri al. Senkron planların aracı." },
                new AbilityDef { name = "Tel Tuzağı", kind = AbilityKind.Trap, useTime = 1.2f, range = 6f, ammo = 2, description = "Yere tel gerer. Üstünden geçen ilk muhafız takılıp düşer ve sessizce bayılır. 2 tel. Devriye yoluna kur." },
                new AbilityDef { name = "İlk Yardım", kind = AbilityKind.Heal, useTime = 2.5f, ammo = 3, description = "2,5 m içindeki en yaralı arkadaşı (kendisi dahil) 1 can iyileştirir. 3 sargı, sıhhiye çantasından dolar." },
            });
            var pm = hilmiGo.GetComponent<PlayerUnit>(); pm.canPick = true; pm.ammoBonus = 1;

            // ---------------- v0.8: imzalara özel yerler ----------------
            BuildSignatureProps(world);

            var camRig = new GameObject("Kamera");
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(camRig.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.06f, 0.1f);
            cam.nearClipPlane = 0.5f; cam.farClipPlane = 300f;
            camGo.AddComponent<AudioListener>();
            var iso = camRig.AddComponent<IsoCamera>();
            iso.cam = cam; iso.focusTarget = player.transform;
            camRig.transform.position = player.transform.position;

            var ctrlGo = new GameObject("Oyuncu_Kontrol");
            var ctrl = ctrlGo.AddComponent<PlayerController>();
            ctrl.cam = cam; ctrl.isoCamera = iso;
            var hud = ctrlGo.AddComponent<HUD>();
            hud.controller = ctrl;

            // ---------------- Muhafızlar ----------------
            var enemies = new GameObject("Muhafizlar").transform;
            // Kişilikler: m1 Tembel, m2 Dikkatli, m3 Meraklı, m4 Subay (yoklamayı yapar), m5 Korkak (çana ilk o koşar), m6 Cesur
            var m1 = BuildEnemy(enemies, "m1", false, Trait.Tembel, new[] { RP(-20f, 14f, 2.5f, 90f), RP(18f, 14f, 2.5f, 270f) });               // rıhtım devriyesi (vinç altından geçer)
            BuildEnemy(enemies, "m2", false, Trait.Dikkatli, true, new[] { RP(-14f, -3.5f, 3f, -20f), RP(-14f, -3.5f, 3f, 40f) });               // depo kapısı nöbetçisi
            BuildEnemy(enemies, "m3", false, Trait.Merakli, new[] { RP(-20f, -15f, 2f, 0f), RP(-12.5f, -9f, 2f, 180f) });                 // depo içi devriye
            BuildEnemy(enemies, "m4", true, Trait.Normal, new[] { RP(9f, -8f, 3f, -30f), RP(9f, -8f, 3f, 30f) });                        // subay (elit), gümrük önü
            BuildEnemy(enemies, "m5", false, Trait.Korkak, new[] { RP(-8f, 4f, 2f, 90f), RP(10f, 4f, 2f, 270f) });                        // orta devriye
            BuildEnemy(enemies, "m6", false, Trait.Cesur, new[] { RP(6.4f, 22.5f, 3f, 180f), RP(6.4f, 28.5f, 4f, 0f) });          // iskele devriyesi (batı kenarı: suya çekilebilir, tuzağın üstünden geçer)

            GiveLantern(m1); // rıhtım devriyesi fenerli: geçtiği yer aydınlanır

            // Çatı nişancısı (v0.9): han çatısında, dar ve uzun koni. Merdivenden arkasına çıkılır.
            var sniperRoute = new[] { new RoutePoint { position = new Vector3(20.5f, 5f, -8.9f), wait = 6f, lookYaw = 330f }, new RoutePoint { position = new Vector3(20.5f, 5f, -8.9f), wait = 6f, lookYaw = 300f } };
            var m7 = BuildEnemy(enemies, "m7", false, Trait.Dikkatli, true, sniperRoute);
            m7.fovOverride = 40f; m7.rangeOverride = 18f; m7.typeName = "Çatı nişancısı";

            // ---------------- Kaydet ----------------
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath);
            Selection.activeGameObject = player;
            EditorUtility.DisplayDialog("İstanbul Gölgeleri",
                "Rıhtım Testi haritası kuruldu (v0.4):\n" + ScenePath + "\n\nOynamak için Play'e bas. Kontroller ve yeni muhafız kuralları oyun içinde H tuşunda.", "Tamam");
        }

        // ================= Yapı parçaları =================

        internal static void BuildWarehouse(Transform world)
        {
            // Depo: x -22..-10, z -18..-6, kuzey duvarında kapı (x -17..-15). Çatı, içeri girilince gizlenir.
            var root = new GameObject("Depo").transform; root.SetParent(world);
            string m = "Duvar"; Color c = new Color(0.68f, 0.6f, 0.5f);
            float h = 4f, t = 0.4f;
            // güney duvarında kilitli arka kapı (x -15..-13): Hilmi'nin maymuncuğuyla alternatif giriş
            Box(root, "Depo_Duvar_Guney_Bati", new Vector3(-18.5f, h / 2f, -18f), new Vector3(7f, h, t), m, c);
            Box(root, "Depo_Duvar_Guney_Dogu", new Vector3(-11.5f, h / 2f, -18f), new Vector3(3f, h, t), m, c);
            Box(root, "Depo_ArkaKapi_Ustu", new Vector3(-14f, h - 0.6f, -18f), new Vector3(2f, 1.2f, t), m, c);
            var doorRoot = new GameObject("Depo_Arka_Kapi"); doorRoot.transform.SetParent(root);
            doorRoot.transform.position = new Vector3(-14f, 0f, -18f);
            var leaf = Box(doorRoot.transform, "Kapi_Kanadi", new Vector3(-14f, 1.4f, -18f), new Vector3(2f, 2.8f, 0.25f), "Kapi", new Color(0.32f, 0.2f, 0.12f));
            leaf.isStatic = false;
            var dobs = leaf.AddComponent<NavMeshObstacle>(); dobs.carving = true; dobs.size = Vector3.one;
            var door = doorRoot.AddComponent<LockedDoor>();
            door.id = "depo_arka_kapi"; door.label = "Kilidi aç (maymuncuk)"; door.useTime = 2f; door.doorLeaf = leaf.transform;
            var dip = new GameObject("KapiNoktasi").transform; dip.SetParent(doorRoot.transform); dip.position = new Vector3(-14f, 0f, -19.2f);
            door.interactPoint = dip;
            Box(root, "Depo_Duvar_Bati", new Vector3(-22f, h / 2f, -12f), new Vector3(t, h, 12f), m, c);
            Box(root, "Depo_Duvar_Dogu", new Vector3(-10f, h / 2f, -12f), new Vector3(t, h, 12f), m, c);
            Box(root, "Depo_Duvar_Kuzey_Bati", new Vector3(-19.5f, h / 2f, -6f), new Vector3(5f, h, t), m, c);
            Box(root, "Depo_Duvar_Kuzey_Dogu", new Vector3(-12.5f, h / 2f, -6f), new Vector3(5f, h, t), m, c);
            var lintel = Box(root, "Depo_Kapi_Ustu", new Vector3(-16f, h - 0.6f, -6f), new Vector3(2f, 1.2f, t), m, c);
            var roof = Box(root, "Depo_Cati", new Vector3(-16f, h + 0.2f, -12f), new Vector3(12.6f, 0.4f, 12.6f), "Cati", new Color(0.55f, 0.26f, 0.18f));
            Object.DestroyImmediate(roof.GetComponent<Collider>());

            // iç eşyalar
            Box(root, "Depo_Masa", new Vector3(-20f, 0.45f, -16.5f), new Vector3(2f, 0.9f, 1f), "Ahsap", new Color(0.36f, 0.26f, 0.18f));
            Crate(root, "Depo_Sandik_1", new Vector3(-12f, 0f, -16f), 1.1f);
            Crate(root, "Depo_Sandik_2", new Vector3(-18f, 0f, -9f), 1.1f);
            Crate(root, "Depo_Sandik_3", new Vector3(-13.5f, 0f, -12f), 2.4f, 1.6f);
            var container = Hiding(root, "Depo_Bos_Sandik", new Vector3(-21f, 0.5f, -8f), new Vector3(1.2f, 1f, 1.2f), HidingKind.Container, "Boş sandık");
            var cm = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(cm.GetComponent<Collider>());
            cm.name = "Bos_Sandik_Gorsel"; cm.transform.SetParent(container.transform, false);
            cm.transform.localScale = new Vector3(1f, 0.6f, 1f); cm.transform.localPosition = new Vector3(0f, -0.2f, 0f);
            cm.GetComponent<Renderer>().sharedMaterial = Mat("SandikAcik", new Color(0.5f, 0.38f, 0.24f));

            // görev eşyası: sevk defteri
            var doc = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(doc.GetComponent<Collider>());
            doc.name = "Sevk_Defteri";
            doc.transform.SetParent(root);
            doc.transform.position = new Vector3(-20f, 1.1f, -16.5f);
            doc.transform.localScale = new Vector3(0.45f, 0.08f, 0.6f);
            doc.GetComponent<Renderer>().sharedMaterial = Mat("Belge", new Color(0.95f, 0.85f, 0.4f));
            var item = doc.AddComponent<ObjectiveItem>();
            item.id = "sevk_defteri"; item.label = "Sevk defterini al"; item.useTime = 0.8f;
            var ip = new GameObject("AlmaNoktasi").transform; ip.SetParent(doc.transform, true);
            ip.position = new Vector3(-20f, 0f, -15.4f);
            item.interactPoint = ip;
            var light = new GameObject("Masa_Lambasi").AddComponent<Light>();
            light.transform.SetParent(root); light.transform.position = new Vector3(-20f, 2f, -16f);
            light.type = LightType.Point; light.range = 6f; light.intensity = 2.2f; light.color = new Color(1f, 0.75f, 0.45f);

            var cut = root.gameObject.AddComponent<RoofCutaway>();
            cut.roofRenderers = new[] { roof.GetComponent<Renderer>(), lintel.GetComponent<Renderer>() };
            cut.interiorCenter = new Vector3(-16f, 2f, -12f);
            cut.interiorSize = new Vector3(11.6f, 4f, 11.6f);
        }

        internal static void BuildCrane(Transform world)
        {
            var root = new GameObject("Vinc").transform; root.SetParent(world);
            Color steel = new Color(0.2f, 0.22f, 0.26f);
            Box(root, "Vinc_Kule", new Vector3(8f, 4f, 17f), new Vector3(1f, 8f, 1f), "Celik", steel);
            var boom = Box(root, "Vinc_Kol", new Vector3(5.5f, 8.2f, 15.5f), new Vector3(0.5f, 0.5f, 6.5f), "Celik", steel);
            boom.transform.rotation = Quaternion.Euler(0f, 59f, 0f);
            Object.DestroyImmediate(boom.GetComponent<Collider>());
            var ropeTop = new GameObject("Halat_Ucu").transform; ropeTop.SetParent(root);
            ropeTop.position = new Vector3(3f, 8f, 14f);

            var crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crate.name = "Asili_Sandik";
            crate.transform.SetParent(root);
            crate.transform.localScale = new Vector3(1.6f, 1.2f, 1.6f);
            crate.transform.position = new Vector3(3f, 6.2f, 14f);
            crate.GetComponent<Renderer>().sharedMaterial = Mat("Sandik", new Color(0.55f, 0.4f, 0.25f));
            crate.GetComponent<Collider>().enabled = false;
            var obs = crate.AddComponent<NavMeshObstacle>();
            obs.carving = true; obs.size = Vector3.one; obs.enabled = false;

            var leverGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            leverGo.name = "Vinc_Kolu";
            leverGo.transform.SetParent(root);
            leverGo.transform.position = new Vector3(9.2f, 0.6f, 16.2f);
            leverGo.transform.localScale = new Vector3(0.2f, 0.6f, 0.2f);
            leverGo.GetComponent<Renderer>().sharedMaterial = Mat("Kol", new Color(0.8f, 0.2f, 0.15f));
            Object.DestroyImmediate(leverGo.GetComponent<Collider>());

            var rope = leverGo.AddComponent<LineRenderer>();
            rope.positionCount = 2; rope.widthMultiplier = 0.05f; rope.useWorldSpace = true;
            rope.sharedMaterial = Mat("Halat", new Color(0.8f, 0.75f, 0.6f));
            rope.SetPosition(0, ropeTop.position); rope.SetPosition(1, crate.transform.position + Vector3.up * 0.6f);

            var hc = leverGo.AddComponent<HangingCrate>();
            hc.id = "vinc_sandik"; hc.label = "Vinç kolunu çek (kaza)"; hc.useTime = 0.6f;
            hc.crate = crate.transform; hc.rope = rope; hc.ropeTop = ropeTop;
            var ip = new GameObject("CekmeNoktasi").transform; ip.SetParent(root);
            ip.position = new Vector3(9.8f, 0f, 15.2f);
            hc.interactPoint = ip;

            // düşeceği yerde yerde bir işaret
            var mark = Box(root, "Kaza_Isareti", new Vector3(3f, 0.015f, 14f), new Vector3(1.8f, 0.02f, 1.8f), "KazaIsareti", new Color(0.85f, 0.35f, 0.2f));
            Object.DestroyImmediate(mark.GetComponent<Collider>());
        }

        internal static GameObject BuildPlayer(string name, string role, Color color, Vector3 pos, int hp, float walk, float crouch, float carry, int capacity, List<AbilityDef> abilities)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            var col = go.AddComponent<CapsuleCollider>(); col.height = 1.8f; col.radius = 0.35f; col.center = new Vector3(0f, 0.9f, 0f);
            var agent = go.AddComponent<NavMeshAgent>();
            agent.radius = 0.35f; agent.height = 1.8f; agent.enabled = false;
            var preset = name == "Haldun" ? Mannequin.Preset.Haldun : name == "Leyla" ? Mannequin.Preset.Leyla : name == "Hilmi" ? Mannequin.Preset.Hilmi : name == "Selim" ? Mannequin.Preset.Selim : Mannequin.Preset.Man;
            var model = Body(go.transform, "Govde", color, preset);
            var u = go.AddComponent<PlayerUnit>();
            u.displayName = name; u.role = role; u.color = color; u.model = model; u.maxHealth = hp;
            u.walkSpeed = walk; u.crouchSpeed = crouch; u.carrySpeed = carry; u.carryCapacity = capacity; u.runSpeed = walk * 1.7f;
            u.abilities = abilities;
            u.climber = name == "Leyla"; // sarmaşık ve cumbalara sadece Leyla tırmanır
            SetLayerRecursive(go, IgnoreRaycast);
            return go;
        }

        internal static Enemy BuildEnemy(Transform parent, string id, bool elite, Trait trait, RoutePoint[] route) => BuildEnemy(parent, id, elite, trait, false, route);

        internal static Enemy BuildEnemy(Transform parent, string id, bool elite, Trait trait, bool stationary, RoutePoint[] route)
        {
            var go = new GameObject(elite ? "Subay_" + id : "Muhafiz_" + id);
            go.transform.SetParent(parent);
            go.transform.position = route[0].position;
            go.transform.rotation = Quaternion.Euler(0f, route[0].lookYaw, 0f);
            var col = go.AddComponent<CapsuleCollider>(); col.height = 1.8f; col.radius = 0.35f; col.center = new Vector3(0f, 0.9f, 0f);
            var agent = go.AddComponent<NavMeshAgent>();
            agent.radius = 0.35f; agent.height = 1.8f; agent.enabled = false;
            var model = Body(go.transform, "Govde", elite ? new Color(0.16f, 0.16f, 0.2f) : new Color(0.42f, 0.47f, 0.36f), elite ? Mannequin.Preset.Officer : Mannequin.Preset.Guard);
            var e = go.AddComponent<Enemy>();
            e.id = id; e.elite = elite; e.trait = trait; e.stationary = stationary; e.model = model;
            e.route = new List<RoutePoint>(route);
            var cone = go.AddComponent<VisionCone>();
            cone.enemy = e;
            SetLayerRecursive(go, IgnoreRaycast);
            return e;
        }

        /// <summary>Fenerli devriye: elinde fener taşır, önündeki halkayı aydınlatır.</summary>
        internal static void GiveLantern(Enemy e)
        {
            var hand = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(hand.GetComponent<Collider>());
            hand.name = "El_Feneri"; hand.transform.SetParent(e.transform, false);
            hand.transform.localPosition = new Vector3(0.35f, 1.0f, 0.35f); hand.transform.localScale = new Vector3(0.18f, 0.25f, 0.18f);
            hand.GetComponent<Renderer>().sharedMaterial = Mat("FenerCam", new Color(1f, 0.82f, 0.45f));
            hand.layer = IgnoreRaycast;
            var l = new GameObject("Fener_Isigi").AddComponent<Light>();
            l.transform.SetParent(e.transform, false); l.transform.localPosition = new Vector3(0f, 1.6f, 2f);
            l.type = LightType.Point; l.range = 6.5f; l.intensity = 2f; l.color = new Color(1f, 0.76f, 0.42f); l.shadows = LightShadows.None;
            e.lantern = l; e.lanternRadius = 4f;
        }

        /// <summary>
        /// Karakter gövdesi: v1.1'den itibaren eklemli insan mankeni (Mannequin). Manken oyun başında kendini kurar ve
        /// kodla sürülen animasyonla oynar. Ayak tabanı kökte (y = 0).
        /// </summary>
        internal static Transform Body(Transform parent, string name, Color color, Mannequin.Preset preset = Mannequin.Preset.Man)
        {
            var body = new GameObject(name);
            body.transform.SetParent(parent, false);
            body.transform.localPosition = Vector3.zero;
            body.layer = parent.gameObject.layer;
            var m = body.AddComponent<Mannequin>();
            m.preset = preset;
            m.clothes = color;
            m.clothes2 = new Color(color.r * 0.45f, color.g * 0.45f, color.b * 0.45f);
            switch (preset)
            {
                case Mannequin.Preset.Haldun: m.height = 1.86f; m.bulk = 1.18f; m.clothes2 = new Color(0.28f, 0.22f, 0.17f); break;
                case Mannequin.Preset.Leyla: m.height = 1.68f; m.bulk = 0.85f; m.clothes2 = new Color(0.22f, 0.13f, 0.28f); break;
                case Mannequin.Preset.Hilmi: m.height = 1.72f; m.bulk = 0.95f; m.clothes2 = new Color(0.2f, 0.24f, 0.25f); break;
                case Mannequin.Preset.Selim: m.height = 1.62f; m.bulk = 0.86f; m.clothes2 = new Color(0.3f, 0.26f, 0.2f); break;
                case Mannequin.Preset.Guard: m.height = 1.78f; m.bulk = 1f; m.clothes2 = new Color(0.3f, 0.33f, 0.26f); break;
                case Mannequin.Preset.Officer: m.height = 1.82f; m.bulk = 1.02f; m.clothes2 = new Color(0.1f, 0.1f, 0.12f); break;
            }
            return body.transform;
        }

        internal static GameObject Box(Transform parent, string name, Vector3 center, Vector3 size, string matKey, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.position = center;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = Mat(matKey, color);
            go.isStatic = true;
            return go;
        }

        internal static void Crate(Transform parent, string name, Vector3 groundPos, float height, float width = 1.2f)
        {
            var go = Box(parent, name, new Vector3(groundPos.x, height / 2f, groundPos.z), new Vector3(width, height, width), height > 2f ? "SandikYigini" : "Sandik",
                         height > 2f ? new Color(0.45f, 0.33f, 0.22f) : new Color(0.58f, 0.42f, 0.26f));
            go.isStatic = true;
            // kaplamasız ama okunur: kapak ve demir kuşaklar
            Color band = new Color(0.22f, 0.17f, 0.12f);
            for (float yy = 0.25f; yy < height; yy += height > 2f ? 1.1f : 0.8f)
            {
                var b = Box(parent, name + "_Kusak", new Vector3(groundPos.x, yy, groundPos.z), new Vector3(width + 0.04f, 0.08f, width + 0.04f), "SandikKusak", band);
                Object.DestroyImmediate(b.GetComponent<Collider>());
            }
            var lid = Box(parent, name + "_Kapak", new Vector3(groundPos.x, height + 0.03f, groundPos.z), new Vector3(width * 0.92f, 0.06f, width * 0.92f), "SandikKusak", band);
            Object.DestroyImmediate(lid.GetComponent<Collider>());
        }

        internal static void Sacks(Transform parent, string name, Vector3 groundPos)
        {
            var spot = Hiding(parent, name, new Vector3(groundPos.x, 0.5f, groundPos.z), new Vector3(2.4f, 1f, 2.4f), HidingKind.Concealment, "Çuval yığını");
            var rnd = new System.Random(name.Length * 31 + (int)groundPos.x);
            for (int i = 0; i < 5; i++)
            {
                var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.DestroyImmediate(s.GetComponent<Collider>());
                s.name = "Cuval";
                s.transform.SetParent(spot.transform, false);
                float x = (float)(rnd.NextDouble() - 0.5) * 1.6f, z = (float)(rnd.NextDouble() - 0.5) * 1.6f;
                s.transform.localPosition = new Vector3(x / 2.4f, 0.1f, z / 2.4f);
                s.transform.localScale = new Vector3(0.45f, 0.75f, 0.45f);
                s.GetComponent<Renderer>().sharedMaterial = Mat("Cuval", new Color(0.62f, 0.55f, 0.4f));
            }
        }

        internal static GameObject Hiding(Transform parent, string name, Vector3 center, Vector3 size, HidingKind kind, string label)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = center;
            go.transform.localScale = size;
            go.layer = IgnoreRaycast;
            var bc = go.AddComponent<BoxCollider>(); bc.isTrigger = true;
            var hs = go.AddComponent<HidingSpot>(); hs.kind = kind; hs.label = label;
            return go;
        }

        /// <summary>Merdiven ya da sarmaşık: alt uçta "çık", üst uçta "in" etkileşimi.</summary>
        internal static void BuildLadder(Transform world, string name, Vector3 foot, float height, Vector3 bottomPoint, Vector3 topPoint, bool vine)
        {
            var root = new GameObject(name).transform; root.SetParent(world); root.position = foot;
            var vis = Box(root, name + "_Gorsel", foot + new Vector3(0f, height * 0.5f, 0f), new Vector3(vine ? 1.2f : 0.7f, height, 0.12f),
                          vine ? "Sarmasik" : "Ahsap", vine ? new Color(0.22f, 0.4f, 0.18f) : new Color(0.4f, 0.29f, 0.18f));
            Object.DestroyImmediate(vis.GetComponent<Collider>());
            if (Mathf.Abs(bottomPoint.x - topPoint.x) > Mathf.Abs(bottomPoint.z - topPoint.z)) vis.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            var bottom = new GameObject("Alt").transform; bottom.SetParent(root); bottom.position = bottomPoint;
            var top = new GameObject("Ust").transform; top.SetParent(root); top.position = topPoint;
            var up = bottom.gameObject.AddComponent<Climbable>();
            up.id = name + "_cik"; up.label = vine ? "Sarmaşığa tırman (Leyla)" : "Merdivenden çık"; up.useTime = vine ? 1.6f : 1.2f;
            up.destination = top; up.climbersOnly = vine; up.interactPoint = bottom;
            var down = top.gameObject.AddComponent<Climbable>();
            down.id = name + "_in"; down.label = vine ? "Sarmaşıktan in" : "Merdivenden in"; down.useTime = vine ? 1.4f : 1f;
            down.destination = bottom; down.climbersOnly = vine; down.interactPoint = top;
        }

        internal static void BuildSupply(Transform world, string name, string id, Vector3 pos, AbilityKind kind, int amount, Color color)
        {
            var box = Box(world, name, pos + new Vector3(0f, 0.3f, 0f), new Vector3(0.8f, 0.6f, 0.55f), "Ikmal_" + id, color);
            Object.DestroyImmediate(box.GetComponent<Collider>());
            box.isStatic = false;
            var sc = box.AddComponent<SupplyCrate>();
            sc.id = id; sc.kind = kind; sc.amount = amount; sc.useTime = 0.8f;
            sc.label = kind == AbilityKind.Rifle ? "Mermi sandığı (Hilmi)" : "Sıhhiye çantası (Hilmi)";
            var ip = new GameObject("AlmaNoktasi").transform; ip.SetParent(box.transform, true); ip.position = pos + new Vector3(0f, 0f, 0.9f);
            sc.interactPoint = ip;
        }

        /// <summary>Hanın kuzey kapısı kışla: çan çalarsa buradan 3 asker takviye çıkar.</summary>
        internal static void BuildBarracks(Transform world)
        {
            var door = Box(world, "Kisla_Kapisi", new Vector3(23f, 1.3f, -7.95f), new Vector3(1.8f, 2.6f, 0.12f), "Kapi", new Color(0.25f, 0.16f, 0.1f));
            Object.DestroyImmediate(door.GetComponent<Collider>());
            var rp = new GameObject("Takviye_Noktasi");
            rp.transform.SetParent(world);
            rp.transform.position = new Vector3(23f, 0f, -6.6f);
            var r = rp.AddComponent<ReinforcementPoint>();
            r.count = 3; r.label = "Kışla";
        }

        /// <summary>
        /// Karakter imzalarının haritadaki karşılıkları: kıyafet sepeti (Leyla), devrilebilir yığın (Haldun),
        /// telgraf kutusu (Hilmi), Fransızca gizli not (Leyla).
        /// </summary>
        internal static void BuildSignatureProps(Transform world)
        {
            // Kıyafet sepeti: başlangıç noktasının yanında
            var basket = Box(world, "Kiyafet_Sepeti", new Vector3(-25.8f, 0.35f, 4.6f), new Vector3(0.9f, 0.7f, 0.7f), "Sepet", new Color(0.62f, 0.5f, 0.32f));
            Object.DestroyImmediate(basket.GetComponent<Collider>()); basket.isStatic = false;
            var dc = basket.AddComponent<DisguiseCrate>(); dc.id = "kiyafet_sepeti"; dc.label = "Kıyafet sepeti (Leyla: kılık)"; dc.useTime = 1.2f;
            var dip = new GameObject("GiyinmeNoktasi").transform; dip.SetParent(basket.transform, true); dip.position = new Vector3(-25.8f, 0f, 5.5f); dc.interactPoint = dip;

            // Devrilebilir yığın: rıhtım devriyesinin (m1, z = 14) şeridine kuzeye devrilir
            var stackRoot = new GameObject("Devrilir_Yigin").transform; stackRoot.SetParent(world); stackRoot.position = new Vector3(-6f, 0f, 11.4f);
            var stack = Box(stackRoot, "Yigin", new Vector3(-6f, 1.2f, 11.4f), new Vector3(1.6f, 2.4f, 1.6f), "SandikYigini", new Color(0.45f, 0.33f, 0.22f));
            Object.DestroyImmediate(stack.GetComponent<Collider>()); stack.isStatic = false;
            var ts = stackRoot.gameObject.AddComponent<TopplingStack>();
            ts.id = "devrilir_yigin"; ts.label = "Yığını devir (Haldun · kaza)"; ts.useTime = 1f; ts.stack = stack.transform;
            ts.fallDirection = Vector3.forward; ts.fallLength = 3.6f; ts.laneWidth = 1.8f;
            var tip = new GameObject("ItmeNoktasi").transform; tip.SetParent(stackRoot); tip.position = new Vector3(-6f, 0f, 10.2f); ts.interactPoint = tip;

            // Telgraf kutusu: hanın batı duvarında, kışlanın arkasında
            var tel = Box(world, "Telgraf_Kutusu", new Vector3(17.75f, 1.4f, -16f), new Vector3(0.3f, 0.7f, 0.5f), "Kol", new Color(0.3f, 0.3f, 0.34f));
            Object.DestroyImmediate(tel.GetComponent<Collider>()); tel.isStatic = false;
            var tb = tel.AddComponent<TelegraphBox>(); tb.id = "telgraf_kutusu"; tb.label = "Telgraf hattını kes (Hilmi)"; tb.useTime = 2f;
            var tlp = new GameObject("KesmeNoktasi").transform; tlp.SetParent(tel.transform, true); tlp.position = new Vector3(17f, 0f, -16f); tb.interactPoint = tlp;
            var wire = tel.AddComponent<LineRenderer>();
            wire.positionCount = 2; wire.widthMultiplier = 0.03f; wire.useWorldSpace = true;
            wire.sharedMaterial = Mat("Halat", new Color(0.8f, 0.75f, 0.6f));
            wire.SetPosition(0, new Vector3(17.75f, 1.75f, -16f)); wire.SetPosition(1, new Vector3(17.75f, 5f, -16f));

            // Gizli not: rıhtım ortasındaki alçak sandığın üstünde (Leyla okur)
            var note = Box(world, "Gizli_Not", new Vector3(13f, 1.13f, 0f), new Vector3(0.35f, 0.04f, 0.45f), "Belge", new Color(0.95f, 0.9f, 0.75f));
            Object.DestroyImmediate(note.GetComponent<Collider>()); note.isStatic = false;
            var sn = note.AddComponent<SecretNote>(); sn.id = "gizli_not"; sn.label = "Fransızca not (Leyla okur)"; sn.useTime = 1.5f;
            var np = new GameObject("OkumaNoktasi").transform; np.SetParent(note.transform, true); np.position = new Vector3(13f, 0f, -1f); sn.interactPoint = np;
        }

        internal static void BuildBarrels(Transform world)
        {
            // Orta devriyenin (m5, z = 4) şeridine doğru yuvarlanır. Takoz kuzey tarafta.
            var root = new GameObject("Varil_Yigini").transform; root.SetParent(world);
            Vector3 c = new Vector3(-2f, 0f, 9.4f);
            root.position = c;
            Vector3[] offs = { new Vector3(-0.6f, 0.42f, 0f), new Vector3(0.6f, 0.42f, 0f), new Vector3(0f, 1.15f, 0f) };
            var list = new List<Transform>();
            for (int i = 0; i < offs.Length; i++)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.DestroyImmediate(b.GetComponent<Collider>());
                b.name = "Varil_" + i; b.transform.SetParent(root);
                b.transform.position = c + offs[i];
                b.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
                b.transform.localScale = new Vector3(0.8f, 0.5f, 0.8f);
                b.GetComponent<Renderer>().sharedMaterial = Mat("Varil", new Color(0.35f, 0.22f, 0.12f));
                for (int hh = -1; hh <= 1; hh += 2)
                {
                    var hoop = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    Object.DestroyImmediate(hoop.GetComponent<Collider>());
                    hoop.name = "Cember"; hoop.transform.SetParent(b.transform, false);
                    hoop.transform.localPosition = new Vector3(0f, hh * 0.6f, 0f); hoop.transform.localScale = new Vector3(1.05f, 0.06f, 1.05f);
                    hoop.GetComponent<Renderer>().sharedMaterial = Mat("SandikKusak", new Color(0.22f, 0.17f, 0.12f));
                }
                list.Add(b.transform);
            }
            var wedge = Box(root, "Takoz", c + new Vector3(0f, 0.12f, -0.55f), new Vector3(1.6f, 0.24f, 0.25f), "Ahsap", new Color(0.3f, 0.21f, 0.14f));
            Object.DestroyImmediate(wedge.GetComponent<Collider>());
            var rb = root.gameObject.AddComponent<RollingBarrels>();
            rb.id = "varil_yigini"; rb.label = "Varil takozunu çek (kaza)"; rb.useTime = 0.8f;
            rb.barrels = list.ToArray(); rb.rollDirection = Vector3.back; rb.rollLength = 9f; rb.rollTime = 1.4f; rb.laneWidth = 2f;
            var ip = new GameObject("TakozNoktasi").transform; ip.SetParent(root); ip.position = c + new Vector3(0f, 0f, 1.3f);
            rb.interactPoint = ip;
            // yuvarlanma yolu işareti
            var mark = Box(root, "Varil_Yolu", c + new Vector3(0f, 0.012f, -4.5f), new Vector3(2f, 0.02f, 9f), "KazaIsareti", new Color(0.85f, 0.35f, 0.2f));
            Object.DestroyImmediate(mark.GetComponent<Collider>());
            mark.GetComponent<Renderer>().enabled = false; // gri kutuda kapalı; istenirse açılır
        }

        internal static void BuildTrapPlank(Transform world)
        {
            var root = new GameObject("Iskele_Tuzagi").transform; root.SetParent(world);
            Vector3 c = new Vector3(6.4f, 0f, 25.5f);
            root.position = c;
            var plank = Box(root, "Gevsek_Tahta", c + new Vector3(0f, 0.03f, 0f), new Vector3(1.6f, 0.06f, 0.55f), "Tahta", new Color(0.5f, 0.38f, 0.24f));
            Object.DestroyImmediate(plank.GetComponent<Collider>());
            plank.isStatic = false;
            var tp = root.gameObject.AddComponent<TrapPlank>();
            tp.id = "iskele_tuzagi"; tp.label = "İskele tahtasını gevşet (tuzak)"; tp.useTime = 2f;
            tp.plank = plank.transform; tp.triggerRadius = 0.8f;
            var ip = new GameObject("GevsetmeNoktasi").transform; ip.SetParent(root); ip.position = c + new Vector3(1.2f, 0f, 0f);
            tp.interactPoint = ip;
        }

        internal static void BuildBell(Transform world)
        {
            var root = new GameObject("Alarm_Cani").transform; root.SetParent(world);
            Vector3 c = new Vector3(2.2f, 0f, -11.5f);
            root.position = c;
            Color wood = new Color(0.3f, 0.21f, 0.14f);
            Box(root, "Can_Direk_Bati", c + new Vector3(-0.75f, 1.6f, 0f), new Vector3(0.22f, 3.2f, 0.22f), "Ahsap", wood);
            Box(root, "Can_Direk_Dogu", c + new Vector3(0.75f, 1.6f, 0f), new Vector3(0.22f, 3.2f, 0.22f), "Ahsap", wood);
            var bar = Box(root, "Can_Kiris", c + new Vector3(0f, 3.25f, 0f), new Vector3(1.9f, 0.22f, 0.28f), "Ahsap", wood);
            Object.DestroyImmediate(bar.GetComponent<Collider>());
            var pivot = new GameObject("Can_Mafsal").transform; pivot.SetParent(root); pivot.position = c + new Vector3(0f, 3.1f, 0f);
            var bell = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(bell.GetComponent<Collider>());
            bell.name = "Can"; bell.transform.SetParent(pivot, false);
            bell.transform.localPosition = new Vector3(0f, -0.45f, 0f); bell.transform.localScale = new Vector3(0.7f, 0.8f, 0.7f);
            bell.GetComponent<Renderer>().sharedMaterial = Mat("Bronz", new Color(0.72f, 0.5f, 0.2f));
            var ropeGo = new GameObject("Can_Ipi"); ropeGo.transform.SetParent(root);
            var rope = ropeGo.AddComponent<LineRenderer>();
            rope.positionCount = 2; rope.widthMultiplier = 0.05f; rope.useWorldSpace = true;
            rope.sharedMaterial = Mat("Halat", new Color(0.8f, 0.75f, 0.6f));
            rope.SetPosition(0, c + new Vector3(0f, 2.5f, 0f)); rope.SetPosition(1, c + new Vector3(0f, 0.9f, 0.6f));
            var ab = root.gameObject.AddComponent<AlarmBell>();
            ab.id = "alarm_cani"; ab.label = "Çanın ipini kes (sabotaj)"; ab.useTime = 1.5f;
            ab.bellVisual = pivot; ab.rope = rope;
            var ip = new GameObject("CanNoktasi").transform; ip.SetParent(root); ip.position = c + new Vector3(0f, 0f, 1.1f);
            ab.interactPoint = ip;
        }

        internal static void Lamp(Transform parent, string name, string id, Vector3 groundPos, Vector3 useOffset)
        {
            var root = new GameObject(name).transform; root.SetParent(parent); root.position = groundPos;
            var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            post.name = "Direk"; post.transform.SetParent(root, false);
            post.transform.localScale = new Vector3(0.15f, 1.6f, 0.15f); post.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            post.GetComponent<Renderer>().sharedMaterial = Mat("Direk", new Color(0.12f, 0.12f, 0.14f));
            var head = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(head.GetComponent<Collider>());
            head.name = "Fener"; head.transform.SetParent(root, false);
            head.transform.localScale = new Vector3(0.35f, 0.45f, 0.35f); head.transform.localPosition = new Vector3(0f, 3.3f, 0f);
            head.GetComponent<Renderer>().sharedMaterial = Mat("FenerCam", new Color(1f, 0.82f, 0.45f));
            // kaide, şapka ve dört köşe çerçeve (kaplamasız sokak feneri)
            Color iron = new Color(0.12f, 0.12f, 0.14f);
            var baseB = Box(root, "Kaide", groundPos + new Vector3(0f, 0.2f, 0f), new Vector3(0.38f, 0.4f, 0.38f), "Direk", iron); Object.DestroyImmediate(baseB.GetComponent<Collider>());
            var cap = Box(root, "Sapka", groundPos + new Vector3(0f, 3.6f, 0f), new Vector3(0.5f, 0.1f, 0.5f), "Direk", iron); Object.DestroyImmediate(cap.GetComponent<Collider>());
            var cap2 = Box(root, "Sapka2", groundPos + new Vector3(0f, 3.7f, 0f), new Vector3(0.22f, 0.12f, 0.22f), "Direk", iron); Object.DestroyImmediate(cap2.GetComponent<Collider>());
            for (int fx = -1; fx <= 1; fx += 2) for (int fz = -1; fz <= 1; fz += 2)
            {
                var fr = Box(root, "Cerceve", groundPos + new Vector3(fx * 0.18f, 3.3f, fz * 0.18f), new Vector3(0.03f, 0.5f, 0.03f), "Direk", iron);
                Object.DestroyImmediate(fr.GetComponent<Collider>());
            }
            var l = new GameObject("Isik").AddComponent<Light>();
            l.transform.SetParent(root, false); l.transform.localPosition = new Vector3(0f, 3.2f, 0f);
            l.type = LightType.Point; l.range = 9f; l.intensity = 2.5f; l.color = new Color(1f, 0.74f, 0.4f);
            l.shadows = LightShadows.None;
            var lamp = root.gameObject.AddComponent<Lamp>();
            lamp.id = id; lamp.label = "Feneri söndür"; lamp.useTime = 0.8f;
            lamp.lightSource = l; lamp.glass = head.GetComponent<Renderer>(); lamp.radius = 4.5f;
            var ip = new GameObject("SondurmeNoktasi").transform; ip.SetParent(root); ip.position = groundPos + useOffset;
            lamp.interactPoint = ip;
        }

        // ================= Yardımcılar =================

        internal static RoutePoint RP(float x, float z, float wait, float yaw) => new RoutePoint { position = new Vector3(x, 0f, z), wait = wait, lookYaw = yaw };

        internal static Material Mat(string key, Color color)
        {
            Material m;
            if (mats.TryGetValue(key, out m) && m != null) return m;     // silinmiş varlık önbellekte kalmasın
            string path = Root + "/Materials/" + key + ".mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                EnsureFolder(Root, "Materials");                            // klasör yoksa CreateAsset başarısız olur
                Shader s = Shader.Find("Universal Render Pipeline/Lit");
                if (s == null) s = Shader.Find("Standard");
                m = new Material(s);
                AssetDatabase.CreateAsset(m, path);
            }
            m.color = color;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.15f);
            if (key == "FenerCam" || key == "Belge")
            {
                m.EnableKeyword("_EMISSION");
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", color * 2f);
            }
            EditorUtility.SetDirty(m);
            mats[key] = m;
            return m;
        }

        internal static string ColorKey(Color c) => ((int)(c.r * 255)).ToString("X2") + ((int)(c.g * 255)).ToString("X2") + ((int)(c.b * 255)).ToString("X2");

        internal static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform t in go.transform) SetLayerRecursive(t.gameObject, layer);
        }

        internal static void EnsureFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder("Assets/_IstanbulGolgeleri")) AssetDatabase.CreateFolder("Assets", "_IstanbulGolgeleri");
            if (!AssetDatabase.IsValidFolder(parent + "/" + child)) AssetDatabase.CreateFolder(parent, child);
        }

        internal static void AddToBuildSettings(string path)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var s in list) if (s.path == path) return;
            list.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
            SortBuildSettings();
        }

        /// <summary>v1.6: derleme sırası: ana menü ilk sahne (oyun oradan açılır), sonra bölümler hikâye sırasıyla.</summary>
        internal static void SortBuildSettings()
        {
            string[] order = { "AnaMenu", "Prolog_Rihtim", "Ch1_Galata", "Siginak", "RihtimTesti" };
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            list.Sort((a, b) =>
            {
                int ia = System.Array.IndexOf(order, System.IO.Path.GetFileNameWithoutExtension(a.path)), ib = System.Array.IndexOf(order, System.IO.Path.GetFileNameWithoutExtension(b.path));
                if (ia < 0) ia = 99; if (ib < 0) ib = 99;
                return ia.CompareTo(ib);
            });
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
