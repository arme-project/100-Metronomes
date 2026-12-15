using System;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Metronomes
{
    // One shared model for the 99 seats, plus a more detailed solo instrument.
    // Preview objects are regenerated on load and never serialized into the scene.
    internal sealed class ConcertStage : IDisposable
    {
        public GameObject Root { get; }
        public Transform Player { get; }
        public Transform[] Followers { get; } = new Transform[EnsembleClock.Count];
        readonly float[] pans = new float[EnsembleClock.Count];
        readonly Camera camera;
        readonly InstrumentModel solo = new(true);
        readonly InstrumentModel ensemble = new(false);
        readonly Material wood, stage, velvet, mist;
        readonly Mesh scenery, effects, screen;
        readonly bool live;
        const float Aspect = 16f / 9;
        const float OrbitCenter = -1.6f;

        // Radius, first and last azimuths, seat count, instrument scale.
        static readonly (float radius, float start, float end, int seats, float scale)[] Rows =
        {
            (3.70f, 21, 77, 12, .53f),
            (4.95f, 17, 62, 14, .50f),
            (6.25f, 15, 53, 16, .47f),
            (7.75f, 13, 47, 18, .46f),
            (9.45f, 12, 43, 18, .46f),
            (11.3f, 10, 39, 21, .44f)
        };

        public ConcertStage(Transform parent, Camera auditorium, Shader finish, Shader backdrop, Shader haze)
        {
            live = Application.IsPlaying(parent.gameObject);
            camera = auditorium;
            Root = Group("Concert stage", parent);
            if (!live) Root.hideFlags |= HideFlags.HideInHierarchy;
            wood = Surface(finish, "Walnut and brass");
            wood.SetVector("_BulbCenter", InstrumentModel.BulbCenter);
            stage = Surface(finish, "Theatre");
            velvet = Surface(backdrop, "Velvet");
            mist = Surface(haze, "Atmosphere");

            var hall = new StageMesh();
            var details = new StageMesh();
            Transform platform = Group("Auditorium", Root.transform).transform;
            hall.Rostrum();
            Player = Seat("Player", Root.transform, solo, Vector3.up * .55f, 0, 1.06f, details, 0);
            int seat = 0;
            for (int row = 0; row < Rows.Length; row++)
            {
                var (radius, first, last, count, size) = Rows[row];
                var tier = Group($"Tier {row + 1}  ({count})", Root.transform);
                float height = row * .27f;
                if (row > 0) hall.Tier(OrbitCenter, radius, height);
                for (int side = -1; side <= 1; side += 2)
                {
                    int n = side < 0 ? count / 2 : count - count / 2;
                    for (int j = 0; j < n; j++)
                    {
                        float t = j / (n - 1f);
                        float azimuth = side * Mathf.Lerp(first, last, t) * Mathf.Deg2Rad;
                        var pos = new Vector3(radius * Mathf.Sin(azimuth), height,
                                              radius * Mathf.Cos(azimuth) + OrbitCenter);
                        float towardCamera = Mathf.Atan2(pos.x, pos.z + 8) * Mathf.Rad2Deg;
                        float yaw = .8f * towardCamera + .2f * azimuth * Mathf.Rad2Deg;
                        pans[seat] = side * Mathf.Lerp(.17f, .86f, t);
                        Followers[seat] = Seat($"Metronome {seat + 1:00}", tier.transform, ensemble, pos, yaw, size, details, seat + 1);
                        seat++;
                    }
                }
            }
            scenery = hall.Build("Fluted risers and podium");
            effects = details.Build("Foot shadows and lamp glows");
            screen = StageMesh.Screen();
            Render("Risers", platform, scenery, stage);
            Render("Shadows and lights", platform, effects, mist);
            Render("Curtain", platform, screen, velvet);
            Render("Light shafts", platform, screen, mist);
        }

        public float Pan(int index) => pans[index];

        Transform Seat(string name, Transform parent, InstrumentModel model, Vector3 position,
            float yaw, float size, StageMesh details, int channel)
        {
            Transform body = Render(name, parent, model.Body, wood);
            body.localPosition = position;
            body.localRotation = Quaternion.Euler(0, yaw, 0);
            body.localScale = Vector3.one * size;
            var arm = Render("Pendulum", body, model.Arm, wood);
            arm.localPosition = model.Pivot;
            details.Shadow(position, size, yaw);
            var bulb = position + body.localRotation * (InstrumentModel.BulbCenter * size);
            details.LampGlow(bulb, InstrumentModel.BulbRadius * size, channel);
            return arm;
        }

        GameObject Group(string name, Transform parent)
        {
            var item = new GameObject(name) { hideFlags = live ? HideFlags.None : HideFlags.DontSave };
            item.transform.SetParent(parent, false);
            return item;
        }

        Transform Render(string name, Transform parent, Mesh mesh, Material material)
        {
            var item = Group(name, parent);
            item.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = item.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return item.transform;
        }

        static Material Surface(Shader shader, string name) => new(shader)
        {
            name = name, enableInstancing = true, hideFlags = HideFlags.DontSave
        };

        // Maintain the whole seating plan on narrow windows.
        public void FrameCamera(float elapsed)
        {
            float expansion = Mathf.Max(1, Aspect / camera.aspect);
            float entrance = Mathf.SmoothStep(0, 1, elapsed / 1.6f);
            float angle = Mathf.Lerp(36, 33.4f, entrance);
            float tilt = 14.03624f + 1.32f * (1 - entrance);
            if (Mathf.Abs(camera.transform.localEulerAngles.x - tilt) > .001f)
                camera.transform.localRotation = Quaternion.Euler(tilt, 0, 0);
            float fov = 2 * Mathf.Atan(Mathf.Tan(angle * Mathf.Deg2Rad / 2) * expansion) * Mathf.Rad2Deg;
            if (Mathf.Abs(camera.fieldOfView - fov) > .001f) camera.fieldOfView = fov;
        }

        static readonly int Lighting = Shader.PropertyToID("_Lighting");
        static readonly int Arm = Shader.PropertyToID("_Arm");
        static readonly int Atmosphere = Shader.PropertyToID("_Atmosphere");
        static readonly int LampLevels = Shader.PropertyToID("_LampLevels");
        public void Light(float exposure, float spotlight, float atmosphere, float click, float coupling, float[] levels)
        {
            var lighting = new Vector4(exposure, spotlight, click, coupling);
            wood.SetVector(Lighting, lighting);
            wood.SetVector(Arm, Player.localRotation * Vector3.up);
            stage.SetVector(Lighting, lighting);
            mist.SetVector(Lighting, lighting);
            velvet.SetVector(Lighting, lighting);
            mist.SetFloat(Atmosphere, atmosphere);
            mist.SetFloatArray(LampLevels, levels);
        }

        public void Dispose()
        {
            Remove(Root);
            solo.Dispose();
            ensemble.Dispose();
            Remove(wood);
            Remove(stage);
            Remove(velvet);
            Remove(mist);
            Remove(scenery);
            Remove(effects);
            Remove(screen);
        }

        void Remove(Object value)
        {
            if (live) Object.Destroy(value);
            else Object.DestroyImmediate(value);
        }
    }
}
