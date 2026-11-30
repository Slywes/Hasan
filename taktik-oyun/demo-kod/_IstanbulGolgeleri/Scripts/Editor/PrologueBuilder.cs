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
    /// "İstanbul Gölgeleri → Prolog Gri Kutusunu Kur" menüsü (v0.7).
    /// Galata rıhtımı boyunca doğudan batıya uzanan 9 öğretici bölüm, açılış sinematiği için 4 küçük set
    /// (saatçi dükkânı, Pera büro önü, Tünel durağı, çatılar), Haldun, yapay zekâ Selim, Çavuş Hasan, 8 muhafız.
    /// Bölüm düzeni: docs/13-ogretici-tasarimi.md §3.
    /// </summary>
    public static class PrologueBuilder
    {
        const string ScenePath = T.Root + "/Scenes/Prolog_Rihtim.unity";
        static readonly Vector3 HaldunStart = new Vector3(-41f, 0f, 3f);

        [MenuItem("İstanbul Gölgeleri/Prolog Gri Kutusunu Kur (v0.7)", priority = 2)]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            T.EnsureFolder(T.Root, "Scenes");
            T.EnsureFolder(T.Root, "Materials");
            T.mats.Clear();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---------------- Işık: yağmurlu gece, şafağa yarım saat ----------------
            var sun = new GameObject("Ay Isigi").AddComponent<Light>();
            sun.type = LightType.Directional; sun.color = new Color(0.55f, 0.62f, 0.9f); sun.intensity = 0.4f;
            sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.2f, 0.23f, 0.33f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = new Color(0.09f, 0.11f, 0.18f); RenderSettings.fogDensity = 0.01f;

            Transform world = new GameObject("Dunya").transform;
            Color dock = new Color(0.4f, 0.31f, 0.22f), wall = new Color(0.62f, 0.55f, 0.46f), wall2 = new Color(0.55f, 0.47f, 0.4f);

            // ---------------- Zemin, su, sınırlar ----------------
            T.Box(world, "Rihtim_Zemin", new Vector3(0f, -0.5f, -1f), new Vector3(96f, 1f, 18f), "Zemin", dock);
            var water = T.Box(world, "Deniz", new Vector3(0f, -1.3f, 40f), new Vector3(200f, 0.2f, 64f), "Su", new Color(0.07f, 0.15f, 0.25f));
            Object.DestroyImmediate(water.GetComponent<Collider>());
            T.Hiding(world, "SuKenari", new Vector3(0f, 0.5f, 7.4f), new Vector3(96f, 1f, 1.2f), HidingKind.Water, "Su kenarı");
            T.Box(world, "Sinir_Bati", new Vector3(-47.7f, 2f, -1f), new Vector3(0.6f, 4f, 18f), "Duvar", wall);
            T.Box(world, "Sinir_Dogu", new Vector3(47.7f, 2f, -3.5f), new Vector3(0.6f, 4f, 13f), "Duvar", wall);
            // güney: kesintisiz depo sırası (z -10..-4), aralarda yükseklik farkı
            float[] xs = { -48f, -36f, -20f, -8f, 8f, 20f, 32f, 48f };
            for (int i = 0; i < xs.Length - 1; i++)
            {
                float cx = (xs[i] + xs[i + 1]) * 0.5f, w = xs[i + 1] - xs[i], h = 4.5f + (i % 3) * 0.8f;
                GreyboxKit.Building(world, "Depo_Sirasi_" + i, new Vector3(cx, 0f, -7f), new Vector3(w, h, 6f), i % 2 == 0 ? wall : wall2, 1, true, i % 2 == 1);
            }

            // ---------------- Bölüm 1: Kâhya kulübesi ----------------
            T.Box(world, "Kahya_Kulubesi", new Vector3(-42f, 1.5f, -1.5f), new Vector3(4f, 3f, 4f), "Ahsap", new Color(0.36f, 0.26f, 0.18f));
            Figure(world, "Cavus_Hasan", new Vector3(-39.3f, 0f, 0.6f), new Color(0.55f, 0.5f, 0.38f), 300f, Mannequin.Preset.Civilian);
            foreach (float z in new[] { -3f, -1.6f, 2.6f, 4f }) T.Crate(world, "Sandik_Sirasi", new Vector3(-34f, 0f, z), 1.1f);
            T.Lamp(world, "Fener_Kulube", "fener_k", new Vector3(-38.5f, 0f, -3.4f), new Vector3(0.9f, 0f, 0.6f));

            // ---------------- Bölüm 2: Fenerli bekçi ----------------
            T.Lamp(world, "Fener_Bekci", "fener_b", new Vector3(-27.8f, 0f, -3.6f), new Vector3(-0.9f, 0f, 0.6f));
            foreach (float x in new[] { -30f, -28.8f, -23.2f, -22f }) T.Crate(world, "Siper", new Vector3(x, 0f, 3f), 1.1f);

            // ---------------- Bölüm 3: Kayıt köşesi ----------------
            T.Crate(world, "Yigin_Kose", new Vector3(-16.5f, 0f, -2.6f), 2.4f, 1.6f);

            // ---------------- Bölüm 4: Geçit ----------------
            T.Box(world, "Gecit_Guney", new Vector3(-6f, 2f, -1.75f), new Vector3(1f, 4f, 4.5f), "Duvar2", wall2);
            T.Box(world, "Gecit_Kuzey", new Vector3(-6f, 2f, 5.25f), new Vector3(1f, 4f, 5.5f), "Duvar2", wall2);
            T.Sacks(world, "Cuval_Gecit", new Vector3(-11f, 0f, -2.6f));
            T.Crate(world, "Siper_Gecit", new Vector3(-12f, 0f, 4.2f), 1.1f);

            // ---------------- Bölüm 5-6: Sigara içen asker, saklama ----------------
            T.Sacks(world, "Cuval_Saklama", new Vector3(6f, 0f, -2.6f));
            T.Crate(world, "Siper_5", new Vector3(-1f, 0f, 4.5f), 1.1f);

            // ---------------- Bölüm 7: Vinç ----------------
            BuildCrane(world, new Vector3(12f, 6.2f, 1f), new Vector3(14.6f, 0.6f, -3.2f), new Vector3(14f, 0f, -2.3f));
            T.Sacks(world, "Cuval_Vinc", new Vector3(16f, 0f, -2.8f));
            T.Crate(world, "Yigin_Vinc", new Vector3(9f, 0f, 4.6f), 2.4f, 1.6f);

            // ---------------- Bölüm 8: Birbirini gören ikili ----------------
            T.Crate(world, "Yigin_Ikili", new Vector3(23f, 0f, 1f), 2.4f, 1.6f);
            T.Crate(world, "Siper_Ikili", new Vector3(22.5f, 0f, -3.1f), 1.1f);

            // ---------------- Bölüm 9: Son sandık ----------------
            T.Lamp(world, "Fener_Kayik", "fener_s", new Vector3(40.5f, 0f, -3.4f), new Vector3(0.9f, 0f, 0.6f));
            T.Sacks(world, "Cuval_Son_1", new Vector3(35.5f, 0f, 5.4f));
            T.Sacks(world, "Cuval_Son_2", new Vector3(45f, 0f, -2.6f));
            BuildBarrels(world, new Vector3(37f, 0f, -3.2f));
            var boat = T.Box(world, "Yorgo_nun_Kayigi", new Vector3(45.5f, -0.7f, 10.5f), new Vector3(2.6f, 1f, 6f), "Ahsap", new Color(0.33f, 0.22f, 0.14f));
            Object.DestroyImmediate(boat.GetComponent<Collider>());
            var exitMark = T.Box(world, "Kayik_Iskelesi", new Vector3(45.6f, 0.02f, 6.2f), new Vector3(3f, 0.04f, 3f), "Cikis", new Color(0.35f, 0.75f, 0.4f));
            Object.DestroyImmediate(exitMark.GetComponent<Collider>());

            // ---------------- Açılış sinematiği setleri (haritanın çok uzağında) ----------------
            var sets = new GameObject("Sinematik_Setleri").transform;
            Transform hilmiA, selimA, selimRoof;
            BuildSets(sets, out hilmiA, out selimA, out selimRoof);

            // ---------------- Yönetici, karakterler ----------------
            var gmGo = new GameObject("GameManager");
            var gm = gmGo.AddComponent<GameManager>();
            gm.navBoundsCenter = new Vector3(0f, 2f, -1f);
            gm.navBoundsSize = new Vector3(100f, 14f, 22f);
            gm.objectiveText = TutorialDirector.Objectives[1];
            gm.rollCallInterval = 99999f; // prologda yoklama yok
            gm.victoryTitle = "Prolog Tamamlandı";
            gm.victoryBody = "R: baştan başla";

            var haldunGo = T.BuildPlayer("Haldun", "Hamal kâhyası · Eski yüzbaşı", new Color(0.88f, 0.48f, 0.22f), HaldunStart, 4, 3.5f, 2.0f, 2.8f, 2, new List<AbilityDef>
            {
                new AbilityDef { name = "Kanca", kind = AbilityKind.MeleeLethal, useTime = 0.7f, noise = 2f, range = 1.25f, worksOnElite = true, description = "Yakın dövüş öldürme. Arkadan hızlı ve sessiz." },
                new AbilityDef { name = "Kapış", kind = AbilityKind.MeleeKnockout, useTime = 1.3f, noise = 1.5f, range = 1.25f, description = "Boğarak bayıltır. 45 sn sonra ayılır (seni görmediyse sessizce yerine döner)." },
                new AbilityDef { name = "Nara", kind = AbilityKind.Shout, useTime = 0.4f, radius = 9f, cooldown = 6f, description = "Halkadaki muhafızlar sesi araştırmaya gelir." },
            });
            var haldun = haldunGo.GetComponent<PlayerUnit>();

            var selimGo = T.BuildPlayer("Selim", "Gazeteci · Kurye", new Color(0.95f, 0.8f, 0.3f), HaldunStart + new Vector3(-1.5f, 0f, 0.6f), 2, 3.8f, 2.3f, 1.8f, 1, new List<AbilityDef>
            {
                new AbilityDef { name = "Sapan", kind = AbilityKind.Sling, useTime = 0.4f, range = 10f, radius = 5f, noise = 1.5f, cooldown = 6f, worksOnElite = true, description = "Hedefi 5 sn sersemletir: görmez, kımıldamaz." },
            });
            var selim = selimGo.GetComponent<PlayerUnit>();
            selim.aiControlled = true; selim.selectable = false;
            var comp = selimGo.AddComponent<CompanionAI>();
            comp.unit = selim; comp.leader = haldun;

            // ---------------- Muhafızlar ----------------
            var enemies = new GameObject("Muhafizlar").transform;
            T.BuildEnemy(enemies, "g1", false, Trait.Normal, true, new[] { T.RP(-26f, -3.2f, 4f, 0f), T.RP(-26f, -3.2f, 4f, 20f) });          // fenerli bekçi
            T.BuildEnemy(enemies, "g2", false, Trait.Normal, false, new[] { T.RP(-6f, 1.5f, 5f, 270f), T.RP(-6f, 1.5f, 5f, 260f) });         // geçit
            T.BuildEnemy(enemies, "g3", false, Trait.Tembel, true, new[] { T.RP(3f, 1f, 6f, 90f), T.RP(3f, 1f, 6f, 100f) });                 // sigara içen
            T.BuildEnemy(enemies, "g4", false, Trait.Normal, false, new[] { T.RP(19f, 1f, 99999f, 270f), T.RP(1.5f, 1f, 3f, 90f) });         // devriye (6. bölümde yola çıkar)
            T.BuildEnemy(enemies, "g5", false, Trait.Normal, true, new[] { T.RP(27f, -2.4f, 5f, 0f), T.RP(27f, -2.4f, 5f, 0f) });            // ikili A
            T.BuildEnemy(enemies, "g6", false, Trait.Dikkatli, true, new[] { T.RP(27f, 4.6f, 5f, 180f), T.RP(27f, 4.6f, 5f, 180f) });        // ikili B
            var g7 = T.BuildEnemy(enemies, "g7", false, Trait.Normal, false, new[] { T.RP(34f, 1.5f, 2f, 90f), T.RP(42f, 1.5f, 2f, 270f) }); // fenerli devriye
            T.GiveLantern(g7);
            T.BuildEnemy(enemies, "g8", false, Trait.Cesur, true, new[] { T.RP(43.5f, 4.8f, 5f, 250f), T.RP(43.5f, 4.8f, 5f, 235f) });       // kayık nöbetçisi

            // ---------------- Kamera, kontrol, arayüz ----------------
            var camRig = new GameObject("Kamera");
            var camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera"; camGo.transform.SetParent(camRig.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.04f, 0.05f, 0.09f);
            cam.nearClipPlane = 0.3f; cam.farClipPlane = 400f; cam.fieldOfView = 30f;
            camGo.AddComponent<AudioListener>();
            var iso = camRig.AddComponent<IsoCamera>();
            iso.cam = cam; iso.focusTarget = haldun.transform; iso.enabled = false; // sinematik bitince açılır

            var ctrlGo = new GameObject("Oyuncu_Kontrol");
            var ctrl = ctrlGo.AddComponent<PlayerController>(); ctrl.cam = cam; ctrl.isoCamera = iso; ctrl.enabled = false;
            var hud = ctrlGo.AddComponent<HUD>(); hud.controller = ctrl; hud.demoHints = false;

            // ---------------- Senaryo: öğretici, kapanış, açılış ----------------
            var scriptGo = new GameObject("Prolog_Senaryo");
            var closing = scriptGo.AddComponent<ClosingSequence>();
            closing.rig = camRig.transform; closing.iso = iso; closing.hud = hud; closing.controller = ctrl; closing.orbitCenter = new Vector3(0f, 0f, 0f);
            closing.slides = ClosingSlides();

            var dir = scriptGo.AddComponent<TutorialDirector>();
            dir.haldun = haldun; dir.selim = selim; dir.companion = comp; dir.closing = closing; dir.controller = ctrl;
            dir.boatPoint = new Vector3(45.8f, 0f, 6.8f); dir.exitCenter = new Vector3(45.6f, 0f, 6.2f); dir.exitRadius = 2f;

            var intro = scriptGo.AddComponent<IntroSequence>();
            intro.rig = camRig.transform; intro.iso = iso; intro.hud = hud; intro.controller = ctrl; intro.director = dir;
            intro.shots = IntroShots(iso, hilmiA, selimA, selimRoof);
            camRig.transform.position = intro.shots[1].from;

            // ---------------- Kaydet ----------------
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            T.AddToBuildSettings(ScenePath);
            Selection.activeGameObject = haldunGo;
            EditorUtility.DisplayDialog("İstanbul Gölgeleri",
                "Prolog gri kutusu kuruldu (v0.7):\n" + ScenePath + "\n\nPlay'e bas: önce açılış sinematiği \"Üç Yüz\" (Space ile geçilir), sonra 9 öğretici bölüm, en sonda kapanış \"16 Mart\".", "Tamam");
        }

        // ================= Parçalar =================

        static Transform Figure(Transform parent, string name, Vector3 pos, Color color, float yaw, Mannequin.Preset preset = Mannequin.Preset.Man)
        {
            var root = new GameObject(name).transform; root.SetParent(parent); root.position = pos; root.rotation = Quaternion.Euler(0f, yaw, 0f);
            var body = T.Body(root, "Govde", color, preset);
            // sinematik konuşmacı adı: "A_Hilmi" → "Hilmi" (konuşurken jest yapar, diğerleri ona döner)
            body.GetComponent<Mannequin>().actorName = name.Contains("_") ? name.Substring(name.IndexOf('_') + 1) : name;
            return root;
        }

        static void BuildCrane(Transform world, Vector3 cratePos, Vector3 leverPos, Vector3 pullPoint)
        {
            var root = new GameObject("Vinc").transform; root.SetParent(world);
            Color steel = new Color(0.2f, 0.22f, 0.26f);
            T.Box(root, "Vinc_Kule", new Vector3(cratePos.x - 3f, 4f, -3.2f), new Vector3(1f, 8f, 1f), "Celik", steel);
            var boom = T.Box(root, "Vinc_Kol", new Vector3(cratePos.x - 1.5f, 8.2f, (cratePos.z - 3.2f) * 0.5f), new Vector3(0.5f, 0.5f, 6f), "Celik", steel);
            boom.transform.rotation = Quaternion.Euler(0f, 35f, 0f);
            Object.DestroyImmediate(boom.GetComponent<Collider>());
            var ropeTop = new GameObject("Halat_Ucu").transform; ropeTop.SetParent(root); ropeTop.position = new Vector3(cratePos.x, 8f, cratePos.z);
            var crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crate.name = "Asili_Sandik"; crate.transform.SetParent(root);
            crate.transform.localScale = new Vector3(1.6f, 1.2f, 1.6f); crate.transform.position = cratePos;
            crate.GetComponent<Renderer>().sharedMaterial = T.Mat("Sandik", new Color(0.55f, 0.4f, 0.25f));
            crate.GetComponent<Collider>().enabled = false;
            var obs = crate.AddComponent<NavMeshObstacle>(); obs.carving = true; obs.size = Vector3.one; obs.enabled = false;
            var lever = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            lever.name = "Vinc_Kolu"; lever.transform.SetParent(root);
            lever.transform.position = leverPos; lever.transform.localScale = new Vector3(0.2f, 0.6f, 0.2f);
            lever.GetComponent<Renderer>().sharedMaterial = T.Mat("Kol", new Color(0.8f, 0.2f, 0.15f));
            Object.DestroyImmediate(lever.GetComponent<Collider>());
            var rope = lever.AddComponent<LineRenderer>();
            rope.positionCount = 2; rope.widthMultiplier = 0.05f; rope.useWorldSpace = true;
            rope.sharedMaterial = T.Mat("Halat", new Color(0.8f, 0.75f, 0.6f));
            rope.SetPosition(0, ropeTop.position); rope.SetPosition(1, cratePos + Vector3.up * 0.6f);
            var hc = lever.AddComponent<HangingCrate>();
            hc.id = "prolog_vinc"; hc.label = "Vinç kolunu çek (kaza)"; hc.useTime = 0.6f;
            hc.crate = crate.transform; hc.rope = rope; hc.ropeTop = ropeTop;
            var ip = new GameObject("CekmeNoktasi").transform; ip.SetParent(root); ip.position = pullPoint;
            hc.interactPoint = ip;
            var mark = T.Box(root, "Kaza_Isareti", new Vector3(cratePos.x, 0.015f, cratePos.z), new Vector3(1.8f, 0.02f, 1.8f), "KazaIsareti", new Color(0.85f, 0.35f, 0.2f));
            Object.DestroyImmediate(mark.GetComponent<Collider>());
        }

        static void BuildBarrels(Transform world, Vector3 c)
        {
            var root = new GameObject("Varil_Yigini").transform; root.SetParent(world); root.position = c;
            Vector3[] offs = { new Vector3(-0.6f, 0.42f, 0f), new Vector3(0.6f, 0.42f, 0f), new Vector3(0f, 1.15f, 0f) };
            var list = new List<Transform>();
            for (int i = 0; i < offs.Length; i++)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.DestroyImmediate(b.GetComponent<Collider>());
                b.name = "Varil_" + i; b.transform.SetParent(root);
                b.transform.position = c + offs[i]; b.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
                b.transform.localScale = new Vector3(0.8f, 0.5f, 0.8f);
                b.GetComponent<Renderer>().sharedMaterial = T.Mat("Varil", new Color(0.35f, 0.22f, 0.12f));
                for (int hh = -1; hh <= 1; hh += 2)
                {
                    var hoop = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    Object.DestroyImmediate(hoop.GetComponent<Collider>());
                    hoop.name = "Cember"; hoop.transform.SetParent(b.transform, false);
                    hoop.transform.localPosition = new Vector3(0f, hh * 0.6f, 0f); hoop.transform.localScale = new Vector3(1.05f, 0.06f, 1.05f);
                    hoop.GetComponent<Renderer>().sharedMaterial = T.Mat("SandikKusak", new Color(0.22f, 0.17f, 0.12f));
                }
                list.Add(b.transform);
            }
            var rb = root.gameObject.AddComponent<RollingBarrels>();
            rb.id = "prolog_varil"; rb.label = "Varil takozunu çek (kaza)"; rb.useTime = 0.8f;
            rb.barrels = list.ToArray(); rb.rollDirection = Vector3.forward; rb.rollLength = 7f; rb.rollTime = 1.2f; rb.laneWidth = 2f;
            var ip = new GameObject("TakozNoktasi").transform; ip.SetParent(root); ip.position = c + new Vector3(-1.4f, 0f, -0.2f);
            rb.interactPoint = ip;
        }

        /// <summary>Açılış sinematiği için küçük setler: saatçi dükkânı, Pera büro önü, Tünel durağı, çatılar.</summary>
        static void BuildSets(Transform sets, out Transform hilmiA, out Transform selimA, out Transform selimRoof)
        {
            Color floor = new Color(0.3f, 0.25f, 0.2f), stone = new Color(0.6f, 0.56f, 0.5f);
            // A: Kapalıçarşı, saatçi dükkânı (x 200)
            T.Box(sets, "A_Zemin", new Vector3(200f, -0.1f, 0f), new Vector3(8f, 0.2f, 8f), "Ahsap", floor);
            T.Box(sets, "A_Duvar_Arka", new Vector3(200f, 1.6f, 3.9f), new Vector3(8f, 3.2f, 0.2f), "Duvar", stone);
            T.Box(sets, "A_Duvar_Sol", new Vector3(196.1f, 1.6f, 0f), new Vector3(0.2f, 3.2f, 8f), "Duvar", stone);
            T.Box(sets, "A_Duvar_Sag", new Vector3(203.9f, 1.6f, 0f), new Vector3(0.2f, 3.2f, 8f), "Duvar", stone);
            T.Box(sets, "A_Tezgah", new Vector3(200f, 0.45f, 1.4f), new Vector3(2.4f, 0.9f, 0.9f), "Ahsap", new Color(0.36f, 0.26f, 0.18f));
            T.Box(sets, "A_Fotograf", new Vector3(201.2f, 2f, 3.75f), new Vector3(0.6f, 0.8f, 0.05f), "Belge", new Color(0.85f, 0.8f, 0.65f));
            T.Box(sets, "A_Saat", new Vector3(200f, 0.95f, 1.3f), new Vector3(0.18f, 0.06f, 0.18f), "FenerCam", new Color(1f, 0.82f, 0.45f));
            var la = new GameObject("A_Lamba").AddComponent<Light>(); la.transform.SetParent(sets); la.transform.position = new Vector3(200f, 2.2f, 1f);
            la.type = LightType.Point; la.range = 7f; la.intensity = 2.4f; la.color = new Color(1f, 0.75f, 0.45f);
            hilmiA = Figure(sets, "A_Hilmi", new Vector3(200f, 0f, 2.3f), new Color(0.25f, 0.72f, 0.66f), 180f, Mannequin.Preset.Hilmi);
            selimA = Figure(sets, "A_Selim", new Vector3(198.6f, 0f, -0.4f), new Color(0.95f, 0.8f, 0.3f), 40f, Mannequin.Preset.Selim);

            // B: Pera, irtibat bürosu önü (x 230)
            T.Box(sets, "B_Cadde", new Vector3(230f, -0.1f, 0f), new Vector3(16f, 0.2f, 10f), "Zemin", new Color(0.35f, 0.33f, 0.32f));
            T.Box(sets, "B_Bina", new Vector3(230f, 4f, 4f), new Vector3(16f, 8f, 2f), "Duvar2", new Color(0.72f, 0.66f, 0.58f));
            T.Box(sets, "B_Kapi", new Vector3(232f, 1.3f, 2.95f), new Vector3(1.6f, 2.6f, 0.1f), "Kapi", new Color(0.25f, 0.16f, 0.1f));
            T.Box(sets, "B_Merdiven", new Vector3(232f, 0.15f, 2.3f), new Vector3(2.4f, 0.3f, 1.2f), "Duvar", stone);
            var lb = new GameObject("B_Fener").AddComponent<Light>(); lb.transform.SetParent(sets); lb.transform.position = new Vector3(233.5f, 3f, 2f);
            lb.type = LightType.Point; lb.range = 9f; lb.intensity = 2.6f; lb.color = new Color(1f, 0.78f, 0.5f);
            Figure(sets, "B_Leyla", new Vector3(231f, 0f, 1.2f), new Color(0.7f, 0.42f, 0.85f), 200f, Mannequin.Preset.Leyla);
            Figure(sets, "B_Crane", new Vector3(233.2f, 0f, 1.9f), new Color(0.18f, 0.18f, 0.22f), 240f, Mannequin.Preset.Officer);

            // C: Tünel önü, tramvay durağı (x 260)
            T.Box(sets, "C_Cadde", new Vector3(260f, -0.1f, 0f), new Vector3(14f, 0.2f, 10f), "Zemin", new Color(0.35f, 0.33f, 0.32f));
            T.Box(sets, "C_Direk", new Vector3(262f, 1.6f, 1.5f), new Vector3(0.15f, 3.2f, 0.15f), "Direk", new Color(0.12f, 0.12f, 0.14f));
            T.Box(sets, "C_Bina", new Vector3(260f, 3.5f, 4.5f), new Vector3(14f, 7f, 1f), "Duvar", stone);
            var lc = new GameObject("C_Fener").AddComponent<Light>(); lc.transform.SetParent(sets); lc.transform.position = new Vector3(262f, 3.2f, 1.2f);
            lc.type = LightType.Point; lc.range = 8f; lc.intensity = 2.4f; lc.color = new Color(1f, 0.78f, 0.5f);
            Figure(sets, "C_Selim", new Vector3(260.6f, 0f, 0.8f), new Color(0.95f, 0.8f, 0.3f), 260f, Mannequin.Preset.Selim);
            Figure(sets, "C_Leyla", new Vector3(259.6f, 0f, 0.6f), new Color(0.7f, 0.42f, 0.85f), 80f, Mannequin.Preset.Leyla);

            // D: Galata çatıları (x 290)
            float[] roofX = { 284f, 288.5f, 293f, 297.5f };
            float[] roofH = { 5f, 5.6f, 5.2f, 5.8f };
            for (int i = 0; i < roofX.Length; i++)
            {
                T.Box(sets, "D_Bina_" + i, new Vector3(roofX[i], roofH[i] * 0.5f, 1f), new Vector3(3.8f, roofH[i], 7f), i % 2 == 0 ? "Duvar" : "Duvar2", i % 2 == 0 ? stone : new Color(0.62f, 0.52f, 0.44f));
                var r = T.Box(sets, "D_Cati_" + i, new Vector3(roofX[i], roofH[i] + 0.25f, 1f), new Vector3(4.2f, 0.5f, 7.4f), "Cati", new Color(0.55f, 0.26f, 0.18f));
                Object.DestroyImmediate(r.GetComponent<Collider>());
            }
            var ld = new GameObject("D_Devriye_Feneri").AddComponent<Light>(); ld.transform.SetParent(sets); ld.transform.position = new Vector3(291f, 1.5f, -3f);
            ld.type = LightType.Point; ld.range = 7f; ld.intensity = 2.2f; ld.color = new Color(1f, 0.76f, 0.42f);
            selimRoof = Figure(sets, "D_Selim", new Vector3(283f, 5.5f, 1f), new Color(0.95f, 0.8f, 0.3f), 90f, Mannequin.Preset.Selim);

            foreach (Transform t in sets) SetStaticFalse(t);
        }

        static void SetStaticFalse(Transform t) { t.gameObject.isStatic = false; foreach (Transform c in t) SetStaticFalse(c); }

        static List<IntroSequence.Shot> IntroShots(IsoCamera iso, Transform hilmiA, Transform selimA, Transform selimRoof)
        {
            Vector3 h = HaldunStart;
            Quaternion rot = Quaternion.Euler(iso.pitch, iso.yaw, 0f);
            Vector3 isoPos = h - rot * Vector3.forward * iso.distance; // oyun kamerasının ilk karesi
            var list = new List<IntroSequence.Shot>
            {
                new IntroSequence.Shot { black = true, duration = 3.6f, caption = "İstanbul. 15 Mart 1920. Gece.", from = new Vector3(200f, 1.6f, -3.5f), to = new Vector3(200f, 1.6f, -3.5f), lookFrom = new Vector3(200f, 1f, 1.5f), lookTo = new Vector3(200f, 1f, 1.5f) },
                new IntroSequence.Shot { duration = 4.5f, caption = "Kapalıçarşı. Bir saatçi dükkânı. Nasırlı eller bir cep saatini kuruyor. Duvarda genç bir askerin fotoğrafı.",
                    from = new Vector3(199.2f, 1.5f, -1.2f), to = new Vector3(199.6f, 1.3f, 0.2f), lookFrom = new Vector3(200f, 1f, 1.4f), lookTo = new Vector3(200f, 0.95f, 1.3f) },
                new IntroSequence.Shot { duration = 5f, caption = "Haliç'te yabancı savaş gemilerinin projektörleri minareleri, kubbeleri tarıyor. Uzakta bir gramofon çalıyor.",
                    from = new Vector3(-50f, 26f, -34f), to = new Vector3(30f, 32f, -30f), lookFrom = new Vector3(-25f, 0f, 2f), lookTo = new Vector3(20f, 0f, 4f) },
                new IntroSequence.Shot { duration = 8f, from = new Vector3(226.5f, 1.8f, -5f), to = new Vector3(228.2f, 1.7f, -3.6f), lookFrom = new Vector3(232f, 1.4f, 1.6f), lookTo = new Vector3(231.6f, 1.4f, 1.3f),
                    speakers = new[] { "Crane", "Leyla", "" }, lines = new[] { "Geç saatlere kadar çalışıyorsunuz, Matmazel. (Bir Yunan şiirinin ilk dizesi)", "(Dizenin devamını söyler, gülümser ve yürür.)", "(Crane arkasından bakar, defterine bir şey yazar.)" },
                    cardTitle = "LEYLA", cardSub = "Tercüman. Ve daha fazlası." },
                new IntroSequence.Shot { duration = 6.5f, from = new Vector3(256.8f, 1.7f, -3.6f), to = new Vector3(258.4f, 1.6f, -2.6f), lookFrom = new Vector3(260.2f, 1.2f, 0.7f), lookTo = new Vector3(260.2f, 1.2f, 0.7f),
                    speakers = new[] { "Selim", "" }, lines = new[] { "Son baskı! Son baskı!", "(Leyla gazeteyi alırken avucuna katlanmış bir mektup bırakır. Selim göz kırpar.)" },
                    cardTitle = "SELİM", cardSub = "Gazeteci. Kurye. Haylaz." },
                new IntroSequence.Shot { duration = 4.2f, caption = "Galata'nın çatıları. Saatin tik takı hızlanıyor.", from = new Vector3(282f, 9.5f, -6.5f), to = new Vector3(297f, 9.5f, -5.5f), lookFrom = new Vector3(285f, 5.5f, 1f), lookTo = new Vector3(298f, 5.8f, 1f),
                    mover = selimRoof, moverFrom = new Vector3(283f, 5.5f, 1f), moverTo = new Vector3(298f, 6.05f, 1f) },
                new IntroSequence.Shot { duration = 8f, from = new Vector3(197.6f, 1.7f, -2.6f), to = new Vector3(198.4f, 1.6f, -2f), lookFrom = new Vector3(199.5f, 1.2f, 1.2f), lookTo = new Vector3(199.6f, 1.2f, 1.4f),
                    speakers = new[] { "Selim", "Hilmi", "" }, lines = new[] { "Usta, adın listede! Kaç!", "Ağabeyine ver. Saat beşte rıhtımda kimse kalmasın.", "(Hilmi mektubu lamba alevinde yakar, cep saatini Selim'in avucuna koyar.)" },
                    cardTitle = "HİLMİ USTA", cardSub = "Saatçi. Eskiden başka şeyler yapardı." },
                new IntroSequence.Shot { duration = 6.5f, from = h + new Vector3(3.2f, 1.7f, 3.4f), to = h + new Vector3(2.2f, 1.6f, 2.6f), lookFrom = h + new Vector3(0f, 1.4f, 0f), lookTo = h + new Vector3(-0.4f, 1.3f, 0.3f),
                    speakers = new[] { "Selim", "", "Haldun" }, lines = new[] { "Abi! Hilmi Usta yolladı.", "(Haldun saate bakar: 04.31.)", "Yirmi dokuz dakika." },
                    cardTitle = "HALDUN", cardSub = "Hamal kâhyası. Eskiden yüzbaşı." },
                new IntroSequence.Shot { duration = 3.6f, from = h + new Vector3(1.5f, 2.4f, 2.4f), to = isoPos, lookFrom = h + new Vector3(0f, 1.3f, 0f), lookTo = h },
            };
            return list;
        }

        static List<ClosingSequence.Slide> ClosingSlides()
        {
            return new List<ClosingSequence.Slide>
            {
                new ClosingSequence.Slide { text = "Saat tam 05.00. Liman saat kulesi çalar. Bir an sessizlik.", duration = 4f },
                new ClosingSequence.Slide { text = "Sonra rıhtımın iki ucundan kamyonlar ve süngülü askerler dolar. Projektörler yanar. Hamallar dağılır.", duration = 5f },
                new ClosingSequence.Slide { speaker = "", text = "Çavuş Hasan sevkiyat defterini yakmak için kulübeye koşar. Bir el silah sesi.", duration = 4.5f },
                new ClosingSequence.Slide { speaker = "Haldun", text = "SELİM!", duration = 2.5f },
                new ClosingSequence.Slide { text = "Kayıktan bunu gören Selim, abisinin emrine rağmen iskeleye atlar ve Hasan'a koşar.", duration = 4.5f },
                new ClosingSequence.Slide { speaker = "Hilmi", text = "(Kapalıçarşı. Kapı tekmelenir.) Hoş geldiniz. Biraz geç kaldınız.", duration = 4.5f },
                new ClosingSequence.Slide { text = "Askerler dükkânı didik didik arar. Dükkân boştur. Saatlerin tik takları arasında arka duvardaki gizli kapı sessizce kapanır.", duration = 5f },
                new ClosingSequence.Slide { text = "Cihangir. Leyla perdenin aralığından geçen kamyonları izler. Elinde yakılmamış bir sigara.", duration = 4.5f },
                new ClosingSequence.Slide { speaker = "Hasan", text = "Git, Yüzbaşım... Bu sefer git.", duration = 4f },
                new ClosingSequence.Slide { text = "Selim yere yatırılır, kollarına kelepçe takılır. Kardeşler son kez göz göze gelir.", duration = 4.5f },
                new ClosingSequence.Slide { text = "Haldun denize atlar. Yorgo'nun kayığı karanlığa kaybolur. Bir vapur düdüğü.", duration = 4.5f },
                new ClosingSequence.Slide { black = true, text = "16 Mart 1920. İstanbul işgal edildi.\nO sabah yüzlerce kişi tutuklandı.", duration = 5.5f },
            };
        }
    }
}
