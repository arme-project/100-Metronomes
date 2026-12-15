using System.Collections.Generic;
using UnityEngine;

namespace Metronomes
{
    // Turn profiles around the stage axis. UV.x identifies the finish to Hall.shader.
    internal sealed class StageMesh
    {
        readonly List<Vector3> points = new();
        readonly List<Vector3> normals = new();
        readonly List<Color32> colors = new();
        readonly List<Vector2> uvs = new();
        readonly List<int> triangles = new();

        static readonly Color32 Gold = new(222, 161, 75, 255);
        static readonly Color32 Bronze = new(128, 76, 36, 227);
        static readonly Color32 Black = new(23, 18, 21, 0);
        static readonly Color32 Rosewood = new(91, 35, 23, 0);
        static readonly Color32 Stage = new(56, 38, 35, 0);
        static readonly Color32 Ebony = new(35, 29, 31, 0);

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            return mesh;
        }

        public void Rostrum()
        {
            Strip(0, 3, (30, 0, Stage), (0, 0, Stage));
            Strip(0, 1, (1.24f, 0, Black), (1.24f, .059f, Bronze),
                (1.215f, .085f, Rosewood), (1.215f, .11f, Gold), (1.19f, .132f, Black),
                (1.15f, .145f, Bronze), (1.15f, .169f, Rosewood), (1.135f, .187f, Ebony),
                (1.135f, .38f, Bronze), (1.15f, .40f, Gold), (1.15f, .422f, Black),
                (1.19f, .448f, Rosewood), (1.19f, .50f, Gold), (1.176f, .532f, Bronze),
                (1.155f, .55f, Black), (1.095f, .55f, Gold), (1.074f, .55f, Rosewood),
                (1.03f, .55f, Bronze), (1.02f, .55f, Stage), (0, .55f, Stage));
            Strip(0, 4, (1.193f, .462f, Gold), (1.193f, .474f, Gold));
            // A chapter ring set into the upper rim, graduated like a clock face.
            for (int i = 0; i < 120; i++)
            {
                float angle = i * Mathf.PI / 60;
                var radial = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                bool major = i % 5 == 0;
                var halfWidth = Vector3.Cross(Vector3.up, radial) * (major ? .009f : .004f);
                var outer = radial * 1.002f + Vector3.up * .551f;
                var inner = outer - radial * (major ? .114f : .052f);
                var finish = major ? Gold : Bronze;
                Add(outer - halfWidth, Vector3.up, finish, Vector2.right);
                Add(inner - halfWidth, Vector3.up, finish, Vector2.right);
                Add(outer + halfWidth, Vector3.up, finish, Vector2.right);
                Add(inner + halfWidth, Vector3.up, finish, Vector2.right);
                Quad(points.Count - 4);
            }
            // Double hairline inlay in the parquet.
            foreach (float r in new [] { 1.44f, 1.5f, 2.65f, 2.69f })
                Strip(0, 3, (r, .002f, Bronze), (r - .014f, .002f, Bronze));
        }

        public void Tier(float z, float radius, float y)
        {
            float r = radius - .58f;
            Strip(z, 2, (radius + 1.38f, y, Ebony), (r + .12f, y, Bronze),
                (r + .095f, y, Black), (r + .034f, y, Gold), (r, y - .027f, Rosewood),
                (r, y - .074f, Bronze), (r + .03f, y - .095f, Ebony),
                (r + .03f, y - .225f, Bronze), (r, y - .24f, Black), (r, y - .28f, Black));
            Strip(z, 4, (r + .026f, y - .11f, Gold), (r + .026f, y - .122f, Gold));
        }

        void Strip(float center, float finish, params (float radius, float height, Color32 color)[] profile)
        {
            const int sides = 160;
            for (int i = 1; i < profile.Length; i++)
            {
                var (r0, y0, color) = profile[i - 1];
                var (r1, y1, _) = profile[i];
                int start = points.Count;
                for (int j = 0; j <= sides; j++)
                {
                    float a = j * (2 * Mathf.PI / sides);
                    var radial = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                    var normal = ((y1 - y0) * radial + (r0 - r1) * Vector3.up).normalized;
                    Add(radial * r0 + new Vector3(0, y0, center), normal, color, new Vector2(finish, 0));
                    Add(radial * r1 + new Vector3(0, y1, center), normal, color, new Vector2(finish, 0));
                    if (j > 0) Quad(start + 2 * (j - 1));
                }
            }
        }

        public void Shadow(Vector3 position, float scale, float yaw)
        {
            var rotation = Quaternion.Euler(0, yaw, 0);
            int start = points.Count;
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                var p = rotation * new Vector3(.96f * x, .004f, .72f * z);
                Add(position + scale * p, Vector3.up, Color.black, new Vector2(x, z));
            }
            Quad(start);
        }

        // One quad per bulb in the shared effects mesh. The vertex shader expands
        // it toward the camera. Blue identifies the matching sound/light channel.
        public void LampGlow(Vector3 center, float radius, int channel)
        {
            int start = points.Count;
            var marker = new Color32(0, 255, (byte)channel, 255);
            for (int x = -1; x <= 1; x += 2)
            for (int y = -1; y <= 1; y += 2)
                Add(center, Vector3.back, marker, radius * new Vector2(x, y));
            Quad(start);
        }

        public static Mesh Screen()
        {
            var m = new StageMesh();
            for (int x = -1; x <= 1; x += 2)
            for (int y = -1; y <= 1; y += 2)
                m.Add(new Vector3(x, y, 0), Vector3.back, Color.white, new Vector2(x, y));
            m.Quad(0);
            return m.Build("Backdrop quad");
        }

        void Add(Vector3 point, Vector3 normal, Color32 color, Vector2 uv)
        {
            points.Add(point);
            normals.Add(normal);
            colors.Add(color);
            uvs.Add(uv);
        }

        void Quad(int i)
        {
            triangles.Add(i); triangles.Add(i + 2); triangles.Add(i + 1);
            triangles.Add(i + 1); triangles.Add(i + 2); triangles.Add(i + 3);
        }
    }
}
