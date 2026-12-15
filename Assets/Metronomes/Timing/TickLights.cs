using System;

namespace Metronomes
{
    // Same channel order as TickMixer. The centre is 0 and the tiers are 1..99.
    public sealed class TickLights
    {
        readonly double[] strikes = new double[EnsembleClock.Count + 1];
        public float[] Levels { get; } = new float[EnsembleClock.Count + 1];

        public TickLights() => Reset();

        public void Reset()
        {
            for (int i = 0; i < strikes.Length; i++)
                strikes[i] = double.NegativeInfinity;
            Array.Clear(Levels, 0, Levels.Length);
        }

        public void Strike(int index, double time) => strikes[index] = time;

        public void Evaluate(double now, float duration, float brightness)
        {
            for (int i = 0; i < strikes.Length; i++)
            {
                double age = now - strikes[i];
                if (age < 0 || age >= duration)
                {
                    Levels[i] = 0;
                    continue;
                }

                // Instant attack, a short bright filament, then a soft fall to black.
                float t = Math.Max(0, ((float)age / duration - .15f) / .85f);
                Levels[i] = brightness * (1 - t * t * (3 - 2 * t));
            }
        }
    }
}
