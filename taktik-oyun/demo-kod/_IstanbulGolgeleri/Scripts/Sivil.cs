using System.Collections.Generic;
using UnityEngine;

namespace IstanbulGolgeleri
{
    /// <summary>
    /// v2.0 · Sivil: şehrin günlük hayatı. Rocketbox gövdesi (InsanGovde) ve küçük bir etkinlik makinesi.
    /// Etkinlikler (harita üreticisinin yazdığı ch1v2_yerlesim.json → siviller):
    ///   otur    · bankta / kapı önünde oturur, arada kalkıp gerinir, etrafa bakar, yeniden oturur
    ///   kahve   · kahvehane masasında oturur, arada çayını içer
    ///   sohbet / dinle · aynı gruptakiler sırayla konuşur ve dinler (birbirine döner)
    ///   satici  · tezgâh başında: müşteriye seslenir, mal düzeltir, etrafa bakar
    ///   bekle   · ayakta bekler, esner, kafa kaşır, etrafa bakar
    ///   yuru    · sokak boyunca gidip gelir (yol noktaları), arada durup bakınır
    ///   cift    · aynı gruptaki ikili yan yana, el ele yürür
    ///   balik   · rıhtım kenarında oturur
    /// Panik (v2.0): silah sesi, yakında boğuşma/bıçak sesi, alarm ya da yerde yatan muhafız gören sivil kaçar (evine koşup içeri girer).
    /// Kaçanların bir kısmı (ihbarcı) en yakın muhafıza koşar ve gördüğünü söyler: muhafız o noktayı araştırmaya gider.
    /// Kaçan siviller kalabalık sayılmaz (kalabalık dağılır).
    /// </summary>
    public class Sivil : MonoBehaviour
    {
        public string rol = "Erkek1";
        public string etkinlik = "bekle";
        public int grup;
        public int sira;                       // grup içindeki sıra (sohbet sırası, çiftte sol/sağ)
        public List<Vector3> yol = new List<Vector3>();
        public float hiz = 1.2f;
        [Tooltip("Akşam ezanında döneceği ev kapısı")] public Vector3 ev;
        public bool Evde { get; private set; }
        public static IReadOnlyList<Sivil> Hepsi => all;
        UnityEngine.AI.NavMeshAgent eveAgent; bool eveDonuyor; float eveSure;
        /// <summary>Kaçıyor ya da muhafıza haber vermeye koşuyor.</summary>
        public bool Panikte { get; private set; }
        Enemy ihbarHedef; Vector3 panikNokta; string panikNeden; float ihbarSure, cesetTimer;
        static float sonIhbarToast = -99f;
        // bahşiş (Hilmi): muhafıza git, lafa tut, yerine dön
        Enemy bahsis; int bahsisFaz; float bahsisSure, bahsisBitis; Vector3 donus; Quaternion donusYon;
        public bool Mesgul => bahsis != null || ihbarHedef != null || eveDonuyor || Panikte || Evde;

        InsanGovde h;
        System.Random rnd;
        float nextEvent, eventEnd, pause;
        string eventState;
        int idx, dir = 1;
        bool standing;
        Sivil partner;

        /// <summary>Sivil gövdeleri (Rocketbox yetişkinleri, hikâye karakterleri hariç). İndirildiyse "S_&lt;avatar&gt;" prefabı kullanılır.</summary>
        public static readonly string[] Avatarlar =
        {
            "Female_Adult_01", "Female_Adult_02", "Female_Adult_03", "Female_Adult_04", "Female_Adult_05", "Female_Adult_07", "Female_Adult_08",
            "Female_Adult_09", "Female_Adult_13", "Female_Adult_14", "Female_Adult_15", "Female_Adult_17",
            "Male_Adult_01", "Male_Adult_04", "Male_Adult_06", "Male_Adult_09", "Male_Adult_10", "Male_Adult_12", "Male_Adult_14",
            "Male_Adult_16", "Male_Adult_19", "Male_Adult_20", "Male_Adult_21",
        };

