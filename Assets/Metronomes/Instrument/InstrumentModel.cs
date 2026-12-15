using System;
using UnityEngine;

namespace Metronomes
{
    /// <summary>Build once per level of detail. The foot plane is Y=0, and the dial faces -Z.</summary>
    public sealed class InstrumentModel : IDisposable
    {
        public Mesh Body { get; }
        public Mesh Arm { get; }
        public Vector3 Pivot => new(0, .60f, -.41f);
        public static readonly Vector3 BulbCenter = new(0, 2.105f, -.235f);
        public const float BulbRadius = .078f;

        // RGB is the finish in sRGB. The shader reads A as the amount of metal.
        static readonly Color32 Ebony = new(37, 23, 21, 0);
        static readonly Color32 Shadow = new(18, 14, 17, 0);
        static readonly Color32 Lacquer = new(77, 30, 21, 0);
        static readonly Color32 Ink = new(43, 28, 23, 0);
        static readonly Color32 Ivory = new(246, 223, 164, 0);
        static readonly Color32 Bronze = new(152, 88, 38, 220);
        static readonly Color32 Brass = new(234, 174, 82, 255);
        static readonly Color32 Gold = new(255, 218, 130, 255);
        static readonly Color32 Steel = new(48, 47, 52, 170);
        readonly bool hero;

        public InstrumentModel(bool hero)
        {
            this.hero = hero;
            var body = new InstrumentMesh();
            BuildCase(body);
            BuildDial(body);
            BuildFittings(body);
            Body = body.Build(hero ? "Concert case" : "Walnut case");
            Arm = BuildPendulum();
        }

        void BuildCase(InstrumentMesh m)
        {
            var walnut = hero ? new Color32(150, 74, 41, 0) : new Color32(120, 57, 32, 0);
            // Height, full width, front, rear, corner chamfer, finish up to next step.
            m.Case(
                (.056f, .948f, -.368f, .368f, .037f, Ebony),
                (.076f, .998f, -.396f, .396f, .040f, Brass),
                (.094f, .998f, -.396f, .396f, .040f, Lacquer),
                (.123f, .998f, -.396f, .396f, .040f, walnut),
                (.171f, .916f, -.355f, .355f, .036f, Ebony),
                (.186f, .916f, -.355f, .355f, .036f, Brass),
                (.197f, .924f, -.359f, .359f, .036f, walnut),
                (.471f, .835f, -.359f, .324f, .034f, Lacquer),
                (.489f, .848f, -.368f, .332f, .035f, Brass),
                (.508f, .848f, -.368f, .332f, .035f, walnut),
                (.536f, .795f, -.340f, .307f, .033f, walnut),
                (1.89f, .282f, -.340f, -.071f, .019f, Ebony),
                (1.90f, .282f, -.340f, -.071f, .019f, Brass),
                (1.91f, .304f, -.351f, -.060f, .020f, Lacquer),
                (1.936f, .304f, -.351f, -.060f, .020f, walnut),
                (1.964f, .256f, -.327f, -.084f, .018f, walnut));

            // Turned feet.
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                var foot = new Vector3(x * .366f, 0, z * .269f);
                m.Turn(foot, Vector3.up, hero ? 16 : 6,
                    (0, .049f, Ebony), (.019f, .060f, Bronze),
                    (.047f, .067f, Brass), (.060f, .054f, Ebony));
            }
            // Pilot lamp with a stepped brass socket, insulating band and amber glass.
            var glass = new Color32(102, 48, 14, 0);
            m.Turn(BulbCenter, Vector3.up, hero ? 24 : 10,
                (-.143f, .083f, Bronze), (-.130f, .083f, Gold),
                (-.121f, .068f, Ebony), (-.104f, .060f, Bronze),
                (-.099f, .063f, Brass), (-.075f, .063f, Gold),
                (-.069f, .068f, Bronze), (-.062f, .068f, Brass),
                (-.058f, .052f, glass), (-.039f, .068f, glass),
                (-.020f, .075f, glass), (0, BulbRadius, glass),
                (.020f, .075f, glass), (.039f, .068f, glass),
                (.055f, .055f, glass), (.068f, .039f, glass),
                (.075f, .020f, glass), (BulbRadius, .006f, glass));
        }

