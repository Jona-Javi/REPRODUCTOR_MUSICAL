using System;

namespace PROYECTO_REPRODUCTOR_MUSICAL.Modelos
{
    public sealed class AudioFrame
    {
        public static readonly AudioFrame Empty = new AudioFrame(new float[0], new float[0], 0f, 0, TimeSpan.Zero, TimeSpan.Zero, false);

        public AudioFrame(float[] waveform, float[] spectrum, float amplitude, int sampleRate, TimeSpan position, TimeSpan duration, bool isPlaying)
        {
            Waveform = waveform ?? new float[0];
            Spectrum = spectrum ?? new float[0];
            Amplitude = amplitude;
            SampleRate = sampleRate;
            Position = position;
            Duration = duration;
            IsPlaying = isPlaying;
        }

        public float[] Waveform { get; private set; }
        public float[] Spectrum { get; private set; }
        public float Amplitude { get; private set; }
        public int SampleRate { get; private set; }
        public TimeSpan Position { get; private set; }
        public TimeSpan Duration { get; private set; }
        public bool IsPlaying { get; private set; }
    }
}
