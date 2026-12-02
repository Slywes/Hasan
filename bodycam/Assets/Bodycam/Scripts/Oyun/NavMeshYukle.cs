using UnityEngine;
using UnityEngine.AI;

// Editörde pişirilen NavMesh verisini sahne açılınca yükler (botların NavMeshAgent'larından önce).
[DefaultExecutionOrder(-1000)]
public class NavMeshYukle : MonoBehaviour
{
    public NavMeshData veri;
    NavMeshDataInstance ornek;
    void Awake() { if (veri && !ornek.valid) ornek = NavMesh.AddNavMeshData(veri); }
    void OnEnable() { if (veri && !ornek.valid) ornek = NavMesh.AddNavMeshData(veri); }
    void OnDisable() { ornek.Remove(); }
}
