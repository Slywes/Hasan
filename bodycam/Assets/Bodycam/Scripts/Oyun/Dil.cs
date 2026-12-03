using UnityEngine;

// Arayüz dili (M6): Türkçe / English. D("Türkçe", "English") seçili dildeki metni döndürür. Ayar: PlayerPrefs "dil" (0 TR, 1 EN).
public static class Dil
{
    public static bool En { get => PlayerPrefs.GetInt("dil", 0) == 1; set { PlayerPrefs.SetInt("dil", value ? 1 : 0); PlayerPrefs.Save(); } }
    public static string D(string tr, string en) => En ? en : tr;
}
