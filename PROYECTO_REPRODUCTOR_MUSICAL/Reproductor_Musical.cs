using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using PROYECTO_REPRODUCTOR_MUSICAL.Calculos_Matematicos;
using PROYECTO_REPRODUCTOR_MUSICAL.ModelosGraficos;
using System.Runtime.InteropServices;

namespace PROYECTO_REPRODUCTOR_MUSICAL
{
    public partial class Reproductor_Musical : Form
    {
        // ARQUITECTURA POO: Colección polimórfica que gestiona la escena actual
        private List<IEfecto> elementosGraficos = new List<IEfecto>();
        private BarraEspectro espectro;
        private List<Particula> particulas = new List<Particula>();
        private Circulo_Geometrico disco;

        // Sincronización de reloj maestro para los 60 FPS
        private bool isPlaying = false;
        private int songElapsedMs = 0;
        private readonly int tickIntervalMs = 16;

        private int volumen = 0;
        private Random rng = new Random();
        private string nombreCancionActiva = "Ninguna pista cargada";

        // Controles de texto agregados por código para el HUD
        private Label lblCancionAbajo;
        private Label lblVolumenAbajo;

        // Motor e interfaces nativas de comunicación de hardware
        private WMPLib.WindowsMediaPlayer motorAudio = null;
        private IAudioMeterInformation audioMeter = null;