        /// <summary>Role uygun, indirilmiş bir sivil gövde seç (kadın/erkek); yoksa eski eşleme.</summary>
        string PickBody()
        {
            bool female = rol.StartsWith("Kadin");
            var pool = new List<string>();
            foreach (var av in Avatarlar)
                if (av.StartsWith("Female") == female && InsanGovde.Prefab("S_" + av) != null) pool.Add("S_" + av);
            if (pool.Count > 0) return pool[rnd.Next(pool.Count)];
            return Govde.TryGetValue(rol, out var b) ? b : "Hasan";
        }

        static readonly Dictionary<string, string> Govde = new Dictionary<string, string>
        {
            { "Erkek1", "Selim" }, { "Erkek2", "Hasan" }, { "Erkek3", "Hilmi" }, { "Yasli", "NuriBaba" },
            { "Kadin1", "Kadin1" }, { "Kadin2", "Kadin2" }, { "Kadin3", "Kadin1" },
        };
        // dönem paleti: koyu yün, kahve, haki, gri, soluk mavi; çarpımla bugünün kıyafetleri (kot, tişört) dönem kumaşına yaklaşır
        static readonly Color[] Tones =
        {
            new Color(0.62f, 0.52f, 0.42f), new Color(0.45f, 0.4f, 0.36f), new Color(0.55f, 0.32f, 0.26f), new Color(0.34f, 0.38f, 0.44f),
            new Color(0.5f, 0.46f, 0.3f), new Color(0.7f, 0.66f, 0.58f), new Color(0.32f, 0.3f, 0.28f), new Color(0.48f, 0.36f, 0.5f),
            new Color(0.4f, 0.33f, 0.26f), new Color(0.58f, 0.55f, 0.48f), new Color(0.36f, 0.4f, 0.36f), new Color(0.52f, 0.42f, 0.34f),
        };
        static readonly List<Sivil> all = new List<Sivil>();

        void OnEnable() { all.Add(this); }
        void OnDisable() { all.Remove(this); }

        void Start()
        {
            rnd = new System.Random(GetInstanceID() ^ (grup * 7919));
            string body = PickBody();
            h = InsanGovde.Create(transform, body, gameObject.layer);
            if (h == null) { Fallback(); return; }
            h.Tint(Tones[rnd.Next(Tones.Length)]);
            if (!rol.StartsWith("Kadin"))
            {
                var hats = new[] { InsanGovde.Hat.Fes, InsanGovde.Hat.Fes, InsanGovde.Hat.Kasket, InsanGovde.Hat.Takke, InsanGovde.Hat.None };
                var hat = hats[rnd.Next(hats.Length)];
                if (hat != InsanGovde.Hat.None) h.AddHat(hat, hat == InsanGovde.Hat.Fes ? new Color(0.6f, 0.12f, 0.1f) : hat == InsanGovde.Hat.Takke ? new Color(0.85f, 0.82f, 0.75f) : new Color(0.25f, 0.22f, 0.2f));
            }
            nextEvent = Time.time + 4f + (float)rnd.NextDouble() * 18f;
            if (GunSaati.Instance != null) { GunSaati.Instance.YasakBasladi += EveDon; if (GunSaati.Instance.Yasak) { Evde = true; gameObject.SetActive(false); return; } }
            hiz = etkinlik == "cift" ? 1.05f : 1.05f + (float)rnd.NextDouble() * 0.4f;
            if (yol.Count >= 2)
            {
                float best = float.MaxValue;
                for (int i = 0; i < yol.Count; i++) { float d = (yol[i] - transform.position).sqrMagnitude; if (d < best) { best = d; idx = i; } }
                dir = rnd.Next(2) == 0 ? 1 : -1;
            }
        }

