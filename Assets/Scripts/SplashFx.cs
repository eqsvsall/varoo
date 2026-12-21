using UnityEngine;

namespace Frenix
{
    /// <summary>
    /// Cipratan air dari tiap mesin: semburan (rooster tail) ke belakang-atas dan buih
    /// di permukaan. Jumlah mengikuti dorongan dan kecepatan mesin itu sendiri.
    /// </summary>
    public class SplashFx : MonoBehaviour
    {
        EngineUnit unit;
        ParticleSystem spray, foam;

        public static void Attach(EngineUnit u)
        {
            var fx = u.gameObject.AddComponent<SplashFx>();
            fx.Init(u);
        }

        void Init(EngineUnit u)
        {
            unit = u;
            var mat = Resources.Load<Material>("Generated/Particle");
            Transform parent = u.boat.transform;

            spray = Make("Spray_" + u.name, parent, mat, 500);
            var m = spray.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.0f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(3f, 7.5f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.42f);
            m.startColor = new Color(0.92f, 0.97f, 1f, 0.75f);
            m.gravityModifier = 1.6f;
            var sh = spray.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 16f;
            sh.radius = 0.10f;
            var col = spray.colorOverLifetime;
            col.enabled = true;
            col.color = FadeOut(1f);
            var size = spray.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.4f));
            var inh = spray.inheritVelocity;
            inh.enabled = true;
            inh.mode = ParticleSystemInheritVelocityMode.Initial;
            inh.curve = 0.35f;
            spray.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.Billboard;
            spray.Play();

            foam = Make("Foam_" + u.name, parent, mat, 400);
            var fm = foam.main;
            fm.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4.0f);
            fm.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.4f);
            fm.startSize = new ParticleSystem.MinMaxCurve(0.7f, 1.4f);
            fm.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.283f);
            fm.startColor = new Color(0.9f, 0.97f, 1f, 0.55f);
            fm.gravityModifier = 0f;
            var fsh = foam.shape;
            fsh.shapeType = ParticleSystemShapeType.Sphere;
            fsh.radius = 0.15f;
            var fcol = foam.colorOverLifetime;
            fcol.enabled = true;
            fcol.color = FadeOut(0.9f);
            var fsize = foam.sizeOverLifetime;
            fsize.enabled = true;
            fsize.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 3.4f));
            foam.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            foam.Play();
        }

        static ParticleSystem Make(string name, Transform parent, Material mat, int max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max;
            var em = ps.emission;
            em.rateOverTime = 0f;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
            return ps;
        }

        static Gradient FadeOut(float startAlpha)
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(startAlpha, 0f), new GradientAlphaKey(startAlpha * 0.8f, 0.25f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        void LateUpdate()
        {
            if (unit == null || spray == null) return;
            Vector3 p = unit.propPoint.position;
            float wh = WaterWaves.Height(p.x, p.z);

            Vector3 f = unit.boat.transform.forward; f.y = 0f; f.Normalize();
            float speed01 = Mathf.Clamp01(unit.boat.SpeedMS / 18f);
            float power = unit.inWater * Mathf.Clamp01(unit.load * 1.4f + speed01 * 0.3f);

            var st = spray.transform;
            st.position = new Vector3(p.x, wh + 0.05f, p.z) - f * 0.25f;
            st.rotation = Quaternion.LookRotation(-f * 0.75f + Vector3.up * 0.65f);
            var e = spray.emission;
            e.rateOverTime = power * (40f + 240f * speed01);
            var sm = spray.main;
            float k = 0.7f + 0.9f * speed01;
            sm.startSpeed = new ParticleSystem.MinMaxCurve(3f * k, 7.5f * k);

            foam.transform.position = new Vector3(p.x, wh + 0.04f, p.z);
            var fe = foam.emission;
            fe.rateOverTime = power * (10f + 45f * speed01);
        }
    }
}
