using UnityEngine;

/// <summary>Mermi alabilen her şey (asker botları, oyuncu): hasar, isabet noktası, mermi yönü, ateş edenin takımı.</summary>
public interface IVurulabilir
{
    void Vur(float hasar, Vector3 nokta, Vector3 yon, int takim);
    int Takim { get; }
}
