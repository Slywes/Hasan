using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

// Merkezi tuş atama (M6): her eylemin klavye tuşu PlayerPrefs'te ("tus_<eylem>"), menüden değiştirilir.
// Kumanda (gamepad) her eylem için sabit bir düğmeye bağlıdır; sol çubuk hareket, sağ çubuk bakış, tetikler ateş/nişan.
public static class Tuslar
{
    public struct Eylem { public string id, ad, adEn; public Key varsayilan; public System.Func<Gamepad, ButtonControl> kol; }

    public static readonly Eylem[] HEPSI =
    {
        new Eylem { id = "ileri",   ad = "İleri",               adEn = "Forward",          varsayilan = Key.W },
        new Eylem { id = "geri",    ad = "Geri",                adEn = "Back",             varsayilan = Key.S },
        new Eylem { id = "sol",     ad = "Sol",                 adEn = "Left",             varsayilan = Key.A },
        new Eylem { id = "sag",     ad = "Sağ",                 adEn = "Right",            varsayilan = Key.D },
        new Eylem { id = "kos",     ad = "Koş",                 adEn = "Sprint",           varsayilan = Key.LeftShift, kol = g => g.leftStickButton },
        new Eylem { id = "comel",   ad = "Çömel",               adEn = "Crouch",           varsayilan = Key.LeftCtrl,  kol = g => g.buttonEast },
        new Eylem { id = "yuzustu", ad = "Yüzüstü yat",         adEn = "Prone",            varsayilan = Key.Z,         kol = g => g.dpad.down },
        new Eylem { id = "atla",    ad = "Engel aş",            adEn = "Vault",            varsayilan = Key.Space,     kol = g => g.buttonSouth },
        new Eylem { id = "egilsol", ad = "Sola eğil",           adEn = "Lean left",        varsayilan = Key.Q,         kol = g => g.leftShoulder },
        new Eylem { id = "egilsag", ad = "Sağa eğil",           adEn = "Lean right",       varsayilan = Key.E,         kol = g => g.rightShoulder },
        new Eylem { id = "etkiles", ad = "Etkileşim / bağır",   adEn = "Interact / shout", varsayilan = Key.F,         kol = g => g.buttonWest },
        new Eylem { id = "sarjor",  ad = "Şarjör",              adEn = "Reload",           varsayilan = Key.R,         kol = g => g.buttonNorth },
        new Eylem { id = "tekme",   ad = "Tekme",               adEn = "Kick",             varsayilan = Key.V,         kol = g => g.rightStickButton },
        new Eylem { id = "bomba",   ad = "Bomba fırlat",        adEn = "Throw grenade",    varsayilan = Key.G,         kol = g => g.dpad.right },
        new Eylem { id = "bombatur",ad = "Bomba türü",          adEn = "Grenade type",     varsayilan = Key.H,         kol = g => g.dpad.left },
        new Eylem { id = "gece",    ad = "Gece görüşü",         adEn = "Night vision",     varsayilan = Key.N,         kol = g => g.dpad.up },
        new Eylem { id = "fener",   ad = "Fener",               adEn = "Flashlight",       varsayilan = Key.L },
        new Eylem { id = "susturucu",ad = "Susturucu",          adEn = "Suppressor",       varsayilan = Key.T },
        new Eylem { id = "serbest", ad = "Serbest bakış",       adEn = "Free look",        varsayilan = Key.LeftAlt },
        new Eylem { id = "skor",    ad = "Skor / durum",        adEn = "Scoreboard",       varsayilan = Key.Tab,       kol = g => g.selectButton },
    };

    static readonly Dictionary<string, Key> onbellek = new Dictionary<string, Key>();
    static Eylem Bul(string id) { foreach (var e in HEPSI) if (e.id == id) return e; return default; }

    public static Key Tus(string id)
    {
        if (onbellek.TryGetValue(id, out var k)) return k;
        var e = Bul(id); k = (Key)PlayerPrefs.GetInt("tus_" + id, (int)e.varsayilan); onbellek[id] = k; return k;
    }
    public static void Ata(string id, Key k) { PlayerPrefs.SetInt("tus_" + id, (int)k); onbellek[id] = k; PlayerPrefs.Save(); }
    public static void Sifirla() { foreach (var e in HEPSI) PlayerPrefs.DeleteKey("tus_" + e.id); onbellek.Clear(); }
    public static string TusAdi(string id) { var k = Tus(id); var kb = Keyboard.current; return kb != null && k != Key.None ? kb[k].displayName : k.ToString(); }

    static KeyControl K(string id) { var kb = Keyboard.current; var k = Tus(id); return kb != null && k != Key.None ? kb[k] : null; }
    static ButtonControl G(string id) { var g = Gamepad.current; var e = Bul(id); return g != null && e.kol != null ? e.kol(g) : null; }

    public static bool Basili(string id) { var k = K(id); var g = G(id); return (k != null && k.isPressed) || (g != null && g.isPressed); }
    public static bool Basildi(string id) { var k = K(id); var g = G(id); return (k != null && k.wasPressedThisFrame) || (g != null && g.wasPressedThisFrame); }
    public static bool Birakildi(string id) { var k = K(id); var g = G(id); return (k != null && k.wasReleasedThisFrame) || (g != null && g.wasReleasedThisFrame); }

    /// <summary>Hareket ekseni: WASD (atanmış) + sol çubuk.</summary>
    public static Vector2 Hareket()
    {
        var v = new Vector2((Basili("sag") ? 1 : 0) - (Basili("sol") ? 1 : 0), (Basili("ileri") ? 1 : 0) - (Basili("geri") ? 1 : 0));
        var g = Gamepad.current; if (g != null) { var s = g.leftStick.ReadValue(); if (s.sqrMagnitude > 0.04f) v += s; }
        return Vector2.ClampMagnitude(v, 1f);
    }
    /// <summary>Kumanda sağ çubuğundan bakış (derece/sn ölçeğinde fare deltasına eşdeğer piksel).</summary>
    public static Vector2 KolBakis(float dt)
    {
        var g = Gamepad.current; if (g == null) return Vector2.zero;
        var s = g.rightStick.ReadValue(); if (s.sqrMagnitude < 0.02f) return Vector2.zero;
        s *= s.magnitude;   // ince ayar için eğri
        return s * 900f * dt;
    }
    public static bool Ates => (Mouse.current != null && Mouse.current.leftButton.isPressed) || (Gamepad.current != null && Gamepad.current.rightTrigger.isPressed);
    public static bool AtesBasildi => (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) || (Gamepad.current != null && Gamepad.current.rightTrigger.wasPressedThisFrame);
    public static bool TestNisan;   // otomatik test: sağ tık basılı say
    public static bool Nisan => TestNisan || (Mouse.current != null && Mouse.current.rightButton.isPressed) || (Gamepad.current != null && Gamepad.current.leftTrigger.isPressed);
    public static bool KolVar => Gamepad.current != null;
}
