namespace IstanbulGolgeleri
{
    /// <summary>
    /// Oyun kurallarını etkileyen bütün rastgelelik buradan gelir (tek tohum, durumu kayda girer).
    /// Böylece "kaydet → yükle → aynı şeyi yap" her seferinde aynı sonucu verir (determinizm, D-21/D-22).
    /// Görsel ve konuşma rastgeleliği (replik seçimi gibi) bunun dışında kalabilir.
    /// </summary>
    public static class GameRandom
    {
        public static uint State = 0x1920_0316u;

        public static void Seed(uint seed) { State = seed == 0 ? 0x9E3779B9u : seed; }

        /// <summary>xorshift32</summary>
        public static uint NextUInt()
        {
            uint x = State;
            x ^= x << 13; x ^= x >> 17; x ^= x << 5;
            State = x;
            return x;
        }

        /// <summary>[0, 1)</summary>
        public static float Value => (NextUInt() & 0xFFFFFF) / 16777216f;

        /// <summary>[min, max)</summary>
        public static int Range(int min, int max) => max <= min ? min : min + (int)(NextUInt() % (uint)(max - min));

        public static float Range(float min, float max) => min + (max - min) * Value;
    }
}
