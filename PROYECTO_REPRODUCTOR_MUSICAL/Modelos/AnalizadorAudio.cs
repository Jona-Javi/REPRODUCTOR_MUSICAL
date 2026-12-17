using System;
using System.Diagnostics;
using System.Numerics;

namespace PROYECTO_REPRODUCTOR_MUSICAL.Modelos
{
    public sealed class AudioAnalyzer
    {
        private const int FftSize = 2048;
        private const int HopSize = 512;
        private const int WaveformSize = 1024;
        // Historial circular (potencia de 2) para sincronizar la ventana temporal con la posición real de reproducción (~740 ms a 44.1 kHz)
        private const int WaveformHistorySize = 32768;
        private const int WaveformHistoryMask = WaveformHistorySize - 1;

        private static readonly double[] HannWindow = CreateHannWindow();
        private static readonly int[] BitReverseTable = CreateBitReverseTable();

        private readonly object sync = new object();
        private readonly Stopwatch pushClock = Stopwatch.StartNew();
        private readonly float[] fftInput = new float[FftSize];
        private readonly float[] waveformHistory = new float[WaveformHistorySize];
        private readonly Complex[] fftBuffer = new Complex[FftSize];
        private readonly float[] spectrum = new float[FftSize / 2];

        private int fftWriteIndex;
        private int hopCounter;
        private long totalSamplesWritten;
        private double lastPushTimeSeconds;
        private int lastPushCount;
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
                Array.Clear(waveformHistory, 0, waveformHistory.Length);
                Array.Clear(spectrum, 0, spectrum.Length);
                fftWriteIndex = 0;
                hopCounter = 0;
                totalSamplesWritten = 0;
                lastPushTimeSeconds = pushClock.Elapsed.TotalSeconds;
                lastPushCount = 0;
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
                    waveformHistory[totalSamplesWritten & WaveformHistoryMask] = sample;
                    totalSamplesWritten++;
                    squareSum += sample * sample;
                    squareCount++;
                    hopCounter++;

                    if (hopCounter >= HopSize)
                    {
                        hopCounter = 0;
                        ComputeSpectrumInPlace(fftWriteIndex);
                    }
                }

                lastPushTimeSeconds = pushClock.Elapsed.TotalSeconds;
                lastPushCount = count;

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
            return Snapshot(sampleRate, position, duration, isPlaying, null);
        }

        public AudioFrame Snapshot(int sampleRate, TimeSpan position, TimeSpan duration, bool isPlaying, long? playbackSampleIndex)
        {
            lock (sync)
            {
                long endSample = ResolveWaveformEndSample(sampleRate, isPlaying, playbackSampleIndex);

                float[] orderedWaveform = new float[WaveformSize];
                long startSample = endSample - WaveformSize;
                for (int i = 0; i < WaveformSize; i++)
                {
                    long idx = startSample + i;
                    orderedWaveform[i] = (idx >= 0 && idx < totalSamplesWritten)
                        ? waveformHistory[idx & WaveformHistoryMask]
                        : 0f;
                }

                float[] spectrumCopy = new float[spectrum.Length];
                Array.Copy(spectrum, spectrumCopy, spectrum.Length);

                return new AudioFrame(orderedWaveform, spectrumCopy, isPlaying ? amplitude : 0f, sampleRate, position, duration, isPlaying);
            }
        }

        private long ResolveWaveformEndSample(int sampleRate, bool isPlaying, long? playbackSampleIndex)
        {
            if (totalSamplesWritten <= 0)
                return 0;

            if (playbackSampleIndex.HasValue && sampleRate > 0)
            {
                long requested = playbackSampleIndex.Value;
                long minAvailable = Math.Max(0L, totalSamplesWritten - WaveformHistorySize + WaveformSize);
                long maxAllowedLag = Math.Max(WaveformSize, (long)(sampleRate * 0.25));
                long maxAllowedLead = Math.Max(256L, (long)(sampleRate * 0.05));

                if (requested <= totalSamplesWritten + maxAllowedLead && (totalSamplesWritten - requested) <= maxAllowedLag)
                    return Math.Max(minAvailable, Math.Min(totalSamplesWritten, requested));
            }

            if (!isPlaying || sampleRate <= 0 || lastPushCount <= 0)
                return totalSamplesWritten;

            // Respaldo: interpolación continua dentro del último bloque recibido si el driver no reporta GetPosition
            double elapsed = Math.Max(0.0, pushClock.Elapsed.TotalSeconds - lastPushTimeSeconds);
            long advance = (long)(elapsed * sampleRate);
            long basePos = Math.Max(0L, totalSamplesWritten - lastPushCount);
            return Math.Min(totalSamplesWritten, basePos + advance);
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
