namespace Frenix
{
    public struct EngineSpec
    {
        public string label;
        public float x;          // posisi lateral di transom (m)
        public float maxThrust;  // gaya dorong maksimum (N)
        public float topSpeed;   // kecepatan teoritis (m/s) di mana dorongan turun ke 0
    }

    /// <summary>Data perahu. Mesin 1 dan Mesin 2 pada versi twin sengaja berbeda kecepatannya.</summary>
    public class BoatSpec
    {
        public string name;
        public float length, beam, mass;
        public EngineSpec[] engines;

        public static readonly BoatSpec Single = new BoatSpec
        {
            name = "Mesin Tunggal",
            length = 7.0f, beam = 2.3f, mass = 1100f,
            engines = new[]
            {
                new EngineSpec { label = "MESIN", x = 0f, maxThrust = 6500f, topSpeed = 22f },
            }
        };

        public static readonly BoatSpec Twin = new BoatSpec
        {
            name = "Mesin Ganda",
            length = 8.4f, beam = 2.8f, mass = 1650f,
            engines = new[]
            {
                // Mesin 1 lebih kencang, Mesin 2 lebih lambat
                new EngineSpec { label = "MESIN 1", x = -0.72f, maxThrust = 5200f, topSpeed = 25f },
                new EngineSpec { label = "MESIN 2", x = 0.72f, maxThrust = 5200f, topSpeed = 19f },
            }
        };

        public static BoatSpec ByIndex(int i) { return i == 1 ? Twin : Single; }
    }
}