        public Reproductor_Musical()
        {
            InitializeComponent();

            trackBar1.Scroll += TrackBar1_Scroll;
            timer1.Interval = tickIntervalMs;
            timer1.Tick += Timer1_Tick;

            // Enlace seguro de manejadores de eventos delegados
            this.Load += Reproductor_Musical_Load;
            pictureBox1.Paint += PictureBox1_Paint;
            cmbModos.SelectedIndexChanged += CmbModos_SelectedIndexChanged;

            // FILTRO DE ENLACE SEGURO: Evita duplicación de clics desvinculando cualquier residuo del diseñador
            button1.Click -= button1_Click; button1.Click += button1_Click; // Cargar
            button2.Click -= button2_Click; button2.Click += button2_Click; // Play
            button3.Click -= button3_Click; button3.Click += button3_Click; // Pausa
            button4.Click -= button4_Click; button4.Click += button4_Click; // Stop

            txtTiempo.Text = "00:00";

            try
            {
                motorAudio = new WMPLib.WindowsMediaPlayer();
                motorAudio.settings.autoStart = false;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Fallo en la inicialización del subsistema multimedia: " + ex.Message, "Error de Sistema", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            InitAudioMeter();
        }

        private void Reproductor_Musical_Load(object sender, EventArgs e)
        {
            cmbModos.Items.Clear();
            cmbModos.Items.AddRange(new object[] { "Espectro", "Partículas", "Disco Estroboscópico" });
            cmbModos.SelectedIndex = 0;

            trackBar1.Minimum = 0;
            trackBar1.Maximum = 100;
            trackBar1.Value = 50;
            if (motorAudio != null) motorAudio.settings.volume = trackBar1.Value;

            int ancho = pictureBox1.Width > 0 ? pictureBox1.Width : 500;
            int alto = pictureBox1.Height > 0 ? pictureBox1.Height : 300;

            espectro = new BarraEspectro(40);
            disco = new Circulo_Geometrico();

            particulas.Clear();
            for (int i = 0; i < 120; i++)
            {
                particulas.Add(new Particula(ancho, alto));
            }

            UpdateElementosPorModo();
            EnableDoubleBuffering(pictureBox1);

            // 1.nombre de la canción 
            lblCancionAbajo = new Label();
            lblCancionAbajo.AutoSize = true;
            lblCancionAbajo.Font = new Font("Segoe UI Semibold", 9f, FontStyle.Italic);
            lblCancionAbajo.ForeColor = Color.FromArgb(255, 0, 242, 254); // Cian Neón
            lblCancionAbajo.Text = "🎵 Pista: Ninguna cargada";
            lblCancionAbajo.Location = new Point(button1.Left, button1.Bottom + 12);
            this.Controls.Add(lblCancionAbajo);

            // 2 porcentaje numérico de volumen 
            lblVolumenAbajo = new Label();
            lblVolumenAbajo.AutoSize = true;
            lblVolumenAbajo.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            lblVolumenAbajo.ForeColor = Color.FromArgb(230, 255, 255, 255); // Blanco
            lblVolumenAbajo.Text = $"Volumen Real: {trackBar1.Value}%";
            lblVolumenAbajo.Location = new Point(trackBar1.Left + 10, trackBar1.Bottom + 8);
            this.Controls.Add(lblVolumenAbajo);

            timer1.Start();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Filter = "Archivos de Audio Soportados|*.mp3;*.wav";
                dlg.Title = "Cargar Flujo Multimedia";

                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    nombreCancionActiva = dlg.SafeFileName;
                    lblCancionAbajo.Text = "🎵 Pista: " + nombreCancionActiva;

                    if (motorAudio == null) return;

                    try
                    {
                        motorAudio.URL = dlg.FileName;
                        motorAudio.controls.stop();

                        isPlaying = false;
                        songElapsedMs = 0;
                        txtTiempo.Text = "00:00";

                        UpdateElementosPorModo();
                        pictureBox1.Invalidate();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error de entrada/salida de flujo de audio: " + ex.Message, "Fallo I/O", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }
       private void button2_Click(object sender, EventArgs e)
        {
            if (motorAudio == null || string.IsNullOrEmpty(motorAudio.URL))
            {
                MessageBox.Show("Por favor, cargue una pista de audio válida en el reproductor.", "Validación de Estado", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                motorAudio.settings.mute = false;
                motorAudio.settings.volume = trackBar1.Value;
                motorAudio.controls.play();
                isPlaying = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error del controlador de salida del dispositivo: " + ex.Message, "Fallo de Hardware", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void button3_Click(object sender, EventArgs e)
        {
            if (motorAudio != null && isPlaying)
            {
                motorAudio.controls.pause();
                isPlaying = false;
            }
        }
        private void button4_Click(object sender, EventArgs e)
        {
            if (motorAudio != null) motorAudio.controls.stop();

            isPlaying = false;
            songElapsedMs = 0;
            txtTiempo.Text = "00:00";

            volumen = 0;
            if (espectro != null) espectro.Actualizar(0);
            if (disco != null) disco.Actualizar(0);
            foreach (var p in particulas) p.Actualizar(0);

            pictureBox1.Invalidate();
        }
        private void CmbModos_SelectedIndexChanged(object sender, EventArgs e) => UpdateElementosPorModo();

        private void UpdateElementosPorModo()
        {
            elementosGraficos.Clear();

            if (cmbModos.SelectedIndex == 0)
            {
                if (espectro != null) elementosGraficos.Add(espectro);
            }
            else if (cmbModos.SelectedIndex == 1)
            {
                elementosGraficos.AddRange(particulas);
            }
            else if (cmbModos.SelectedIndex == 2)
            {
                if (disco != null) elementosGraficos.Add(disco);
            }
        }
        private void Timer1_Tick(object sender, EventArgs e)
        {
            // 1. IMPLEMENTACIÓN  Si el usuario baja el trackBar de volumen a 0, congelamos todo a CERO
            if (trackBar1.Value == 0)
            {
                volumen = 0;

                // Actualizamos el cronómetro de la canción si el motor sigue reproduciendo de fondo
                if (motorAudio != null && motorAudio.playState == WMPLib.WMPPlayState.wmppsPlaying && isPlaying)
                {
                    songElapsedMs = (int)(motorAudio.controls.currentPosition * 1000);
                    txtTiempo.Text = FormatTime(songElapsedMs);
                }
            }
            else
            {
                // 2. COMPORTAMIENTO NORMAL: Si el volumen es mayor que cero, se calcula la física del audio de forma habitual
                bool estaReproduciendoReal = motorAudio != null &&
                                             motorAudio.playState == WMPLib.WMPPlayState.wmppsPlaying;

                if (estaReproduciendoReal && isPlaying)
                {
                    songElapsedMs = (int)(motorAudio.controls.currentPosition * 1000);
                    txtTiempo.Text = FormatTime(songElapsedMs);

                    float peak = 0f;
                    if (audioMeter != null)
                    {
                        try { audioMeter.GetPeakValue(out peak); } catch { peak = 0f; }
                    }

                    volumen = (int)Math.Round(Math.Max(0f, Math.Min(1f, peak)) * 100.0);

                    // Pequeño ruido de oscilación para silencios internos (solo si el volumen general NO es cero)
                    if (volumen == 0) volumen = rng.Next(3, 10);
                }
                else
                {
                    volumen = 0;

                    if (motorAudio != null && motorAudio.playState == WMPLib.WMPPlayState.wmppsMediaEnded)
                    {
                        isPlaying = false;
                    }
                }
            }

            // Actualización polimórfica pasándole el volumen calculado 
            if (espectro != null) espectro.Actualizar(volumen);
            if (disco != null) disco.Actualizar(volumen);
            foreach (var p in particulas) p.Actualizar(volumen);

            pictureBox1.Invalidate();
        }

        private void PictureBox1_Paint(object sender, PaintEventArgs e)
        {
            GraphicsContext.Current = e.Graphics;
            GraphicsContext.CanvasSize = pictureBox1.ClientSize;

            using (System.Drawing.Drawing2D.LinearGradientBrush fondoBrush = new System.Drawing.Drawing2D.LinearGradientBrush(
                pictureBox1.ClientRectangle,
                Color.FromArgb(10, 15, 30),
                Color.FromArgb(2, 4, 8),
                System.Drawing.Drawing2D.LinearGradientMode.Vertical))
            {
                e.Graphics.FillRectangle(fondoBrush, pictureBox1.ClientRectangle);
            }

            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            foreach (var el in elementosGraficos) el.Dibujar();

            using (var fontFuerte = new Font("Segoe UI", 9f, FontStyle.Bold))
            using (var fontSutil = new Font("Segoe UI Semibold", 9f))
            using (var brushCyan = new SolidBrush(Color.FromArgb(255, 0, 242, 254)))
            using (var brushBlanco = new SolidBrush(Color.FromArgb(200, 255, 255, 255)))
            {
                e.Graphics.DrawString("MOTOR RENDIMIENTO:", fontFuerte, brushCyan, 8, 8);
                e.Graphics.DrawString("60 FPS", fontSutil, brushBlanco, 155, 8);

                string modoSeleccionado = cmbModos.SelectedItem != null ? cmbModos.SelectedItem.ToString() : "Espectro";
                string textoModo = $"Visualización: {modoSeleccionado}";
                SizeF tamanoTextoModo = e.Graphics.MeasureString(textoModo, fontSutil);
                e.Graphics.DrawString(textoModo, fontSutil, brushCyan, pictureBox1.Width - tamanoTextoModo.Width - 12, 8);
            }

            GraphicsContext.Current = null;
        }

        private static string FormatTime(int ms)
        {
            int totalSeconds = ms / 1000;
            return string.Format("{0:00}:{1:00}", totalSeconds / 60, totalSeconds % 60);
        }

        private void EnableDoubleBuffering(Control ctrl)
        {
            var prop = typeof(Control).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            prop?.SetValue(ctrl, true, null);
        }

        private void InitAudioMeter()
        {
            try
            {
                var enumerator = new MMDeviceEnumerator() as IMMDeviceEnumerator;
                IMMDevice device;
                enumerator.GetDefaultAudioEndpoint(EDataFlow.eRender, ERole.eMultimedia, out device);
                Guid IID_IAudioMeterInformation = typeof(IAudioMeterInformation).GUID;
                device.Activate(ref IID_IAudioMeterInformation, 0, IntPtr.Zero, out object obj);
                audioMeter = obj as IAudioMeterInformation;
            }
            catch { audioMeter = null; }
        }

        #region SUBSISTEMA DE CAPA NATIVA COM (CoreAudio API Windows)
        private enum EDataFlow { eRender = 0, eCapture = 1, eAll = 2 }
        private enum ERole { eConsole = 0, eMultimedia = 1, eCommunications = 2 }
        [ComImport]
        [Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        private class MMDeviceEnumerator { }

        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
        private interface IMMDeviceEnumerator
        {
            int NotImpl1();
            [PreserveSig] int GetDefaultAudioEndpoint(EDataFlow dataFlow, ERole role, out IMMDevice ppDevice);
        }
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        [Guid("D666063F-1587-4E43-81F1-B948E807363F")]
        private interface IMMDevice
        {
            [PreserveSig] int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
        }

        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        [Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064")]
        private interface IAudioMeterInformation
        {
            [PreserveSig] int GetPeakValue(out float pfPeak);
        }
        #endregion

        private void TrackBar1_Scroll(object sender, EventArgs e)
        {
            if (motorAudio != null)
            {
                motorAudio.settings.volume = trackBar1.Value;
            }
            lblVolumenAbajo.Text = $"Volumen Real: {trackBar1.Value}%";
        }
        private void cmbModos_SelectedIndexChanged_1(object sender, EventArgs e)
        {
        }
    }
}