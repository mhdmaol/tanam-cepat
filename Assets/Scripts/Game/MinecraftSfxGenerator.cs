using UnityEngine;

namespace TanamCepat.Game
{
    public static class MinecraftSfxGenerator
    {
        private const int SampleRate = 44100;

        public static AudioClip CreateClickClip()
        {
            return BuildSequenceClip("McSfx_Click", new[]
            {
                (720f, 0.045f, 0.22f)
            }, true);
        }

        public static AudioClip CreateCorrectClip()
        {
            return BuildSequenceClip("McSfx_Correct", new[]
            {
                (523.25f, 0.08f, 0.25f), // C5
                (659.25f, 0.08f, 0.25f), // E5
                (783.99f, 0.09f, 0.26f), // G5
                (1046.50f, 0.17f, 0.28f) // C6
            }, false);
        }

        public static AudioClip CreateWrongClip()
        {
            return BuildSequenceClip("McSfx_Wrong", new[]
            {
                (260f, 0.11f, 0.24f),
                (185f, 0.18f, 0.24f)
            }, true);
        }

        public static AudioClip CreateFanfareClip()
        {
            return BuildSequenceClip("McSfx_Fanfare", new[]
            {
                (523.25f, 0.09f, 0.24f), // C5
                (659.25f, 0.09f, 0.24f), // E5
                (783.99f, 0.09f, 0.25f), // G5
                (1046.50f, 0.14f, 0.27f), // C6
                (1318.51f, 0.24f, 0.28f)  // E6
            }, false);
        }

        public static AudioClip CreateGameOverClip()
        {
            return BuildSequenceClip("McSfx_GameOver", new[]
            {
                (392.00f, 0.14f, 0.24f), // G4
                (349.23f, 0.14f, 0.24f), // F4
                (311.13f, 0.14f, 0.24f), // Eb4
                (261.63f, 0.30f, 0.26f)  // C4
            }, true);
        }

        private static AudioClip BuildSequenceClip(string clipName, (float freq, float dur, float amp)[] notes, bool squareWave)
        {
            int totalSamples = 0;
            for (int i = 0; i < notes.Length; i++)
                totalSamples += Mathf.Max(1, Mathf.RoundToInt(notes[i].dur * SampleRate));

            float[] samples = new float[totalSamples];
            int cursor = 0;

            for (int i = 0; i < notes.Length; i++)
            {
                float freq = notes[i].freq;
                int count = Mathf.Max(1, Mathf.RoundToInt(notes[i].dur * SampleRate));
                float amp = notes[i].amp;

                int fadeIn = Mathf.Min(count / 4, Mathf.RoundToInt(0.006f * SampleRate));
                int fadeOut = Mathf.Min(count / 2, Mathf.RoundToInt(0.025f * SampleRate));

                for (int s = 0; s < count; s++)
                {
                    float t = (float)s / SampleRate;
                    float phase = (t * freq) % 1f;
                    float wave = squareWave
                        ? (phase < 0.5f ? 0.85f : -0.85f)
                        : (4f * Mathf.Abs(phase - 0.5f) - 1f); // crisp triangle chime

                    float env = 1f;
                    if (fadeIn > 0 && s < fadeIn)
                        env = (float)s / fadeIn;
                    else if (fadeOut > 0 && s >= count - fadeOut)
                        env = (float)(count - 1 - s) / fadeOut;

                    samples[cursor + s] = wave * amp * env;
                }

                cursor += count;
            }

            var clip = AudioClip.Create(clipName, totalSamples, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
