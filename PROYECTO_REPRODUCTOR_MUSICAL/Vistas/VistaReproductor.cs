using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using PROYECTO_REPRODUCTOR_MUSICAL.Controladores;
using PROYECTO_REPRODUCTOR_MUSICAL.Modelos;

namespace PROYECTO_REPRODUCTOR_MUSICAL.Vistas
{
    public partial class VistaReproductor : Form
    {
        private static readonly Color ColorTenue = Color.FromArgb(151, 165, 185);
        private readonly PlayerController controlador;
        private readonly Timer temporizadorVisualizacion;
        private readonly ToolTip ayudas;
        private bool arrastrandoProgreso;
        private bool actualizandoSelectores;

        public VistaReproductor()
        {
            InitializeComponent();
            KeyPreview = true;

            controlador = new PlayerController(new AudioPlayerModel());
            temporizadorVisualizacion = new Timer { Interval = 16 };
            ayudas = new ToolTip { InitialDelay = 300, ReshowDelay = 150, AutoPopDelay = 5000 };

            ConfigurarAyudas();

            actualizandoSelectores = true;
            selectorModo.SelectedIndex = 0;
            selectorPaleta.SelectedIndex = 0;
            actualizandoSelectores = false;

            controlador.StateChanged += Controlador_StateChanged;
            botonAbrir.Click += AbrirPista_Click;
            botonReproducir.Click += Reproducir_Click;
            botonPausar.Click += Pausar_Click;
            botonDetener.Click += Detener_Click;
            controlVolumen.Scroll += Volumen_Scroll;
            selectorModo.SelectedIndexChanged += Modo_Seleccionado;
            selectorPaleta.SelectedIndexChanged += Paleta_Seleccionada;
            barraProgreso.MouseDown += BarraProgreso_MouseDown;
            barraProgreso.MouseMove += BarraProgreso_MouseMove;
            barraProgreso.MouseUp += BarraProgreso_MouseUp;
            temporizadorVisualizacion.Tick += ActualizarVisualizacion_Tick;

            controlador.SetVolume(controlVolumen.Value);
            AplicarAcentoPaleta();
            ActualizarEncabezadoModo();
            ActualizarVista();
            temporizadorVisualizacion.Start();
        }

        private void ConfigurarAyudas()
        {
            ayudas.SetToolTip(botonAbrir, "Abrir un archivo MP3 o WAV");
            ayudas.SetToolTip(botonReproducir, "Reproducir pista (Espacio)");
            ayudas.SetToolTip(botonPausar, "Pausar reproducción (Espacio)");
            ayudas.SetToolTip(botonDetener, "Detener y volver al inicio");
            ayudas.SetToolTip(barraProgreso, "Haz clic o arrastra para saltar a otro punto de la pista");
            ayudas.SetToolTip(controlVolumen, "Ajustar el volumen de salida y la intensidad de la visualización");
            ayudas.SetToolTip(selectorModo, "Cambiar visualización activa (teclas 1 a 8)");
            ayudas.SetToolTip(selectorPaleta, "Cambiar paleta cromática (tecla P)");
        }

        private void Controlador_StateChanged(object sender, EventArgs e)
        {
            if (IsDisposed) return;
            AplicarAcentoPaleta();
            ActualizarEncabezadoModo();
            ActualizarVista();
        }

