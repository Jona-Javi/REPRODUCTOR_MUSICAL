using System;
using System.Collections.Generic;
using System.IO;
using PROYECTO_REPRODUCTOR_MUSICAL.Modelos;

namespace PROYECTO_REPRODUCTOR_MUSICAL.Controladores
{
    public enum VisualizationMode
    {
        Spectrum,
        Waveform,
        Geometry,
        Bezier,
        BSpline,
        Clipping,
        Wireframe,
        FloodFill
    }

    public enum ColorTheme
    {
        Spectrum,
        Aurora,
        Sunset,
        Cyberpunk,
        Ocean,
        Fire,
        Pastel,
        Monochrome
    }

    public enum AppTheme
    {
        Dark,
        Light
    }

    public sealed class PlayerController : IDisposable
    {
        private readonly AudioPlayerModel player;
        private readonly List<string> playlist = new List<string>();
        private int currentTrackIndex = -1;
        private VisualizationMode mode;
        private ColorTheme theme;
        private AppTheme uiTheme;

        public PlayerController(AudioPlayerModel player)
        {
            this.player = player ?? throw new ArgumentNullException("player");
            mode = VisualizationMode.Spectrum;
            theme = ColorTheme.Spectrum;
            uiTheme = AppTheme.Dark;
        }

        public event EventHandler StateChanged;

        public VisualizationMode Mode
        {
            get { return mode; }
            set
            {
                if (mode == value) return;
                mode = value;
                RaiseStateChanged();
            }
        }

        public ColorTheme Theme
        {
            get { return theme; }
            set
            {
                if (theme == value) return;
                theme = value;
                RaiseStateChanged();
            }
        }

        public AppTheme UiTheme
        {
            get { return uiTheme; }
            set
            {
                if (uiTheme == value) return;
                uiTheme = value;
                RaiseStateChanged();
            }
        }

        public void ToggleUiTheme()
        {
            UiTheme = uiTheme == AppTheme.Dark ? AppTheme.Light : AppTheme.Dark;
        }

        public string TrackName { get { return player.TrackName ?? "Ninguna pista cargada"; } }
        public string TrackPath { get { return player.TrackPath; } }
        public IReadOnlyList<string> Playlist { get { return playlist.AsReadOnly(); } }
        public int CurrentTrackIndex { get { return currentTrackIndex; } }
        public bool IsLoaded { get { return player.IsLoaded; } }
        public bool IsPlaying { get { return player.IsPlaying; } }
        public bool IsPaused { get { return player.IsPaused; } }
        public int VolumePercent { get { return (int)Math.Round(player.Volume * 100f); } }

        public void Load(string path)
        {
            player.Load(path);
            int idx = FindTrackIndex(path);
            if (idx < 0)
            {
                playlist.Add(path);
                idx = playlist.Count - 1;
            }
            currentTrackIndex = idx;
            RaiseStateChanged();
        }

        public void SetPlaylist(IEnumerable<string> paths, bool loadFirst = false, bool autoPlay = false)
        {
            playlist.Clear();
            currentTrackIndex = -1;
            if (paths != null)
            {
                foreach (string p in paths)
                {
                    if (!string.IsNullOrWhiteSpace(p) && File.Exists(p) && FindTrackIndex(p) < 0)
                        playlist.Add(p);
                }
            }

            if (loadFirst && playlist.Count > 0)
            {
                SelectTrack(0, autoPlay);
                return;
            }

            RaiseStateChanged();
        }

        public int AddTracks(IEnumerable<string> paths, bool playFirstAdded = false)
        {
            if (paths == null) return 0;
            int firstIndex = -1;
            int added = 0;

            foreach (string p in paths)
            {
                if (string.IsNullOrWhiteSpace(p) || !File.Exists(p)) continue;
                int existing = FindTrackIndex(p);
                if (existing < 0)
                {
                    playlist.Add(p);
                    existing = playlist.Count - 1;
                    added++;
                }
                if (firstIndex < 0) firstIndex = existing;
            }

            if (firstIndex >= 0 && (playFirstAdded || !IsLoaded))
            {
                SelectTrack(firstIndex, playFirstAdded);
                return added;
            }

            if (added > 0) RaiseStateChanged();
            return added;
        }

        public void SelectTrack(int index, bool autoPlay)
        {
            if (index < 0 || index >= playlist.Count) return;
            player.Load(playlist[index]);
            currentTrackIndex = index;
            if (autoPlay) player.Play();
            RaiseStateChanged();
        }

        public void NextTrack(bool autoPlay = true)
        {
            if (playlist.Count == 0) return;
            int next = currentTrackIndex < 0 ? 0 : (currentTrackIndex + 1) % playlist.Count;
            SelectTrack(next, autoPlay);
        }

        public void PreviousTrack(bool autoPlay = true)
        {
            if (playlist.Count == 0) return;
            int prev = currentTrackIndex <= 0 ? playlist.Count - 1 : currentTrackIndex - 1;
            SelectTrack(prev, autoPlay);
        }

        public bool ConsumeTrackCompleted()
        {
            return player.ConsumeTrackCompleted();
        }

        private int FindTrackIndex(string path)
        {
            for (int i = 0; i < playlist.Count; i++)
            {
                if (string.Equals(playlist[i], path, StringComparison.OrdinalIgnoreCase))
                    return i;
            }
            return -1;
        }

        public void Play()
        {
            player.Play();
            RaiseStateChanged();
        }

        public void Pause()
        {
            player.Pause();
            RaiseStateChanged();
        }

        public void TogglePlayPause()
        {
            if (player.IsPlaying) Pause();
            else Play();
        }

        public void Stop()
        {
            player.Stop();
            RaiseStateChanged();
        }

        public void Seek(double normalizedPosition)
        {
            player.Seek(normalizedPosition);
            RaiseStateChanged();
        }

        public void SeekRelative(TimeSpan delta)
        {
            player.SeekRelative(delta);
            RaiseStateChanged();
        }

        public void SetVolume(int volumePercent)
        {
            player.Volume = Math.Max(0, Math.Min(100, volumePercent)) / 100f;
        }

        public AudioFrame GetFrame()
        {
            return player.GetFrame();
        }

        // Alias en español para mantener compatibilidad con la documentación y vistas
        public VisualizationMode Modo { get { return Mode; } set { Mode = value; } }
        public ColorTheme Paleta { get { return Theme; } set { Theme = value; } }
        public AppTheme TemaInterfaz { get { return UiTheme; } set { UiTheme = value; } }
        public void AlternarTema() { ToggleUiTheme(); }
        public string NombrePista { get { return TrackName; } }
        public bool TienePista { get { return IsLoaded; } }
        public void Cargar(string path) { Load(path); }
        public void Reproducir() { Play(); }
        public void Pausar() { Pause(); }
        public void Detener() { Stop(); }
        public void Buscar(double posicionNormalizada) { Seek(posicionNormalizada); }
        public void EstablecerVolumen(int porcentaje) { SetVolume(porcentaje); }
        public AudioFrame ObtenerMarco() { return GetFrame(); }

        private void RaiseStateChanged()
        {
            EventHandler handler = StateChanged;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        public void Dispose()
        {
            player.Dispose();
        }
    }
}
