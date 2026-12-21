using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Frenix
{
    /// <summary>Pembantu kecil untuk membangun mesh prosedural (hull, mesin, kursi).</summary>
    public class MeshBuilder
    {
        readonly List<Vector3> v = new List<Vector3>();
        readonly List<int> t = new List<int>();

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
        {
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c);
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) >= 0f) { t.Add(i); t.Add(i + 1); t.Add(i + 2); }
            else { t.Add(i); t.Add(i + 2); t.Add(i + 1); }
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
        {
            Tri(a, b, c, outward);
            Tri(a, c, d, outward);
        }

        /// <summary>Dua baris titik yang berhadapan; vertex dipakai bersama sehingga halus sepanjang strip.</summary>
        public void Strip(IList<Vector3> rowA, IList<Vector3> rowB, Func<Vector3, Vector3> outwardAt)
        {
            int n = rowA.Count;
            int start = v.Count;
            for (int i = 0; i < n; i++) v.Add(rowA[i]);
            for (int i = 0; i < n; i++) v.Add(rowB[i]);
            int mid = Mathf.Max(0, n / 2 - 1);
            Vector3 pa = v[start + mid], pb = v[start + n + mid], pc = v[start + mid + 1];
            Vector3 probe = Vector3.Cross(pb - pa, pc - pa);
            Vector3 mp = (pa + pb + pc) / 3f;
            bool flip = Vector3.Dot(probe, outwardAt(mp)) < 0f;
            for (int i = 0; i < n - 1; i++)
            {
                int a0 = start + i, a1 = start + i + 1, b0 = start + n + i, b1 = start + n + i + 1;
                if (!flip)
                {
                    t.Add(a0); t.Add(b0); t.Add(a1);
                    t.Add(a1); t.Add(b0); t.Add(b1);
                }
                else
                {
                    t.Add(a0); t.Add(a1); t.Add(b0);
                    t.Add(a1); t.Add(b1); t.Add(b0);
                }
            }
        }

        public void Box(Vector3 center, Vector3 size)
        {
            Vector3 h = size * 0.5f;
            Vector3 x = new Vector3(h.x, 0, 0), y = new Vector3(0, h.y, 0), z = new Vector3(0, 0, h.z);
            Face(center, x, y, z, Vector3.forward);
            Face(center, x, y, -z, Vector3.back);
            Face(center, z, y, x, Vector3.right);
            Face(center, z, y, -x, Vector3.left);
            Face(center, x, z, y, Vector3.up);
            Face(center, x, z, -y, Vector3.down);
        }

        void Face(Vector3 c, Vector3 u, Vector3 w, Vector3 n, Vector3 outward)
        {
            Vector3 f = c + n;
            Quad(f - u - w, f + u - w, f + u + w, f - u + w, outward);
        }

        /// <summary>Silinder/kerucut terpotong dari a ke b, dengan tutup.</summary>
        public void Cylinder(Vector3 a, Vector3 b, float r0, float r1, int seg)
        {
            Vector3 axis = (b - a).normalized;
            Vector3 up = Mathf.Abs(Vector3.Dot(axis, Vector3.up)) > 0.95f ? Vector3.right : Vector3.up;
            Vector3 side = Vector3.Cross(axis, up).normalized;
            Vector3 fwd = Vector3.Cross(side, axis).normalized;
            var ra = new List<Vector3>(seg + 1);
            var rb = new List<Vector3>(seg + 1);
            for (int i = 0; i <= seg; i++)
            {
                float ang = i / (float)seg * Mathf.PI * 2f;
                Vector3 dir = side * Mathf.Cos(ang) + fwd * Mathf.Sin(ang);
                ra.Add(a + dir * r0);
                rb.Add(b + dir * r1);
            }
            Vector3 mid = (a + b) * 0.5f;
            Strip(ra, rb, p => { Vector3 d = p - mid; return d - axis * Vector3.Dot(d, axis); });
            for (int i = 0; i < seg; i++)
            {
                Tri(a, ra[i], ra[i + 1], -axis);
                Tri(b, rb[i], rb[i + 1], axis);
            }
        }

        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
