using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using PROYECTO_REPRODUCTOR_MUSICAL.Controladores;
using PROYECTO_REPRODUCTOR_MUSICAL.Modelos;

namespace PROYECTO_REPRODUCTOR_MUSICAL.Vistas
{
    public partial class VistaReproductor : Form
    {
        private static readonly Color ColorTenueOscuro = Color.FromArgb(151, 165, 185);
        private static readonly Color ColorTenueClaro = Color.FromArgb(88, 104, 128);
        private readonly PlayerController controlador;
        private readonly Timer temporizadorVisualizacion;
        private readonly ToolTip ayudas;
        private readonly Font fuenteListaActiva;
        private readonly bool altaPrecisionTemporizador;
        private bool arrastrandoProgreso;
        private bool actualizandoSelectores;
        private bool actualizandoLista;
        private int indiceHoverLista = -1;
        private string ultimaCarpetaSeleccionada;

        [DllImport("winmm.dll")]
        private static extern uint timeBeginPeriod(uint uPeriod);

        [DllImport("winmm.dll")]
        private static extern uint timeEndPeriod(uint uPeriod);

        public VistaReproductor()
        {
            InitializeComponent();
            KeyPreview = true;

            altaPrecisionTemporizador = ActivarTemporizadorAltaPrecision();
            controlador = new PlayerController(new AudioPlayerModel());
            // Con resolución de 1 ms en Windows, Interval = 10 ms entrega ~90-100 FPS reales
            // (con Interval = 16 sin timeBeginPeriod Windows redondeaba a 31.25 ms = ~32 FPS).
            temporizadorVisualizacion = new Timer { Interval = 10 };
            ayudas = new ToolTip { InitialDelay = 300, ReshowDelay = 150, AutoPopDelay = 5000 };
            fuenteListaActiva = new Font(listaReproduccion.Font, FontStyle.Bold);

            ConfigurarAyudas();

            actualizandoSelectores = true;
            selectorModo.SelectedIndex = 0;
            selectorPaleta.SelectedIndex = 0;
            actualizandoSelectores = false;

            controlador.StateChanged += Controlador_StateChanged;
            botonAbrir.Click += AbrirPista_Click;
            botonCarpeta.Click += CargarCarpeta_Click;
            botonTema.Click += AlternarTema_Click;
            botonAnterior.Click += Anterior_Click;
            botonReproducir.Click += Reproducir_Click;
            botonPausar.Click += Pausar_Click;
            botonDetener.Click += Detener_Click;
            botonSiguiente.Click += Siguiente_Click;
            listaReproduccion.SelectedIndexChanged += ListaReproduccion_SelectedIndexChanged;
            listaReproduccion.DrawItem += ListaReproduccion_DrawItem;
            listaReproduccion.MouseMove += ListaReproduccion_MouseMove;
            listaReproduccion.MouseLeave += ListaReproduccion_MouseLeave;
            controlVolumen.Scroll += Volumen_Scroll;
            selectorModo.SelectedIndexChanged += Modo_Seleccionado;
            selectorPaleta.SelectedIndexChanged += Paleta_Seleccionada;
            barraProgreso.MouseDown += BarraProgreso_MouseDown;
            barraProgreso.MouseMove += BarraProgreso_MouseMove;
            barraProgreso.MouseUp += BarraProgreso_MouseUp;
            temporizadorVisualizacion.Tick += ActualizarVisualizacion_Tick;

            controlador.SetVolume(controlVolumen.Value);
            CargarListaInicialDesdeEjemplos();
            SincronizarListaReproduccion();
            AplicarTemaInterfaz();
            ActualizarEncabezadoModo();
            ActualizarVista();
            temporizadorVisualizacion.Start();
        }