        /// <summary>Rocketbox kurulmadıysa basit bir gövde (oyun yine oynanır).</summary>
        void Fallback()
        {
            var c = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Destroy(c.GetComponent<Collider>());
            c.transform.SetParent(transform, false); c.transform.localPosition = new Vector3(0f, 0.9f, 0f); c.transform.localScale = new Vector3(0.5f, 0.9f, 0.5f);
        }

        Sivil Partner()
        {
            if (partner != null || grup == 0) return partner;
            foreach (var s in all) if (s != this && s.grup == grup) { partner = s; break; }
            return partner;
        }

        void OnDestroy() { if (GunSaati.Instance != null) GunSaati.Instance.YasakBasladi -= EveDon; }

        /// <summary>Akşam ezanı: herkes evine. NavMesh ile kapısına yürür (biraz telaşla), varınca içeri girer.</summary>
        void EveDon() { EveDon(1.7f + (float)rnd.NextDouble() * 0.5f); }

        void EveDon(float hizi)
        {
            if (Evde || !isActiveAndEnabled) return;
            if (eveDonuyor) { if (eveAgent != null) eveAgent.speed = Mathf.Max(eveAgent.speed, hizi); return; }
            eveDonuyor = true; eveSure = 40f + (float)rnd.NextDouble() * 10f;
            Ajan(hizi, ev);
        }

        /// <summary>NavMesh ajanı (gerekirse ekler) ve hedef.</summary>
        void Ajan(float hizi, Vector3 hedef)
        {
            if (eveAgent == null && UnityEngine.AI.NavMesh.SamplePosition(transform.position, out var hit, 3f, UnityEngine.AI.NavMesh.AllAreas))
            {
                transform.position = hit.position;
                eveAgent = gameObject.AddComponent<UnityEngine.AI.NavMeshAgent>();
                eveAgent.radius = 0.3f; eveAgent.height = 1.75f; eveAgent.angularSpeed = 540f; eveAgent.acceleration = 12f;
                eveAgent.avoidancePriority = 70; eveAgent.stoppingDistance = 0.4f;
            }
            if (eveAgent != null && !eveAgent.enabled) { eveAgent.enabled = true; eveAgent.Warp(transform.position); }
            if (eveAgent != null && eveAgent.isOnNavMesh) { eveAgent.speed = hizi; eveAgent.isStopped = false; eveAgent.SetDestination(hedef); }
        }

        // ---------------- panik ----------------
        /// <summary>Bir olay: yarıçap içindeki siviller kaçar. ihbar: kaçanların bir kısmı en yakın muhafıza koşar.</summary>
        public static void Panik(Vector3 pos, float yaricap, string neden, bool ihbar)
        {
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var s = all[i];
                if (s == null || s.Evde || s.Panikte || s.h == null) continue;
                Vector3 d = s.transform.position - pos; d.y = 0f;
                if (d.magnitude <= yaricap) s.Korktu(pos, neden, ihbar);
            }
        }

        /// <summary>Ses olayı (Noise.Emit): silah sesi geniş alanda, boğuşma / bıçak / çarpma sesi yakında panik yaratır.</summary>
        public static void SesDuydu(Vector3 pos, float radius, NoiseKind kind)
        {
            switch (kind)
            {
                case NoiseKind.Gunshot: case NoiseKind.Rifle: Panik(pos, Mathf.Max(radius, 14f), "silah sesi", false); break;
                case NoiseKind.Kill: Panik(pos, Mathf.Min(radius, 6f), "bir adamın bıçaklandığını", true); break;
                case NoiseKind.Scuffle: Panik(pos, Mathf.Min(radius, 3.5f), "bir boğuşmayı", true); break;
                case NoiseKind.Crash: Panik(pos, Mathf.Min(radius, 6f), "bir gürültüyü", false); break;
            }
        }

