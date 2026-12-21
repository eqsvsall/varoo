using UnityEngine;

namespace Frenix
{
    /// <summary>
    /// Gelombang air. Konstanta HARUS sama dengan FrenixWater.shader supaya perahu
    /// mengapung di permukaan yang sama dengan yang digambar.
    /// </summary>
    public static class WaterWaves
    {
        // dir.x, dir.y, k (bilangan gelombang), amplitudo, kecepatan fase
        static readonly Vector4[] W =
        {
            new Vector4(0.8f, 0.6f, 0.35f, 0.18f),
            new Vector4(-0.5f, 0.87f, 0.52f, 0.11f),
            new Vector4(0.2f, -0.98f, 0.90f, 0.06f),
            new Vector4(-0.95f, -0.3f, 1.60f, 0.03f),
        };
        static readonly float[] Speed = { 1.1f, 1.4f, 1.9f, 2.6f };

        /// <summary>Skala tinggi gelombang (0.5 tenang … 1.6 berombak).</summary>
        public static float Scale = 1f;
        /// <summary>Waktu bersama; dikirim juga ke shader (_FrenixTime).</summary>
        public static float Time;

        public static float Height(float x, float z)
        {
            float h = 0f;
            for (int i = 0; i < W.Length; i++)
            {
                Vector2 d = new Vector2(W[i].x, W[i].y).normalized;
                float phase = W[i].z * (d.x * x + d.y * z) + Speed[i] * Time;
                h += W[i].w * Mathf.Sin(phase);
            }
            return h * Scale;
        }
    }
}
