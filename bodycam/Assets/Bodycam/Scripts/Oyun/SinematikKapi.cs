using UnityEngine;

/// <summary>Sinematikte kapı: verilen anda açılır (oyunda Kapi.Ac ile, editör kaydında kanat doğrudan döner); sinematik bitince kapanır.</summary>
public class SinematikKapi : MonoBehaviour, ISinematikZaman
{
    public Kapi kapi; public float acT = 0f, sure = 1.2f, derece = 95f; public Vector3 acanYonu = Vector3.forward;
    bool acildi;
    public void Uygula(float t)
    {
        if (!kapi || !kapi.kanat) return;
        if (Application.isPlaying) { if (!acildi && t >= acT) { acildi = true; kapi.Ac(kapi.transform.position - acanYonu, derece, derece / sure); } }
        else { float u = Mathf.Clamp01((t - acT) / sure); u = u * u * (3 - 2 * u); kapi.kanat.localRotation = Quaternion.Euler(0, derece * u, 0); }
    }
    public void Bitti() { if (kapi) kapi.Kapat(); }
}