        void Korktu(Vector3 pos, string neden, bool ihbar)
        {
            Panikte = true; panikNokta = pos; panikNeden = neden;
            bahsis = null;
            standing = false; eventEnd = 0f;
            h.Play("Hareket", 0.15f, 0f, true);
            // ihbarcı: dört sivilden biri, gördüğü şeyi en yakın muhafıza söyler (ateş edilen yerde değil: o zaten duyuldu)
            if (ihbar && rnd.Next(4) == 0)
            {
                Enemy best = null; float bd = 32f;
                var gm = GameManager.Instance;
                if (gm != null)
                    foreach (var e in gm.Enemies)
                    {
                        if (e == null || e.IsDown || e.InCombat) continue;
                        float d = Vector3.Distance(e.transform.position, transform.position);
                        if (d < bd) { bd = d; best = e; }
                    }
                if (best != null)
                {
                    ihbarHedef = best; ihbarSure = 25f;
                    Ajan(3.3f, best.transform.position);
                    if (gm != null && Time.time - sonIhbarToast > 6f) { sonIhbarToast = Time.time; gm.Push("Bir sivil " + neden + " gördü, muhafıza haber vermeye koşuyor!", ToastKind.Warn); }
                    return;
                }
            }
            EveDon(3.2f + (float)rnd.NextDouble() * 0.6f);
        }

        /// <summary>Bahşiş alabilecek en yakın boştaki sivil (Hilmi'den yarıçap içinde, muhafıza 30 m'den yakın).</summary>
        public static Sivil BahsisAlabilir(Vector3 from, float yaricap, Enemy hedef)
        {
            Sivil best = null; float bd = yaricap;
            foreach (var s in all)
            {
                if (s == null || s.h == null || s.Mesgul || !s.isActiveAndEnabled) continue;
                float d = Vector3.Distance(s.transform.position, from);
                if (d > bd || (hedef != null && Vector3.Distance(s.transform.position, hedef.transform.position) > 30f)) continue;
                bd = d; best = s;
            }
            return best;
        }

        /// <summary>Bahşişi al: muhafıza yürü, saniye boyunca lafa tut, sonra yerine dön.</summary>
        public bool Bahsis(Enemy e, float saniye)
        {
            if (e == null || Mesgul || h == null) return false;
            bahsis = e; bahsisFaz = 0; bahsisSure = saniye; bahsisBitis = Time.time + 40f;
            donus = transform.position; donusYon = transform.rotation;
            standing = false;
            Ajan(1.5f, e.transform.position);
            if (eveAgent == null || !eveAgent.isOnNavMesh) { bahsis = null; return false; }    // yol ağı yok: gidemez
            return true;
        }

