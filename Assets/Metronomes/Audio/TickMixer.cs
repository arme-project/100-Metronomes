using System;
using UnityEngine;

namespace Metronomes
{
    // A single procedural AudioSource keeps all 100 strikes audible even with
    // the default Unity limit on the number of real AudioSource voices.
    [RequireComponent(typeof(AudioSource)), DisallowMultipleComponent]
    public sealed class TickMixer : MonoBehaviour
    {
        struct Hit
        {
            public float[] Samples;
            public float Left, Right;
            public double Time, Travel;
            public int Cursor;
        }

        // The main thread publishes completed hits by advancing write. The
        // audio thread owns the active tails and never locks or allocates.
        readonly Hit[] pending = new Hit[256];
        readonly Hit[] playing = new Hit[256];
        volatile int read, write;
        int playingCount;
        volatile int sampleRate;
        TickSamples samples;
        float playerGain, ensembleGain, variation;

        void OnEnable()
        {
            AudioSettings.OnAudioConfigurationChanged += RefreshSamples;
            RefreshSamples(false);
        }

        void OnDisable() => AudioSettings.OnAudioConfigurationChanged -= RefreshSamples;

        void RefreshSamples(bool deviceChanged)
        {
            int rate = AudioSettings.outputSampleRate;
            if (rate <= 0 || rate == sampleRate) return;
            samples = new TickSamples(rate);
            sampleRate = rate;
        }

        public void Configure(float masterVolume, float playerVolume, float ensembleVolume, float voiceVariation)
        {
            float master = Mathf.Clamp01(masterVolume);
            playerGain = master * Mathf.Clamp01(playerVolume) * 0.8f;
            ensembleGain = master * Mathf.Clamp01(ensembleVolume) * 0.065f;
            variation = Mathf.Clamp01(voiceVariation);
        }

        public void Strike(int index, double dspTime, float pan, bool alternate)
        {
            float gain = index == 0 ? playerGain : ensembleGain;
            int next = (write + 1) % pending.Length;
            if (gain <= 0 || samples == null || next == read) return;

            pan = Mathf.Clamp(pan, -1f, 1f);
            pending[write] = new Hit
            {
                Samples = samples.Select(index, alternate, variation),
                Left = gain * Mathf.Sqrt(0.5f - 0.5f * pan),
                Right = gain * Mathf.Sqrt(0.5f + 0.5f * pan),
                Time = dspTime,
                // Instruments are numbered front to back. The few milliseconds
                // of acoustic travel also prevent 99 identical attacks stacking.
                Travel = index == 0 ? 0 : index * 0.00005 + Math.Abs(pan) * 0.001
            };
            write = next;
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            double now = AudioSettings.dspTime;
            int rate = sampleRate;
            int end = write;
            // A render frame can report several past crossings together. Keep
            // their spacing so the free-running clocks don't pulse at the FPS.
            double earliest = now;
            for (int i = read; i != end; i = (i + 1) % pending.Length)
            {
                double time = pending[i].Time;
                if (time > now - 0.05) earliest = Math.Min(earliest, time);
            }
            while (read != end)
            {
                Hit hit = pending[read];
                read = (read + 1) % pending.Length;
                // Drop stale events after a hitch instead of replaying a backlog.
                if (hit.Time < now - 0.1 || playingCount == playing.Length) continue;
                double origin = hit.Travel > 0 && hit.Time <= now ? earliest : now;
                double delay = Math.Max(0, hit.Time - origin) + hit.Travel;
                hit.Cursor = -(int)Math.Round(delay * rate);
                playing[playingCount++] = hit;
            }

            int frames = data.Length / channels;
            for (int i = playingCount - 1; i >= 0; i--)
            {
                ref Hit hit = ref playing[i];
                int start = Math.Max(0, -hit.Cursor);
                int stop = Math.Min(frames, hit.Samples.Length - hit.Cursor);
                for (int f = start; f < stop; f++)
                {
                    float sample = hit.Samples[f + hit.Cursor];
                    if (channels == 1)
                        data[f] += sample * (hit.Left + hit.Right) * 0.5f;
                    else
                    {
                        data[f * channels] += sample * hit.Left;
                        data[f * channels + 1] += sample * hit.Right;
                    }
                }
                hit.Cursor += frames;
                if (hit.Cursor >= hit.Samples.Length) playing[i] = playing[--playingCount];
            }

            // Soft limiting leaves quiet ticks alone and bounds unison peaks.
            for (int i = 0; i < data.Length; i++)
            {
                float v = data[i];
                data[i] = v / (float)Math.Sqrt(1f + v * v);
            }
        }
    }
}