        void BuildDial(InstrumentMesh m)
        {
            // A dark well, bordered with a raised gilt fillet, behind the pendulum.
            m.Panel(.547f, 1.877f, .639f, .214f, .020f,
                (0, -.340f, Lacquer), (.011f, -.354f, Brass),
                (.021f, -.354f, Bronze), (.033f, -.344f, Ebony));
            m.Panel(.719f, 1.811f, .170f, .139f, .014f,
                (0, -.345f, Bronze), (.008f, -.351f, Ivory));

            int divisions = hero ? 5 : 2;
            int count = divisions * (ScaleLabels.Length - 1);
            for (int i = 0; i <= count; i++)
            {
                float t = (float)i / count;
                float y = Mathf.Lerp(1.770f, .765f, t);
                bool major = i % divisions == 0;
                float half = Mathf.Lerp(.057f, .072f, t);
                float inner = major ? .031f : half - .014f;
                float width = hero ? (major ? .006f : .003f) : (major ? .013f : .008f);
                for (int s = -1; s <= 1; s += 2)
                    m.Line(Ink, -.354f, width, half * s, y, inner * s, y);
                if (hero && major) Engrave(m, ScaleLabels[i / divisions], y);
            }
            if (!hero) return;

            for (int s = -1; s <= 1; s += 2)
            {
                m.Line(Bronze, -.346f, .005f, .268f * s, .595f, .091f * s, 1.678f);
                m.Line(Brass, -.346f, .005f, .117f * s, .659f, .235f * s, .659f);
                m.Line(Brass, -.346f, .005f, .235f * s, .659f, .092f * s, 1.553f);
                m.Line(Bronze, -.346f, .004f, .109f * s, .713f, .109f * s, 1.346f);
                m.Turn(new Vector3(.179f * s, .758f, -.344f), Vector3.back, 12,
                    (0, .019f, Bronze), (.006f, .013f, Brass));
                m.Line(Ink, -.352f, .004f, .172f * s, .751f, .186f * s, .765f);
            }
        }

        // Small, single-stroke numerals cut directly into the enamel scale. Each pair
        // is an x,y pen position on a 4 by 8 grid, with spaces separating strokes.
        static readonly string[] ScaleLabels = { "40", "50", "60", "72", "84", "100", "120", "144", "168", "208" };
        static readonly string[] Numerals =
        {
            "180701103041473818", "062820 0040", "0718384746010040",
            "07183847463414 344341301001", "30380343", "480804344331301001",
            "3818070110304143341403", "07084810", "14344547381807051403011030414334",
            "0130414738180705143445"
        };

        static void Engrave(InstrumentMesh m, string label, float y)
        {
            float origin = -.010f * (label.Length - 1) - .0064f;
            foreach (char digit in label)
            {
                string path = Numerals[digit - '0'];
                Vector2? previous = null;
                for (int i = 0; i < path.Length;)
                {
                    if (path[i] == ' ') { previous = null; i++; continue; }
                    var p = new Vector2(origin + (path[i++] - '0') * .0032f, y + (path[i++] - '4') * .0034f);
                    if (previous is Vector2 q) m.Line(Ink, -.354f, .0036f, q.x, q.y, p.x, p.y);
                    previous = p;
                }
                origin += .020f;
            }
        }

