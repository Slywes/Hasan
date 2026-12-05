using System.Collections.Generic;
using UnityEngine;

namespace IstanbulGolgeleri
{
    /// <summary>
    /// Zorluk (D3 modeli, sade): koni ve görüş kuralları HİÇ değişmez (tutarlılık). Değişen: tespit hızı,
    /// muhafızın nişan alma süresi, karakter canı ve fazladan mermi. F2 ile değiştirilir, kalıcıdır.
    /// Can ve mermi farkı bir sonraki başlatmada (R) uygulanır.
    /// </summary>
    public static class Difficulty
    {
        public enum Level { Kolay, Normal, Zor }
        const string Key = "IstanbulGolgeleri_Zorluk";

        public static Level Current
        {
            get { return (Level)Mathf.Clamp(PlayerPrefs.GetInt(Key, 1), 0, 2); }
            set { PlayerPrefs.SetInt(Key, (int)value); PlayerPrefs.Save(); }
        }

        public static float DetectMul => Current == Level.Kolay ? 0.7f : Current == Level.Zor ? 1.5f : 1f;
        public static float AimMul => Current == Level.Kolay ? 1.4f : Current == Level.Zor ? 0.75f : 1f;
        public static int HealthBonus => Current == Level.Kolay ? 1 : Current == Level.Zor ? -1 : 0;
        public static int AmmoBonus => Current == Level.Kolay ? 1 : 0;
        public static string Name => Current == Level.Kolay ? "Kolay" : Current == Level.Zor ? "Zor" : "Normal";

        public static string Describe()
        {
            switch (Current)
            {
                case Level.Kolay: return "Kolay: tespit %30 yavaş, muhafızlar geç nişan alır, +1 can, +1 mermi.";
                case Level.Zor: return "Zor: tespit %50 hızlı, muhafızlar çabuk nişan alır, −1 can.";
                default: return "Normal: türün dengeli ayarı.";
            }
        }

        public static void Cycle() { Current = (Level)(((int)Current + 1) % 3); }
    }

    /// <summary>Görev sonu rozetleri (rıhtım testi). Kazanılanlar kalıcı olarak saklanır.</summary>
    public static class Badges
    {
        public class Badge { public string id, name, desc; public bool earned, everEarned; }

        public static List<Badge> Evaluate(GameManager gm)
        {
            var list = gm.badgeSet == "ch1" ? new List<Badge>
            {
                Make("ch1_hayalet", "Gölgedeki Adam", "Hiç alarm olmadan bitir.", gm.AlarmCount == 0),
                Make("ch1_kansiz", "Kansız", "Kimseyi öldürmeden bitir.", gm.Kills == 0 && gm.Accidents == 0),
                Make("ch1_hasan", "Geride Kimse Kalmaz", "Hasan'ın naaşını Nuri Baba'nın el arabasına taşı.", gm.OptionalDone),
                Make("ch1_karanlik", "Karanlık Bizim", "En az 5 fener söndür.", gm.LampsOut >= 5),
                Make("ch1_yoklama", "Yoklamada Tam", "Hiçbir yoklamada eksik muhafız çıkmasın.", gm.RollCallCaught == 0),
                Make("ch1_yukaridan", "Yukarıdan Selam", "Subayı damdan atlayarak indir.", gm.FlagOfficerFromAbove),
                Make("ch1_kader", "Kader de Bizden Yana", "En az 2 muhafızı kazayla indir.", gm.Accidents >= 2),
                Make("ch1_saat", "Sabaha Kadar Değil", "12 dakikanın altında bitir.", gm.PlayTime < 720f),
                Make("ch1_kafes", "Kafes Açıldı", "Karaköy'deki tutukluları serbest bırak.", Ch1State.PrisonersFreed),
                Make("ch1_bildiri", "Bu Şehir Uyumaz", "Bütün işgal bildirilerini yırt.", Ch1State.PostersTotal > 0 && Ch1State.PostersTorn >= Ch1State.PostersTotal),
                Make("ch1_not", "Fransızca Bilen", "Bütün gizli notları oku.", gm.SecretsTotal > 0 && gm.SecretsFound >= gm.SecretsTotal),
                Make("ch1_lagim", "Lağım Faresi", "Lağımdan Liman İdaresi'ne geç.", Ch1State.SewerUsed),
                Make("ch1_kayik", "Kayıkçının Dostu", "Yorgo'nun kayığıyla Liman'ın arkasına geç.", Ch1State.BoatUsed),
            } : new List<Badge>
            {
                Make("hayalet", "Hayalet", "Hiç alarm olmadan bitir.", gm.AlarmCount == 0),
                Make("kansiz", "Kansız", "Kimseyi öldürmeden bitir (bayıltmak serbest).", gm.Kills == 0 && gm.Accidents == 0),
                Make("kader", "Kader de Bizden Yana", "En az 2 muhafızı kazayla indir.", gm.Accidents >= 2),
                Make("yukaridan", "Yukarıdan Selam", "Subayı çatıdan atlayarak indir.", gm.FlagOfficerFromAbove),
                Make("kahve", "Bir Fincan Kahve", "Leyla'nın sohbete tuttuğu bir muhafızı indir.", gm.FlagCharmTakedown),
                Make("aynianda", "Aynı Anda", "3 muhafızı 1 saniye içinde etkisiz hâle getir.", gm.FlagTriple),
                Make("saat", "Saat Gibi", "10 dakikanın altında bitir.", gm.PlayTime < 600f),
                Make("not", "Fransızca Bilen", "Gizli notu oku.", gm.SecretsTotal > 0 && gm.SecretsFound >= gm.SecretsTotal),
            };
            foreach (var b in list)
            {
                string k = "IstanbulGolgeleri_Rozet_" + b.id;
                if (b.earned) { PlayerPrefs.SetInt(k, 1); }
                b.everEarned = PlayerPrefs.GetInt(k, 0) == 1;
            }
            PlayerPrefs.Save();
            return list;
        }

        static Badge Make(string id, string name, string desc, bool earned) => new Badge { id = id, name = name, desc = desc, earned = earned };
    }
}
