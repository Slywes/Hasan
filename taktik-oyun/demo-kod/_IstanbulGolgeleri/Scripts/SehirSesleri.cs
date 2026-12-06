using System.Collections.Generic;
using UnityEngine;

namespace IstanbulGolgeleri
{
    /// <summary>
    /// v2.0 · Şehrin sesi (gerçek kayıtlar, Resources/Ortam; kaynaklar docs/16-ses-kaynaklari.md):
    ///   · Dalga ve martılar: dinleme noktası rıhtıma yaklaştıkça yükselir (martılar gece susar)
    ///   · Kalabalık uğultusu: dinleme noktasının çevresindeki sokaktaki sivil sayısıyla (alarmda ve yasakta söner)
    ///   · Kahvehanede gramofon: 1910'ların kamu malı taş plak kayıtları, yaklaşınca duyulur (yasakta susar)
    ///   · Faytonun nal sesi faytonla birlikte dolaşır, vapur arada düdük çalar
    ///   · Öğle ve ikindi ezanı mescitten, öğle çanı kiliseden; akşam ezanı sokağa çıkma yasağını başlatır
    /// Dinleme noktası, efektlerle aynı: seçili ekip üyesi (yoksa kamera). Ses yüksekliği ve sağ/sol, uzaklık ve ekrandaki yere göre.
    /// </summary>
    public class SehirSesleri : MonoBehaviour
    {
        public Transform mescit, kilise, kahvehane;
        [Tooltip("Rıhtım çizgisi (z bundan küçükse deniz)")] public float denizZ = -46f;
        public float ogleEzani = 12.75f, ikindiEzani = 15.75f, ogleCani = 12.0f;

        class Konumlu { public Transform t; public Vector3 p; public AudioSource s; public float maxDist, vol; }
        readonly List<Konumlu> konumlu = new List<Konumlu>();
        AudioSource dalga, martilar, kalabalik;
        Konumlu gramofon;
        AudioClip[] plaklar;
        int plak;
        Transform vapur;
        float dudukT = 25f, lastSaat = -1f, kalabalikHedef;
        bool yasakBagli;

        void Start()
        {
            dalga = Dongu("dalga"); martilar = Dongu("martilar"); kalabalik = Dongu("kalabalik");
            foreach (var a in FindObjectsByType<Arac>(FindObjectsSortMode.None))
            {
                if (a.name.Contains("Fayton")) Ekle(a.transform, Vector3.zero, "nal", 26f, 0.55f);
                if (a.name.Contains("Vapur")) vapur = a.transform;
            }
            var p1 = AudioManager.Kayit("gramofon_1"); var p2 = AudioManager.Kayit("gramofon_2");
            var pl = new List<AudioClip>(); if (p1 != null) pl.Add(p1); if (p2 != null) pl.Add(p2);
            plaklar = pl.ToArray();
            if (kahvehane != null && plaklar.Length > 0)
            {
                gramofon = Ekle(null, kahvehane.position + Vector3.up, null, 20f, 0.6f);
                gramofon.s.loop = false;
                // ham kayıt geldiyse bile boru hoparlör tınısı: dar bant
                gramofon.s.gameObject.AddComponent<AudioHighPassFilter>().cutoffFrequency = 280f;
                gramofon.s.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = 3600f;
            }
        }

        void OnDestroy() { if (yasakBagli && GunSaati.Instance != null) GunSaati.Instance.YasakBasladi -= AksamEzani; }

        AudioSource Dongu(string kayit)
        {
            var c = AudioManager.Kayit(kayit);
            if (c == null) return null;
            var go = new GameObject("Ortam_" + kayit); go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.clip = c; s.loop = true; s.volume = 0f; s.spatialBlend = 0f; s.playOnAwake = false;
            s.time = Random.Range(0f, c.length * 0.9f);
            s.Play();
            return s;
        }

        Konumlu Ekle(Transform t, Vector3 p, string kayit, float maxDist, float vol)
        {
            var go = new GameObject("Konumlu_" + (kayit ?? "gramofon")); go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.spatialBlend = 0f; s.playOnAwake = false; s.volume = 0f;
            if (kayit != null)
            {
                var c = AudioManager.Kayit(kayit);
                if (c == null) { Destroy(go); return null; }
                s.clip = c; s.loop = true; s.time = Random.Range(0f, c.length * 0.9f); s.Play();
            }
            var k = new Konumlu { t = t, p = p, s = s, maxDist = maxDist, vol = vol };
            konumlu.Add(k);
            return k;
        }

