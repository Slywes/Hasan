using UnityEngine;

namespace IstanbulGolgeleri
{
    /// <summary>
    /// v2.0 · Hamal küfesi (Haldun): rıhtımdaki yük yığınlarında durur. Haldun sırtlayınca gündüz hamal sanılır:
    /// sivil bölgede ve kontrol noktasında muhafızlar dönüp bakmaz (hamal yük taşır, geçer); Liman İdaresi avlusu, karakol ve kule yine yasaktır.
    /// Subay 6 m'den tanır. Koşmak, çömelmek, ceset taşımak, yetenek kullanmak küfeyi düşürür. Herhangi bir yük yığınına tıklayınca bırakır.
    /// Akşam ezanıyla liman kapanır: yasakta küfe işe yaramaz.
    /// </summary>
    public class HamalKufesi : Interactable
    {
        public override bool CanUse(PlayerUnit u) => u != null && u.strong && u.Carrying.Count == 0 && (u.Hamal || GunSaati.Instance == null || !GunSaati.Instance.Yasak);

        public override string WhyNot(PlayerUnit u)
        {
            if (u == null) return null;
            if (!u.strong) return "Küfeyi ancak Haldun sırtlar.";
            if (GunSaati.Instance != null && GunSaati.Instance.Yasak) return "Yasakta liman kapalı: hamal olmaz.";
            return null;
        }

        public override void Use(PlayerUnit u)
        {
            u.SetHamal(!u.Hamal);
            AudioManager.Instance?.Play("thud", transform.position, 0.5f);
            if (u.Hamal)
            {
                GameManager.Instance.Push(u.displayName + " küfeyi sırtladı: gündüz hamal sanılır, kontrol noktasından geçer. Koşma, çömelme, saldırma; subay 6 m'den tanır. Liman İdaresi, karakol ve kule yine yasak.", ToastKind.Good);
                Barks.Script(u.displayName, u.color, "(Bir hamal daha. Kimse hamalın yüzüne bakmaz.)", true);
            }
            else GameManager.Instance.Push(u.displayName + " küfeyi bıraktı.", ToastKind.Info);
        }

        protected override void Start() { base.Start(); label = "Hamal küfesi (Haldun: sırtla / bırak)"; useTime = 1f; }
    }
}
