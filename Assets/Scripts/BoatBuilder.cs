using System.Collections.Generic;
using UnityEngine;

namespace Frenix
{
    /// <summary>
    /// Membangun speedboat secara prosedural (hull V-bottom, dek, kokpit, kaca depan,
    /// outboard). Badan perahu menyesuaikan jumlah mesin: versi twin lebih lebar dan
    /// lebih panjang. Model Blender nanti bisa menggantikan ini lewat prefab.
    /// </summary>
    public static class BoatBuilder
    {
        const int Stations = 30;

        static Material Mat(string n) { return Resources.Load<Material>("Generated/" + n); }

        static void AddPart(Transform parent, string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
        }

        public static BoatController Build(BoatSpec s, Vector3 position, float yaw)
        {
            float L = s.length, B = s.beam;
            var root = new GameObject("Boat_" + s.name);
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));

            // ---------------- profil hull
            float zS = -L * 0.5f;
            System.Func<float, float> zAt = t => Mathf.Lerp(zS, L * 0.5f, t);
            System.Func<float, float> half = t =>
            {
                float u = Mathf.Clamp01((t - 0.42f) / 0.58f);
                return B * 0.5f * (1f - Mathf.Pow(u, 2.1f));
            };
            System.Func<float, float> keel = t => -Mathf.Lerp(0.44f, 0.12f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 1f, t)));
            System.Func<float, float> top = t => 0.62f + 0.40f * t * t;
            System.Func<float, float> chineY = t => Mathf.Lerp(-0.10f, 0.12f, t);

            System.Func<int, float, Vector3> P = (j, t) =>
            {
                float w = half(t), z = zAt(t);
                switch (j)
                {
                    case 0: return new Vector3(-w, top(t), z);
                    case 1: return new Vector3(-w * 0.93f, chineY(t), z);
                    case 2: return new Vector3(0f, keel(t), z);
                    case 3: return new Vector3(w * 0.93f, chineY(t), z);
                    default: return new Vector3(w, top(t), z);
                }
            };
            System.Func<Vector3, Vector3> outSide = p => p - new Vector3(0f, 0.15f, p.z);
            System.Func<Vector3, Vector3> outUp = p => Vector3.up;

            var white = new MeshBuilder();
            var blue = new MeshBuilder();
            var dark = new MeshBuilder();
            var glass = new MeshBuilder();
            var metal = new MeshBuilder();

            for (int strip = 0; strip < 4; strip++)
            {
                var A = new List<Vector3>(); var Bv = new List<Vector3>();
                for (int i = 0; i <= Stations; i++)
                {
                    float t = i / (float)Stations;
                    A.Add(P(strip, t)); Bv.Add(P(strip + 1, t));
                }
                (strip == 1 || strip == 2 ? blue : white).Strip(A, Bv, outSide);
            }
            // transom (buritan)
            for (int j = 1; j < 4; j++) white.Tri(P(0, 0f), P(j, 0f), P(j + 1, 0f), Vector3.back);

            // dek depan
            float t0 = 0.46f;
            {
                var A = new List<Vector3>(); var Bv = new List<Vector3>();
                for (int i = 0; i <= Stations; i++)
                {
                    float t = Mathf.Lerp(t0, 1f, i / (float)Stations);
                    A.Add(P(0, t) + Vector3.down * 0.02f); Bv.Add(P(4, t) + Vector3.down * 0.02f);
                }
                white.Strip(A, Bv, outUp);
            }

            // kokpit
            float zEnd = zAt(t0);
            float cockLen = zEnd - (zS + 0.12f);
            dark.Box(new Vector3(0, 0.02f, (zEnd + zS + 0.12f) * 0.5f), new Vector3(B * 0.88f, 0.06f, cockLen));
            // bangku belakang
            dark.Box(new Vector3(0, 0.26f, zS + 0.5f), new Vector3(B * 0.82f, 0.36f, 0.5f));
            // kursi depan
            float seatZ = zEnd - 1.55f;
            dark.Box(new Vector3(-B * 0.23f, 0.30f, seatZ), new Vector3(B * 0.34f, 0.42f, 0.52f));
            dark.Box(new Vector3(B * 0.23f, 0.30f, seatZ), new Vector3(B * 0.34f, 0.42f, 0.52f));
            dark.Box(new Vector3(-B * 0.23f, 0.62f, seatZ - 0.24f), new Vector3(B * 0.34f, 0.40f, 0.10f));
            dark.Box(new Vector3(B * 0.23f, 0.62f, seatZ - 0.24f), new Vector3(B * 0.34f, 0.40f, 0.10f));
            // konsol
            float consoleZ = zEnd - 0.50f;
            dark.Box(new Vector3(0, 0.40f, consoleZ), new Vector3(B * 0.62f, 0.62f, 0.62f));
            dark.Box(new Vector3(0, 0.74f, consoleZ - 0.05f), new Vector3(B * 0.60f, 0.07f, 0.52f));
            // roda kemudi (visual)
            metal.Cylinder(new Vector3(-B * 0.14f, 0.84f, consoleZ - 0.22f), new Vector3(-B * 0.14f, 0.90f, consoleZ - 0.30f), 0.17f, 0.17f, 16);
            // kaca depan + bingkai
            float gw = B * 0.46f;
            Vector3 g0 = new Vector3(-gw, 0.78f, consoleZ + 0.18f), g1 = new Vector3(gw, 0.78f, consoleZ + 0.18f);
            Vector3 g2 = new Vector3(gw * 0.9f, 1.38f, consoleZ - 0.22f), g3 = new Vector3(-gw * 0.9f, 1.38f, consoleZ - 0.22f);
            glass.Quad(g0, g1, g2, g3, new Vector3(0, 0.5f, 1f));
            metal.Cylinder(g0, g3, 0.022f, 0.022f, 6);
            metal.Cylinder(g1, g2, 0.022f, 0.022f, 6);
            metal.Cylinder(g3, g2, 0.022f, 0.022f, 6);
            metal.Cylinder(g0, g1, 0.022f, 0.022f, 6);
            // pagar haluan
            for (int side = -1; side <= 1; side += 2)
            {
                float tt = 0.66f;
                Vector3 a = P(side < 0 ? 0 : 4, tt) + Vector3.up * 0.02f;
                Vector3 b = P(side < 0 ? 0 : 4, 0.98f) + Vector3.up * 0.02f;
                metal.Cylinder(a, b, 0.018f, 0.018f, 5);
            }

            AddPart(root.transform, "HullWhite", white.ToMesh("HullWhite"), Mat("HullWhite"));
            AddPart(root.transform, "HullBlue", blue.ToMesh("HullBlue"), Mat("HullBlue"));
            AddPart(root.transform, "Interior", dark.ToMesh("Interior"), Mat("Deck"));
            AddPart(root.transform, "Glass", glass.ToMesh("Glass"), Mat("Glass"));
            AddPart(root.transform, "Trim", metal.ToMesh("Trim"), Mat("Metal"));

            // ---------------- fisika
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = s.mass;
            rb.drag = 0.02f;
            rb.angularDrag = 1.4f;
            rb.centerOfMass = new Vector3(0, -0.20f, -0.35f);
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 0.08f, 0);
            col.size = new Vector3(B * 0.9f, 0.9f, L * 0.94f);
            col.material = new PhysicMaterial("Hull") { dynamicFriction = 0.05f, staticFriction = 0.05f, bounciness = 0f };

            var ctrl = root.AddComponent<BoatController>();
            ctrl.spec = s;
            ctrl.body = rb;

            // titik apung
            float fy = -0.25f, fx = B * 0.40f;
            Vector3[] fp =
            {
                new Vector3(-fx, fy, zS + 0.5f), new Vector3(fx, fy, zS + 0.5f),
                new Vector3(-fx, fy, 0f),        new Vector3(fx, fy, 0f),
                new Vector3(-fx * 0.55f, fy, L * 0.30f), new Vector3(fx * 0.55f, fy, L * 0.30f),
            };
            ctrl.floatPoints = new Transform[fp.Length];
            for (int i = 0; i < fp.Length; i++)
            {
                var go = new GameObject("Float" + i);
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = fp[i];
                ctrl.floatPoints[i] = go.transform;
            }

            // ---------------- outboard
            var engineMat = Mat("Metal");
            var cowlMat = Mat("HullBlue");
            ctrl.engines = new List<EngineUnit>();
            for (int e = 0; e < s.engines.Length; e++)
            {
                var es = s.engines[e];
                var pivot = new GameObject("Engine" + (e + 1));
                pivot.transform.SetParent(root.transform, false);
                pivot.transform.localPosition = new Vector3(es.x, 0.60f, zS - 0.24f);

                var cowl = new MeshBuilder();
                cowl.Box(new Vector3(0, 0.26f, 0.0f), new Vector3(0.44f, 0.56f, 0.64f));
                cowl.Box(new Vector3(0, 0.56f, 0.02f), new Vector3(0.36f, 0.06f, 0.52f));
                AddPart(pivot.transform, "Cowling", cowl.ToMesh("Cowling"), cowlMat);

                var leg = new MeshBuilder();
                leg.Box(new Vector3(0, -0.50f, -0.04f), new Vector3(0.16f, 1.10f, 0.32f));
                leg.Cylinder(new Vector3(0, -1.12f, 0.10f), new Vector3(0, -1.12f, -0.38f), 0.115f, 0.075f, 12);
                leg.Box(new Vector3(0, -0.88f, -0.16f), new Vector3(0.05f, 0.34f, 0.40f)); // sirip anti-kavitasi
                AddPart(pivot.transform, "Leg", leg.ToMesh("Leg"), engineMat);

                var prop = new MeshBuilder();
                prop.Cylinder(new Vector3(0, -1.12f, -0.38f), new Vector3(0, -1.12f, -0.43f), 0.20f, 0.20f, 14);
                AddPart(pivot.transform, "Propeller", prop.ToMesh("Propeller"), engineMat);

                var propPoint = new GameObject("PropPoint");
                propPoint.transform.SetParent(pivot.transform, false);
                propPoint.transform.localPosition = new Vector3(0, -1.12f, -0.42f);

                var unit = pivot.AddComponent<EngineUnit>();
                unit.spec = es;
                unit.propPoint = propPoint.transform;
                unit.boat = ctrl;
                ctrl.engines.Add(unit);
                SplashFx.Attach(unit);
            }
            return ctrl;
        }
    }
}
