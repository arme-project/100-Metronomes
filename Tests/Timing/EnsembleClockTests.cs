using System;
using System.Collections.Generic;
using Metronomes;

static class EnsembleClockTests
{
    const int Count = EnsembleClock.Count;

    static EnsembleClock Create()
    {
        var clock = new EnsembleClock(42, 62, 146, 9, 2.5);
        clock.Start(0);
        return clock;
    }

    static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    static double Error(EnsembleClock clock, int index)
    {
        double delta = clock.Phase(index) - clock.TapIndex;
        return Math.Abs(delta - 2 * Math.Round(delta / 2));
    }

    static double WorstError(EnsembleClock clock)
    {
        double worst = 0;
        for (int i = 0; i < Count; i++)
            worst = Math.Max(worst, Error(clock, i));
        return worst;
    }

    static void FreeRunning()
    {
        var clock = Create();
        var phases = new double[Count];
        var counts = new int[Count];
        var timestamps = new double[Count];
        for (int i = 0; i < Count; i++)
            phases[i] = clock.Phase(i);
        clock.Beat += (i, t) => {
            Check(t > timestamps[i] && t <= 5, "Unexpected free-running crossing time");
            timestamps[i] = t;
            counts[i]++;
        };
        clock.Advance(5);
        var rates = new HashSet<double>();
        for (int i = 0; i < Count; i++)
        {
            double bpm = (clock.Phase(i) - phases[i]) * 12;
            Check(bpm >= 62 && bpm <= 146 && rates.Add(bpm), "Expected independent natural tempos");
            int last = (int)clock.Phase(i);
            Check(last - (int)phases[i] == counts[i], "Lost or duplicated beat after a stall");
            Check(Math.Abs(phases[i] + timestamps[i] * bpm / 60 - last) < 1e-8, "Inaccurate crossing");
        }
        Check(rates.Count == 99 && clock.TapIndex == -1 && clock.Coupling == 0, "Invalid initial state");
        clock.Start(100);
        for (int i = 0; i < Count; i++)
            Check(clock.Phase(i) == phases[i], "Seeded restart changed initial phases");
    }

    static void TapAndRelease(double period)
    {
        var clock = Create();
        Check(clock.Tap(0) && !clock.Tap(0.03) && !clock.Tap(-1), "Debounce failed");
        clock.Advance(period);
        Check(clock.Coupling == 0 && clock.TapIndex == 0, "One click should not set a tempo");
        double now = period;
        while (now <= 18)
        {
            double before = clock.Phase(0);
            Check(clock.Tap(now), "Valid tap rejected");
            if (now == period) Check(clock.Phase(0) == before, "Click jumped phase");
            if (now >= 3 && now < 3 + period)
                Check(clock.Coupling < 0.5 && WorstError(clock) > 0.5, "Premature lock");
            now += period;
        }
        Check(Math.Abs(clock.Period - period) < 1e-8 && clock.Coupling == 1, "Wrong target tempo");
        Check(WorstError(clock) < 0.002, "Did not lock phase and swing direction");
        Console.WriteLine("{0:F0} BPM, max phase error at lock {1:F3} ms", 60 / period, WorstError(clock) * period * 1000);

        now += 2.5 * period + 15;
        clock.Advance(now);
        Check(clock.Coupling == 0 && WorstError(clock) > 0.7, "No return to independent motion");
        Check(clock.Tap(now) && clock.Tap(now + 0.6), "Cannot restart after silence");
        Check(Math.Abs(clock.Period - 0.6) < 1e-8, "Old taps polluted new tempo");
    }

    static double ErrorAfterLateTap(double alpha)
    {
        var clock = Create();
        for (int i = 0; i <= 40; i++) clock.Tap(i * 0.5);
        // The same 50 ms delay after lock gives every level the same error.
        clock.Tap(20.55);
        double phase = clock.Phase(0), period = clock.Period;
        clock.SetResponse(9, 2.5, alpha);
        Check(clock.TapIndex == 41 && clock.Phase(0) == phase &&
              clock.Period == period && clock.Coupling == 1, "Changing alpha reset the clock");

        clock.Tap(20.55 + period);
        double residual = WorstError(clock);
        for (int i = 2; i <= 40; i++) clock.Tap(20.55 + i * period);
        Check(WorstError(clock) < 0.002, alpha + " alpha did not regain synchrony");
        Console.WriteLine("Alpha {0}, error one beat after a late click {1:F2} ms", alpha, residual * period * 1000);
        return residual;
    }

    // The length of the mean phase vector is one for aligned swings and
    // approaches zero as the pendulums spread out around a full cycle.
    static double Coherence(EnsembleClock clock)
    {
        double x = 0, y = 0;
        for (int i = 0; i < Count; i++)
        {
            double angle = Math.PI * clock.Phase(i);
            x += Math.Cos(angle);
            y += Math.Sin(angle);
        }
        return Math.Sqrt(x * x + y * y) / Count;
    }

    static EnsembleClock AfterSilence(double driftSeconds)
    {
        var clock = new EnsembleClock(42, 62, 146, 9, 4, 0.05, driftSeconds);
        clock.Start(0);
        for (int i = 0; i <= 40; i++) clock.Tap(i * 0.5);
        clock.Advance(22); // Four silent beats at 120 BPM.
        Check(clock.Coupling == 1 && WorstError(clock) < 0.002, "Lost sync before the hold elapsed");
        for (int i = 1; i <= 60; i++) // Observe three seconds of drift.
        {
            double before = clock.Coupling;
            clock.Advance(22 + i * 0.05);
            Check(clock.Coupling <= before && before - clock.Coupling < 0.05, "Abrupt release");
        }
        return clock;
    }

