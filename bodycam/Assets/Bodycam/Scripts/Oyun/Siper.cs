using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Siper arama: tehdidin göremediği (çömelik baş yüksekliğinde engel arkası), ama bir adım yana ya da ayağa kalkınca
// tehdidi görebilen (bakma noktası) yakın yol ağı noktaları. Alçak siper: ayağa kalkarak, yüksek siper: yana çıkarak bakılır.
public static class Siper
{
    public struct Nokta { public Vector3 gizlen, bak; public bool alcak; public float puan; }
    const float COMEL_BAS = 1.0f, AYAKTA_BAS = 1.55f;
    static readonly List<Vector3> aday = new List<Vector3>();

    static bool Gorur(Vector3 goz, Vector3 hedef)
    {
        if (!Physics.Linecast(goz, hedef, out var h, ~0, QueryTriggerInteraction.Ignore)) return true;
        return h.collider.GetComponentInParent<IVurulabilir>() != null;   // insanlar engel sayılmaz
    }

    /// <summary>benim konumumdan en çok yaricap uzaklıkta siper; tehdit: düşmanın göğsü. Bulunamazsa false.</summary>
    public static bool Ara(Vector3 benim, Vector3 tehdit, float yaricap, out Nokta sonuc, IList<Vector3> dolu = null)
    {
        sonuc = default; float enIyi = float.MaxValue; bool var = false;
        aday.Clear();
        // tehdide göre arkada/yanda halkalar halinde 20 aday
        var geri = benim - tehdit; geri.y = 0; geri = geri.sqrMagnitude > 0.01f ? geri.normalized : Vector3.forward;
        for (int halka = 1; halka <= 3; halka++)
            for (int i = 0; i < 8; i++)
            {
                float aci = i * 45f + halka * 15f, r = yaricap * halka / 3f;
                var p = benim + Quaternion.Euler(0, aci, 0) * geri * r;
                if (NavMesh.SamplePosition(p, out var nh, 1.2f, ~0)) aday.Add(nh.position);
            }
        aday.Add(benim);
        foreach (var p in aday)
        {
            if (dolu != null) { bool yakin = false; foreach (var d in dolu) if ((d - p).sqrMagnitude < 1.2f * 1.2f) { yakin = true; break; } if (yakin) continue; }
            var comel = p + Vector3.up * COMEL_BAS;
            if (Gorur(comel, tehdit)) continue;                         // çömelince de görünüyor: siper değil
            float m = Vector3.Distance(p, tehdit); if (m < 5f) continue;     // dibinde siper olmaz
            bool alcak = Gorur(p + Vector3.up * AYAKTA_BAS, tehdit);
            Vector3 bak = p; bool bakabilir = alcak;
            if (!alcak)
            {   // yüksek engel: yana bir adım çıkınca görüyor mu
                var yan = Vector3.Cross(Vector3.up, (tehdit - p).normalized);
                foreach (float s in new[] { 0.75f, -0.75f, 1.2f, -1.2f })
                {
                    var q = p + yan * s;
                    if (!NavMesh.SamplePosition(q, out var qh, 0.4f, ~0)) continue;
                    if (Gorur(qh.position + Vector3.up * AYAKTA_BAS, tehdit)) { bak = qh.position; bakabilir = true; break; }
                }
            }
            if (!bakabilir) continue;
            float yol = Vector3.Distance(benim, p);
            float puan = yol * 1.0f + Mathf.Abs(m - 16f) * 0.15f + (alcak ? 0f : 0.6f);
            if (puan < enIyi) { enIyi = puan; sonuc = new Nokta { gizlen = p, bak = bak, alcak = alcak, puan = puan }; var = true; }
        }
        return var;
    }

    /// <summary>Yandan sarma noktası: hedefin yanında (bot-hedef doğrusuna dik), hedefe 7–11 m, yol ağında, yolu çok uzun değil.</summary>
    public static bool SarmaNoktasi(Vector3 benim, Vector3 hedef, out Vector3 nokta)
    {
        nokta = default;
        var d = hedef - benim; d.y = 0; if (d.sqrMagnitude < 4f) return false; d.Normalize();
        var yan = Vector3.Cross(Vector3.up, d);
        float direkt = Vector3.Distance(benim, hedef);
        var yol = new NavMeshPath(); float enIyi = float.MaxValue; bool var = false;
        foreach (float s in new[] { 1f, -1f })
            foreach (float r in new[] { 9f, 7f, 11f })
            {
                var p = hedef + yan * s * r - d * 2f;
                if (!NavMesh.SamplePosition(p, out var h, 2.5f, ~0)) continue;
                if (!NavMesh.CalculatePath(benim, h.position, ~0, yol) || yol.status != NavMeshPathStatus.PathComplete) continue;
                float L = 0; for (int k = 1; k < yol.corners.Length; k++) L += Vector3.Distance(yol.corners[k - 1], yol.corners[k]);
                if (L > direkt * 2.6f + 8f) continue;
                if (L < enIyi) { enIyi = L; nokta = h.position; var = true; }
            }
        return var;
    }

    /// <summary>Bomba atış hızı: p'den hedefe, verilen açıyla (derece) ulaşan ilk hız (bulunamazsa düz atış).</summary>
    public static Vector3 AtisHizi(Vector3 p, Vector3 hedef, float aciDer = 38f)
    {
        var d = hedef - p; float yuk = d.y; d.y = 0; float x = d.magnitude; if (x < 0.5f) return Vector3.up * 3f;
        float a = aciDer * Mathf.Deg2Rad, g = 9.81f;
        float pay = 2f * Mathf.Cos(a) * Mathf.Cos(a) * (x * Mathf.Tan(a) - yuk);
        if (pay <= 0.01f) return d.normalized * 12f + Vector3.up * 4f;
        float v = Mathf.Sqrt(g * x * x / pay); v = Mathf.Min(v, 18f);
        return d.normalized * v * Mathf.Cos(a) + Vector3.up * v * Mathf.Sin(a);
    }
}
