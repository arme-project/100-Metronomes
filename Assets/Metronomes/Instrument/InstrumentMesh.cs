using System.Collections.Generic;
using UnityEngine;

namespace Metronomes
{
    // All ornament, joinery and hardware share one vertex-coloured mesh per moving part.
    internal sealed class InstrumentMesh
    {
        readonly List<Vector3> vertices = new();
        readonly List<Color32> colors = new();
        readonly List<int> indices = new();

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        void Quad(Color32 color, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int i = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            vertices.Add(d);
            for (int n = 0; n < 4; n++) colors.Add(color);
            indices.Add(i); indices.Add(i + 1); indices.Add(i + 2);
            indices.Add(i); indices.Add(i + 2); indices.Add(i + 3);
        }

        void Cap(Color32 color, Vector3[] points, bool reverse = false)
        {
            int start = vertices.Count;
            vertices.AddRange(points);
            for (int i = 0; i < points.Length; i++) colors.Add(color);
            for (int i = 2; i < points.Length; i++)
            {
                indices.Add(start);
                indices.Add(start + (reverse ? i : i - 1));
                indices.Add(start + (reverse ? i - 1 : i));
            }
        }

        void Join(Color32 color, Vector3[] from, Vector3[] to)
        {
            for (int i = 0; i < from.Length; i++)
            {
                int j = (i + 1) % from.Length;
                Quad(color, from[i], to[i], to[j], from[j]);
            }
        }

        // Sweep a chamfered rectangle upwards. Each profile colors the strip above it.
        public void Case(params (float height, float width, float front, float back,
            float corner, Color32 color)[] profiles)
        {
            Vector3[] last = null;
            for (int i = 0; i < profiles.Length; i++)
            {
                var (y, width, z, rear, cut, color) = profiles[i];
                float x = width * .5f;
                var ring = new Vector3[]
                {
                    new(-x + cut, y, z), new(x - cut, y, z),
                    new(x, y, z + cut), new(x, y, rear - cut),
                    new(x - cut, y, rear), new(-x + cut, y, rear),
                    new(-x, y, rear - cut), new(-x, y, z + cut)
                };
                if (i == 0) Cap(color, ring);
                else Join(profiles[i - 1].color, last, ring);
                last = ring;
            }
            Cap(profiles[profiles.Length - 1].color, last, true);
        }

        // Ring offsets are measured out from the mounting surface along the shaft.
        // A profile that returns to its starting point produces a hollow ring.
        public void Turn(Vector3 center, Vector3 axis, int sides,
            params (float offset, float radius, Color32 color)[] profile)
        {
            Vector3 u = axis == Vector3.right ? Vector3.forward : Vector3.right;
            Vector3 v = Vector3.Cross(u, axis);
            var direction = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float angle = 2f * Mathf.PI * i / sides;
                direction[i] = u * Mathf.Cos(angle) + v * Mathf.Sin(angle);
            }
            bool hollow = profile[0].offset == profile[^1].offset && profile[0].radius == profile[^1].radius;
            Vector3[] last = null;
            for (int i = 0; i < profile.Length; i++)
            {
                var (offset, radius, color) = profile[i];
                var ring = new Vector3[sides];
                for (int j = 0; j < sides; j++)
                    ring[j] = center + offset * axis + radius * direction[j];
                if (i != 0) Join(profile[i - 1].color, last, ring);
                else if (!hollow) Cap(color, ring);
                last = ring;
            }
            if (!hollow) Cap(profile[^1].color, last, true);
        }

        // Front-facing inlays and their raised or recessed bevels.
        public void Panel(float bottom, float top, float baseWidth, float topWidth, float cut,
            params (float inset, float z, Color32 color)[] profile)
        {
            Vector3[] last = null;
            for (int i = 0; i < profile.Length; i++)
            {
                var (inset, z, _) = profile[i];
                float a = baseWidth * .5f - inset, b = topWidth * .5f - inset;
                float low = bottom + inset, high = top - inset;
                var ring = new Vector3[]
                {
                    new(-a + cut, low, z), new(a - cut, low, z),
                    new(a, low + cut, z), new(b, high - cut, z),
                    new(b - cut, high, z), new(-b + cut, high, z),
                    new(-b, high - cut, z), new(-a, low + cut, z)
                };
                if (i != 0) Join(profile[i - 1].color, last, ring);
                last = ring;
            }
            Cap(profile[profile.Length - 1].color, last, true);
        }

        public void Line(Color32 color, float z, float width, float x1, float y1, float x2, float y2)
        {
            var a = new Vector3(x1, y1, z);
            var b = new Vector3(x2, y2, z);
            var side = new Vector3(y1 - y2, x2 - x1, 0).normalized * (width * .5f);
            Quad(color, a - side, a + side, b + side, b - side);
        }
    }
}
