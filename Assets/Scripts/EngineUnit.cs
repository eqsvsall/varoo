using UnityEngine;

namespace Frenix
{
    /// <summary>Satu mesin tempel. Dorongan dan kecepatan puncaknya sendiri-sendiri.</summary>
    public class EngineUnit : MonoBehaviour
    {
        public EngineSpec spec;
        public Transform propPoint;
        public BoatController boat;

        /// <summary>0..1, seberapa terbenam baling-baling.</summary>
        public float inWater;
        /// <summary>0..1, dorongan saat ini dibanding maksimum.</summary>
        public float load;
        /// <summary>0..1 untuk suara dan indikator.</summary>
        public float rpm;
        /// <summary>Kecepatan perahu yang dihitung terhadap mesin ini, m/s.</summary>
        public float speedMS;

        float angle;

        void Update()
        {
            // Mesin tempel menoleh berlawanan arah belok: baling-baling mendorong buritan ke sisi sebaliknya.
            float target = -boat.steer * boat.maxEngineAngle;
            angle = Mathf.Lerp(angle, target, 1f - Mathf.Exp(-9f * Time.deltaTime));
            transform.localRotation = Quaternion.Euler(0f, angle, 0f);
            float goal = Mathf.Abs(boat.throttle) * 0.85f + 0.15f * Mathf.Clamp01(boat.SpeedMS / spec.topSpeed);
            rpm = Mathf.Lerp(rpm, goal, 1f - Mathf.Exp(-3.5f * Time.deltaTime));
        }

        public void Apply(Rigidbody rb, float throttle, float forwardSpeed)
        {
            Vector3 p = propPoint.position;
            float depth = WaterWaves.Height(p.x, p.z) - p.y;
            inWater = Mathf.Clamp01((depth + 0.02f) / 0.15f);
            speedMS = forwardSpeed;

            float f;
            if (throttle >= 0f)
                f = throttle * spec.maxThrust * Mathf.Clamp01(1f - Mathf.Max(0f, forwardSpeed) / spec.topSpeed);
            else
                f = throttle * spec.maxThrust * 0.45f * Mathf.Clamp01(1f - Mathf.Max(0f, -forwardSpeed) / (spec.topSpeed * 0.3f));
            f *= inWater;
            load = Mathf.Abs(f) / spec.maxThrust;
            if (Mathf.Abs(f) > 0.01f)
                rb.AddForceAtPosition(transform.forward * f, p);
        }
    }
}