        void BuildFittings(InstrumentMesh m)
        {
            // Escapement bearing, turned bezel and central maker's medallion.
            int sides = hero ? 36 : 10;
            m.Turn(new Vector3(0, Pivot.y, -.34f), Vector3.back, sides,
                (0, .104f, Ebony), (.035f, .104f, Bronze), (.043f, .093f, Brass),
                (.047f, .082f, Steel), (.048f, .069f, Steel));
            m.Turn(new Vector3(0, .338f, -.357f), Vector3.back, sides,
                (0, .090f, Bronze), (.014f, .086f, Gold), (.019f, .075f, Brass),
                (.020f, .066f, Ebony));
            for (int s = -1; s <= 1; s += 2)
            {
                m.Line(Brass, -.363f, .011f, .10f * s, .338f, .308f * s, .338f);
                if (!hero) continue;
                m.Line(Bronze, -.363f, .006f, .391f * s, .226f, .357f * s, .447f);
                m.Line(Brass, -.363f, .004f, .391f * s, .226f, 0, .226f);
                m.Line(Brass, -.363f, .004f, .357f * s, .447f, 0, .447f);
                for (int i = -1; i <= 1; i += 2)
                {
                    m.Line(Gold, -.363f, .005f, .10f * s, .338f + .032f * i,
                        .255f * s, .338f + .018f * i);
                    m.Line(Brass, -.363f, .007f, .295f * s, .338f + .020f * i, .323f * s, .338f);
                }
            }
            // Eight-point compass rose.
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4;
                float r = i % 2 == 0 ? .055f : .032f;
                m.Line(Gold, -.380f, .011f, 0, .338f, Mathf.Cos(a) * r, .338f + Mathf.Sin(a) * r);
            }
            if (!hero) return;
            m.Turn(new Vector3(0, .338f, -.381f), Vector3.back, 16,
                (0, .024f, Brass), (.005f, .016f, Gold));
            m.Turn(new Vector3(.405f, .338f, -.18f), Vector3.right, 20,
                (0, .064f, Bronze), (.048f, .064f, Gold), (.059f, .051f, Bronze),
                (.060f, .020f, Brass), (.113f, .020f, Brass));
            // A pair of open loops on the winding key.
            for (int s = -1; s <= 1; s += 2)
                m.Turn(new Vector3(.530f, .338f + .043f * s, -.166f), Vector3.back, 20,
                    (0, .047f, Bronze), (.024f, .047f, Gold), (.029f, .042f, Brass),
                    (.029f, .030f, Bronze), (0, .030f, Brass), (0, .047f, Bronze));
        }

        Mesh BuildPendulum()
        {
            var m = new InstrumentMesh();
            // Straight blued steel rod with a gilt edge to remain visible off the dial.
            m.Case((0, .052f, -.015f, .015f, .006f, Steel),
                (1.273f, .052f, -.015f, .015f, .006f, Steel));
            for (int s = -1; s <= 1; s += 2)
                m.Line(Gold, -.017f, .010f, s * .019f, .04f, s * .019f, 1.262f);
            m.Case((1.236f, .066f, -.021f, .021f, .006f, Brass),
                (1.272f, .066f, -.021f, .021f, .006f, Gold),
                (1.285f, .040f, -.016f, .016f, .006f, Gold));
            // Sliding poise, with a dark index line and a milled crown.
            m.Case(
                (.791f, .154f, -.036f, .036f, .012f, Bronze),
                (.818f, .210f, -.046f, .046f, .019f, Brass),
                (.877f, .190f, -.046f, .046f, .018f, Shadow),
                (.890f, .186f, -.046f, .046f, .018f, Brass),
                (.949f, .166f, -.040f, .040f, .017f, Gold),
                (.972f, .130f, -.033f, .033f, .014f, Brass));
            if (hero)
            {
                for (int i = -5; i <= 5; i++)
                    m.Line(Bronze, -.047f, .005f, .012f * i, .835f, .012f * i, .860f);
                m.Line(Gold, -.047f, .006f, -.074f, .822f, .074f, .822f);
            }
            m.Turn(new Vector3(0, 0, -.012f), Vector3.back, hero ? 24 : 8,
                (0, .065f, Bronze), (.026f, .065f, Brass), (.038f, .052f, Gold),
                (.039f, .031f, Bronze), (.043f, .025f, Brass));
            m.Line(Shadow, -.057f, .007f, -.015f, -.008f, .015f, .008f);
            return m.Build(hero ? "Concert pendulum" : "Pendulum");
        }

        public void Dispose()
        {
            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(Body);
                UnityEngine.Object.Destroy(Arm);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(Body);
                UnityEngine.Object.DestroyImmediate(Arm);
            }
        }
    }
}
