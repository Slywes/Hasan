using System.Collections.Generic;
using UnityEngine;

namespace IstanbulGolgeleri
{
    /// <summary>
    /// Oyun içi konuşmalar (bark). Karakterler olaylara kendi seslerine uygun kısa repliklerle tepki verir.
    /// Gerçekçilik kuralları:
    ///  - Konuşanın 3 m yakınında uyanık bir muhafız varsa SUSAR.
    ///  - 8 m yakınında muhafız varsa FISILDAR (altyazı italik ve soluk).
    ///  - Her olay türünün ve konuşmanın genel bir bekleme süresi var; arka arkaya konuşmazlar.
    /// Yazım: dialogue-systems skill'indeki bark ilkeleri; ileride Ink'e taşınacak.
    /// </summary>
    public static class Barks
    {
        public struct Line { public string speaker; public Color color; public string text; public bool whisper; public float time; }
        public static readonly List<Line> Recent = new List<Line>();

        static readonly Dictionary<string, Dictionary<string, string[]>> lines = new Dictionary<string, Dictionary<string, string[]>>
        {
            ["Haldun"] = new Dictionary<string, string[]>
            {
                ["select"] = new[] { "Emret.", "Hazırım.", "Buradayım.", "Söyle." },
                ["takedown"] = new[] { "Biri eksildi.", "Sessiz kalsın.", "Yolumuz açıldı." },
                ["knockout"] = new[] { "Uyusun biraz.", "Bir süre kalkmaz." },
                ["hidden"] = new[] { "Görmezler artık.", "İz kalmadı." },
                ["alarm"] = new[] { "Dağılın! Gölgeye!", "Saklanın, hemen!" },
                ["spotted"] = new[] { "Dikkat, bakıyor!", "Kıpırdama!" },
                ["respond"] = new[] { "Temiz iş.", "Güzel.", "Aferin." },
                ["idle"] = new[] { "Acele etmek yok. Her adım hesaplı.", "Gözünüz devriyelerde olsun.", "Bu gece kimseyi geride bırakmıyoruz." },
                ["doc"] = new[] { "Defter bizde. Çekiliyoruz." },
                ["accident"] = new[] { "Kader de bizden yana." },
            },
            ["Leyla"] = new Dictionary<string, string[]>
            {
                ["select"] = new[] { "Dinliyorum, Yüzbaşım.", "Söyle bakalım.", "Yine ben mi?", "Hazırım, tabii ki." },
                ["takedown"] = new[] { "Hiç acımadı, değil mi?", "Şapka iğnesi, en sadık dostum.", "Bir beyefendi daha eksik." },
                ["knockout"] = new[] { "Tatlı rüyalar, efendim.", "Hemşirelik bazen işe yarıyor." },
                ["blind"] = new[] { "Biraz kolonya, ferahlatır.", "Gözleriniz yanıyor mu? Ne yazık." },
                ["hidden"] = new[] { "Çuvallar sır tutar.", "Kimse aramaz oraya." },
                ["alarm"] = new[] { "Harika... Şimdi koşuyor muyuz?", "Bu plana dahil değildi!" },
                ["spotted"] = new[] { "Bana bakıyor, kımıldama!", "Gözü bizde..." },
                ["respond"] = new[] { "Temiz iş, Yüzbaşım.", "Fena değil.", "Etkileyici, itiraf ediyorum." },
                ["idle"] = new[] { "Bu iş bitince bana bir kahve borçlusun.", "Pera'da olsam şimdi baloda olurdum.", "Bu rıhtımın kokusu üstüme sindi." },
                ["accident"] = new[] { "Ne talihsiz bir kaza." },
            },
            ["Hilmi"] = new Dictionary<string, string[]>
            {
                ["select"] = new[] { "Buyur, evlat.", "Saat işliyor.", "Hazırım." },
                ["shot"] = new[] { "Bir... iki... şimdi.", "Tam isabet.", "Allah rahmet eylesin." },
                ["clock"] = new[] { "Beş saniye. Sonra herkes oraya bakacak.", "Saat kuruldu." },
                ["lockpick"] = new[] { "Kilit dediğin, sabırsız bir saattir.", "Açıldı. Buyurun." },
                ["hidden"] = new[] { "İz bırakmadık." },
                ["alarm"] = new[] { "Acele işe şeytan karışır!", "Sakin olun, evlatlar." },
                ["spotted"] = new[] { "Gözünü dört aç, evlat.", "Bakıyor, dur." },
                ["respond"] = new[] { "Aferin, evlat.", "Eline sağlık." },
                ["idle"] = new[] { "Sabreden derviş muradına ermiş.", "Saatin tik takı gibi, evlat. Ritmi tut.", "Mehmet de böyle gecelerde sabırsızlanırdı." },
                ["accident"] = new[] { "Vinç de bizdenmiş." },
            },
        };

