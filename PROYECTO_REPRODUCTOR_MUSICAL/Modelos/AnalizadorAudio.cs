using System;
using System.Numerics;

namespace PROYECTO_REPRODUCTOR_MUSICAL.Modelos
{
    public sealed class AudioAnalyzer
    {
        private const int FftSize = 2048;
        private const int HopSize = 512;
        private const int WaveformSize = 1024;

        private static readonly double[] HannWindow = CreateHannWindow();
        private static readonly int[] BitReverseTable = CreateBitReverseTable();

        private readonly object sync = new object();
        private readonly float[] fftInput = new float[FftSize];
        private readonly float[] waveform = new float[WaveformSize];
        private readonly Complex[] fftBuffer = new Complex[FftSize];
        private readonly float[] spectrum = new float[FftSize / 2];

        private int fftWriteIndex;
        private int hopCounter;
        private int waveformWriteIndex;
        private float amplitude;
        private double squareSum;
        private long squareCount;

        private static double[] CreateHannWindow()
        {
            double[] window = new double[FftSize];
            for (int i = 0; i < FftSize; i++)
                window[i] = 0.5 - 0.5 * Math.Cos(2.0 * Math.PI * i / (FftSize - 1));
            return window;
        }

        private static int[] CreateBitReverseTable()
        {
            int[] table = new int[FftSize];
            for (int i = 0; i < FftSize; i++)
            {
                int reversed = 0;
                int value = i;
                for (int bit = 1; bit < FftSize; bit <<= 1)
                {
                    reversed = (reversed << 1) | (value & 1);
                    value >>= 1;
                }
                table[i] = reversed;
            }
            return table;
        }

        public void Reset()
        {
            lock (sync)
            {
                Array.Clear(fftInput, 0, fftInput.Length);
                Array.Clear(waveform, 0, waveform.Length);
                Array.Clear(spectrum, 0, spectrum.Length);
                fftWriteIndex = 0;
                hopCounter = 0;
                waveformWriteIndex = 0;
                squareSum = 0;
                squareCount = 0;
                amplitude = 0;
            }
        }

        public void Push(float[] samples, int offset, int count)
        {
            if (samples == null) throw new ArgumentNullException("samples");
            if (offset < 0 || count < 0 || offset > samples.Length - count) throw new ArgumentOutOfRangeException("count");
            if (count == 0) return;

            lock (sync)
            {
                for (int i = offset; i < offset + count; i++)
                {
                    float sample = Math.Max(-1f, Math.Min(1f, samples[i]));
                    fftInput[fftWriteIndex] = sample;
                    fftWriteIndex = (fftWriteIndex + 1) % FftSize;
                    waveform[waveformWriteIndex] = sample;
                    waveformWriteIndex = (waveformWriteIndex + 1) % WaveformSize;
                    squareSum += sample * sample;
                    squareCount++;
                    hopCounter++;

                    if (hopCounter >= HopSize)
                    {
                        hopCounter = 0;
                        ComputeSpectrumInPlace(fftWriteIndex);
                    }
                }

                if (squareCount > 0)
                {
                    amplitude = (float)Math.Sqrt(squareSum / squareCount);
                    squareSum = 0;
                    squareCount = 0;
                }
            }
        }

        public AudioFrame Snapshot(int sampleRate, TimeSpan position, TimeSpan duration, bool isPlaying)
        {
            lock (sync)
            {
                float[] orderedWaveform = new float[WaveformSize];
                for (int i = 0; i < WaveformSize; i++)
                    orderedWaveform[i] = waveform[(waveformWriteIndex + i) % WaveformSize];

                float[] spectrumCopy = new float[spectrum.Length];
                Array.Copy(spectrum, spectrumCopy, spectrum.Length);

                return new AudioFrame(orderedWaveform, spectrumCopy, isPlaying ? amplitude : 0f, sampleRate, position, duration, isPlaying);
            }
        }

        private void ComputeSpectrumInPlace(int oldestIndex)
        {
            for (int i = 0; i < FftSize; i++)
            {
                int sourceIndex = (oldestIndex + i) % FftSize;
                fftBuffer[BitReverseTable[i]] = new Complex(fftInput[sourceIndex] * HannWindow[i], 0.0);
            }

            for (int length = 2; length <= FftSize; length <<= 1)
            {
                double angle = -2.0 * Math.PI / length;
                Complex root = new Complex(Math.Cos(angle), Math.Sin(angle));
                int half = length >> 1;

                for (int start = 0; start < FftSize; start += length)
                {
                    Complex factor = Complex.One;
                    for (int k = 0; k < half; k++)
                    {
                        Complex even = fftBuffer[start + k];
                        Complex odd = factor * fftBuffer[start + k + half];
                        fftBuffer[start + k] = even + odd;
                        fftBuffer[start + k + half] = even - odd;
                        factor *= root;
                    }
                }
            }

            // Magnitudes normalizadas con compensación perceptual suave para equilibrar graves, medios y agudos.
            const double scale = 2.0 / FftSize;
            for (int i = 0; i < spectrum.Length; i++)
            {
                double normalized = fftBuffer[i].Magnitude * scale;
                double tilt = 5.5 + 9.0 * ((double)i / spectrum.Length);
                double boosted = normalized * tilt;
                spectrum[i] = boosted < 0.0015 ? 0f : (float)Math.Min(1.0, Math.Pow(boosted, 0.72));
            }
        }
    }
}
