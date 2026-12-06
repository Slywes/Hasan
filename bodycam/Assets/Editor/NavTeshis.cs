using UnityEngine; using UnityEditor; using UnityEngine.AI; using System.Linq;
// Yol ağı teşhisi: haritayı kurar, NavMesh'i yükler, doğma noktalarından orta noktalara yol var mı bakar.
public static class NavTeshis
{
    public static void Calis() => Calis(0);
    public static void CalisIstasyon() => Calis(1);
    static void Calis(int h)
    {
        OyunKur.Kur(h);
        var y = Object.FindFirstObjectByType<NavMeshYukle>(); if (!y || !y.veri) { Debug.LogError("NAV veri yok"); return; }
        NavMesh.RemoveAllNavMeshData(); NavMesh.AddNavMeshData(y.veri);
        var mac = Object.FindFirstObjectByType<TakimMaci>();
        foreach (var bot in Object.FindObjectsByType<Bot>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (bot.rota == null || bot.rota.Length == 0) continue;
            var bas = bot.transform.position; NavMesh.SamplePosition(bas, out var hb, 3f, ~0);
            var yol = new NavMeshPath(); var onceki = hb.position; string rapor = "";
            foreach (var w in bot.rota)
            {
                bool ok = NavMesh.SamplePosition(w, out var hw, 2f, ~0);
                NavMesh.CalculatePath(onceki, ok ? hw.position : w, ~0, yol);
                rapor += $" -> {w:F0}:{(ok ? "" : "ÖRNEKYOK ")}{yol.status}";
                if (yol.status == NavMeshPathStatus.PathComplete) onceki = hw.position;
            }
            Debug.Log($"NAV {bot.name} bas={bas:F1}{rapor}");
        }
        Debug.Log("TAMAM nav teshis");
    }
}