        void Update()
        {
            var am = AudioManager.Instance; var gm = GameManager.Instance;
            if (am == null) return;
            if (!yasakBagli && GunSaati.Instance != null) { GunSaati.Instance.YasakBasladi += AksamEzani; yasakBagli = true; }
            Vector3 L = am.Listener();
            var gs = GunSaati.Instance;
            bool yasak = gs != null && gs.Yasak;
            bool gece = gs != null ? GunSaati.FenerVakti : RenderSettings.ambientIntensity < 0.4f;
            bool alarm = gm != null && gm.AlarmActive;
            float sfx = GameSettings.Sfx, dt = Time.unscaledDeltaTime;
            float deniz = Mathf.Clamp01(1f - (L.z - denizZ) / 38f);

            Yumusat(dalga, deniz * 0.5f * sfx, dt);
            Yumusat(martilar, (gece ? 0.05f : 0.42f) * Mathf.Clamp01(1f - (L.z - denizZ) / 70f) * sfx, dt);
            // kalabalık: 22 m içindeki sokaktaki siviller (yarım saniyede bir sayılır)
            if (Time.frameCount % 30 == 0)
            {
                int n = 0;
                foreach (var s in Sivil.Hepsi)
                    if (s != null && !s.Evde && !s.Panikte && (s.transform.position - L).sqrMagnitude < 22f * 22f) n++;
                kalabalikHedef = Mathf.Clamp01(n / 9f);
            }
            Yumusat(kalabalik, (alarm || yasak ? 0f : kalabalikHedef * 0.32f) * sfx, dt * 0.5f);

            // konumlu sesler: uzaklık ve ekrandaki yer
            var cam = Camera.main;
            foreach (var k in konumlu)
            {
                if (k == null || k.s == null) continue;
                Vector3 p = k.t != null ? k.t.position : k.p;
                Vector3 d = p - L; d.y = 0f;
                float att = Mathf.Clamp01(1f - d.magnitude / k.maxDist); att *= att;
                k.s.volume = att * k.vol * sfx;
                if (cam != null) { Vector3 vp = cam.WorldToViewportPoint(p); k.s.panStereo = Mathf.Clamp((vp.x - 0.5f) * 1.6f, -0.9f, 0.9f); }
            }
            // gramofon: plaklar sırayla, arada iğne değişimi kadar sessizlik; yasakta susar
            if (gramofon != null)
            {
                if (yasak) { if (gramofon.s.isPlaying) gramofon.s.Stop(); }
                else if (!gramofon.s.isPlaying && Time.frameCount % 90 == 0) { gramofon.s.clip = plaklar[plak++ % plaklar.Length]; gramofon.s.Play(); }
            }
            // vapur düdüğü
            if (vapur != null)
            {
                dudukT -= Time.deltaTime;
                if (dudukT <= 0f) { dudukT = Random.Range(70f, 130f); am.Play("duduk", vapur.position, 0.9f, 0.02f, 170f); }
            }
            // saat olayları: öğle çanı, öğle ve ikindi ezanı
            if (gs != null)
            {
                float h = gs.saat;
                if (lastSaat >= 0f)
                {
                    if (Gecti(lastSaat, h, ogleCani) && kilise != null) am.Play("can", kilise.position, 0.8f, 0f, 220f);
                    if (Gecti(lastSaat, h, ogleEzani) || Gecti(lastSaat, h, ikindiEzani)) Ezan();
                }
                lastSaat = h;
            }
        }

        static bool Gecti(float a, float b, float t) => a < t && b >= t;

        void AksamEzani() { Ezan(); }

        void Ezan()
        {
            var am = AudioManager.Instance; if (am == null) return;
            Vector3 p = mescit != null ? mescit.position : am.Listener() + new Vector3(30f, 0f, 30f);
            am.Play("ezan", p, 1f, 0f, 260f);
        }

        static void Yumusat(AudioSource s, float hedef, float dt)
        {
            if (s == null) return;
            s.volume = Mathf.MoveTowards(s.volume, hedef, dt * 0.35f);
        }
    }
}