        private void ConfigurarAyudas()
        {
            ayudas.SetToolTip(botonAbrir, "Agregar una o varias canciones MP3/WAV a la lista");
            ayudas.SetToolTip(botonCarpeta, "Cargar todos los archivos MP3/WAV de una carpeta");
            ayudas.SetToolTip(listaReproduccion, "Haz clic en cualquier canción para reproducirla al instante");
            ayudas.SetToolTip(botonTema, "Alternar entre tema oscuro y tema claro (tecla T)");
            ayudas.SetToolTip(botonAnterior, "Pista anterior de la lista");
            ayudas.SetToolTip(botonReproducir, "Reproducir pista (Espacio)");
            ayudas.SetToolTip(botonPausar, "Pausar reproducción (Espacio)");
            ayudas.SetToolTip(botonDetener, "Detener y volver al inicio");
            ayudas.SetToolTip(botonSiguiente, "Siguiente pista de la lista");
            ayudas.SetToolTip(barraProgreso, "Haz clic o arrastra para saltar a otro punto de la pista");
            ayudas.SetToolTip(controlVolumen, "Ajustar el volumen de salida y la intensidad de la visualización");
            ayudas.SetToolTip(selectorModo, "Cambiar visualización activa (teclas 1 a 8)");
            ayudas.SetToolTip(selectorPaleta, "Cambiar paleta cromática (tecla P)");
        }

        private void Controlador_StateChanged(object sender, EventArgs e)
        {
            if (IsDisposed) return;
            SincronizarListaReproduccion();
            AplicarTemaInterfaz();
            ActualizarEncabezadoModo();
            ActualizarVista();
        }

        private void AlternarTema_Click(object sender, EventArgs e)
        {
            controlador.ToggleUiTheme();
        }

        private void CargarListaInicialDesdeEjemplos()
        {
            string carpetaEjemplos = BuscarCarpetaEjemplos();
            if (string.IsNullOrEmpty(carpetaEjemplos)) return;
            ultimaCarpetaSeleccionada = carpetaEjemplos;
            List<string> archivos = BuscarArchivosAudioEnCarpeta(carpetaEjemplos);
            if (archivos.Count == 0) return;

            try
            {
                controlador.SetPlaylist(archivos, true, false);
                controlador.SetVolume(controlVolumen.Value);
            }
            catch
            {
                controlador.SetPlaylist(archivos, false, false);
            }
        }

