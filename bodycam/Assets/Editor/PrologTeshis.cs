using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Teşhis: bodrum merdiveni çevresindeki nesneler (ad, sınır, çarpıştırıcı) ve merdiven ekseni boyunca yol ağı örnekleri.</summary>
public static class PrologTeshis
{
    public static void Merdiven()
    {
        EditorSceneManager.OpenScene("Assets/Vanta/Scenes/Prolog.unity");
        var alan = new Bounds(new Vector3(72f, -1.5f, 22.5f), new Vector3(7f, 8f, 8f));
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (!alan.Intersects(r.bounds)) continue;
            var c = r.GetComponent<Collider>();
            Debug.Log($"TESHIS nesne {r.name} merkez={r.bounds.center:F2} boyut={r.bounds.size:F2} carp={(c ? c.GetType().Name + (c.enabled ? "" : "(kapalı)") : "yok")}");
        }
        var nav = AssetDatabase.LoadAssetAtPath<UnityEngine.AI.NavMeshData>("Assets/Bodycam/Navigasyon/_NavMesh.asset");
        if (!nav) { Debug.Log("TESHIS navmesh yok"); EditorApplication.Exit(0); return; }
        var ek = UnityEngine.AI.NavMesh.AddNavMeshData(nav);
        for (float z = 26f; z >= 19.6f; z -= 0.4f)
        {
            Physics.Raycast(new Vector3(72f, 5f, z), Vector3.down, out var y, 20f, ~0, QueryTriggerInteraction.Ignore);
            var p = y.collider ? y.point : new Vector3(72f, 0f, z);
            bool var_ = UnityEngine.AI.NavMesh.SamplePosition(p, out var h, 0.6f, ~0);
            Debug.Log($"TESHIS z={z:F1} zemin={(y.collider ? y.collider.name + "@" + y.point.y.ToString("F2") : "-")} nav={(var_ ? h.position.ToString("F2") : "yok")}");
        }
        UnityEngine.AI.NavMesh.RemoveNavMeshData(ek);
        EditorApplication.Exit(0);
    }
}
