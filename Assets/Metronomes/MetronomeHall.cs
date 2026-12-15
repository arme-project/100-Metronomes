using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace Metronomes
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class MetronomeHall : MonoBehaviour
    {
        [Header("Independent tempos at Start")]
        [SerializeField, Range(30, 300)] float slowestBpm = 62;
        [SerializeField, Range(30, 300)] float fastestBpm = 146;
        [SerializeField, Tooltip("Changes the starting phases and tempos.")] int seed = 1846;

        [Header("Response to clicks")]
        [SerializeField, Tooltip("Phase correction from 0 to 1. Try 0.01 for gentle, 0.05 for medium or 0.10 for strong. Zero matches tempo only.")]
        float _alphaLevel = .05f;
        [SerializeField, Range(1, 40), Tooltip("Seconds of tapping to reach full influence.")]
        float responseSeconds = 9;
        [SerializeField, Range(12, 28)] float swingDegrees = 26;

        [Header("Return to chaos")]
        [FormerlySerializedAs("releaseBeats")]
        [SerializeField, Min(1.1f), Tooltip("Beats after the last click before the first metronomes begin drifting. At 120 BPM, 4 beats is 2 seconds.")]
        float holdBeats = 2.5f;
        [SerializeField, Min(.1f), Tooltip("Seconds for all 99 metronomes to ease back to their individual tempos after the hold. Larger values give a slower return.")]
        float driftSeconds = 15;

        [Header("Sound")]
        [SerializeField, Range(0, 1)] float masterVolume = .84f;
        [SerializeField, Range(0, 1)] float playerVolume = .95f;
        [SerializeField, Range(0, 1)] float ensembleVolume = .72f;
        [SerializeField, Range(0, 1), Tooltip("At full variation, half the ensemble uses alternative timbres.")]
        float voiceVariation = .72f;

        [Header("Tick lights")]
        [SerializeField, Range(0, 2), Tooltip("Peak glow on each tick. Set to zero to disable the blinking bulbs.")]
        float bulbBrightness = 1;
        [SerializeField, Range(.04f, .18f), Tooltip("Seconds for a bulb to fade to black after each strike.")]
        float flashSeconds = .14f;

        [Header("Stage lighting")]
        [SerializeField, Range(.4f, 2)] float exposure = 1;
        [SerializeField, Range(0, 2)] float spotlight = 1;
        [SerializeField, Range(0, 2)] float atmosphere = 1;

        [SerializeField, HideInInspector] Camera auditorium;
        [SerializeField, HideInInspector] Shader finish, backdrop, haze;
        ConcertStage stage;
        EnsembleClock clock;
        StartScreen menu;
        TickMixer mixer;
        readonly TickLights bulbs = new();
        bool performing, refreshPreview;
        double lastClick, swingTime, frameTime, startTime;
        float startAngle, endAngle;

        void OnValidate()
        {
            fastestBpm = Mathf.Max(fastestBpm, slowestBpm);
            _alphaLevel = Mathf.Clamp01(_alphaLevel);
            refreshPreview = true;
        }

        void OnEnable()
        {
            if (!auditorium || !finish || !backdrop || !haze) return;
            stage = new ConcertStage(transform, auditorium, finish, backdrop, haze);
            Preview();
            if (!Application.IsPlaying(gameObject)) return;
            mixer = stage.Root.AddComponent<TickMixer>();
            menu = new StartScreen(stage.Root.transform);
        }

        void Preview()
        {
            clock = new EnsembleClock(seed, slowestBpm, fastestBpm, responseSeconds, holdBeats, _alphaLevel, driftSeconds);
            clock.Start(0);
            clock.Beat += Strike;
            bulbs.Reset();
            performing = refreshPreview = false;
            lastClick = double.NegativeInfinity;
            startAngle = endAngle = swingDegrees;
            swingTime = clock.Period;
            Draw(0);
        }

        void Update()
        {
            if (stage == null) return;
            if (refreshPreview)
            {
                if (!performing) Preview();
                else clock.SetResponse(responseSeconds, holdBeats, _alphaLevel, driftSeconds);
                refreshPreview = false;
            }
            if (!Application.IsPlaying(gameObject)) return;

            mixer.Configure(masterVolume, playerVolume, ensembleVolume, voiceVariation);
            double time = AudioSettings.dspTime;
            if (!performing)
            {
                stage.FrameCamera(0);
                if (menu.StartRequested()) Begin(time);
                return; // Never use the menu click as a beat.
            }
            Step(time, Input.GetMouseButtonDown(0));
        }

        void Begin(double time)
        {
            menu.Hide();
            clock.Start(time);
            startTime = frameTime = time;
            performing = true;
        }

        void Step(double time, bool click)
        {
            // The audio device can restart its timeline when the output changes.
            if (time < frameTime)
            {
                clock.Start(time);
                bulbs.Reset();
                lastClick = double.NegativeInfinity;
                endAngle = swingDegrees;
            }
            frameTime = time;
            if (click && clock.Tap(time))
            {
                startAngle = PlayerAngle(time);
                bool alternate = (clock.TapIndex & 1) != 0;
                endAngle = alternate ? swingDegrees : -swingDegrees;
                lastClick = time;
                swingTime = clock.Period;
                Tick(0, time, 0, alternate);
            }
            clock.Advance(time);
            Draw(time);
        }

        float PlayerAngle(double time)
        {
            // Each click releases one half swing. Wait at the far stop for the
            // next impulse. If a tap is early, reverse from the current angle.
            double t = Math.Min(1, (time - lastClick) / swingTime);
            return Mathf.Lerp(startAngle, endAngle, .5f - .5f * (float)Math.Cos(Math.PI * t));
        }

        void Strike(int index, double time)
        {
            if (frameTime - time > .08) return;
            bool alternate = ((long)clock.Phase(index) & 1) != 0;
            Tick(index + 1, time, stage.Pan(index), alternate);
        }

        void Tick(int channel, double time, float pan, bool alternate)
        {
            bulbs.Strike(channel, time);
            mixer.Strike(channel, time, pan, alternate);
        }

        void Draw(double time)
        {
            float impulse = (float)Math.Exp(-10 * (time - lastClick));
            stage.FrameCamera(performing ? (float)(time - startTime) : 0);
            stage.Player.localRotation = Quaternion.AngleAxis(PlayerAngle(time), Vector3.forward);
            bulbs.Evaluate(time, flashSeconds, bulbBrightness);
            stage.Light(exposure, spotlight, atmosphere, impulse, (float)clock.Coupling, bulbs.Levels);
            for (int i = 0; i < EnsembleClock.Count; i++)
            {
                float angle = swingDegrees * (float)Math.Cos(Math.PI * clock.Phase(i));
                stage.Followers[i].localRotation = Quaternion.AngleAxis(angle, Vector3.forward);
            }
        }

        void OnDisable()
        {
            menu?.Dispose();
            menu = null;
            stage?.Dispose();
            stage = null;
        }
    }
}