    static void GradualRelease()
    {
        var quick = AfterSilence(2.5);
        var slow = AfterSilence(15);
        Check(quick.Coupling == 0 && slow.Coupling > 0 && slow.Coupling < 1, "Wrong release duration");
        Check(Coherence(slow) > Coherence(quick) + 0.35, "Slower drift did not keep swings together");

        double phase = slow.Phase(0), coupling = slow.Coupling;
        slow.SetResponse(9, 4, 0.0375, 6);
        Check(slow.Phase(0) == phase && slow.Coupling == coupling, "Live edit reset the release");
        Check(slow.Tap(25) && slow.TapIndex == 41 && slow.Phase(0) == phase &&
              slow.Coupling == coupling, "Resuming clicks jumped phase or reset the clock");
        for (int i = 1; i <= 40; i++) slow.Tap(25 + i * 0.5);
        Check(WorstError(slow) < 0.002, "Could not resynchronise during release");
        slow.Advance(45 + 2 + 6.05);
        Check(slow.Coupling == 0, "Live drift duration was ignored");
    }

    static void IndependentLights()
    {
        var lights = new TickLights();
        const float duration = 0.125f;
        lights.Evaluate(0, duration, 1);
        Check(lights.Levels.Length == Count + 1 && Array.TrueForAll(lights.Levels, v => v == 0),
              "Lights should start dark");
        lights.Strike(0, 0);
        lights.Evaluate(0, duration, 1);
        Check(lights.Levels[0] == 1 && lights.Levels[1] == 0, "Click lit a follower");
        lights.Strike(Count, duration / 2);
        lights.Evaluate(duration / 2, duration, 1);
        Check(lights.Levels[0] > 0 && lights.Levels[0] < 1 && lights.Levels[Count] == 1,
              "Each strike needs its own fade");
        lights.Evaluate(duration, duration, 1);
        Check(lights.Levels[0] == 0, "Flash outlasted its duration");
        lights.Strike(Count, duration);
        lights.Evaluate(duration, duration, 1);
        Check(lights.Levels[Count] == 1, "A second tick must relight a fading bulb");
        lights.Evaluate(duration, duration, 0);
        Check(Array.TrueForAll(lights.Levels, v => v == 0), "Zero brightness left a bulb lit");
        lights.Reset();
        lights.Evaluate(duration, duration, 1);
        Check(Array.TrueForAll(lights.Levels, v => v == 0), "Reset replayed a strike");
    }

    static void SynchronizedLights()
    {
        var clock = Create();
        var lights = new TickLights();
        clock.Beat += (i, time) => lights.Strike(i + 1, time);
        for (double t = 0; t <= 18; t += 0.5)
            if (clock.Tap(t)) lights.Strike(0, t);
        clock.Advance(18.01);
        lights.Evaluate(18.01, 0.14f, 1);
        Check(Array.TrueForAll(lights.Levels, v => v > 0.8f), "Expected all 100 flashes at 120 BPM");
        clock.Advance(18.2);
        lights.Evaluate(18.2, 0.14f, 1);
        Check(Array.TrueForAll(lights.Levels, v => v == 0), "Lights stayed on between beats");
        clock.Advance(18.51);
        lights.Evaluate(18.51, 0.14f, 1);
        Check(lights.Levels[0] == 0 && lights.Levels[1] > 0.8f, "Centre must only flash on clicks");
    }

    static List<double>[] ChangingTempo(double frame)
    {
        var clock = Create();
        var events = new List<double>[Count];
        for (int i = 0; i < Count; i++) events[i] = new List<double>();
        clock.Beat += (i, t) => {
            var times = events[i];
            if (times.Count > 0) Check(t - times[times.Count - 1] > 0.2, "Double tick");
            times.Add(t);
        };
        double now = 0;
        double sample = 0;
        for (int i = 0; i < 64; i++)
        {
            now += (i < 28 ? 0.65 : 0.42) + (i % 2 == 0 ? 0.012 : -0.012);
            while (sample < now)
            {
                clock.Advance(sample);
                sample += frame;
            }
            Check(clock.Tap(now) && clock.TapIndex == i, "Lost user click");
            if (i == 27 || i == 63) Check(WorstError(clock) < 0.05, "Did not track jittery tempo");
        }
        Check(Math.Abs(clock.Period - 0.42) < 0.005, "Did not adapt to new tempo");
        for (int i = 0; i < Count; i++)
            Check(events[i].Count > 50, "Missing follower beats");
        return events;
    }

    static void Main()
    {
        FreeRunning();
        foreach (double period in new[] { 0.2, 0.333, 0.5, 1.0, 2.0 }) TapAndRelease(period);
        double low = ErrorAfterLateTap(0.01);
        double custom = ErrorAfterLateTap(0.0375);
        double medium = ErrorAfterLateTap(0.05);
        double high = ErrorAfterLateTap(0.10);
        Check(low > custom && custom > medium && medium > high, "Higher alpha must correct phase errors faster");
        GradualRelease();
        IndependentLights();
        SynchronizedLights();
        var slow = ChangingTempo(1.0 / 23);
        var fast = ChangingTempo(1.0 / 144);
        for (int i = 0; i < Count; i++)
        {
            Check(slow[i].Count == fast[i].Count, "Frame rate changed beat count");
            for (int k = 0; k < slow[i].Count; k++)
                Check(Math.Abs(slow[i][k] - fast[i][k]) < 1e-8, "Frame rate changed timing");
        }
        Console.WriteLine("Timing tests passed.");
    }
}
