using System.Collections.Generic;
using UnityEngine;

namespace Frenix
{
    /// <summary>
    /// Suara mesin dan deru air, dibuat secara prosedural (tanpa file audio) memakai Unity Audio.
    /// Tiap mesin punya nada sendiri mengikuti rpm-nya.
    /// </summary>
    public class EngineAudio : MonoBehaviour
    {
        BoatController boat;
        readonly List<AudioSource> engineSources = new List<AudioSource>();
        AudioSource water;
        static AudioClip engineClip, waterClip;

        public static void Attach(BoatController b)
        {
            var a = b.gameObject.AddComponent<EngineAudio>();
            a.boat = b;
            a.Build();
        }

        void Build()
        {
            if (engineClip == null) engineClip = MakeEngineClip();
            if (waterClip == null) waterClip = MakeWaterClip();

            for (int i = 0; i < boat.engines.Count; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.clip = engineClip;
                s.loop = true;
                s.spatialBlend = 0f;
                s.volume = 0f;
                s.playOnAwake = false;
                s.Play();
                engineSources.Add(s);
            }
            water = gameObject.AddComponent<AudioSource>();
            water.clip = waterClip;
            water.loop = true;
            water.spatialBlend = 0f;
            water.volume = 0f;
            water.Play();
        }

        void Update()
        {
            float n = Mathf.Max(1, engineSources.Count);
            for (int i = 0; i < engineSources.Count; i++)
            {
                var e = boat.engines[i];
                var s = engineSources[i];
                float detune = 1f + i * 0.045f;
                s.pitch = (0.65f + e.rpm * 1.9f) * detune;
                s.volume = (0.10f + 0.42f * e.rpm) / Mathf.Sqrt(n);
            }
            float sp = Mathf.Clamp01(boat.SpeedMS / 16f);
            water.volume = 0.04f + 0.38f * sp;
            water.pitch = 0.8f + 0.5f * sp;
        }

        // 55 Hz tepat 55 siklus per detik -> loop mulus
        static AudioClip MakeEngineClip()
        {
            const int rate = 44100;
            var data = new float[rate];
            float[] amp = { 1f, 0.62f, 0.46f, 0.30f, 0.20f, 0.12f };
            var rnd = new System.Random(5);
            float norm = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)rate, v = 0f;
                for (int h = 0; h < amp.Length; h++) v += amp[h] * Mathf.Sin(2f * Mathf.PI * 55f * (h + 1) * t);
                // getaran pembakaran: modulasi amplitudo 4x per siklus
                v *= 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 55f * 0.5f * t);
                v += ((float)rnd.NextDouble() * 2f - 1f) * 0.12f;
                data[i] = v;
                norm = Mathf.Max(norm, Mathf.Abs(v));
            }
            for (int i = 0; i < data.Length; i++) data[i] /= norm;
            var clip = AudioClip.Create("engine", data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip MakeWaterClip()
        {
            const int rate = 22050;
            var data = new float[rate * 2];
            var rnd = new System.Random(9);
            float lp = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float n = (float)rnd.NextDouble() * 2f - 1f;
                lp += (n - lp) * 0.18f;
                data[i] = lp;
            }
            // sambung ujung agar tidak berklik
            int fade = 512;
            for (int i = 0; i < fade; i++)
            {
                float k = i / (float)fade;
                data[i] = Mathf.Lerp(data[data.Length - fade + i], data[i], k);
            }
            float max = 0.0001f;
            for (int i = 0; i < data.Length; i++) max = Mathf.Max(max, Mathf.Abs(data[i]));
            for (int i = 0; i < data.Length; i++) data[i] /= max;
            var clip = AudioClip.Create("water", data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
