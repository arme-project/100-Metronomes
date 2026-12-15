using System;

namespace Metronomes
{
    // Prepare one tick/tock pair per timbre when the audio device is ready.
    internal sealed class TickSamples
    {
        readonly float[][] player, maple, walnut, brass;

        public TickSamples(int rate)
        {
            player = Pair(rate, 332, 870, 2010, 0.29);
            maple = Pair(rate, 555, 1321, 2230, 0.20);
            walnut = Pair(rate, 379, 955, 1660, 0.16);
            brass = Pair(rate, 703, 1560, 2860, 0.45);
        }

        public float[] Select(int index, bool alternate, float variation)
        {
            int side = alternate ? 1 : 0;
            if (index == 0) return player[side];
            // Permute the 99 seats so extra colours are spread across the stage.
            int seat = (index * 37) % 99;
            if (seat + 0.5f > variation * 49) return maple[side];
            return seat % 3 == 0 ? brass[side] : walnut[side];
        }

        static float[][] Pair(int rate, int body, int plate, int tooth, double metal)
        {
            var pair = new float[2][];
            for (int side = 0; side < 2; side++)
            {
                float[] wave = pair[side] = new float[rate / 10];
                var random = new Random(tooth + side);
                double pitch = side == 0 ? 1 : 0.866;

                // The escapement strikes the tooth and settles against the stop.
                // Excite the same case on each side, with different contact tones.
                int stop = (int)(rate * (side == 0 ? 0.0103 : 0.0121));
                for (int i = 0; i < wave.Length; i++)
                {
                    double t = i / (double)rate;
                    double noise = random.NextDouble() * 2 - 1;
                    double click = 0.64 * noise * Math.Exp(-t / 0.0028)
                                 + Ring(t, tooth * pitch, 0.0042) * 0.51
                                 + Ring(t, tooth * pitch * 1.27, 0.0031) * 0.35
                                 + Ring(t, tooth * 2.34, 0.0085) * metal
                                 + Ring(t, tooth * 2.52, 0.0061) * metal * 0.65;
                    wave[i] += (float)(click
                             + Ring(t, body, 0.014) * 0.43
                             + Ring(t, body * 1.37, 0.012) * 0.28
                             + Ring(t, plate * pitch, 0.009) * 0.52
                             + Ring(t, plate * 1.063, 0.006) * 0.26);
                    if (i + stop < wave.Length) wave[i + stop] += (float)(click * 0.48);
                }

                // Soft early reflections from the wooden stage and the room.
                int floor = (int)(rate * 0.0061);
                int wall = (int)(rate * 0.0237);
                for (int i = wall; i < wave.Length; i++) wave[i] += wave[i - wall] * 0.19f;
                for (int i = floor; i < wave.Length; i++) wave[i] += wave[i - floor] * 0.24f;

                float peak = 0;
                for (int i = 0; i < wave.Length; i++) peak = Math.Max(peak, Math.Abs(wave[i]));
                for (int i = 0; i < wave.Length; i++) wave[i] /= peak;
            }
            return pair;
        }

        static double Ring(double t, double frequency, double decay) =>
            Math.Sin(2 * Math.PI * frequency * t) * Math.Exp(-t / decay);
    }
}
