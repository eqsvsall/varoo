using System.Collections.Generic;
using UnityEngine;

namespace Frenix
{
    /// <summary>
    /// Fisika perahu dengan Unity Physics (Rigidbody): daya apung dari enam titik terhadap
    /// gelombang yang sama dengan shader, dorongan per mesin, hambatan air, keel (anti-selip).
    /// </summary>
    public class BoatController : MonoBehaviour
    {
        public BoatSpec spec;
        public Rigidbody body;
        public Transform[] floatPoints;
        public List<EngineUnit> engines;

        /// <summary>-1 (mundur penuh) .. 1 (maju penuh). Diisi oleh HUD.</summary>
        public float throttle;
        /// <summary>-1 (kiri penuh) .. 1 (kanan penuh). Diisi oleh setir.</summary>
        public float steer;
        public float maxEngineAngle = 24f;

        public float SpeedMS { get; private set; }
        public float SpeedKmh { get { return SpeedMS * 3.6f; } }
        public float ForwardSpeed { get; private set; }

        float kBuoy, cBuoy, c1, c2, rudder;
        float flippedTime;

        void Start()
        {
            const float draft = 0.30f;
            kBuoy = spec.mass * 9.81f / (floatPoints.Length * draft);
            cBuoy = 0.45f * 2f * Mathf.Sqrt(kBuoy * spec.mass / floatPoints.Length);
            c1 = spec.mass * 0.030f;
            c2 = spec.mass * 0.0035f;
            rudder = spec.mass * 4f;
        }

        void FixedUpdate()
        {
            Vector3 vel = body.velocity;
            Vector3 fwd = transform.forward;
            Vector3 fwdFlat = new Vector3(fwd.x, 0f, fwd.z);
            if (fwdFlat.sqrMagnitude < 1e-4f) fwdFlat = Vector3.forward;
            fwdFlat.Normalize();
            Vector3 rightFlat = new Vector3(fwdFlat.z, 0f, -fwdFlat.x);

            float fs = Vector3.Dot(vel, fwdFlat);
            ForwardSpeed = fs;
            SpeedMS = new Vector2(vel.x, vel.z).magnitude;

            // daya apung (perahu "naik" ke permukaan saat melaju / planing)
            float lift = 1f + 0.55f * Mathf.Clamp01(Mathf.Abs(fs) / 16f);
            int under = 0;
            for (int i = 0; i < floatPoints.Length; i++)
            {
                Vector3 wp = floatPoints[i].position;
                float depth = WaterWaves.Height(wp.x, wp.z) - wp.y;
                if (depth <= 0f) continue;
                under++;
                float f = kBuoy * Mathf.Min(depth, 1.2f) * lift - cBuoy * body.GetPointVelocity(wp).y;
                if (f > 0f) body.AddForceAtPosition(Vector3.up * f, wp);
            }

            float wet = under / (float)floatPoints.Length;
            if (wet > 0f)
            {
                float drag = -(c1 + c2 * Mathf.Abs(fs)) * fs;
                body.AddForce(fwdFlat * drag * wet);
                float side = Vector3.Dot(vel, rightFlat);
                body.AddForce(-rightFlat * side * spec.mass * 2.2f * wet);
            }

            for (int i = 0; i < engines.Count; i++) engines[i].Apply(body, throttle, fs);

            // sedikit bantuan kemudi supaya terasa responsif
            float sp = Mathf.Clamp01(Mathf.Abs(fs) / 7f) * (fs >= 0f ? 1f : -1f);
            body.AddTorque(Vector3.up * steer * rudder * sp * wet);

            // pulihkan kalau terbalik
            if (Vector3.Dot(transform.up, Vector3.up) < 0.15f) flippedTime += Time.fixedDeltaTime; else flippedTime = 0f;
            if (flippedTime > 2.5f) Recover();
        }

        void LateUpdate()
        {
            Vector3 f = transform.forward; f.y = 0f; f.Normalize();
            Vector3 p = transform.position;
            Shader.SetGlobalVector("_FrenixBoat", new Vector4(p.x, p.z, f.x, f.z));
            Shader.SetGlobalFloat("_FrenixBoatSpeed", Mathf.Clamp01(SpeedMS / 14f));
        }

        public void Recover()
        {
            flippedTime = 0f;
            Vector3 p = transform.position;
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            transform.SetPositionAndRotation(new Vector3(p.x, WaterWaves.Height(p.x, p.z) + 0.6f, p.z),
                Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
        }
    }
}
