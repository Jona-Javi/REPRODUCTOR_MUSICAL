using System;
using System.IO;
using NAudio.Wave;

namespace PROYECTO_REPRODUCTOR_MUSICAL.Modelos
{
    public sealed class AudioPlayerModel : IDisposable
    {
        private readonly object stateLock = new object();
        private AudioFileReader reader;
        private WaveOutEvent output;
        private AudioAnalyzer analyzer = new AudioAnalyzer();
        private int sampleRate;
        private volatile float volume = 0.65f;
        private bool disposed;

        public string TrackName { get; private set; }

        public bool IsLoaded
        {
            get
            {
                lock (stateLock) return reader != null;
            }
        }

        public bool IsPlaying
        {
            get
            {
                lock (stateLock) return output != null && output.PlaybackState == PlaybackState.Playing;
            }
        }

        public bool IsPaused
        {
            get
            {
                lock (stateLock) return output != null && output.PlaybackState == PlaybackState.Paused;
            }
        }

        public float Volume
        {
            get { return volume; }
            set { volume = Math.Max(0f, Math.Min(1f, value)); }
        }

        public void Load(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("Debe seleccionar un archivo de audio.", "path");

            AudioFileReader nextReader = null;
            WaveOutEvent nextOutput = null;
            try
            {
                nextReader = new AudioFileReader(path);
                // Aplicamos el volumen antes de enviar las muestras al analizador (post-fader)
                // para que las visualizaciones respondan tanto a la música como al volumen elegido.
                nextReader.Volume = 1.0f;

                AudioAnalyzer nextAnalyzer = new AudioAnalyzer();
                nextOutput = new WaveOutEvent();
                nextOutput.Init(new AnalyzingSampleProvider(nextReader, nextAnalyzer, () => volume));

                lock (stateLock)
                {
                    DisposeCurrentLocked();
                    reader = nextReader;
                    output = nextOutput;
                    analyzer = nextAnalyzer;
                    sampleRate = reader.WaveFormat.SampleRate;
                    TrackName = Path.GetFileName(path);
                    nextReader = null;
                    nextOutput = null;
                }
            }
            finally
            {
                if (nextOutput != null) nextOutput.Dispose();
                if (nextReader != null) nextReader.Dispose();
            }
        }

        public void Play()
        {
            lock (stateLock)
            {
                EnsureLoadedLocked();
                bool reachedEnd = reader.Position >= reader.Length ||
                                  (reader.TotalTime > TimeSpan.Zero && reader.CurrentTime >= reader.TotalTime - TimeSpan.FromMilliseconds(150));
                if (output.PlaybackState == PlaybackState.Stopped && reachedEnd)
                {
                    reader.CurrentTime = TimeSpan.Zero;
                    analyzer.Reset();
                }
                output.Play();
            }
        }

        public void Pause()
        {
            lock (stateLock)
            {
                if (output != null && output.PlaybackState == PlaybackState.Playing)
                    output.Pause();
            }
        }

        public void Stop()
        {
            lock (stateLock)
            {
                if (output == null || reader == null) return;
                output.Stop();
                reader.CurrentTime = TimeSpan.Zero;
                analyzer.Reset();
            }
        }

        public void Seek(double normalizedPosition)
        {
            lock (stateLock)
            {
                if (reader == null || reader.TotalTime <= TimeSpan.Zero) return;
                double clamped = Math.Max(0.0, Math.Min(1.0, normalizedPosition));
                TimeSpan maxSafe = reader.TotalTime > TimeSpan.FromMilliseconds(100)
                    ? reader.TotalTime - TimeSpan.FromMilliseconds(100)
                    : reader.TotalTime;
                TimeSpan target = TimeSpan.FromMilliseconds(clamped * maxSafe.TotalMilliseconds);
                reader.CurrentTime = target;
                if (output == null || output.PlaybackState != PlaybackState.Playing)
                    analyzer.Reset();
            }
        }

        public void SeekRelative(TimeSpan delta)
        {
            lock (stateLock)
            {
                if (reader == null || reader.TotalTime <= TimeSpan.Zero) return;
                double nextMs = reader.CurrentTime.TotalMilliseconds + delta.TotalMilliseconds;
                double clampedMs = Math.Max(0.0, Math.Min(reader.TotalTime.TotalMilliseconds - 50.0, nextMs));
                if (clampedMs < 0.0) clampedMs = 0.0;
                reader.CurrentTime = TimeSpan.FromMilliseconds(clampedMs);
            }
        }

        public AudioFrame GetFrame()
        {
            lock (stateLock)
            {
                TimeSpan position = reader == null ? TimeSpan.Zero : reader.CurrentTime;
                TimeSpan duration = reader == null ? TimeSpan.Zero : reader.TotalTime;
                bool playing = output != null && output.PlaybackState == PlaybackState.Playing;
                return analyzer.Snapshot(sampleRate, position, duration, playing);
            }
        }

        private void EnsureLoadedLocked()
        {
            if (reader == null || output == null)
                throw new InvalidOperationException("Primero debe cargar un archivo MP3 o WAV.");
        }

        private void DisposeCurrentLocked()
        {
            if (output != null)
            {
                output.Stop();
                output.Dispose();
                output = null;
            }
            if (reader != null)
            {
                reader.Dispose();
                reader = null;
            }
        }

        public void Dispose()
        {
            lock (stateLock)
            {
                if (disposed) return;
                DisposeCurrentLocked();
                disposed = true;
            }
        }

        private sealed class AnalyzingSampleProvider : ISampleProvider
        {
            private readonly ISampleProvider source;
            private readonly AudioAnalyzer analyzer;
            private readonly Func<float> getVolume;
            private readonly int channels;
            private float[] monoSamples = new float[0];

            public AnalyzingSampleProvider(ISampleProvider source, AudioAnalyzer analyzer, Func<float> getVolume)
            {
                this.source = source;
                this.analyzer = analyzer;
                this.getVolume = getVolume;
                channels = Math.Max(1, source.WaveFormat.Channels);
            }

            public WaveFormat WaveFormat { get { return source.WaveFormat; } }

            public int Read(float[] buffer, int offset, int count)
            {
                int samplesRead = source.Read(buffer, offset, count);
                if (samplesRead <= 0) return samplesRead;

                int frameCount = samplesRead / channels;
                if (monoSamples.Length < frameCount) monoSamples = new float[frameCount];

                float gain = getVolume();
                for (int frame = 0; frame < frameCount; frame++)
                {
                    int baseIndex = offset + frame * channels;
                    float sum = 0f;
                    for (int channel = 0; channel < channels; channel++)
                    {
                        float scaledSample = buffer[baseIndex + channel] * gain;
                        buffer[baseIndex + channel] = scaledSample;
                        sum += scaledSample;
                    }
                    monoSamples[frame] = sum / channels;
                }

                analyzer.Push(monoSamples, 0, frameCount);
                return samplesRead;
            }
        }
    }
}