        static readonly Dictionary<string, float> lastEventTime = new Dictionary<string, float>();
        static float lastAnyTime = -10f;
        static readonly System.Random rng = new System.Random(1920);

        public static void Reset() { Recent.Clear(); lastEventTime.Clear(); lastAnyTime = -10f; }

        /// <summary>Bir karakterin bir olaya tepki vermesi. force=true olursa genel bekleme süresine bakılmaz.</summary>
        public static bool Say(PlayerUnit speaker, string evt, bool force = false, bool allowResponse = true)
        {
            if (speaker == null || speaker.IsDead) return false;
            Dictionary<string, string[]> book;
            string[] pool;
            if (!lines.TryGetValue(speaker.displayName, out book) || !book.TryGetValue(evt, out pool) || pool.Length == 0) return false;

            float now = Time.unscaledTime;
            string key = speaker.displayName + ":" + evt;
            float last;
            if (lastEventTime.TryGetValue(key, out last) && now - last < 8f) return false;
            if (!force && now - lastAnyTime < 2.5f) return false;

            float nearest = NearestAwakeEnemy(speaker.transform.position);
            if (nearest < 3f) return false; // dibinde muhafız varken konuşulmaz
            bool whisper = nearest < 8f;

            string text = pool[rng.Next(pool.Length)];
            Recent.Add(new Line { speaker = speaker.displayName, color = speaker.color, text = text, whisper = whisper, time = now });
            if (Recent.Count > 4) Recent.RemoveAt(0);
            lastEventTime[key] = now;
            lastAnyTime = now;

            // ara sıra bir ekip arkadaşı karşılık verir
            if (allowResponse && (evt == "takedown" || evt == "knockout" || evt == "shot") && rng.NextDouble() < 0.45)
            {
                var gm = GameManager.Instance;
                if (gm != null)
                    foreach (var p in gm.Players)
                        if (p != null && p != speaker && !p.IsDead && Vector3.Distance(p.transform.position, speaker.transform.position) < 25f)
                        {
                            Pending = p; PendingAt = now + 1.4f;
                            break;
                        }
            }
            return true;
        }

        static PlayerUnit Pending;
        static float PendingAt;

        /// <summary>Her kare çağrılır: bekleyen cevaplar ve boşta sohbet.</summary>
        public static void Tick(GameManager gm)
        {
            float now = Time.unscaledTime;
            if (Pending != null && now >= PendingAt) { Say(Pending, "respond", true, false); Pending = null; }
            for (int i = Recent.Count - 1; i >= 0; i--) if (now - Recent[i].time > 5f) Recent.RemoveAt(i);

            // boşta sohbet: kimse fark edilmiyorken ve alarm yokken arada bir
            if (gm.AlarmActive || gm.PlanMode || gm.GameOver || gm.Victory) return;
            if (now - lastAnyTime < 28f) return;
            foreach (var e in gm.Enemies) if (e != null && e.IsDetectingPlayer) return;
            var speakers = new List<PlayerUnit>();
            foreach (var p in gm.Players) if (p != null && !p.IsDead && NearestAwakeEnemy(p.transform.position) > 10f) speakers.Add(p);
            if (speakers.Count == 0) return;
            Say(speakers[rng.Next(speakers.Count)], "idle", true, false);
            lastAnyTime = now;
        }

        static float NearestAwakeEnemy(Vector3 p)
        {
            var gm = GameManager.Instance;
            float best = float.MaxValue;
            if (gm == null) return best;
            foreach (var e in gm.Enemies)
            {
                if (e == null || e.IsDown) continue;
                Vector3 d = e.transform.position - p; d.y = 0f;
                best = Mathf.Min(best, d.magnitude);
            }
            return best;
        }
    }
}