        private void AbrirPista_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog dialogo = new OpenFileDialog())
            {
                dialogo.Title = "Abrir archivo de audio";
                dialogo.Filter = "Archivos de audio (*.mp3;*.wav)|*.mp3;*.wav|MP3 (*.mp3)|*.mp3|WAV (*.wav)|*.wav";
                dialogo.CheckFileExists = true;

                string carpetaEjemplos = BuscarCarpetaEjemplos();
                if (!string.IsNullOrEmpty(carpetaEjemplos))
                    dialogo.InitialDirectory = carpetaEjemplos;

                if (dialogo.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    controlador.Load(dialogo.FileName);
                    controlador.SetVolume(controlVolumen.Value);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "No se pudo cargar el archivo de audio.\n\n" + ex.Message, "Error al abrir la pista", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void Reproducir_Click(object sender, EventArgs e)
        {
            if (!controlador.TienePista)
            {
                MessageBox.Show(this, "Abre primero un archivo MP3 o WAV.", "No hay una pista cargada", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            EjecutarAccion(controlador.Play);
        }

        private void Pausar_Click(object sender, EventArgs e) { EjecutarAccion(controlador.Pause); }
        private void Detener_Click(object sender, EventArgs e) { EjecutarAccion(controlador.Stop); }

        private void Volumen_Scroll(object sender, EventArgs e)
        {
            controlador.SetVolume(controlVolumen.Value);
            EstablecerTextoSiCambio(etiquetaPorcentajeVolumen, controlVolumen.Value + "%");
        }

        private void Modo_Seleccionado(object sender, EventArgs e)
        {
            if (actualizandoSelectores) return;
            if (selectorModo.SelectedIndex >= 0)
                controlador.Mode = (VisualizationMode)selectorModo.SelectedIndex;
        }

        private void Paleta_Seleccionada(object sender, EventArgs e)
        {
            if (actualizandoSelectores) return;
            if (selectorPaleta.SelectedIndex >= 0)
                controlador.Theme = (ColorTheme)selectorPaleta.SelectedIndex;
        }

        private void BarraProgreso_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || !controlador.IsLoaded) return;
            arrastrandoProgreso = true;
            BuscarDesdePosicionMouse(e.X);
        }

        private void BarraProgreso_MouseMove(object sender, MouseEventArgs e)
        {
            if (!arrastrandoProgreso || e.Button != MouseButtons.Left) return;
            BuscarDesdePosicionMouse(e.X);
        }

        private void BarraProgreso_MouseUp(object sender, MouseEventArgs e)
        {
            arrastrandoProgreso = false;
        }

        private void BuscarDesdePosicionMouse(int x)
        {
            if (barraProgreso.Width <= 0) return;
            double ratio = Math.Max(0.0, Math.Min(1.0, (double)x / barraProgreso.Width));
            controlador.Seek(ratio);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (selectorModo.DroppedDown || selectorPaleta.DroppedDown)
                return base.ProcessCmdKey(ref msg, keyData);

            if (keyData == Keys.Space)
            {
                if (controlador.IsLoaded)
                    EjecutarAccion(controlador.TogglePlayPause);
                return true;
            }

            if (keyData >= Keys.D1 && keyData <= Keys.D8)
            {
                SeleccionarModo(keyData - Keys.D1);
                return true;
            }

            if (keyData >= Keys.NumPad1 && keyData <= Keys.NumPad8)
            {
                SeleccionarModo(keyData - Keys.NumPad1);
                return true;
            }

            if (keyData == Keys.P)
            {
                int siguiente = (selectorPaleta.SelectedIndex + 1) % selectorPaleta.Items.Count;
                actualizandoSelectores = true;
                selectorPaleta.SelectedIndex = siguiente;
                actualizandoSelectores = false;
                controlador.Theme = (ColorTheme)siguiente;
                return true;
            }

            if (keyData == Keys.Right && controlador.IsLoaded)
            {
                controlador.SeekRelative(TimeSpan.FromSeconds(5));
                return true;
            }

            if (keyData == Keys.Left && controlador.IsLoaded)
            {
                controlador.SeekRelative(TimeSpan.FromSeconds(-5));
                return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void SeleccionarModo(int index)
        {
            if (index < 0 || index >= selectorModo.Items.Count) return;
            actualizandoSelectores = true;
            selectorModo.SelectedIndex = index;
            actualizandoSelectores = false;
            controlador.Mode = (VisualizationMode)index;
        }

        private void ActualizarVisualizacion_Tick(object sender, EventArgs e) { ActualizarVista(); }

        private void ActualizarEncabezadoModo()
        {
            EstablecerTextoSiCambio(etiquetaTituloVisual, VisualizadorGrafico.GetModeTitle(controlador.Mode));
            EstablecerTextoSiCambio(etiquetaSubtituloVisual, VisualizadorGrafico.GetModeSubtitle(controlador.Mode));
        }

        private void AplicarAcentoPaleta()
        {
            Color acento = ObtenerColorAcento();
            etiquetaMarca.ForeColor = acento;
            etiquetaSeccion.ForeColor = acento;
            etiquetaAnalisis.ForeColor = acento;
            botonAbrir.ForeColor = acento;
            botonReproducir.BackColor = acento;
        }

        private Color ObtenerColorAcento()
        {
            switch (controlador.Theme)
            {
                case ColorTheme.Sunset: return Color.FromArgb(255, 126, 82);
                case ColorTheme.Monochrome: return Color.FromArgb(224, 234, 246);
                default: return Color.FromArgb(78, 227, 205);
            }
        }

        private void ActualizarVista()
        {
            AudioFrame marco = controlador.GetFrame();
            lienzoVisualizador.UpdateFrame(marco, controlador.Mode, controlador.Theme);

            EstablecerTextoSiCambio(etiquetaNombrePista, controlador.TrackName);
            string detallePista = controlador.IsLoaded
                ? string.Format("MP3 / WAV · {0} · {1:0.0} kHz", FormatearTiempo(marco.Duration), marco.SampleRate / 1000.0)
                : "MP3 o WAV · listo";
            EstablecerTextoSiCambio(etiquetaDuracionPista, detallePista);

            EstablecerTextoSiCambio(etiquetaTiempo, FormatearTiempo(marco.Position) + "  /  " + FormatearTiempo(marco.Duration));

            int nuevoProgreso = marco.Duration.TotalMilliseconds <= 0
                ? 0
                : (int)Math.Max(0, Math.Min(barraProgreso.Maximum, marco.Position.TotalMilliseconds / marco.Duration.TotalMilliseconds * barraProgreso.Maximum));
            if (barraProgreso.Value != nuevoProgreso)
                barraProgreso.Value = nuevoProgreso;

            string textoEstado = marco.IsPlaying
                ? "REPRODUCIENDO EN VIVO"
                : controlador.IsPaused
                    ? "EN PAUSA"
                    : controlador.IsLoaded
                        ? "PISTA CARGADA"
                        : "LISTO PARA REPRODUCIR";
            EstablecerTextoSiCambio(etiquetaEstado, textoEstado);

            Color colorEstado = marco.IsPlaying ? ObtenerColorAcento() : ColorTenue;
            if (etiquetaEstado.ForeColor != colorEstado)
                etiquetaEstado.ForeColor = colorEstado;

            string textoSenal = marco.IsPlaying
                ? "SEÑAL ACTIVA  ·  FFT RADIX-2"
                : controlador.IsPaused
                    ? "PAUSADO  ·  FFT EN ESPERA"
                    : "FFT RADIX-2  ·  LISTO";
            EstablecerTextoSiCambio(etiquetaEstadoSenal, textoSenal);
        }

        private static void EstablecerTextoSiCambio(Label etiqueta, string texto)
        {
            if (etiqueta.Text != texto) etiqueta.Text = texto;
        }

        private static string BuscarCarpetaEjemplos()
        {
            DirectoryInfo dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            for (int nivel = 0; nivel < 5 && dir != null; nivel++, dir = dir.Parent)
            {
                string candidata = Path.Combine(dir.FullName, "EJEMPLOS_AUDIOS");
                if (Directory.Exists(candidata)) return candidata;
            }
            return null;
        }

        private void EjecutarAccion(Action accion)
        {
            try { accion(); }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "No se pudo ejecutar la acción", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private static string FormatearTiempo(TimeSpan tiempo)
        {
            return string.Format("{0:00}:{1:00}", (int)tiempo.TotalMinutes, tiempo.Seconds);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            temporizadorVisualizacion.Stop();
            temporizadorVisualizacion.Dispose();
            ayudas.Dispose();
            controlador.Dispose();
            base.OnFormClosed(e);
        }
    }
}
