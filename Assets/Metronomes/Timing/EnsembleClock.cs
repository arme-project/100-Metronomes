using System;

namespace Metronomes
{
    /// <summary>
    /// Independent pendulums driven by absolute DSP timestamps in seconds.
    /// One unit of phase is one beat, so the same extreme recurs every two beats.
    /// </summary>
    public sealed class EnsembleClock
    {
        public const int Count = 99;
        const double ControlStep = 0.01;

        struct Pendulum
        {
            public double Phase;
            public double Rate;
            public double NaturalRate;
            public double Responsiveness;
            public double RateAtRelease;
        }

        readonly Pendulum[] players = new Pendulum[Count];
        readonly int seed;
        readonly double minBpm, maxBpm;
        double responseSeconds, releaseBeats, phaseGain, driftSeconds;
        double driftProgress, progressAtRelease;
        double now, lastTap, nextControl, progress;
        bool hasTempo;

        /// <summary>Follower index and the interpolated DSP time of each crossing.</summary>
        public event Action<int, double> Beat;
        /// <summary>-1 until the first accepted click, then 0, 1, 2, ...</summary>
        public long TapIndex { get; private set; } = -1;
        public double Period { get; private set; } = 0.55;
        /// <summary>Strength of attraction to the clicks, from 0 to 1.</summary>
        public double Coupling => Smooth(progress);
        public double Phase(int index) => players[index].Phase;

        public EnsembleClock(int seed, double minBpm, double maxBpm, double responseSeconds,
            double releaseBeats, double alpha = 0.05, double driftSeconds = 15)
        {
            this.seed = seed;
            this.minBpm = Math.Max(1, minBpm);
            this.maxBpm = Math.Max(this.minBpm, maxBpm);
            SetResponse(responseSeconds, releaseBeats, alpha, driftSeconds);
        }

        public void SetResponse(double responseSeconds, double releaseBeats, double alpha, double driftSeconds = 15)
        {
            this.responseSeconds = Math.Max(0.1, responseSeconds);
            this.releaseBeats = Math.Max(1.1, releaseBeats);
            this.driftSeconds = Math.Max(0.1, driftSeconds);
            // The previous Medium setting (0.05) corrects two beats per second
            // per beat of phase error. Tempo tracking is independent of alpha.
            phaseGain = 40 * Math.Max(0, Math.Min(1, alpha));
        }

        public void Start(double time)
        {
            now = time;
            lastTap = double.NegativeInfinity;
            nextControl = double.PositiveInfinity;
            progress = driftProgress = 0;
            hasTempo = false;
            TapIndex = -1;
            Period = 0.55;

            var random = new Random(seed);
            for (int i = 0; i < Count; i++)
            {
                ref Pendulum p = ref players[i];
                p.Phase = random.NextDouble() * 2;
                p.NaturalRate = (minBpm + random.NextDouble() * (maxBpm - minBpm)) / 60;
                p.Rate = p.NaturalRate;
                p.Responsiveness = 1.8 * random.NextDouble() - 0.9;
            }
        }

        public bool Tap(double time)
        {
            // Leave a little tolerance around 30 to 300 BPM for input frame jitter.
            double interval = time - lastTap;
            if (time < now || interval < 0.18 || double.IsNaN(time) || double.IsInfinity(time))
                return false;

            Advance(time);
            TapIndex++;
            lastTap = time;
            if (interval > 2.1 || (hasTempo && (driftProgress > 0 || interval > releaseBeats * Period)))
            {
                // The first click after a pause has no usable preceding interval.
                hasTempo = false;
                return true;
            }

            double measured = Math.Min(2, Math.Max(0.2, interval));
            Period = hasTempo ? Period + 0.35 * (measured - Period) : measured;
            hasTempo = true;
            driftProgress = 0;
            if (double.IsPositiveInfinity(nextControl))
                nextControl = now;
            return true;
        }

        public void Advance(double time)
        {
            if (double.IsInfinity(time)) return;

            // Keep control updates on a fixed DSP grid. A render frame can cut
            // through a step at any point without changing its velocity.
            while (now < time)
            {
                if (now >= nextControl)
                    UpdateRates();

                double end = Math.Min(nextControl, time);
                for (int i = 0; i < Count; i++)
                {
                    ref Pendulum p = ref players[i];
                    double start = p.Phase;
                    p.Phase += p.Rate * (end - now);
                    for (double beat = Math.Floor(start) + 1; beat <= p.Phase; beat++)
                        Beat?.Invoke(i, now + (beat - start) / p.Rate);
                }
                now = end;
            }
        }

        void UpdateRates()
        {
            double age = now - lastTap;
            nextControl = now + ControlStep;
            if (driftProgress > 0 || !hasTempo || age > releaseBeats * Period)
            {
                DriftApart();
                return;
            }

            // A longer hold should not keep increasing influence after tapping stops.
            if (age <= Period)
                progress = Math.Min(1, progress + ControlStep / responseSeconds);

            double tempo = 1 / Period;
            double target = TapIndex + age * tempo;
            for (int i = 0; i < Count; i++)
            {
                ref Pendulum p = ref players[i];
                // Each pendulum catches up at its own pace. All reach the same
                // target at full strength, regardless of their natural tempo.
                double weight = Smooth(progress + p.Responsiveness * progress * (1 - progress));
                double error = target - p.Phase;
                error -= 2 * Math.Round(error / 2); // shortest path including swing direction
                double correction = Math.Max(-0.45 * tempo, Math.Min(0.45 * tempo, phaseGain * error));
                double desired = p.NaturalRate + weight * (tempo + correction - p.NaturalRate);
                p.Rate += 0.1 * (desired - p.Rate);
            }
        }

        void DriftApart()
        {
            // Start from the actual speeds, even if the user stopped mid-swing
            // or before reaching unison. Never change a pendulum's phase here.
            if (driftProgress == 0)
            {
                progressAtRelease = progress;
                for (int i = 0; i < Count; i++)
                    players[i].RateAtRelease = players[i].Rate;
            }

            // Integrating the fraction preserves continuity when edited in play.
            driftProgress = Math.Min(1, driftProgress + ControlStep / driftSeconds);
            progress = progressAtRelease * (1 - driftProgress);
            for (int i = 0; i < Count; i++)
            {
                ref Pendulum p = ref players[i];
                // Stagger departures across the first 60% of the interval.
                // Each pendulum takes 40% of the interval to ease back.
                double delay = 0.3 + p.Responsiveness / 3;
                double t = Math.Max(0, Math.Min(1, (driftProgress - delay) / 0.4));
                p.Rate = p.RateAtRelease + (p.NaturalRate - p.RateAtRelease) * Smooth(t);
            }
            if (driftProgress >= 1) nextControl = double.PositiveInfinity;
        }

        static double Smooth(double t) => t * t * (3 - 2 * t);
    }
}