        private void AbrirPista_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog dialogo = new OpenFileDialog())
            {
                dialogo.Title = "Agregar archivos de audio a la lista";
                dialogo.Filter = "Archivos de audio (*.mp3;*.wav)|*.mp3;*.wav|MP3 (*.mp3)|*.mp3|WAV (*.wav)|*.wav";
                dialogo.CheckFileExists = true;
                dialogo.Multiselect = true;

                string dirInicial = !string.IsNullOrEmpty(ultimaCarpetaSeleccionada) && Directory.Exists(ultimaCarpetaSeleccionada)
                    ? ultimaCarpetaSeleccionada
                    : BuscarCarpetaEjemplos();
                if (!string.IsNullOrEmpty(dirInicial))
                    dialogo.InitialDirectory = dirInicial;

                if (dialogo.ShowDialog(this) != DialogResult.OK) return;
                if (dialogo.FileNames == null || dialogo.FileNames.Length == 0) return;

                try
                {
                    ultimaCarpetaSeleccionada = Path.GetDirectoryName(dialogo.FileNames[0]);
                    controlador.AddTracks(dialogo.FileNames, true);
                    controlador.SetVolume(controlVolumen.Value);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "No se pudo cargar el archivo de audio.\n\n" + ex.Message, "Error al abrir la pista", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void CargarCarpeta_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dialogo = new FolderBrowserDialog())
            {
                dialogo.Description = "Selecciona una carpeta con archivos MP3 o WAV";
                dialogo.ShowNewFolderButton = false;

                string dirInicial = !string.IsNullOrEmpty(ultimaCarpetaSeleccionada) && Directory.Exists(ultimaCarpetaSeleccionada)
                    ? ultimaCarpetaSeleccionada
                    : BuscarCarpetaEjemplos();
                if (!string.IsNullOrEmpty(dirInicial))
                    dialogo.SelectedPath = dirInicial;

                if (dialogo.ShowDialog(this) != DialogResult.OK || string.IsNullOrEmpty(dialogo.SelectedPath))
                    return;

                List<string> archivos = BuscarArchivosAudioEnCarpeta(dialogo.SelectedPath);
                if (archivos.Count == 0)
                {
                    MessageBox.Show(this, "No se encontraron archivos MP3 o WAV en la carpeta seleccionada.", "Carpeta sin pistas", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                try
                {
                    ultimaCarpetaSeleccionada = dialogo.SelectedPath;
                    controlador.SetPlaylist(archivos, true, true);
                    controlador.SetVolume(controlVolumen.Value);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "No se pudo cargar la lista de la carpeta.\n\n" + ex.Message, "Error al cargar carpeta", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void ListaReproduccion_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (actualizandoLista) return;
            int index = listaReproduccion.SelectedIndex;
            if (index < 0 || index >= controlador.Playlist.Count) return;

            if (index == controlador.CurrentTrackIndex && controlador.IsLoaded)
            {
                if (!controlador.IsPlaying)
                    EjecutarAccion(controlador.Play);
                return;
            }

            EjecutarAccion(() =>
            {
                controlador.SelectTrack(index, true);
                controlador.SetVolume(controlVolumen.Value);
            });
        }

        private void ListaReproduccion_MouseMove(object sender, MouseEventArgs e)
        {
            int idx = listaReproduccion.IndexFromPoint(e.Location);
            if (idx != indiceHoverLista)
            {
                indiceHoverLista = idx;
                listaReproduccion.Invalidate();
            }
        }

        private void ListaReproduccion_MouseLeave(object sender, EventArgs e)
        {
            if (indiceHoverLista != -1)
            {
                indiceHoverLista = -1;
                listaReproduccion.Invalidate();
            }
        }

        private void ListaReproduccion_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= listaReproduccion.Items.Count) return;

            bool claro = controlador.UiTheme == AppTheme.Light;
            bool esActual = e.Index == controlador.CurrentTrackIndex;
            bool esHover = e.Index == indiceHoverLista;
            Color acento = ObtenerColorAcento();

            Color bgBase = claro ? Color.FromArgb(238, 243, 250) : Color.FromArgb(22, 30, 47);
            Color bgHover = claro ? Color.FromArgb(224, 233, 246) : Color.FromArgb(32, 44, 66);
            Color bgActivo = claro
                ? Color.FromArgb(Math.Min(255, 224 + acento.R / 10), Math.Min(255, 232 + acento.G / 10), Math.Min(255, 244 + acento.B / 10))
                : Color.FromArgb(Math.Min(255, 26 + acento.R / 7), Math.Min(255, 34 + acento.G / 7), Math.Min(255, 50 + acento.B / 7));

            Color fondoItem = esActual ? bgActivo : (esHover ? bgHover : bgBase);
            using (SolidBrush bgBrush = new SolidBrush(fondoItem))
                e.Graphics.FillRectangle(bgBrush, e.Bounds);

            if (esActual)
            {
                using (SolidBrush barBrush = new SolidBrush(acento))
                    e.Graphics.FillRectangle(barBrush, e.Bounds.Left, e.Bounds.Top + 3, 3, e.Bounds.Height - 6);
            }

            Color separador = claro ? Color.FromArgb(216, 225, 238) : Color.FromArgb(31, 41, 61);
            using (Pen sepPen = new Pen(separador, 1f))
                e.Graphics.DrawLine(sepPen, e.Bounds.Left + 8, e.Bounds.Bottom - 1, e.Bounds.Right - 8, e.Bounds.Bottom - 1);

            string prefijo = esActual
                ? (controlador.IsPlaying ? "▶" : (controlador.IsPaused ? "Ⅱ" : "●"))
                : string.Format("{0:00}", e.Index + 1);

            Color colorPrefijo = esActual ? acento : (claro ? ColorTenueClaro : ColorTenueOscuro);
            Color colorTexto = esActual
                ? (claro ? Color.FromArgb(14, 22, 38) : Color.White)
                : (claro ? Color.FromArgb(34, 46, 66) : Color.FromArgb(215, 225, 238));

            Rectangle rectPrefijo = new Rectangle(e.Bounds.Left + 8, e.Bounds.Top, 24, e.Bounds.Height);
            Rectangle rectTitulo = new Rectangle(e.Bounds.Left + 34, e.Bounds.Top, Math.Max(10, e.Bounds.Width - 40), e.Bounds.Height);

            TextRenderer.DrawText(
                e.Graphics,
                prefijo,
                esActual ? fuenteListaActiva : listaReproduccion.Font,
                rectPrefijo,
                colorPrefijo,
                TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix);

            string titulo = listaReproduccion.Items[e.Index].ToString();
            TextRenderer.DrawText(
                e.Graphics,
                titulo,
                esActual ? fuenteListaActiva : listaReproduccion.Font,
                rectTitulo,
                colorTexto,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        private void SincronizarListaReproduccion()
        {
            IReadOnlyList<string> pistas = controlador.Playlist;
            bool cambioContenido = listaReproduccion.Items.Count != pistas.Count;
            if (!cambioContenido)
            {
                for (int i = 0; i < pistas.Count; i++)
                {
                    if (!string.Equals(listaReproduccion.Items[i].ToString(), Path.GetFileNameWithoutExtension(pistas[i]), StringComparison.Ordinal))
                    {
                        cambioContenido = true;
                        break;
                    }
                }
            }

            actualizandoLista = true;
            try
            {
                if (cambioContenido)
                {
                    listaReproduccion.BeginUpdate();
                    listaReproduccion.Items.Clear();
                    for (int i = 0; i < pistas.Count; i++)
                        listaReproduccion.Items.Add(Path.GetFileNameWithoutExtension(pistas[i]));
                    listaReproduccion.EndUpdate();
                }

                if (controlador.CurrentTrackIndex >= 0 && controlador.CurrentTrackIndex < listaReproduccion.Items.Count)
                {
                    if (listaReproduccion.SelectedIndex != controlador.CurrentTrackIndex)
                        listaReproduccion.SelectedIndex = controlador.CurrentTrackIndex;
                }
                else if (listaReproduccion.SelectedIndex != -1)
                {
                    listaReproduccion.ClearSelected();
                }
            }
            finally
            {
                actualizandoLista = false;
            }

            EstablecerTextoSiCambio(
                etiquetaLista,
                pistas.Count > 0 ? string.Format("LISTA DE REPRODUCCIÓN ({0})", pistas.Count) : "LISTA DE REPRODUCCIÓN");
            listaReproduccion.Invalidate();
        }

        private void Reproducir_Click(object sender, EventArgs e)
        {
            if (!controlador.TienePista)
            {
                if (controlador.Playlist.Count > 0)
                {
                    EjecutarAccion(() => controlador.SelectTrack(0, true));
                    return;
                }
                MessageBox.Show(this, "Agrega una pista o carga una carpeta MP3/WAV.", "No hay una pista cargada", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            EjecutarAccion(controlador.Play);
        }

        private void Anterior_Click(object sender, EventArgs e)
        {
            if (controlador.Playlist.Count == 0) return;
            EjecutarAccion(() =>
            {
                controlador.PreviousTrack(true);
                controlador.SetVolume(controlVolumen.Value);
            });
        }

        private void Siguiente_Click(object sender, EventArgs e)
        {
            if (controlador.Playlist.Count == 0) return;
            EjecutarAccion(() =>
            {
                controlador.NextTrack(true);
                controlador.SetVolume(controlVolumen.Value);
            });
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

            if (keyData == Keys.T)
            {
                controlador.ToggleUiTheme();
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

        private void AplicarTemaInterfaz()
        {
            bool claro = controlador.UiTheme == AppTheme.Light;
            Color fondoPrincipal = claro ? Color.FromArgb(236, 241, 248) : Color.FromArgb(10, 15, 26);
            Color superficiePanel = claro ? Color.FromArgb(249, 251, 255) : Color.FromArgb(17, 24, 39);
            Color superficieControl = claro ? Color.FromArgb(232, 238, 247) : Color.FromArgb(24, 33, 51);
            Color hoverControl = claro ? Color.FromArgb(218, 227, 240) : Color.FromArgb(36, 48, 69);
            Color bordeControl = claro ? Color.FromArgb(196, 208, 224) : Color.FromArgb(44, 58, 78);
            Color textoPrincipal = claro ? Color.FromArgb(18, 26, 42) : Color.White;
            Color textoSecundario = claro ? ColorTenueClaro : ColorTenueOscuro;
            Color acento = ObtenerColorAcento();

            BackColor = fondoPrincipal;
            ForeColor = textoPrincipal;
            distribucionPrincipal.BackColor = fondoPrincipal;
            panelEscenario.BackColor = fondoPrincipal;
            panelTituloVisual.BackColor = fondoPrincipal;
            lienzoVisualizador.BackColor = claro ? Color.FromArgb(245, 248, 253) : Color.FromArgb(10, 15, 27);

            panelCabecera.BackColor = superficiePanel;
            panelLateral.BackColor = superficiePanel;
            panelPie.BackColor = superficiePanel;
            distribucionPie.BackColor = superficiePanel;
            controlesReproduccion.BackColor = superficiePanel;
            controlVolumen.BackColor = superficiePanel;

            etiquetaMarca.ForeColor = acento;
            etiquetaSeccion.ForeColor = acento;
            etiquetaAnalisis.ForeColor = acento;

            etiquetaSubtitulo.ForeColor = textoSecundario;
            etiquetaPista.ForeColor = textoSecundario;
            etiquetaDuracionPista.ForeColor = textoSecundario;
            etiquetaLista.ForeColor = textoSecundario;
            etiquetaModo.ForeColor = textoSecundario;
            etiquetaPaleta.ForeColor = textoSecundario;
            etiquetaDetalleAnalisis.ForeColor = textoSecundario;
            etiquetaSubtituloVisual.ForeColor = textoSecundario;
            etiquetaTiempo.ForeColor = textoSecundario;
            etiquetaEstadoSenal.ForeColor = textoSecundario;
            etiquetaVolumen.ForeColor = textoSecundario;

            etiquetaNombrePista.ForeColor = textoPrincipal;
            etiquetaTituloVisual.ForeColor = textoPrincipal;
            etiquetaPorcentajeVolumen.ForeColor = textoPrincipal;

            listaReproduccion.BackColor = claro ? Color.FromArgb(238, 243, 250) : Color.FromArgb(22, 30, 47);
            listaReproduccion.ForeColor = textoPrincipal;
            listaReproduccion.Invalidate();

            selectorModo.BackColor = superficieControl;
            selectorModo.ForeColor = textoPrincipal;
            selectorPaleta.BackColor = superficieControl;
            selectorPaleta.ForeColor = textoPrincipal;

            botonAbrir.BackColor = claro ? Color.FromArgb(230, 239, 250) : Color.FromArgb(31, 48, 69);
            botonAbrir.ForeColor = acento;
            botonAbrir.FlatAppearance.BorderColor = claro ? Color.FromArgb(180, 198, 222) : Color.FromArgb(53, 78, 103);
            botonAbrir.FlatAppearance.MouseOverBackColor = claro ? Color.FromArgb(215, 228, 245) : Color.FromArgb(38, 60, 82);

            botonCarpeta.BackColor = superficieControl;
            botonCarpeta.ForeColor = textoPrincipal;
            botonCarpeta.FlatAppearance.BorderColor = bordeControl;
            botonCarpeta.FlatAppearance.MouseOverBackColor = hoverControl;

            botonTema.BackColor = superficieControl;
            botonTema.ForeColor = textoPrincipal;
            botonTema.FlatAppearance.BorderColor = bordeControl;
            botonTema.FlatAppearance.MouseOverBackColor = hoverControl;
            botonTema.Text = claro ? "Tema oscuro" : "Tema claro";

            botonAnterior.BackColor = superficieControl;
            botonAnterior.ForeColor = textoPrincipal;
            botonAnterior.FlatAppearance.BorderColor = bordeControl;
            botonAnterior.FlatAppearance.MouseOverBackColor = hoverControl;

            botonDetener.BackColor = superficieControl;
            botonDetener.ForeColor = textoPrincipal;
            botonDetener.FlatAppearance.BorderColor = bordeControl;
            botonDetener.FlatAppearance.MouseOverBackColor = hoverControl;

            botonPausar.BackColor = superficieControl;
            botonPausar.ForeColor = textoPrincipal;
            botonPausar.FlatAppearance.BorderColor = bordeControl;
            botonPausar.FlatAppearance.MouseOverBackColor = hoverControl;

            botonSiguiente.BackColor = superficieControl;
            botonSiguiente.ForeColor = textoPrincipal;
            botonSiguiente.FlatAppearance.BorderColor = bordeControl;
            botonSiguiente.FlatAppearance.MouseOverBackColor = hoverControl;

            botonReproducir.BackColor = acento;
            double luminanciaAcento = (0.299 * acento.R + 0.587 * acento.G + 0.114 * acento.B) / 255.0;
            botonReproducir.ForeColor = luminanciaAcento > 0.62 ? Color.FromArgb(10, 22, 30) : Color.White;
        }

        private Color ObtenerColorAcento()
        {
            bool claro = controlador.UiTheme == AppTheme.Light;
            switch (controlador.Theme)
            {
                case ColorTheme.Spectrum: return claro ? Color.FromArgb(14, 152, 130) : Color.FromArgb(28, 232, 185);
                case ColorTheme.Aurora: return claro ? Color.FromArgb(18, 156, 146) : Color.FromArgb(78, 227, 205);
                case ColorTheme.Sunset: return claro ? Color.FromArgb(215, 76, 48) : Color.FromArgb(255, 126, 82);
                case ColorTheme.Cyberpunk: return claro ? Color.FromArgb(184, 24, 158) : Color.FromArgb(255, 62, 198);
                case ColorTheme.Ocean: return claro ? Color.FromArgb(20, 118, 208) : Color.FromArgb(56, 189, 255);
                case ColorTheme.Fire: return claro ? Color.FromArgb(208, 66, 22) : Color.FromArgb(255, 128, 42);
                case ColorTheme.Pastel: return claro ? Color.FromArgb(124, 92, 198) : Color.FromArgb(174, 152, 255);
                default: return claro ? Color.FromArgb(44, 58, 78) : Color.FromArgb(224, 234, 246);
            }
        }

        private void ActualizarVista()
        {
            if (controlador.ConsumeTrackCompleted() && controlador.Playlist.Count > 1)
            {
                try
                {
                    controlador.NextTrack(true);
                    controlador.SetVolume(controlVolumen.Value);
                }
                catch { }
            }

            AudioFrame marco = controlador.GetFrame();
            lienzoVisualizador.UpdateFrame(marco, controlador.Mode, controlador.Theme, controlador.UiTheme);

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

            Color colorTenue = controlador.UiTheme == AppTheme.Light ? ColorTenueClaro : ColorTenueOscuro;
            Color colorEstado = marco.IsPlaying ? ObtenerColorAcento() : colorTenue;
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

        private static List<string> BuscarArchivosAudioEnCarpeta(string carpeta)
        {
            try
            {
                return Directory.EnumerateFiles(carpeta)
                    .Where(f =>
                    {
                        string ext = Path.GetExtension(f);
                        return string.Equals(ext, ".mp3", StringComparison.OrdinalIgnoreCase)
                            || string.Equals(ext, ".wav", StringComparison.OrdinalIgnoreCase);
                    })
                    .OrderBy(f => Path.GetFileNameWithoutExtension(f), StringComparer.CurrentCultureIgnoreCase)
                    .ToList();
            }
            catch
            {
                return new List<string>();
            }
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

        private static bool ActivarTemporizadorAltaPrecision()
        {
            try { return timeBeginPeriod(1) == 0; }
            catch { return false; }
        }

        private void DesactivarTemporizadorAltaPrecision()
        {
            if (!altaPrecisionTemporizador) return;
            try { timeEndPeriod(1); }
            catch { }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            temporizadorVisualizacion.Stop();
            temporizadorVisualizacion.Dispose();
            DesactivarTemporizadorAltaPrecision();
            fuenteListaActiva.Dispose();
            ayudas.Dispose();
            controlador.Dispose();
            base.OnFormClosed(e);
        }
    }
}
