using UnityEngine;
using UnityEngine.AI;

// Editörde pişirilen NavMesh verisini sahne açılınca yükler.
public class NavMeshYukle : MonoBehaviour
{
    public NavMeshData veri;
    NavMeshDataInstance ornek;
    void OnEnable() { if (veri) ornek = NavMesh.AddNavMeshData(veri); }
    void OnDisable() { ornek.Remove(); }
}
