using System;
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
        Aurora,
        Sunset,
        Monochrome
    }

    public sealed class PlayerController : IDisposable
    {
        private readonly AudioPlayerModel player;
        private VisualizationMode mode;
        private ColorTheme theme;

        public PlayerController(AudioPlayerModel player)
        {
            this.player = player ?? throw new ArgumentNullException("player");
            mode = VisualizationMode.Spectrum;
            theme = ColorTheme.Aurora;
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

        public string TrackName { get { return player.TrackName ?? "Ninguna pista cargada"; } }
        public bool IsLoaded { get { return player.IsLoaded; } }
        public bool IsPlaying { get { return player.IsPlaying; } }
        public bool IsPaused { get { return player.IsPaused; } }
        public int VolumePercent { get { return (int)Math.Round(player.Volume * 100f); } }

        public void Load(string path)
        {
            player.Load(path);
            RaiseStateChanged();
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