        void BahsisUpdate()
        {
            var e = bahsis;
            float sp = eveAgent != null && eveAgent.enabled ? eveAgent.velocity.magnitude : 0f;
            if (bahsisFaz < 2 && (e == null || e.IsDown || e.InCombat || Time.time > bahsisBitis)) { bahsisFaz = 2; Ajan(1.3f, donus); }
            switch (bahsisFaz)
            {
                case 0:     // muhafıza yürü
                    if (Time.frameCount % 20 == 0 && eveAgent != null && eveAgent.isOnNavMesh) eveAgent.SetDestination(e.transform.position);
                    h.Play("Hareket", 0.3f, 0f, true); h.SetSpeed(sp, 0f);
                    if (Vector3.Distance(e.transform.position, transform.position) < 1.6f)
                    {
                        if (eveAgent != null && eveAgent.isOnNavMesh) eveAgent.isStopped = true;
                        e.Oyalan(transform, bahsisSure);
                        bahsisFaz = 1; bahsisBitis = Time.time + bahsisSure;
                    }
                    break;
                case 1:     // lafa tut
                {
                    Vector3 d = e.transform.position - transform.position; d.y = 0f;
                    if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 4f);
                    h.SetSpeed(0f, 0f); h.Play(h.HasState("Konus") ? "Konus" : "Hareket", 0.3f);
                    if (Time.time > bahsisBitis) { bahsisFaz = 2; Ajan(1.3f, donus); }
                    break;
                }
                default:    // yerine dön
                    h.Play("Hareket", 0.3f, 0f, true); h.SetSpeed(sp, 0f);
                    Vector3 r = donus - transform.position; r.y = 0f;
                    if (r.magnitude < 0.5f || eveAgent == null || !eveAgent.isOnNavMesh)
                    {
                        if (eveAgent != null) eveAgent.enabled = false;
                        transform.position = donus; transform.rotation = donusYon;
                        bahsis = null;
                    }
                    break;
            }
        }

        /// <summary>Muhafıza koş; yanına varınca anlat (muhafız gidip bakar), sonra evine kaç.</summary>
        void IhbarUpdate()
        {
            ihbarSure -= Time.deltaTime;
            var e = ihbarHedef;
            if (e == null || e.IsDown || ihbarSure <= 0f) { ihbarHedef = null; EveDon(3.2f); return; }
            if (eveAgent != null && eveAgent.isOnNavMesh)
            {
                if (Time.frameCount % 15 == 0) eveAgent.SetDestination(e.transform.position);
                h.Play("Hareket", 0.2f, 0f, true); h.SetSpeed(eveAgent.velocity.magnitude, 0f);
            }
            else { Vector3 d = e.transform.position - transform.position; d.y = 0f; transform.position += d.normalized * 3.2f * Time.deltaTime; if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d); h.Play("Hareket", 0.2f); h.SetSpeed(3.2f, 0f); }
            if (Vector3.Distance(e.transform.position, transform.position) < 2.4f)
            {
                ihbarHedef = null;
                if (!e.InCombat) e.AssistInvestigate(panikNokta);
                Barks.Script("Sivil", new Color(0.85f, 0.8f, 0.7f), "Efendi! Orada... " + panikNeden + " gördüm!", false);
                GameManager.Instance?.Push("Sivil muhafıza haber verdi: " + e.DisplayName + " gidip bakacak.", ToastKind.Warn);
                EveDon(3.0f);
            }
        }

        /// <summary>Gündüz yerde yatan (saklanmamış) bir muhafız gören sivil çığlık atıp kaçar; bazıları haber verir.</summary>
        void CesetBak()
        {
            cesetTimer -= Time.deltaTime;
            if (cesetTimer > 0f) return;
            cesetTimer = 0.5f + (float)rnd.NextDouble() * 0.3f;
            var gm = GameManager.Instance; if (gm == null) return;
            Vector3 eye = transform.position + Vector3.up * 1.6f;
            foreach (var e in gm.Enemies)
            {
                if (e == null || !e.IsDown || e.Hidden || e.Discovered || e.CarriedBy != null) continue;
                Vector3 b = e.transform.position + Vector3.up * 0.3f;
                Vector3 d = b - eye; float len = d.magnitude;
                if (len > 9f) continue;
                if (Physics.Raycast(eye, d / len, len - 0.4f, Vision.ObstacleMask, QueryTriggerInteraction.Ignore)) continue;
                Noise.Emit(transform.position, 7f, NoiseKind.Shout, true);     // çığlık: yakındaki muhafızlar duyar
                Panik(e.transform.position, 7f, "yerde yatan bir muhafız", true);
                if (!Panikte) Korktu(e.transform.position, "yerde yatan bir muhafız", true);
                return;
            }
        }

        void EveDonUpdate()
        {
            eveSure -= Time.deltaTime;
            float sp = 0f;
            if (eveAgent != null && eveAgent.isOnNavMesh)
            {
                sp = eveAgent.velocity.magnitude;
                if (!eveAgent.pathPending && eveAgent.remainingDistance <= 0.6f) eveSure = 0f;
            }
            else
            {
                Vector3 d = ev - transform.position; d.y = 0f;
                if (d.magnitude < 0.5f) eveSure = 0f;
                else { transform.position += d.normalized * 1.8f * Time.deltaTime; transform.rotation = Quaternion.LookRotation(d); sp = 1.8f; }
            }
            h.Play("Hareket", 0.3f, 0f, true); h.SetSpeed(sp, 0f);
            if (eveSure <= 0f) { Evde = true; gameObject.SetActive(false); }
        }

        void Update()
        {
            if (h == null) return;
            if (bahsis != null) { BahsisUpdate(); return; }
            if (ihbarHedef != null) { IhbarUpdate(); return; }
            if (eveDonuyor) { EveDonUpdate(); return; }
            CesetBak();
            float t = Time.time;
            switch (etkinlik)
            {
                case "otur": Oturan(t, true); break;
                case "balik": Oturan(t, false); break;
                case "kahve": Kahve(t); break;
                case "sohbet": case "dinle": Sohbet(t); break;
                case "satici": Satici(t); break;
                case "yuru": case "cift": Yuru(t); break;
                default: Bekle(t); break;
            }
        }

        void LateUpdate()
        {
            if (h == null) return;
            // çift: iç taraftaki kol eşine uzanır (el ele); diğer hallerde kas eklemesi yok
            if (etkinlik == "cift" && Partner() != null)
            {
                Vector3 toP = partner.transform.position - transform.position;
                bool right = Vector3.Dot(toP, transform.right) > 0f;
                if (right) { h.Set(InsanGovde.K.RArmUp, -0.15f, 0.8f); h.Set(InsanGovde.K.RArmFwd, 0.12f, 0.8f); h.Set(InsanGovde.K.RElbow, 0.85f, 0.8f); }
                else { h.Set(InsanGovde.K.LArmUp, -0.15f, 0.8f); h.Set(InsanGovde.K.LArmFwd, 0.12f, 0.8f); h.Set(InsanGovde.K.LElbow, 0.85f, 0.8f); }
            }
            h.ApplyMuscles();
        }

        bool Event(float t, float minGap, float maxGap)
        {
            if (t < nextEvent) return false;
            nextEvent = t + minGap + (float)rnd.NextDouble() * (maxGap - minGap);
            return true;
        }

        // oturur; arada kalkar, gerinir / etrafa bakar, yeniden oturur
        void Oturan(float t, bool getsUp)
        {
            if (standing)
            {
                h.SetSpeed(0f, 0f);
                if (t > eventEnd) { standing = false; h.Play("Otur", 0.6f, 0f, true); }
                else h.Play(eventState, 0.5f);
                return;
            }
            h.Play("Otur", 0.6f);
            if (getsUp && Event(t, 25f, 70f))
            {
                standing = true; eventEnd = t + 5f + (float)rnd.NextDouble() * 4f;
                eventState = rnd.Next(2) == 0 ? "Esne" : "EtrafaBak";
                h.Play("Hareket", 0.6f, 0f, true); h.SetSpeed(0f, 0f);
            }
        }

        void Kahve(float t)
        {
            if (t < eventEnd) { h.Play(eventState, 0.4f); return; }
            h.Play(h.HasState("Masa") ? "Masa" : "Otur", 0.5f);
            if (Event(t, 8f, 20f)) { eventState = h.HasState("Ic") && rnd.Next(3) > 0 ? "Ic" : "Otur"; eventEnd = t + 3.5f; h.Play(eventState, 0.4f, 3.2f); }
        }

        // aynı gruptakiler sırayla konuşur: biri anlatırken öteki dinler, birbirine döner
        void Sohbet(float t)
        {
            var p = Partner();
            if (p != null)
            {
                Vector3 d = p.transform.position - transform.position; d.y = 0f;
                if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 2f);
            }
            int turn = Mathf.FloorToInt((t + grup * 2.3f) / 6.5f);
            bool talking = (turn + sira + (etkinlik == "dinle" ? 1 : 0)) % 2 == 0;
            h.SetSpeed(0f, 0f);
            if (talking) h.Play(h.HasState("Konus") ? "Konus" : "Hareket", 0.4f);
            else h.Play(rnd.Next(400) == 0 && h.HasState("KafaKasi") ? "KafaKasi" : h.HasState("Dinle") ? "Dinle" : "Hareket", 0.4f);
        }

        void Satici(float t)
        {
            h.SetSpeed(0f, 0f);
            if (t < eventEnd) { h.Play(eventState, 0.4f); return; }
            h.Play("Hareket", 0.5f);
            if (Event(t, 6f, 14f))
            {
                string[] opts = { "Konus", "EtrafaBak", "Masa", "Konus" };
                eventState = opts[rnd.Next(opts.Length)]; if (!h.HasState(eventState)) eventState = "Hareket";
                eventEnd = t + 4f; h.Play(eventState, 0.4f, 3.5f);
            }
        }

        void Bekle(float t)
        {
            h.SetSpeed(0f, 0f);
            if (h.Locked) return;
            h.Play("Hareket", 0.5f);
            if (Event(t, 9f, 22f))
            {
                string[] opts = { "Esne", "KafaKasi", "EtrafaBak", "EtrafaBak" };
                string s = opts[rnd.Next(opts.Length)];
                if (h.HasState(s)) h.Play(s, 0.4f, 3.6f);
            }
        }

        // sokak boyunca gidip gelir; çiftte ikinci kişi birincinin yanında yürür
        void Yuru(float t)
        {
            var p = etkinlik == "cift" ? Partner() : null;
            if (p != null && sira == 1)
            {
                // eşini izle: onun sağında 0,6 m
                Vector3 target = p.transform.position + p.transform.right * 0.6f;
                Vector3 d = target - transform.position; d.y = 0f;
                float sp = Mathf.Clamp(d.magnitude * 2.2f, 0f, p.hiz * 1.3f);
                if (d.sqrMagnitude > 0.0004f) transform.position += d.normalized * Mathf.Min(sp * Time.deltaTime, d.magnitude);
                transform.position = new Vector3(transform.position.x, p.transform.position.y, transform.position.z);
                transform.rotation = Quaternion.Slerp(transform.rotation, p.transform.rotation, Time.deltaTime * 4f);
                h.Play("Hareket", 0.3f); h.SetSpeed(sp > 0.2f ? p.hiz : 0f, 0f);
                return;
            }
            if (yol.Count < 2) { Bekle(t); return; }
            if (t < pause) { h.SetSpeed(0f, 0f); h.Play(h.Locked ? h.State : "Hareket", 0.4f); return; }
            Vector3 goal = yol[idx];
            Vector3 to = goal - transform.position; to.y = 0f;
            if (to.magnitude < 0.3f)
            {
                idx += dir;
                if (idx < 0 || idx >= yol.Count) { dir = -dir; idx = Mathf.Clamp(idx + 2 * dir, 0, yol.Count - 1); }
                if (rnd.Next(12) == 0) { pause = t + 2.5f + (float)rnd.NextDouble() * 3f; if (h.HasState("EtrafaBak")) h.Play("EtrafaBak", 0.4f, 2.5f); }
                return;
            }
            Vector3 step = to.normalized * hiz * Time.deltaTime;
            Vector3 pos = transform.position + step;
            // yükseklik: iki yol noktası arasında doğrusal (yol noktaları zemine oturur)
            int prev = Mathf.Clamp(idx - dir, 0, yol.Count - 1);
            Vector3 a = yol[prev], b = yol[idx];
            float seg = Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
            float k = seg > 0.01f ? Mathf.Clamp01(Vector2.Distance(new Vector2(a.x, a.z), new Vector2(pos.x, pos.z)) / seg) : 1f;
            pos.y = Mathf.Lerp(a.y, b.y, k);
            transform.position = pos;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), Time.deltaTime * 5f);
            h.Play("Hareket", 0.3f); h.SetSpeed(hiz, 0f);
        }
    }
}
