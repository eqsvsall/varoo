using UnityEngine;
using UnityEngine.Rendering;

namespace Frenix
{
    /// <summary>
    /// Permukaan danau: mesh polar yang rapat di dekat kamera dan merenggang jauh sampai 7 km,
    /// mengikuti kamera. Gelombang dihitung dari posisi dunia sehingga tidak ikut bergeser.
    /// </summary>
    public class WaterSurface : MonoBehaviour
    {
        Transform cam;

        public static WaterSurface Create(Material mat, Transform camera)
        {
            var go = new GameObject("Water");
            var ws = go.AddComponent<WaterSurface>();
            ws.cam = camera;
            go.AddComponent<MeshFilter>().sharedMesh = BuildMesh();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return ws;
        }

        static Mesh BuildMesh()
        {
            const int rings = 150, segs = 200;
            const float r0 = 1.5f, rMax = 7000f;
            var v = new Vector3[1 + rings * segs];
            v[0] = Vector3.zero;
            for (int r = 0; r < rings; r++)
            {
                float radius = r0 * Mathf.Pow(rMax / r0, r / (float)(rings - 1));
                for (int s = 0; s < segs; s++)
                {
                    float a = s / (float)segs * Mathf.PI * 2f;
                    v[1 + r * segs + s] = new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
                }
            }
            var t = new System.Collections.Generic.List<int>(rings * segs * 6);
            for (int s = 0; s < segs; s++)
            {
                int a = 1 + s, b = 1 + (s + 1) % segs;
                t.Add(0); t.Add(b); t.Add(a);
            }
            for (int r = 0; r < rings - 1; r++)
            for (int s = 0; s < segs; s++)
            {
                int a = 1 + r * segs + s, b = 1 + r * segs + (s + 1) % segs;
                int c = 1 + (r + 1) * segs + s, d = 1 + (r + 1) * segs + (s + 1) % segs;
                t.Add(a); t.Add(b); t.Add(c);
                t.Add(b); t.Add(d); t.Add(c);
            }
            var m = new Mesh { name = "WaterPolar", indexFormat = IndexFormat.UInt32 };
            m.vertices = v;
            m.SetTriangles(t, 0);
            m.bounds = new Bounds(Vector3.zero, new Vector3(16000f, 200f, 16000f));
            return m;
        }

        void LateUpdate()
        {
            WaterWaves.Time = Time.time;
            Shader.SetGlobalFloat("_FrenixTime", Time.time);
            Shader.SetGlobalFloat("_FrenixWave", WaterWaves.Scale);
            if (cam != null) transform.position = new Vector3(cam.position.x, 0f, cam.position.z);
        }
    }
}
