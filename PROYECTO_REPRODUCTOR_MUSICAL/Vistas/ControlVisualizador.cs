using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using PROYECTO_REPRODUCTOR_MUSICAL.Controladores;
using PROYECTO_REPRODUCTOR_MUSICAL.Modelos;

namespace PROYECTO_REPRODUCTOR_MUSICAL.Vistas
{
    public sealed class VisualizadorGrafico : Control
    {
        private const int BandCount = 48;
        private const int CurveNodeCount = 7;
        private const int WaveBarCount = 96;
        private const int WaveRegionCount = 8;
        private const int WaveCurvePoints = 180;
        private const int FloodCanvasWidth = 420;
        private const int FloodCanvasHeight = 260;

        private static readonly Color BackgroundDark = Color.FromArgb(10, 15, 27);
        private static readonly Color BackgroundLight = Color.FromArgb(245, 248, 253);
        private static readonly Color SurfaceBorderDark = Color.FromArgb(32, 46, 70);
        private static readonly Color SurfaceBorderLight = Color.FromArgb(204, 215, 232);
        private static readonly Color FloodBgDark = Color.FromArgb(255, 13, 20, 35);
        private static readonly Color FloodBgLight = Color.FromArgb(255, 246, 249, 254);
        private static readonly Color FloodBorderDark = Color.FromArgb(255, 225, 236, 248);
        private static readonly Color FloodBorderLight = Color.FromArgb(255, 34, 48, 72);

        // Paletas cromáticas de 7 paradas compartidas por todas las visualizaciones
        private static readonly float[] PalettePositions = { 0f, 0.16f, 0.34f, 0.50f, 0.66f, 0.83f, 1f };
        private static readonly Color[] PaletteSpectrum =
        {
            Color.FromArgb(18, 225, 130),   // Verde esmeralda
            Color.FromArgb(20, 245, 195),   // Cian luminoso
            Color.FromArgb(38, 135, 255),   // Azul eléctrico
            Color.FromArgb(132, 72, 255),   // Violeta
            Color.FromArgb(255, 38, 168),   // Magenta neón
            Color.FromArgb(255, 92, 42),    // Rojo-naranja
            Color.FromArgb(255, 220, 48)    // Amarillo dorado
        };
        private static readonly Color[] PaletteAurora =
        {
            Color.FromArgb(46, 238, 162),
            Color.FromArgb(38, 226, 212),
            Color.FromArgb(56, 182, 255),
            Color.FromArgb(118, 128, 255),
            Color.FromArgb(174, 102, 255),
            Color.FromArgb(236, 98, 214),
            Color.FromArgb(255, 132, 186)
        };
        private static readonly Color[] PaletteSunset =
        {
            Color.FromArgb(255, 214, 72),
            Color.FromArgb(255, 162, 60),
            Color.FromArgb(255, 108, 66),
            Color.FromArgb(248, 72, 114),
            Color.FromArgb(224, 58, 162),
            Color.FromArgb(156, 68, 214),
            Color.FromArgb(88, 78, 216)
        };
        private static readonly Color[] PaletteCyberpunk =
        {
            Color.FromArgb(0, 242, 255),
            Color.FromArgb(46, 146, 255),
            Color.FromArgb(148, 66, 255),
            Color.FromArgb(255, 34, 186),
            Color.FromArgb(255, 52, 116),
            Color.FromArgb(255, 198, 36),
            Color.FromArgb(128, 255, 68)
        };
        private static readonly Color[] PaletteOcean =
        {
            Color.FromArgb(56, 240, 196),
            Color.FromArgb(24, 214, 228),
            Color.FromArgb(32, 174, 255),
            Color.FromArgb(48, 126, 255),
            Color.FromArgb(68, 88, 238),
            Color.FromArgb(112, 74, 226),
            Color.FromArgb(164, 96, 242)
        };
        private static readonly Color[] PaletteFire =
        {
            Color.FromArgb(214, 28, 62),
            Color.FromArgb(245, 58, 42),
            Color.FromArgb(255, 104, 34),
            Color.FromArgb(255, 152, 32),
            Color.FromArgb(255, 196, 44),
            Color.FromArgb(255, 232, 86),
            Color.FromArgb(255, 248, 178)
        };
        private static readonly Color[] PalettePastel =
        {
            Color.FromArgb(112, 234, 198),
            Color.FromArgb(114, 212, 252),
            Color.FromArgb(156, 168, 255),
            Color.FromArgb(212, 146, 255),
            Color.FromArgb(255, 148, 206),
            Color.FromArgb(255, 180, 146),
            Color.FromArgb(255, 226, 134)
        };
        private static readonly Color[] PaletteMonochromeDark =
        {
            Color.FromArgb(245, 249, 255),
            Color.FromArgb(218, 228, 242),
            Color.FromArgb(186, 200, 220),
            Color.FromArgb(156, 174, 198),
            Color.FromArgb(186, 200, 220),
            Color.FromArgb(218, 228, 242),
            Color.FromArgb(245, 249, 255)
        };
        private static readonly Color[] PaletteMonochromeLight =
        {
            Color.FromArgb(28, 38, 56),
            Color.FromArgb(52, 66, 88),
            Color.FromArgb(78, 94, 118),
            Color.FromArgb(104, 120, 144),
            Color.FromArgb(78, 94, 118),
            Color.FromArgb(52, 66, 88),
            Color.FromArgb(28, 38, 56)
        };

        private readonly Stopwatch relojAnimacion = Stopwatch.StartNew();
        private double ultimoInstanteSegundos;

        private AudioFrame frame = AudioFrame.Empty;
        private VisualizationMode mode;
        private ColorTheme theme = ColorTheme.Spectrum;
        private AppTheme uiTheme = AppTheme.Dark;

        // Recursos GDI+ reutilizables para mantener animación fluida sin asignaciones repetidas
        private readonly Font fontHudTitle = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        private readonly Font fontHudBadge = new Font("Segoe UI", 7.5f, FontStyle.Bold);
        private readonly Font fontHudRms = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        private readonly Font fontMiniMeter = new Font("Segoe UI", 7f, FontStyle.Bold);
        private readonly Font fontFooter = new Font("Segoe UI", 8.2f);
        private readonly PointF[] waveCurveBuffer = new PointF[WaveCurvePoints];
        private readonly float[] energiaRegionesOnda = new float[WaveRegionCount];
        private readonly float[] energiaBarrasOnda = new float[WaveBarCount];
        private Bitmap glowCacheBitmap;
        private Color glowCacheColor;
        private int glowCacheAlpha = -1;

        private readonly float[] energiaBarrasSuavizada = new float[BandCount];
        private readonly float[] picosBarras = new float[BandCount];
        private readonly float[] energiaCurvaSuavizada = new float[CurveNodeCount];
        private float energiaBajaSuavizada;
        private float energiaMediaSuavizada;
        private float energiaAltaSuavizada;
        private float amplitudSuavizada;
        private float nivelReproduccion;

        // Ángulos y fases acumulados para evitar saltos cuando varía la intensidad musical
        private double faseAnimacion;
        private double faseOndaSinusoidal;
        private double anguloGeometria;
        private double anguloRecorte;
        private double anguloFloodFill;
        private double angulo3DX;
        private double angulo3DY;
        private double angulo3DZ;

        // Búferes reutilizables para rasterización en tiempo real (Geometría y Flood Fill a 60 FPS)
        private Bitmap rasterBitmap;
        private int[] rasterPixels = new int[0];
        private int rasterWidth;
        private int rasterHeight;

        private readonly Bitmap floodBitmap;
        private readonly int[] floodPixels;
        private readonly int[] floodDisplayPixels;
        private readonly FloodFillProgresivo floodOndaInterna = new FloodFillProgresivo();
        private readonly FloodFillProgresivo floodOndaExterna = new FloodFillProgresivo();
        private readonly FloodFillProgresivo floodOndaUsuario = new FloodFillProgresivo();
        private bool floodInicializado;
        private bool floodModoManual;
        private double floodPausaEntreCiclos;
        private int floodIndiceColorManual;
        private Rectangle floodUltimoDestino;
        private Point floodSemillaInterna;
        private Point floodSemillaExterna;
        private Point floodSemillaUsuario;
        private ColorTheme floodUltimaPaleta;
        private AppTheme floodUltimoTema = (AppTheme)(-1);
        private int floodCicloColor;
        private VisualizationMode modoAnterior = (VisualizationMode)(-1);

        public VisualizadorGrafico()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            BackColor = BackgroundDark;
            floodBitmap = new Bitmap(FloodCanvasWidth, FloodCanvasHeight, PixelFormat.Format32bppArgb);
            floodPixels = new int[FloodCanvasWidth * FloodCanvasHeight];
            floodDisplayPixels = new int[FloodCanvasWidth * FloodCanvasHeight];
            ultimoInstanteSegundos = relojAnimacion.Elapsed.TotalSeconds;
        }

        public void UpdateFrame(AudioFrame newFrame, VisualizationMode newMode, ColorTheme newTheme)
        {
            UpdateFrame(newFrame, newMode, newTheme, uiTheme);
        }

        public void UpdateFrame(AudioFrame newFrame, VisualizationMode newMode, ColorTheme newTheme, AppTheme newUiTheme)
        {
            double ahora = relojAnimacion.Elapsed.TotalSeconds;
            double dt = Math.Max(0.001, Math.Min(0.05, ahora - ultimoInstanteSegundos));
            ultimoInstanteSegundos = ahora;

            frame = newFrame ?? AudioFrame.Empty;
            mode = newMode;
            theme = newTheme;
            uiTheme = newUiTheme;

            bool reproduciendo = frame.IsPlaying;
            float objetivoReproduccion = reproduciendo ? 1f : 0f;
            nivelReproduccion = SuavizarAsimetrico(nivelReproduccion, objetivoReproduccion, 0.35f, 0.14f, dt);

            float bajaObjetivo = reproduciendo ? ObtenerEnergiaBanda(35, 250) : 0f;
            float mediaObjetivo = reproduciendo ? ObtenerEnergiaBanda(250, 4000) : 0f;
            float altaObjetivo = reproduciendo ? ObtenerEnergiaBanda(4000, 16000) : 0f;
            float rmsObjetivo = reproduciendo ? Math.Min(1f, frame.Amplitude * 2.2f) : 0f;

            energiaBajaSuavizada = SuavizarAsimetrico(energiaBajaSuavizada, bajaObjetivo, 0.45f, 0.16f, dt);
            energiaMediaSuavizada = SuavizarAsimetrico(energiaMediaSuavizada, mediaObjetivo, 0.42f, 0.16f, dt);
            energiaAltaSuavizada = SuavizarAsimetrico(energiaAltaSuavizada, altaObjetivo, 0.48f, 0.18f, dt);
            amplitudSuavizada = SuavizarAsimetrico(amplitudSuavizada, rmsObjetivo, 0.40f, 0.16f, dt);

            // Actualizar las 48 bandas logarítmicas y sus picos con caída gravitacional
            if (mode == VisualizationMode.Spectrum || mode == VisualizationMode.Geometry)
            {
                const double minFreq = 35.0;
                const double maxFreq = 16000.0;
                double ratio = maxFreq / minFreq;
                float caidaPico = (float)(0.58 * dt);

                for (int i = 0; i < BandCount; i++)
                {
                    float f0 = (float)(minFreq * Math.Pow(ratio, (double)i / BandCount));
                    float f1 = (float)(minFreq * Math.Pow(ratio, (double)(i + 1) / BandCount));
                    float energia = reproduciendo ? ObtenerEnergiaBanda(f0, Math.Max(f1, f0 * 1.08f)) : 0f;
                    energiaBarrasSuavizada[i] = SuavizarAsimetrico(energiaBarrasSuavizada[i], energia, 0.52f, 0.18f, dt);
                    if (energiaBarrasSuavizada[i] >= picosBarras[i])
                        picosBarras[i] = energiaBarrasSuavizada[i];
                    else
                        picosBarras[i] = Math.Max(0f, picosBarras[i] - caidaPico);
                }
            }

            if (mode == VisualizationMode.Bezier || mode == VisualizationMode.BSpline)
            {
                for (int i = 0; i < CurveNodeCount; i++)
                {
                    float f0 = 60f * (float)Math.Pow(2.0, i * 1.15);
                    float energia = reproduciendo ? ObtenerEnergiaBanda(f0, f0 * 1.7f) : 0f;
                    energiaCurvaSuavizada[i] = SuavizarAsimetrico(energiaCurvaSuavizada[i], energia, 0.40f, 0.16f, dt);
                }
            }

            // Integración suave de fases y ángulos proporcional a la señal activa y al volumen
            // (si el volumen está en 0% o hay silencio total, las figuras se detienen suavemente)
            double nivelSenal = Math.Min(1.0, amplitudSuavizada * 3.5 + (energiaBajaSuavizada + energiaMediaSuavizada + energiaAltaSuavizada) * 0.7);
            double factorActividad = reproduciendo ? nivelSenal : 0.0;
            faseAnimacion += dt * (0.9 + energiaBajaSuavizada * 2.2) * factorActividad;
            faseOndaSinusoidal += dt * (1.20 + energiaBajaSuavizada * 1.15 + energiaMediaSuavizada * 0.90) * factorActividad;
            anguloGeometria += dt * (18.0 + energiaMediaSuavizada * 75.0 + energiaAltaSuavizada * 110.0) * factorActividad;
            anguloRecorte += dt * (22.0 + energiaMediaSuavizada * 68.0 + energiaBajaSuavizada * 55.0) * factorActividad;
            anguloFloodFill += dt * (16.0 + energiaMediaSuavizada * 65.0 + energiaAltaSuavizada * 50.0) * factorActividad;

            double velocidad3D = (0.45 + energiaAltaSuavizada * 1.9 + energiaMediaSuavizada * 0.9) * factorActividad;
            angulo3DX += dt * velocidad3D * 0.72;
            angulo3DY += dt * velocidad3D * 1.05;
            angulo3DZ += dt * velocidad3D * 0.38;

            if (mode == VisualizationMode.Waveform)
                ActualizarOndaSinusoidal(dt, reproduciendo);

            if (mode == VisualizationMode.FloodFill)
                ActualizarFloodFillProgresivo(dt, reproduciendo, nivelSenal);

            modoAnterior = mode;
            Invalidate();
        }

        public static string GetModeTitle(VisualizationMode value)
        {
            switch (value)
            {
                case VisualizationMode.Spectrum: return "Espectro de frecuencias";
                case VisualizationMode.Waveform: return "Forma de onda";
                case VisualizationMode.Geometry: return "Geometría reactiva";
                case VisualizationMode.Bezier: return "Curva paramétrica Bézier";
                case VisualizationMode.BSpline: return "Curva paramétrica B-Spline";
                case VisualizationMode.Clipping: return "Recorte gráfico en vivo";
                case VisualizationMode.Wireframe: return "Modelo Wireframe 3D";
                default: return "Relleno Flood Fill reactivo";
            }
        }

        public static string GetModeSubtitle(VisualizationMode value)
        {
            switch (value)
            {
                case VisualizationMode.Spectrum: return "48 bandas logarítmicas calculadas desde la FFT radix-2 con retención de picos";
                case VisualizationMode.Waveform: return "Ondas sinusoidales multicapa con envolvente espectral cromática en tiempo real";
                case VisualizationMode.Geometry: return "DDA, Bresenham, Punto Medio y Transformaciones 2D (escala, posición, rotación y color)";
                case VisualizationMode.Bezier: return "Evaluación en tiempo real mediante el algoritmo de De Casteljau sobre bandas de frecuencia";
                case VisualizationMode.BSpline: return "Curva B-Spline cúbica uniforme modulada suavemente por el espectro musical";
                case VisualizationMode.Clipping: return "Recorte interactivo de líneas (Cohen–Sutherland) y polígonos (Sutherland–Hodgman)";
                case VisualizationMode.Wireframe: return "Rotación, traslación y escala 3D con proyección en perspectiva y recorte de aristas";
                default: return "Relleno progresivo por inundación (4 vecinos): haz clic dentro de la figura para elegir la semilla";
            }
        }

        public static string GetModeAlgorithmsBadge(VisualizationMode value)
        {
            switch (value)
            {
                case VisualizationMode.Spectrum: return "FFT RADIX-2 · HANN · 48 BANDAS";
                case VisualizationMode.Waveform: return "ONDAS SINUSOIDALES · ENVOLVENTE · FFT";
                case VisualizationMode.Geometry: return "DDA · BRESENHAM · PUNTO MEDIO · 2D";
                case VisualizationMode.Bezier: return "DE CASTELJAU · CURVA BÉZIER";
                case VisualizationMode.BSpline: return "BASE CÚBICA UNIFORME · B-SPLINE";
                case VisualizationMode.Clipping: return "COHEN–SUTHERLAND · SUTHERLAND–HODGMAN";
                case VisualizationMode.Wireframe: return "TRANSFORM 3D · PERSPECTIVA · RECORTE";
                default: return "BRESENHAM · FLOOD FILL 4-VECINOS";
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(CurrentBackground);

            if (ClientSize.Width < 120 || ClientSize.Height < 120) return;

            Color primary = PrimaryColor;
            Color secondary = SecondaryColor;
            Color accent = AccentColor;
            Rectangle bounds = ClientRectangle;

            g.SetClip(bounds);
            DrawAmbientGlow(g, bounds, primary, secondary);
            DrawGrid(g, bounds, IsLightTheme ? Color.FromArgb(24, 96, 122, 162) : Color.FromArgb(16, 120, 160, 200));

            Rectangle plot = new Rectangle(
                bounds.Left + 34,
                bounds.Top + 60,
                bounds.Width - 68,
                bounds.Height - 102);

            if (plot.Width < 40 || plot.Height < 40) return;

            DrawPlotFrame(g, plot);

            switch (mode)
            {
                case VisualizationMode.Spectrum: DrawSpectrum(g, plot, primary, secondary, accent); break;
                case VisualizationMode.Waveform: DrawWaveform(g, plot, primary, secondary, accent); break;
                case VisualizationMode.Geometry: DrawGeometry(g, plot, primary, secondary, accent); break;
                case VisualizationMode.Bezier: DrawCurve(g, plot, primary, secondary, accent, true); break;
                case VisualizationMode.BSpline: DrawCurve(g, plot, primary, secondary, accent, false); break;
                case VisualizationMode.Clipping: DrawClipping(g, plot, primary, secondary, accent); break;
                case VisualizationMode.Wireframe: DrawWireframe(g, plot, primary, secondary, accent); break;
                case VisualizationMode.FloodFill: DrawFloodFill(g, plot, primary, secondary, accent); break;
            }

            DrawHud(g, bounds, primary, secondary, accent);
        }

        private void DrawSpectrum(Graphics g, Rectangle plot, Color primary, Color secondary, Color accent)
        {
            int baselineY = plot.Bottom - 26;
            int maxBarHeight = Math.Max(20, baselineY - (plot.Top + 12));
            Rectangle graphArea = new Rectangle(plot.Left + 8, plot.Top + 12, plot.Width - 16, maxBarHeight);

            DrawHorizontalGuides(g, graphArea, 4);

            float gap = Math.Max(2.5f, graphArea.Width * 0.0045f);
            float width = Math.Max(2f, (graphArea.Width - gap * (BandCount - 1)) / BandCount);
            bool claro = IsLightTheme;

            SmoothingMode prevSmoothing = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.None;

            using (Pen outlinePen = new Pen(claro ? Color.FromArgb(45, 20, 35, 60) : Color.FromArgb(70, Color.White), 1f))
            {
                for (int i = 0; i < BandCount; i++)
                {
                    float frac = (float)i / (BandCount - 1);
                    float valor = Math.Max(0f, Math.Min(1f, energiaBarrasSuavizada[i]));
                    float barHeight = Math.Min(maxBarHeight, Math.Max(3f, valor * maxBarHeight));
                    float x = graphArea.Left + i * (width + gap);
                    float y = baselineY - barHeight;

                    Color barColor = ObtenerColorPaleta(frac);
                    Color topColor = claro
                        ? LerpColor(barColor, ObtenerColorPaleta(Math.Min(1f, frac + 0.08f)), 0.45f)
                        : LerpColor(barColor, Color.White, 0.36f);
                    Color baseColor = claro
                        ? LerpColor(barColor, Color.White, 0.25f)
                        : BlendWithDark(barColor, 0.58f);

                    using (LinearGradientBrush barBrush = new LinearGradientBrush(
                        new PointF(x, baselineY),
                        new PointF(x, y - 1f),
                        baseColor,
                        topColor))
                    {
                        g.FillRectangle(barBrush, x, y, width, barHeight);
                    }

                    if (valor > 0.06f)
                        g.DrawRectangle(outlinePen, x, y, width, barHeight);

                    // Reflejo cromático sutil bajo la línea base
                    float reflectionHeight = Math.Min(18f, barHeight * 0.24f);
                    if (reflectionHeight > 1.5f)
                    {
                        using (SolidBrush reflectBrush = new SolidBrush(Color.FromArgb(claro ? 42 : 38, barColor)))
                            g.FillRectangle(reflectBrush, x, baselineY + 2, width, reflectionHeight);
                    }

                    // Tope de pico flotante con color armónico de la banda
                    float pico = Math.Max(0f, Math.Min(1f, picosBarras[i]));
                    if (pico > 0.02f)
                    {
                        float peakY = baselineY - Math.Min(maxBarHeight, pico * maxBarHeight) - 3f;
                        Color peakColor = claro ? barColor : LerpColor(barColor, Color.White, 0.65f);
                        using (SolidBrush peakBrush = new SolidBrush(Color.FromArgb(235, peakColor)))
                            g.FillRectangle(peakBrush, x, Math.Max(graphArea.Top, peakY), width, 2.4f);
                    }
                }
            }

            g.SmoothingMode = prevSmoothing;

            using (LinearGradientBrush baseBrush = CrearPincelPaletaHorizontal(graphArea.Left, graphArea.Right, baselineY, claro ? 160 : 120, 0f))
            using (Pen basePen = new Pen(baseBrush, 1.4f))
                g.DrawLine(basePen, graphArea.Left, baselineY, graphArea.Right, baselineY);

            // Etiquetas de frecuencia logarítmicas
            string[] etiquetas = { "35 Hz", "120 Hz", "400 Hz", "1.5 kHz", "5 kHz", "16 kHz" };
            Color footerCol = FooterTextColor;
            for (int i = 0; i < etiquetas.Length; i++)
            {
                float frac = (float)i / (etiquetas.Length - 1);
                float tx = graphArea.Left + frac * (graphArea.Width - 42);
                DrawText(g, etiquetas[i], tx, plot.Bottom + 8, footerCol);
            }
        }

        private void ActualizarOndaSinusoidal(double dt, bool reproduciendo)
        {
            const double minFreq = 40.0;
            const double maxFreq = 14000.0;
            double ratio = maxFreq / minFreq;

            // 8 regiones frecuenciales suavizadas para que las barras y ondas respiren con la música sin saltos caóticos
            for (int r = 0; r < WaveRegionCount; r++)
            {
                float f0 = (float)(minFreq * Math.Pow(ratio, (double)r / WaveRegionCount));
                float f1 = (float)(minFreq * Math.Pow(ratio, (double)(r + 1) / WaveRegionCount));
                float objetivo = reproduciendo ? ObtenerEnergiaBanda(f0, Math.Max(f1, f0 * 1.15f)) : 0f;
                energiaRegionesOnda[r] = SuavizarAsimetrico(energiaRegionesOnda[r], objetivo, 0.24f, 0.08f, dt);
            }

            // Envolvente de 4 lóbulos cromáticos (verde, azul, magenta, naranja-amarillo) modulada por el espectro real
            double derivaLobulos = Math.Sin(faseOndaSinusoidal * 0.32) * 0.24;
            for (int i = 0; i < WaveBarCount; i++)
            {
                float u = (float)i / (WaveBarCount - 1);
                float energiaRegional = ObtenerEnergiaRegionOnda(u);

                // Silueta orgánica de 4 colinas luminosas (verde, azul, magenta, naranja-dorado) con bordes suaves
                double lobulo = Math.Pow(Math.Abs(Math.Sin(u * Math.PI * 4.0 + derivaLobulos)), 1.25);
                double pesoVisual = 0.96 + 0.16 * Math.Sin(u * Math.PI * 1.4);
                double borde = Math.Pow(Math.Sin(u * Math.PI), 0.28);
                double respiracion = 0.84 + 0.16 * Math.Sin(u * Math.PI * 7.0 - faseOndaSinusoidal * 0.85);

                float energiaCombinada = (energiaRegional * 0.74f + amplitudSuavizada * 0.26f);
                float objetivoBarra = reproduciendo
                    ? Clamp((float)(energiaCombinada * (0.16 + 0.84 * lobulo) * pesoVisual * borde * respiracion * 1.24), 0f, 1f)
                    : 0f;

                energiaBarrasOnda[i] = SuavizarAsimetrico(energiaBarrasOnda[i], objetivoBarra, 0.26f, 0.09f, dt);
            }
        }

        private float ObtenerEnergiaRegionOnda(float u)
        {
            float pos = Clamp(u, 0f, 1f) * (WaveRegionCount - 1);
            int idx0 = (int)pos;
            int idx1 = Math.Min(WaveRegionCount - 1, idx0 + 1);
            float frac = pos - idx0;
            return energiaRegionesOnda[idx0] + (energiaRegionesOnda[idx1] - energiaRegionesOnda[idx0]) * frac;
        }

        private float ObtenerEnergiaBarraOnda(float u)
        {
            float pos = Clamp(u, 0f, 1f) * (WaveBarCount - 1);
            int idx0 = (int)pos;
            int idx1 = Math.Min(WaveBarCount - 1, idx0 + 1);
            float frac = pos - idx0;
            return energiaBarrasOnda[idx0] + (energiaBarrasOnda[idx1] - energiaBarrasOnda[idx0]) * frac;
        }

        private Color[] ObtenerColoresPaletaActiva()
        {
            switch (theme)
            {
                case ColorTheme.Aurora: return PaletteAurora;
                case ColorTheme.Sunset: return PaletteSunset;
                case ColorTheme.Cyberpunk: return PaletteCyberpunk;
                case ColorTheme.Ocean: return PaletteOcean;
                case ColorTheme.Fire: return PaletteFire;
                case ColorTheme.Pastel: return PalettePastel;
                case ColorTheme.Monochrome: return IsLightTheme ? PaletteMonochromeLight : PaletteMonochromeDark;
                default: return PaletteSpectrum;
            }
        }

        private Color AjustarColorParaTema(Color color)
        {
            if (!IsLightTheme || theme == ColorTheme.Monochrome) return color;
            // En tema claro aumentamos contraste/profundidad para que tonos neón y amarillos resalten con nitidez
            double lum = (0.299 * color.R + 0.587 * color.G + 0.114 * color.B) / 255.0;
            float factor = lum > 0.72 ? 0.74f : (lum > 0.55 ? 0.84f : 0.92f);
            return Color.FromArgb(color.A, (int)(color.R * factor), (int)(color.G * factor), (int)(color.B * factor));
        }

        private Color ObtenerColorPaleta(float t)
        {
            Color[] colores = ObtenerColoresPaletaActiva();
            float clamped = Clamp(t, 0f, 1f);
            for (int i = 0; i < PalettePositions.Length - 1; i++)
            {
                float p0 = PalettePositions[i];
                float p1 = PalettePositions[i + 1];
                if (clamped <= p1)
                {
                    float localT = (clamped - p0) / Math.Max(0.0001f, p1 - p0);
                    return AjustarColorParaTema(LerpColor(colores[i], colores[i + 1], localT));
                }
            }
            return AjustarColorParaTema(colores[colores.Length - 1]);
        }

        private ColorBlend CrearGradientePaleta(int alpha, float mezclaLuz, bool invertir = false)
        {
            Color[] baseColores = ObtenerColoresPaletaActiva();
            int n = baseColores.Length;
            Color[] colores = new Color[n];
            Color objetivoMezcla = IsLightTheme ? Color.FromArgb(20, 30, 50) : Color.White;
            float pesoMezcla = IsLightTheme ? mezclaLuz * 0.25f : mezclaLuz;

            for (int i = 0; i < n; i++)
            {
                Color c = AjustarColorParaTema(baseColores[invertir ? (n - 1 - i) : i]);
                if (pesoMezcla > 0f)
                    c = LerpColor(c, objetivoMezcla, pesoMezcla);
                colores[i] = Color.FromArgb(alpha, c);
            }
            return new ColorBlend(n)
            {
                Colors = colores,
                Positions = PalettePositions
            };
        }

        private LinearGradientBrush CrearPincelPaletaHorizontal(float left, float right, float y, int alpha, float mezclaLuz, bool invertir = false)
        {
            Color[] baseColores = ObtenerColoresPaletaActiva();
            LinearGradientBrush brush = new LinearGradientBrush(
                new PointF(left - 2f, y),
                new PointF(right + 2f, y),
                baseColores[0],
                baseColores[baseColores.Length - 1]);
            brush.InterpolationColors = CrearGradientePaleta(alpha, mezclaLuz, invertir);
            return brush;
        }

        private void DrawWaveform(Graphics g, Rectangle plot, Color primary, Color secondary, Color accent)
        {
            bool claro = IsLightTheme;
            // Fondo de alto contraste adaptado al tema activo
            Color backdrop = claro ? Color.FromArgb(235, 252, 253, 255) : Color.FromArgb(175, 4, 7, 14);
            using (SolidBrush deepBg = new SolidBrush(backdrop))
                g.FillRectangle(deepBg, plot.Left + 1, plot.Top + 1, plot.Width - 2, plot.Height - 2);

            Rectangle area = Rectangle.Inflate(plot, -14, -18);
            if (area.Width < 20 || area.Height < 20) return;

            float centerY = area.Top + area.Height * 0.5f;
            float maxBarAmp = area.Height * 0.46f;
            float maxWaveAmp = area.Height * 0.40f;

            // 1. Columnas verticales simétricas con degradado hacia transparente en los extremos y núcleo luminoso
            SmoothingMode prevSmoothing = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.None;

            float step = (float)area.Width / WaveBarCount;
            float barW = Math.Max(2f, step * 0.56f);
            float[] barPositions = { 0f, 0.22f, 0.42f, 0.50f, 0.58f, 0.78f, 1f };

            for (int i = 0; i < WaveBarCount; i++)
            {
                float u = (float)i / (WaveBarCount - 1);
                float energia = energiaBarrasOnda[i];
                float h = (0.04f + energia * 0.96f) * maxBarAmp * (0.14f + 0.86f * nivelReproduccion);
                if (h < 2.5f) continue;

                float x = area.Left + i * step + (step - barW) * 0.5f;
                Color col = ObtenerColorPaleta(u);
                Color midGlowCol = claro ? col : LerpColor(col, Color.White, 0.32f);
                Color coreCol = claro ? LerpColor(col, Color.White, 0.35f) : LerpColor(col, Color.White, 0.78f);
                int alphaOuter = (int)Clamp((claro ? 70f : 55f) + energia * 170f, 40f, 235f);
                int alphaMid = (int)Clamp((claro ? 115f : 95f) + energia * 140f, 75f, 250f);
                int alphaCore = (int)Clamp((claro ? 145f : 120f) + energia * 110f, 95f, 255f);

                using (LinearGradientBrush barBrush = new LinearGradientBrush(
                    new PointF(x, centerY - h),
                    new PointF(x, centerY + h),
                    Color.FromArgb(0, col),
                    Color.FromArgb(0, col)))
                {
                    barBrush.InterpolationColors = new ColorBlend(7)
                    {
                        Colors = new[]
                        {
                            Color.FromArgb(0, col),
                            Color.FromArgb(alphaOuter, col),
                            Color.FromArgb(alphaMid, midGlowCol),
                            Color.FromArgb(alphaCore, coreCol),
                            Color.FromArgb(alphaMid, midGlowCol),
                            Color.FromArgb(alphaOuter, col),
                            Color.FromArgb(0, col)
                        },
                        Positions = barPositions
                    };
                    g.FillRectangle(barBrush, x, centerY - h, barW, h * 2f);
                }
            }

            g.SmoothingMode = prevSmoothing;

            // 2. Cintas de ondas sinusoidales armónicas multicapa (malla principal + malla secundaria entrelazada)
            float xStep = (float)area.Width / (WaveCurvePoints - 1);
            float yMin = area.Top + 4f;
            float yMax = area.Bottom - 4f;

            DibujarCintaSinusoidal(g, area, centerY, maxWaveAmp, xStep, yMin, yMax, 4, true);
            DibujarCintaSinusoidal(g, area, centerY, maxWaveAmp, xStep, yMin, yMax, 8, false);

            DrawText(g, "Ondas sinusoidales armónicas · envolvente espectral simétrica sincronizada con el audio", plot.Left, plot.Bottom + 8, FooterTextColor);
        }

        private void DibujarCintaSinusoidal(
            Graphics g,
            Rectangle area,
            float centerY,
            float maxWaveAmp,
            float xStep,
            float yMin,
            float yMax,
            int strandCount,
            bool esSecundaria)
        {
            double dir = esSecundaria ? -1.0 : 1.0;
            double freqBase = esSecundaria ? 4.4 : 5.4;
            double freqArm2 = esSecundaria ? 7.6 : 8.6;
            double freqArm3 = esSecundaria ? 2.4 : 2.8;
            double faseBase = esSecundaria ? faseOndaSinusoidal * 0.72 + 1.45 : faseOndaSinusoidal;
            double escalaAmp = esSecundaria ? 0.68 : 1.0;

            for (int s = 0; s < strandCount; s++)
            {
                float sNorm = strandCount <= 1 ? 0.5f : (float)s / (strandCount - 1);
                float sCentered = sNorm - 0.5f;
                float distanciaCentro = Math.Abs(sCentered) * 2f;

                for (int p = 0; p < WaveCurvePoints; p++)
                {
                    float u = (float)p / (WaveCurvePoints - 1);
                    float edgeTaper = (float)Math.Pow(Math.Sin(u * Math.PI), 0.34);
                    float localEnergy = ObtenerEnergiaBarraOnda(u);

                    double w1 = Math.Sin(u * Math.PI * freqBase - dir * faseBase + s * 0.21);
                    double w2 = Math.Sin(u * Math.PI * freqArm2 + dir * faseBase * 0.62 - s * 0.14);
                    double w3 = Math.Cos(u * Math.PI * freqArm3 - dir * faseBase * 0.42 + s * 0.28);

                    double onda = w1 * (0.58 + sCentered * 0.26)
                                + w2 * (0.26 * (0.45 + energiaMediaSuavizada * 0.80) - sCentered * 0.16)
                                + w3 * (0.20 * (0.40 + energiaBajaSuavizada * 0.80));

                    double ampReposo = esSecundaria ? 0.05 : 0.08;
                    double ampActiva = (0.16 + localEnergy * 0.74 + amplitudSuavizada * 0.24) * nivelReproduccion;
                    double perfilHilo = 0.82 + 0.28 * (1.0 - distanciaCentro * 0.75);
                    double yOffset = onda * maxWaveAmp * (ampReposo + ampActiva) * edgeTaper * perfilHilo * escalaAmp;

                    float x = area.Left + p * xStep;
                    float y = Clamp((float)(centerY - yOffset), yMin, yMax);
                    waveCurveBuffer[p] = new PointF(x, y);
                }

                int alpha = esSecundaria
                    ? (int)(65 + (1f - distanciaCentro) * 75)
                    : (int)(105 + (1f - distanciaCentro) * 140);
                float mezclaLuz = esSecundaria
                    ? 0.18f
                    : 0.22f + (1f - distanciaCentro) * 0.42f;
                float grosor = esSecundaria
                    ? 1.05f
                    : (1.1f + (1f - distanciaCentro) * 0.65f);

                using (LinearGradientBrush strandBrush = CrearPincelPaletaHorizontal(area.Left, area.Right, centerY, alpha, mezclaLuz))
                {
                    if (!esSecundaria && s == strandCount / 2)
                    {
                        using (LinearGradientBrush glowBrush = CrearPincelPaletaHorizontal(area.Left, area.Right, centerY, IsLightTheme ? 44 : 58, 0.25f))
                        using (Pen haloPen = new Pen(glowBrush, 4.2f) { LineJoin = LineJoin.Bevel })
                            g.DrawLines(haloPen, waveCurveBuffer);
                    }

                    using (Pen strandPen = new Pen(strandBrush, grosor) { LineJoin = LineJoin.Bevel })
                        g.DrawLines(strandPen, waveCurveBuffer);
                }
            }
        }

        private void DrawGeometry(Graphics g, Rectangle plot, Color primary, Color secondary, Color accent)
        {
            EnsureRasterSurface(plot.Width, plot.Height);
            Array.Clear(rasterPixels, 0, rasterPixels.Length);

            int w = rasterWidth;
            int h = rasterHeight;
            Point center = new Point(w / 2, h / 2);
            int dimensionBase = Math.Min(w, h);
            RectangleF localClip = new RectangleF(4, 4, w - 9, h - 9);

            float bajos = energiaBajaSuavizada;
            float medios = energiaMediaSuavizada;
            float agudos = energiaAltaSuavizada;
            float faseColor = (float)((faseAnimacion * 0.08) % 1.0);

            // Colores dinámicos tomados del espectro completo de la paleta activa
            Color colorNucleo = ObtenerColorPaleta((0.08f + faseColor) % 1f);
            Color colorExterior = ObtenerColorPaleta((0.32f + faseColor) % 1f);
            Color colorElipseH = ObtenerColorPaleta((0.58f + faseColor) % 1f);
            Color colorElipseV = ObtenerColorPaleta((0.82f + faseColor) % 1f);

            // 1. Circunferencias por algoritmo de Punto Medio
            int radioBase = Math.Max(18, (int)(dimensionBase * 0.14 + bajos * dimensionBase * 0.14));
            int radioExterior = Math.Min(dimensionBase / 2 - 12, radioBase + 16 + (int)(amplitudSuavizada * 26));
            PlotPointsToBuffer(AlgoritmosGraficos.MidpointCircle(center, radioBase), colorNucleo, 2);
            PlotPointsToBuffer(AlgoritmosGraficos.MidpointCircle(center, radioExterior), Color.FromArgb(185, colorExterior), 1);

            // 2. Elipses por algoritmo de Punto Medio (horizontal y vertical reactivas a medios/agudos)
            int rx1 = Math.Min(w / 2 - 10, radioBase + 28 + (int)(medios * dimensionBase * 0.18));
            int ry1 = Math.Max(12, radioBase / 2 + (int)(bajos * dimensionBase * 0.10));
            PlotPointsToBuffer(AlgoritmosGraficos.MidpointEllipse(center, rx1, ry1), colorElipseH, 2);

            int rx2 = Math.Max(12, radioBase / 2 + (int)(agudos * dimensionBase * 0.12));
            int ry2 = Math.Min(h / 2 - 10, radioBase + 22 + (int)(medios * dimensionBase * 0.15));
            PlotPointsToBuffer(AlgoritmosGraficos.MidpointEllipse(center, rx2, ry2), Color.FromArgb(185, colorElipseV), 1);

            // 3. 48 rayos radiales multicolor alternando DDA y Bresenham con recorte Cohen–Sutherland
            for (int i = 0; i < BandCount; i++)
            {
                float energia = energiaBarrasSuavizada[i];
                double angulo = i * Math.PI * 2.0 / BandCount + anguloGeometria * Math.PI / 180.0 * 0.15;
                int longitud = radioBase + 8 + (int)(energia * dimensionBase * 0.28);

                PointF p0 = new PointF((float)(center.X + radioBase * Math.Cos(angulo)), (float)(center.Y + radioBase * Math.Sin(angulo)));
                PointF p1 = new PointF((float)(center.X + longitud * Math.Cos(angulo)), (float)(center.Y + longitud * Math.Sin(angulo)));

                if (AlgoritmosGraficos.CohenSutherlandClip(localClip, ref p0, ref p1))
                {
                    Point inicio = Point.Round(p0);
                    Point fin = Point.Round(p1);
                    List<Point> puntos = i % 2 == 0
                        ? AlgoritmosGraficos.DdaLine(inicio, fin)
                        : AlgoritmosGraficos.BresenhamLine(inicio, fin);

                    Color colorRayo = ObtenerColorPaleta((float)i / BandCount);
                    Color rayoConAlpha = Color.FromArgb(115 + (int)(140 * energia), colorRayo);
                    PlotPointsToBuffer(puntos, rayoConAlpha, energia > 0.22f ? 2 : 1);
                }
            }

            // 4. Polígonos con Transformaciones 2D completas y aristas multicolor: ESCALA + TRASLACIÓN + ROTACIÓN + COLOR
            double tx = Math.Cos(faseAnimacion * 1.4) * (6.0 + bajos * 24.0);
            double ty = Math.Sin(faseAnimacion * 1.9) * (5.0 + medios * 18.0);
            double escalaHex = 1.0 + medios * 0.34;
            PointF origenCentro = new PointF(center.X, center.Y);

            PointF[] hexagono = new PointF[6];
            for (int i = 0; i < hexagono.Length; i++)
            {
                double a = Math.PI * 2.0 * i / hexagono.Length;
                PointF basePoint = new PointF(
                    (float)(center.X + radioBase * 1.55 * Math.Cos(a)),
                    (float)(center.Y + radioBase * 1.55 * Math.Sin(a)));
                hexagono[i] = AlgoritmosGraficos.Transform2D(basePoint, origenCentro, tx, ty, escalaHex, escalaHex, anguloGeometria);
            }
            DrawRasterPolygonMulticolorToBuffer(hexagono, localClip, faseColor, 2);

            // Polígono interno contrarrotando con traslación opuesta y fase cromática complementaria
            PointF[] rombo = new PointF[4];
            double escalaRombo = 0.85 + bajos * 0.42;
            for (int i = 0; i < rombo.Length; i++)
            {
                double a = Math.PI * 2.0 * i / rombo.Length;
                PointF basePoint = new PointF(
                    (float)(center.X + radioBase * 0.65 * Math.Cos(a)),
                    (float)(center.Y + radioBase * 0.65 * Math.Sin(a)));
                rombo[i] = AlgoritmosGraficos.Transform2D(basePoint, origenCentro, -tx * 0.45, -ty * 0.45, escalaRombo, escalaRombo, -anguloGeometria * 1.35);
            }
            DrawRasterPolygonMulticolorToBuffer(rombo, localClip, (faseColor + 0.5f) % 1f, 2);

            FlushRasterSurface(g, plot);
            DrawText(g, "DDA (pares) · Bresenham (impares y polígonos) · Punto Medio · Transform2D (posición, escala, giro y color)", plot.Left, plot.Bottom + 8, FooterTextColor);
        }

        private void DrawCurve(Graphics g, Rectangle plot, Color primary, Color secondary, Color accent, bool bezier)
        {
            Rectangle area = Rectangle.Inflate(plot, -16, -18);
            DrawHorizontalGuides(g, area, 4);

            int count = bezier ? 6 : CurveNodeCount;
            PointF[] control = new PointF[count];
            PointF[] controlEco = new PointF[count];

            float centerY = area.Top + area.Height * 0.5f;
            float maxDesplazamiento = area.Height * 0.42f;
            bool claro = IsLightTheme;

            for (int i = 0; i < count; i++)
            {
                float frac = (float)i / (count - 1);
                float x = area.Left + frac * area.Width;
                float baseOsc = (float)Math.Sin(faseAnimacion * 1.2 + i * 1.05) * (area.Height * 0.08f);
                float energia = energiaCurvaSuavizada[i];
                float direccion = i % 2 == 0 ? -1f : 1f;

                float y = Clamp(centerY + baseOsc + direccion * (area.Height * 0.12f + energia * maxDesplazamiento), area.Top + 10, area.Bottom - 10);
                float yEco = Clamp(centerY - baseOsc * 0.7f - direccion * (area.Height * 0.06f + energia * maxDesplazamiento * 0.58f), area.Top + 10, area.Bottom - 10);

                control[i] = new PointF(x, y);
                controlEco[i] = new PointF(x, yEco);
            }

            List<PointF> curve = bezier ? AlgoritmosGraficos.Bezier(control, 180) : AlgoritmosGraficos.BSpline(control, 40);
            List<PointF> curveEco = bezier ? AlgoritmosGraficos.Bezier(controlEco, 140) : AlgoritmosGraficos.BSpline(controlEco, 30);

            // Polígono de control sutil
            Color guideCol = claro ? Color.FromArgb(80, 92, 112, 142) : Color.FromArgb(58, 190, 210, 235);
            using (Pen guide = new Pen(guideCol, 1f) { DashStyle = DashStyle.Dash })
                g.DrawLines(guide, control);

            // Curva armónica secundaria con degradado cromático invertido
            if (curveEco.Count > 1)
            {
                PointF[] ecoArray = curveEco.ToArray();
                using (LinearGradientBrush ecoGlowBrush = CrearPincelPaletaHorizontal(area.Left, area.Right, centerY, claro ? 38 : 48, 0.1f, true))
                using (LinearGradientBrush ecoCoreBrush = CrearPincelPaletaHorizontal(area.Left, area.Right, centerY, claro ? 165 : 155, 0.15f, true))
                using (Pen ecoGlow = new Pen(ecoGlowBrush, 6f) { LineJoin = LineJoin.Bevel })
                using (Pen ecoPen = new Pen(ecoCoreBrush, 1.9f) { LineJoin = LineJoin.Bevel })
                {
                    g.DrawLines(ecoGlow, ecoArray);
                    g.DrawLines(ecoPen, ecoArray);
                }
            }

            // Curva principal multicolor con brillo neón y relleno suave hacia el eje central
            if (curve.Count > 1)
            {
                PointF[] curveArray = curve.ToArray();

                using (GraphicsPath ribbon = new GraphicsPath())
                {
                    ribbon.AddLine(curveArray[0].X, centerY, curveArray[0].X, curveArray[0].Y);
                    ribbon.AddLines(curveArray);
                    ribbon.AddLine(curveArray[curveArray.Length - 1].X, curveArray[curveArray.Length - 1].Y, curveArray[curveArray.Length - 1].X, centerY);
                    ribbon.CloseFigure();

                    using (LinearGradientBrush ribbonBrush = CrearPincelPaletaHorizontal(area.Left, area.Right, centerY, claro ? 42 : 34, 0f))
                        g.FillPath(ribbonBrush, ribbon);
                }

                using (LinearGradientBrush outerBrush = CrearPincelPaletaHorizontal(area.Left, area.Right, centerY, claro ? 34 : 44, 0.1f))
                using (LinearGradientBrush innerBrush = CrearPincelPaletaHorizontal(area.Left, area.Right, centerY, claro ? 105 : 115, 0.25f))
                using (LinearGradientBrush coreBrush = CrearPincelPaletaHorizontal(area.Left, area.Right, centerY, 245, claro ? 0f : 0.30f))
                using (Pen glowOuter = new Pen(outerBrush, 10f) { LineJoin = LineJoin.Bevel })
                using (Pen glowInner = new Pen(innerBrush, 4.5f) { LineJoin = LineJoin.Bevel })
                using (Pen corePen = new Pen(coreBrush, 2.5f) { LineJoin = LineJoin.Bevel })
                {
                    g.DrawLines(glowOuter, curveArray);
                    g.DrawLines(glowInner, curveArray);
                    g.DrawLines(corePen, curveArray);
                }
            }

            // Nodos de control reactivos con el color de su posición en el espectro
            for (int i = 0; i < control.Length; i++)
            {
                float frac = (float)i / (control.Length - 1);
                float r = 3.5f + energiaCurvaSuavizada[i] * 5.5f;
                Color nodeColor = ObtenerColorPaleta(frac);
                using (SolidBrush halo = new SolidBrush(Color.FromArgb(claro ? 85 : 75, nodeColor)))
                using (SolidBrush core = new SolidBrush(claro ? nodeColor : Color.White))
                {
                    g.FillEllipse(halo, control[i].X - r * 1.9f, control[i].Y - r * 1.9f, r * 3.8f, r * 3.8f);
                    g.FillEllipse(core, control[i].X - r, control[i].Y - r, r * 2f, r * 2f);
                }
            }

            DrawText(
                g,
                bezier
                    ? "Curva de Bézier · algoritmo de De Casteljau · 6 nodos modulados por bandas FFT"
                    : "Curva B-Spline cúbica uniforme · 7 nodos modulados por bandas FFT",
                plot.Left,
                plot.Bottom + 8,
                FooterTextColor);
        }

        private void DrawClipping(Graphics g, Rectangle plot, Color primary, Color secondary, Color accent)
        {
            bool claro = IsLightTheme;
            // Ventana de recorte dinámica que pulsa sutilmente con los graves
            float pulso = energiaBajaSuavizada * 14f;
            RectangleF window = new RectangleF(
                plot.Left + plot.Width * 0.24f - pulso * 0.5f,
                plot.Top + plot.Height * 0.21f - pulso * 0.35f,
                plot.Width * 0.52f + pulso,
                plot.Height * 0.58f + pulso * 0.7f);

            // Relleno sutil y borde cromático del viewport de recorte
            using (LinearGradientBrush viewportFill = CrearPincelPaletaHorizontal(window.Left, window.Right, window.Top, claro ? 22 : 24, 0f))
                g.FillRectangle(viewportFill, window);

            using (LinearGradientBrush borderBrushGlow = CrearPincelPaletaHorizontal(window.Left, window.Right, window.Top, claro ? 50 : 60, 0f))
            using (LinearGradientBrush borderBrush = CrearPincelPaletaHorizontal(window.Left, window.Right, window.Top, 215, 0.1f))
            using (Pen borderGlow = new Pen(borderBrushGlow, 4f))
            using (Pen border = new Pen(borderBrush, 1.8f) { DashStyle = DashStyle.Dash })
            {
                g.DrawRectangle(borderGlow, window.X, window.Y, window.Width, window.Height);
                g.DrawRectangle(border, window.X, window.Y, window.Width, window.Height);
            }

            DrawText(g, "VENTANA DE RECORTE", window.Left + 8, window.Top + 6, Color.FromArgb(210, primary));

            PointF center = new PointF(plot.Left + plot.Width / 2f, plot.Top + plot.Height / 2f);
            float alcance = Math.Max(plot.Width, plot.Height) * 0.46f;

            // 1. Cohen–Sutherland: 8 segmentos multicolor dinámicos que giran y cruzan la ventana de recorte
            Color beforeCol = claro ? Color.FromArgb(65, 90, 112, 145) : Color.FromArgb(42, 195, 215, 240);
            using (Pen beforePen = new Pen(beforeCol, 1f) { DashStyle = DashStyle.Dot })
            {
                for (int i = 0; i < 8; i++)
                {
                    double a = (anguloRecorte * 0.55 + i * 22.5) * Math.PI / 180.0;
                    float offset = (float)Math.Sin(faseAnimacion * 1.3 + i) * (window.Height * 0.28f);
                    float dx = (float)Math.Cos(a) * alcance;
                    float dy = (float)Math.Sin(a) * alcance;
                    float nx = -(float)Math.Sin(a) * offset;
                    float ny = (float)Math.Cos(a) * offset;

                    PointF pStart = new PointF(
                        Clamp(center.X + nx - dx, plot.Left + 6, plot.Right - 6),
                        Clamp(center.Y + ny - dy, plot.Top + 6, plot.Bottom - 6));
                    PointF pEnd = new PointF(
                        Clamp(center.X + nx + dx, plot.Left + 6, plot.Right - 6),
                        Clamp(center.Y + ny + dy, plot.Top + 6, plot.Bottom - 6));

                    g.DrawLine(beforePen, pStart, pEnd);

                    PointF clippedStart = pStart;
                    PointF clippedEnd = pEnd;
                    if (AlgoritmosGraficos.CohenSutherlandClip(window, ref clippedStart, ref clippedEnd))
                    {
                        Color segColor = ObtenerColorPaleta((float)i / 7f);
                        using (Pen afterGlow = new Pen(Color.FromArgb(claro ? 48 : 62, segColor), 6f))
                        using (Pen afterPen = new Pen(segColor, 2.3f))
                        using (SolidBrush intersectBrush = new SolidBrush(claro ? segColor : Color.White))
                        {
                            g.DrawLine(afterGlow, clippedStart, clippedEnd);
                            g.DrawLine(afterPen, clippedStart, clippedEnd);
                            g.FillEllipse(intersectBrush, clippedStart.X - 3, clippedStart.Y - 3, 6, 6);
                            g.FillEllipse(intersectBrush, clippedEnd.X - 3, clippedEnd.Y - 3, 6, 6);
                        }
                    }
                }
            }

            // 2. Sutherland–Hodgman: polígono estrella animado con Transform2D (traslación + escala + rotación)
            int puntas = 6;
            PointF[] poligonoOriginal = new PointF[puntas * 2];
            double radioExterior = Math.Min(plot.Width, plot.Height) * (0.29 + energiaBajaSuavizada * 0.13);
            double radioInterior = radioExterior * (0.50 + energiaMediaSuavizada * 0.14);
            double tx = Math.Cos(faseAnimacion * 1.1) * (window.Width * 0.28);
            double ty = Math.Sin(faseAnimacion * 1.45) * (window.Height * 0.22);

            for (int i = 0; i < poligonoOriginal.Length; i++)
            {
                double r = i % 2 == 0 ? radioExterior : radioInterior;
                double ang = Math.PI * 2.0 * i / poligonoOriginal.Length;
                PointF basePoint = new PointF((float)(center.X + r * Math.Cos(ang)), (float)(center.Y + r * Math.Sin(ang)));
                poligonoOriginal[i] = AlgoritmosGraficos.Transform2D(basePoint, center, tx, ty, 1.0, 1.0, anguloRecorte);
            }

            // Silueta original fuera del recorte (tenue)
            using (Pen ghostPoly = new Pen(Color.FromArgb(claro ? 78 : 56, secondary), 1.2f) { DashStyle = DashStyle.Dash })
                g.DrawPolygon(ghostPoly, poligonoOriginal);

            // Polígono recortado en vivo con Sutherland–Hodgman y degradado multicolor
            List<PointF> clipped = AlgoritmosGraficos.SutherlandHodgmanClip(poligonoOriginal, window);
            if (clipped.Count > 2)
            {
                PointF[] clippedArray = clipped.ToArray();
                using (LinearGradientBrush fill = CrearPincelPaletaHorizontal(window.Left, window.Right, center.Y, claro ? 68 : 66, 0f))
                using (LinearGradientBrush glowBrush = CrearPincelPaletaHorizontal(window.Left, window.Right, center.Y, claro ? 55 : 70, 0.1f))
                using (LinearGradientBrush outlineBrush = CrearPincelPaletaHorizontal(window.Left, window.Right, center.Y, 240, claro ? 0f : 0.2f))
                using (Pen outlineGlow = new Pen(glowBrush, 5.2f) { LineJoin = LineJoin.Bevel })
                using (Pen outline = new Pen(outlineBrush, 2.3f) { LineJoin = LineJoin.Bevel })
                {
                    g.FillPolygon(fill, clippedArray);
                    g.DrawPolygon(outlineGlow, clippedArray);
                    g.DrawPolygon(outline, clippedArray);
                    for (int v = 0; v < clippedArray.Length; v++)
                    {
                        PointF vertex = clippedArray[v];
                        Color vCol = claro ? ObtenerColorPaleta((float)v / Math.Max(1, clippedArray.Length - 1)) : Color.White;
                        using (SolidBrush vertexBrush = new SolidBrush(vCol))
                            g.FillEllipse(vertexBrush, vertex.X - 2.5f, vertex.Y - 2.5f, 5, 5);
                    }
                }
            }

            DrawText(g, "Cohen–Sutherland (líneas) · Sutherland–Hodgman (polígono) · sincronizado con audio", plot.Left, plot.Bottom + 8, FooterTextColor);
        }

        private void DrawWireframe(Graphics g, Rectangle plot, Color primary, Color secondary, Color accent)
        {
            bool claro = IsLightTheme;
            PointF center = new PointF(plot.Left + plot.Width / 2f, plot.Top + plot.Height / 2f);
            RectangleF clip = new RectangleF(plot.Left + 4, plot.Top + 4, plot.Width - 8, plot.Height - 8);

            // Plano de perspectiva multicolor sutil en la base para reforzar la sensación de profundidad 3D
            DrawPerspectiveFloor(g, plot, center, clip);

            double escalaBase = Math.Min(plot.Width, plot.Height) * 0.21;
            double escalaCubo = escalaBase * (0.90 + energiaBajaSuavizada * 0.58);
            double tx = Math.Sin(faseAnimacion * 1.1) * (12.0 + energiaMediaSuavizada * 28.0);
            double ty = Math.Cos(faseAnimacion * 1.6) * (8.0 + energiaBajaSuavizada * 22.0);
            double tz = Math.Sin(faseAnimacion * 0.9) * 24.0;

            double focal = Math.Min(plot.Width, plot.Height) * 0.72;
            double cameraDistance = Math.Max(340.0, escalaBase * 4.4);
            float faseColor = (float)((faseAnimacion * 0.06) % 1.0);

            // 1. Cubo exterior 3D multicolor (8 vértices, 12 aristas)
            Vector3D[] cubeVertices = new Vector3D[8];
            PointF[] cubeProjected = new PointF[8];
            for (int i = 0; i < 8; i++)
            {
                Vector3D source = new Vector3D((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1);
                cubeVertices[i] = AlgoritmosGraficos.Transform3D(source, angulo3DX, angulo3DY, angulo3DZ, escalaCubo, tx, ty, tz);
                cubeProjected[i] = AlgoritmosGraficos.PerspectiveProject(cubeVertices[i], center, focal, cameraDistance);
            }

            int edgeIndex = 0;
            for (int i = 0; i < 8; i++)
            {
                for (int bit = 0; bit < 3; bit++)
                {
                    if ((i & (1 << bit)) != 0) continue;
                    int j = i | (1 << bit);
                    Color edgeColor = ObtenerColorPaleta(((float)edgeIndex / 12f + faseColor) % 1f);
                    DrawDepthCuedEdge(g, clip, cubeProjected[i], cubeProjected[j], (cubeVertices[i].Z + cubeVertices[j].Z) * 0.5, escalaCubo, edgeColor, 2.4f);
                    edgeIndex++;
                }
            }

            // Vértices luminosos multicolor del cubo
            for (int i = 0; i < 8; i++)
            {
                PointF p = cubeProjected[i];
                if (!clip.Contains(p)) continue;
                float depthFactor = DepthFactor(cubeVertices[i].Z, escalaCubo);
                float r = 2.5f + depthFactor * 3.0f;
                Color vColor = ObtenerColorPaleta(((float)i / 7f + faseColor) % 1f);
                using (SolidBrush glow = new SolidBrush(Color.FromArgb((int)(95 * depthFactor), vColor)))
                using (SolidBrush dot = new SolidBrush(Color.FromArgb((int)(150 + 105 * depthFactor), claro ? vColor : Color.White)))
                {
                    g.FillEllipse(glow, p.X - r * 2f, p.Y - r * 2f, r * 4f, r * 4f);
                    g.FillEllipse(dot, p.X - r, p.Y - r, r * 2f, r * 2f);
                }
            }

            // 2. Octaedro interior contrarrotando en fase cromática complementaria (6 vértices, 12 aristas)
            double escalaOctaedro = escalaBase * (0.58 + energiaMediaSuavizada * 0.45);
            Vector3D[] octaBase =
            {
                new Vector3D( 1,  0,  0), new Vector3D(-1,  0,  0),
                new Vector3D( 0,  1,  0), new Vector3D( 0, -1,  0),
                new Vector3D( 0,  0,  1), new Vector3D( 0,  0, -1)
            };
            Vector3D[] octaVertices = new Vector3D[6];
            PointF[] octaProjected = new PointF[6];
            for (int i = 0; i < 6; i++)
            {
                octaVertices[i] = AlgoritmosGraficos.Transform3D(octaBase[i], -angulo3DX * 1.4, -angulo3DY * 1.25, angulo3DZ * 1.6, escalaOctaedro, tx * 0.6, ty * 0.6, tz * 0.6);
                octaProjected[i] = AlgoritmosGraficos.PerspectiveProject(octaVertices[i], center, focal, cameraDistance);
            }

            int[,] octaEdges =
            {
                {0,2},{0,3},{0,4},{0,5},
                {1,2},{1,3},{1,4},{1,5},
                {2,4},{4,3},{3,5},{5,2}
            };
            for (int e = 0; e < octaEdges.GetLength(0); e++)
            {
                int a = octaEdges[e, 0];
                int b = octaEdges[e, 1];
                Color octaColor = ObtenerColorPaleta(((float)e / 12f + 0.5f + faseColor) % 1f);
                DrawDepthCuedEdge(g, clip, octaProjected[a], octaProjected[b], (octaVertices[a].Z + octaVertices[b].Z) * 0.5, escalaOctaedro, octaColor, 1.9f);
            }

            DrawText(g, "Transformaciones 3D (rotación, escala y traslación) · proyección en perspectiva · Cohen–Sutherland", plot.Left, plot.Bottom + 8, FooterTextColor);
        }

        private void ActualizarFloodFillProgresivo(double dt, bool reproduciendo, double nivelSenal)
        {
            if (!floodInicializado || modoAnterior != VisualizationMode.FloodFill || floodUltimaPaleta != theme || floodUltimoTema != uiTheme)
            {
                IniciarNuevoCicloFloodFill();
                return;
            }

            // 1. Si el usuario eligió una semilla con clic, animamos la onda siempre para que sea visible al instante
            if (floodOndaUsuario.EstaActivo)
            {
                double impulso = reproduciendo ? Math.Max(0.45, nivelSenal) : 0.75;
                int pasoUsuario = Math.Max(60, (int)((140 + impulso * 280) * dt * 60.0)) + floodOndaUsuario.CantidadFrontera / 3;
                floodOndaUsuario.Avanzar(floodPixels, pasoUsuario);
                floodPausaEntreCiclos = 0.0;
                return;
            }

            // 2. Si las ondas automáticas (semilla interna y externa) están activas, avanzamos visiblemente
            if (floodOndaInterna.EstaActivo || floodOndaExterna.EstaActivo)
            {
                // Si está en reproducción con volumen 0%, detenemos el avance; si está pausado al entrar al modo, completamos la demostración inicial
                if (reproduciendo && nivelSenal <= 0.005) return;

                double velocidad = reproduciendo
                    ? Math.Max(0.25, nivelSenal * (0.75 + energiaBajaSuavizada * 1.2 + energiaMediaSuavizada * 0.8))
                    : 0.65;
                int pasoExterno = Math.Max(35, (int)(165.0 * velocidad * dt * 60.0));
                int pasoInterno = Math.Max(18, pasoExterno / 2);

                floodOndaInterna.Avanzar(floodPixels, pasoInterno);
                floodOndaExterna.Avanzar(floodPixels, pasoExterno);
                floodPausaEntreCiclos = 0.0;
                return;
            }

            // 3. Cuando terminó de llenarse y hay música con volumen activo, esperamos un instante y lanzamos nuevo ciclo
            if (reproduciendo && nivelSenal > 0.015)
            {
                floodPausaEntreCiclos += dt;
                double espera = floodModoManual
                    ? 3.2
                    : (energiaBajaSuavizada > 0.62f ? 0.35 : 0.65);

                if (floodPausaEntreCiclos >= espera)
                    IniciarNuevoCicloFloodFill();
            }
        }

        private void IniciarNuevoCicloFloodFill()
        {
            floodInicializado = true;
            floodModoManual = false;
            floodPausaEntreCiclos = 0.0;
            floodUltimaPaleta = theme;
            floodUltimoTema = uiTheme;
            floodOndaUsuario.Reiniciar();

            Color bgFlood = CurrentFloodBackground;
            Color borderFlood = CurrentFloodBorder;
            int fondoArgb = bgFlood.ToArgb();
            for (int i = 0; i < floodPixels.Length; i++) floodPixels[i] = fondoArgb;

            PointF center = new PointF(FloodCanvasWidth / 2f, FloodCanvasHeight / 2f);
            double tx = Math.Cos(faseAnimacion * 1.2) * (6.0 + energiaMediaSuavizada * 16.0);
            double ty = Math.Sin(faseAnimacion * 1.5) * (4.0 + energiaBajaSuavizada * 10.0);
            floodSemillaInterna = new Point(
                (int)Clamp((float)(center.X + tx), 50, FloodCanvasWidth - 50),
                (int)Clamp((float)(center.Y + ty), 50, FloodCanvasHeight - 50));

            // 1. Contorno exterior de la estrella de 6 puntas rasterizado con Bresenham
            int puntas = 6;
            PointF[] estrella = new PointF[puntas * 2];
            double rExt = 68.0 + energiaBajaSuavizada * 36.0;
            double rInt = 42.0 + energiaMediaSuavizada * 20.0;
            for (int i = 0; i < estrella.Length; i++)
            {
                double r = i % 2 == 0 ? rExt : rInt;
                double ang = Math.PI * 2.0 * i / estrella.Length;
                PointF p = new PointF((float)(center.X + r * Math.Cos(ang)), (float)(center.Y + r * Math.Sin(ang)));
                estrella[i] = AlgoritmosGraficos.Transform2D(p, center, tx, ty, 1.0, 1.0, anguloFloodFill);
            }
            RasterizeClosedPolygonToBuffer(floodPixels, FloodCanvasWidth, FloodCanvasHeight, estrella, borderFlood);

            // 2. Contorno del círculo interior rasterizado con Punto Medio
            int radioInterno = Math.Max(18, (int)(24 + energiaMediaSuavizada * 16));
            foreach (Point pt in AlgoritmosGraficos.MidpointCircle(floodSemillaInterna, radioInterno))
                SetPixelSafe(floodPixels, FloodCanvasWidth, FloodCanvasHeight, pt.X, pt.Y, borderFlood.ToArgb());

            // 3. Semilla exterior dentro del cuerpo de la estrella (fuera del círculo central)
            floodSemillaExterna = new Point(
                (int)Clamp(floodSemillaInterna.X + (estrella[0].X - floodSemillaInterna.X) * 0.62f, 2, FloodCanvasWidth - 3),
                (int)Clamp(floodSemillaInterna.Y + (estrella[0].Y - floodSemillaInterna.Y) * 0.62f, 2, FloodCanvasHeight - 3));
            if (floodPixels[floodSemillaExterna.Y * FloodCanvasWidth + floodSemillaExterna.X] != fondoArgb)
            {
                floodSemillaExterna = new Point(
                    (int)Clamp(floodSemillaInterna.X + (estrella[0].X - floodSemillaInterna.X) * 0.74f, 2, FloodCanvasWidth - 3),
                    (int)Clamp(floodSemillaInterna.Y + (estrella[0].Y - floodSemillaInterna.Y) * 0.74f, 2, FloodCanvasHeight - 3));
            }

            // Cada ciclo recorre paradas vibrantes distintas de la paleta multicolor activa
            float pasoA = ((floodCicloColor * 0.19f) + energiaBajaSuavizada * 0.15f) % 1f;
            float pasoB = (pasoA + 0.44f) % 1f;
            floodCicloColor++;

            Color fillOuter = IsLightTheme
                ? LerpColor(ObtenerColorPaleta(pasoA), Color.White, 0.12f)
                : BlendWithDark(ObtenerColorPaleta(pasoA), 0.84f);
            Color fillInner = IsLightTheme
                ? ObtenerColorPaleta(pasoB)
                : BlendWithDark(ObtenerColorPaleta(pasoB), 0.94f);

            // 4. Iniciar ambas ondas progresivas de 4 vecinos (BFS)
            floodOndaInterna.Iniciar(floodPixels, FloodCanvasWidth, FloodCanvasHeight, floodSemillaInterna, fillInner);
            floodOndaExterna.Iniciar(floodPixels, FloodCanvasWidth, FloodCanvasHeight, floodSemillaExterna, fillOuter);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (mode == VisualizationMode.FloodFill && floodUltimoDestino.Contains(e.Location))
                Cursor = Cursors.Cross;
            else if (Cursor != Cursors.Default)
                Cursor = Cursors.Default;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (mode != VisualizationMode.FloodFill || e.Button != MouseButtons.Left) return;
            if (!floodInicializado || !floodUltimoDestino.Contains(e.Location)) return;
            if (floodUltimoDestino.Width <= 0 || floodUltimoDestino.Height <= 0) return;

            int bx = (int)Clamp((float)(e.X - floodUltimoDestino.Left) / floodUltimoDestino.Width * FloodCanvasWidth, 0, FloodCanvasWidth - 1);
            int by = (int)Clamp((float)(e.Y - floodUltimoDestino.Top) / floodUltimoDestino.Height * FloodCanvasHeight, 0, FloodCanvasHeight - 1);

            int clickedArgb = floodPixels[by * FloodCanvasWidth + bx];
            // No borrar las paredes de la figura si el clic cayó justo sobre el borde
            if (clickedArgb == CurrentFloodBorder.ToArgb()) return;

            Color[] candidatos =
            {
                ObtenerColorPaleta(0.00f),
                ObtenerColorPaleta(0.20f),
                ObtenerColorPaleta(0.42f),
                ObtenerColorPaleta(0.65f),
                ObtenerColorPaleta(0.84f),
                ObtenerColorPaleta(1.00f),
                CurrentFloodBackground
            };

            Color elegido = candidatos[floodIndiceColorManual % candidatos.Length];
            for (int intento = 0; intento < candidatos.Length; intento++)
            {
                Color opcion = candidatos[(floodIndiceColorManual + intento) % candidatos.Length];
                if (opcion.ToArgb() != clickedArgb)
                {
                    elegido = opcion;
                    floodIndiceColorManual = (floodIndiceColorManual + intento + 1) % candidatos.Length;
                    break;
                }
            }

            floodOndaInterna.Reiniciar();
            floodOndaExterna.Reiniciar();
            floodSemillaUsuario = new Point(bx, by);
            floodModoManual = true;
            floodPausaEntreCiclos = 0.0;
            floodOndaUsuario.Iniciar(floodPixels, FloodCanvasWidth, FloodCanvasHeight, floodSemillaUsuario, elegido);
            Invalidate();
        }

        private void DrawFloodFill(Graphics g, Rectangle plot, Color primary, Color secondary, Color accent)
        {
            if (!floodInicializado || floodUltimoTema != uiTheme || floodUltimaPaleta != theme)
                IniciarNuevoCicloFloodFill();

            Color frontierHighlight = IsLightTheme ? Color.FromArgb(24, 34, 54) : Color.White;
            Color frontierAccent = ObtenerColorPaleta(0.75f);

            // Copiamos el búfer puro y dibujamos encima el frente de onda luminoso para ver claramente la expansión 4-vecinos
            Array.Copy(floodPixels, floodDisplayPixels, floodPixels.Length);
            if (floodOndaUsuario.EstaActivo)
                floodOndaUsuario.PintarFrontera(floodDisplayPixels, frontierHighlight);
            if (floodOndaInterna.EstaActivo)
                floodOndaInterna.PintarFrontera(floodDisplayPixels, frontierHighlight);
            if (floodOndaExterna.EstaActivo)
                floodOndaExterna.PintarFrontera(floodDisplayPixels, frontierAccent);

            CopyPixelsToBitmap(floodBitmap, floodDisplayPixels);

            // Presentación centrada a escala limpia dentro del área de visualización
            float scale = Math.Min((plot.Width - 48f) / FloodCanvasWidth, (plot.Height - 40f) / FloodCanvasHeight);
            int destW = Math.Max(1, (int)(FloodCanvasWidth * scale));
            int destH = Math.Max(1, (int)(FloodCanvasHeight * scale));
            Rectangle destination = new Rectangle(
                plot.Left + (plot.Width - destW) / 2,
                plot.Top + (plot.Height - destH) / 2,
                destW,
                destH);
            floodUltimoDestino = destination;

            InterpolationMode previousInterp = g.InterpolationMode;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.DrawImage(floodBitmap, destination);
            g.InterpolationMode = previousInterp;

            // Marco cromático del lienzo Flood Fill y marcadores visuales de las semillas activas
            using (LinearGradientBrush frameBrush = CrearPincelPaletaHorizontal(destination.Left, destination.Right, destination.Top, 185, 0f))
            using (Pen borderPen = new Pen(frameBrush, 1.8f))
                g.DrawRectangle(borderPen, destination);

            if (floodModoManual)
            {
                DrawSeedMarker(g, destination, floodSemillaUsuario, frontierHighlight);
            }
            else
            {
                DrawSeedMarker(g, destination, floodSemillaInterna, frontierHighlight);
                DrawSeedMarker(g, destination, floodSemillaExterna, frontierAccent);
            }

            bool llenando = floodOndaUsuario.EstaActivo || floodOndaInterna.EstaActivo || floodOndaExterna.EstaActivo;
            int totalPixeles = floodModoManual
                ? floodOndaUsuario.PixelesRellenados
                : floodOndaInterna.PixelesRellenados + floodOndaExterna.PixelesRellenados;
            Point semillaInfo = floodModoManual ? floodSemillaUsuario : floodSemillaInterna;
            string estadoOnda = llenando ? "LLENANDO..." : "COMPLETO";

            DrawText(
                g,
                string.Format("Flood Fill 4 vecinos · {0} · Semilla ({1}, {2}) · {3:N0} píxeles · Haz clic para elegir tu semilla", estadoOnda, semillaInfo.X, semillaInfo.Y, totalPixeles),
                plot.Left,
                plot.Bottom + 8,
                FooterTextColor);
        }

        private void DrawSeedMarker(Graphics g, Rectangle destination, Point seedInBuffer, Color color)
        {
            float sx = destination.Left + (float)seedInBuffer.X / FloodCanvasWidth * destination.Width;
            float sy = destination.Top + (float)seedInBuffer.Y / FloodCanvasHeight * destination.Height;
            using (Pen pen = new Pen(Color.FromArgb(200, color), 1.3f))
            {
                g.DrawEllipse(pen, sx - 4, sy - 4, 8, 8);
                g.DrawLine(pen, sx - 7, sy, sx + 7, sy);
                g.DrawLine(pen, sx, sy - 7, sx, sy + 7);
            }
        }

        private void DrawHud(Graphics g, Rectangle bounds, Color primary, Color secondary, Color accent)
        {
            bool claro = IsLightTheme;
            // Título de modo y etiqueta de algoritmos activos (arriba a la izquierda)
            string modeName = GetModeTitle(mode).ToUpperInvariant();
            string badge = GetModeAlgorithmsBadge(mode);

            Color badgeTextCol = claro ? Color.FromArgb(220, 42, 56, 78) : Color.FromArgb(200, 210, 224, 240);
            Color rmsCol = claro ? Color.FromArgb(230, 26, 38, 58) : Color.FromArgb(215, 225, 238, 250);

            using (SolidBrush titleBrush = new SolidBrush(primary))
            using (SolidBrush badgeTextBrush = new SolidBrush(badgeTextCol))
            using (SolidBrush badgeBg = new SolidBrush(Color.FromArgb(claro ? 24 : 26, primary)))
            using (Pen badgeBorder = new Pen(Color.FromArgb(claro ? 95 : 80, primary), 1f))
            {
                g.DrawString(modeName, fontHudTitle, titleBrush, bounds.Left + 34, bounds.Top + 14);
                SizeF titleSize = g.MeasureString(modeName, fontHudTitle);

                float badgeX = bounds.Left + 44 + titleSize.Width;
                SizeF badgeSize = g.MeasureString(badge, fontHudBadge);
                if (badgeX + badgeSize.Width + 410 < bounds.Right)
                {
                    RectangleF badgeRect = new RectangleF(badgeX, bounds.Top + 13, badgeSize.Width + 14, 20);
                    g.FillRectangle(badgeBg, badgeRect);
                    g.DrawRectangle(badgeBorder, badgeRect.X, badgeRect.Y, badgeRect.Width, badgeRect.Height);
                    g.DrawString(badge, fontHudBadge, badgeTextBrush, badgeRect.X + 7, badgeRect.Y + 3);
                }
            }

            // Medidores compactos de energía (Graves / Medios / Agudos) + RMS (arriba a la derecha)
            int rightCursor = bounds.Right - 34;
            string rmsText = "RMS " + (amplitudSuavizada * 100f).ToString("0.0") + "%";
            using (SolidBrush rmsBrush = new SolidBrush(rmsCol))
            {
                SizeF rmsSize = g.MeasureString(rmsText, fontHudRms);
                rightCursor -= (int)Math.Ceiling(rmsSize.Width);
                g.DrawString(rmsText, fontHudRms, rmsBrush, rightCursor, bounds.Top + 15);
            }

            rightCursor -= 18;
            DrawMiniMeter(g, ref rightCursor, bounds.Top + 16, "AGUDOS", energiaAltaSuavizada, accent);
            DrawMiniMeter(g, ref rightCursor, bounds.Top + 16, "MEDIOS", energiaMediaSuavizada, secondary);
            DrawMiniMeter(g, ref rightCursor, bounds.Top + 16, "GRAVES", energiaBajaSuavizada, primary);
        }

        private void DrawMiniMeter(Graphics g, ref int rightX, int topY, string label, float value, Color color)
        {
            const int barW = 38;
            const int barH = 6;
            int barX = rightX - barW;
            bool claro = IsLightTheme;

            Color labelCol = claro ? Color.FromArgb(190, 74, 90, 114) : Color.FromArgb(145, 175, 192, 215);
            Color trackCol = claro ? Color.FromArgb(55, 115, 135, 165) : Color.FromArgb(35, 160, 185, 215);

            using (SolidBrush textBrush = new SolidBrush(labelCol))
            using (SolidBrush trackBrush = new SolidBrush(trackCol))
            using (SolidBrush fillBrush = new SolidBrush(color))
            {
                SizeF textSize = g.MeasureString(label, fontMiniMeter);
                float labelX = barX - textSize.Width - 4;
                g.DrawString(label, fontMiniMeter, textBrush, labelX, topY - 1);
                g.FillRectangle(trackBrush, barX, topY + 4, barW, barH);
                g.FillRectangle(fillBrush, barX, topY + 4, Math.Max(0f, Math.Min(1f, value)) * barW, barH);
                rightX = (int)labelX - 12;
            }
        }

        private void DrawAmbientGlow(Graphics g, Rectangle bounds, Color primary, Color secondary)
        {
            int radius = (int)(Math.Min(bounds.Width, bounds.Height) * (0.48 + energiaBajaSuavizada * 0.18));
            if (radius < 40) return;

            Color glowBase = LerpColor(primary, secondary, 0.35f + energiaMediaSuavizada * 0.45f);
            Color quantizedColor = Color.FromArgb(255, glowBase.R & ~3, glowBase.G & ~3, glowBase.B & ~3);
            int maxAlpha = IsLightTheme ? 26 : 48;
            int alpha = Math.Min(maxAlpha, (IsLightTheme ? 8 : 14) + (int)(energiaBajaSuavizada * (IsLightTheme ? 18 : 34))) & ~1;

            if (glowCacheBitmap == null || glowCacheColor != quantizedColor || glowCacheAlpha != alpha)
            {
                const int cacheSize = 96;
                if (glowCacheBitmap == null)
                    glowCacheBitmap = new Bitmap(cacheSize, cacheSize, PixelFormat.Format32bppPArgb);

                using (Graphics cg = Graphics.FromImage(glowCacheBitmap))
                using (GraphicsPath path = new GraphicsPath())
                {
                    cg.Clear(Color.Transparent);
                    path.AddEllipse(0, 0, cacheSize, cacheSize);
                    using (PathGradientBrush glow = new PathGradientBrush(path))
                    {
                        glow.CenterPoint = new PointF(cacheSize / 2f, cacheSize / 2f);
                        glow.CenterColor = Color.FromArgb(alpha, quantizedColor);
                        glow.SurroundColors = new[] { Color.FromArgb(0, CurrentBackground) };
                        cg.FillEllipse(glow, 0, 0, cacheSize, cacheSize);
                    }
                }
                glowCacheColor = quantizedColor;
                glowCacheAlpha = alpha;
            }

            float cx = bounds.Left + bounds.Width / 2f;
            float cy = bounds.Top + bounds.Height / 2f;
            InterpolationMode prevInterp = g.InterpolationMode;
            g.InterpolationMode = InterpolationMode.Bilinear;
            g.DrawImage(glowCacheBitmap, cx - radius, cy - radius, radius * 2, radius * 2);
            g.InterpolationMode = prevInterp;
        }

        private void DrawPlotFrame(Graphics g, Rectangle plot)
        {
            Color fillCol = IsLightTheme ? Color.FromArgb(228, 255, 255, 255) : Color.FromArgb(72, 14, 21, 36);
            Color borderCol = IsLightTheme ? SurfaceBorderLight : SurfaceBorderDark;
            using (SolidBrush panelFill = new SolidBrush(fillCol))
            using (Pen borderPen = new Pen(borderCol, 1f))
            {
                g.FillRectangle(panelFill, plot);
                g.DrawRectangle(borderPen, plot);
            }
        }

        private static void DrawGrid(Graphics g, Rectangle bounds, Color color)
        {
            SmoothingMode prevSmoothing = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.None;
            using (Pen pen = new Pen(color, 1f))
            {
                for (int x = 0; x < bounds.Width; x += 40) g.DrawLine(pen, x, 0, x, bounds.Height);
                for (int y = 0; y < bounds.Height; y += 40) g.DrawLine(pen, 0, y, bounds.Width, y);
            }
            g.SmoothingMode = prevSmoothing;
        }

        private void DrawHorizontalGuides(Graphics g, Rectangle area, int divisions)
        {
            Color guideCol = IsLightTheme ? Color.FromArgb(46, 108, 128, 160) : Color.FromArgb(42, 165, 185, 215);
            using (Pen pen = new Pen(guideCol, 1f))
            {
                for (int i = 0; i <= divisions; i++)
                {
                    int y = area.Top + i * area.Height / divisions;
                    g.DrawLine(pen, area.Left, y, area.Right, y);
                }
            }
        }

        private void DrawPerspectiveFloor(Graphics g, Rectangle plot, PointF center, RectangleF clip)
        {
            float horizonY = plot.Bottom - plot.Height * 0.24f;
            int alpha = IsLightTheme ? 58 : 38;
            using (LinearGradientBrush floorBrush = CrearPincelPaletaHorizontal(plot.Left, plot.Right, horizonY, alpha, 0f))
            using (Pen pen = new Pen(floorBrush, 1f))
            {
                for (int i = 0; i <= 4; i++)
                {
                    float t = i / 4f;
                    float y = horizonY + (plot.Bottom - 6 - horizonY) * (t * t);
                    g.DrawLine(pen, plot.Left + 8, y, plot.Right - 8, y);
                }
                for (int i = -4; i <= 4; i++)
                {
                    PointF a = new PointF(center.X + i * 28, horizonY);
                    PointF b = new PointF(center.X + i * (plot.Width * 0.14f), plot.Bottom - 6);
                    if (AlgoritmosGraficos.CohenSutherlandClip(clip, ref a, ref b))
                        g.DrawLine(pen, a, b);
                }
            }
        }

        private static void DrawDepthCuedEdge(Graphics g, RectangleF clip, PointF a, PointF b, double avgZ, double scale, Color baseColor, float baseWidth)
        {
            PointF start = a;
            PointF end = b;
            if (!AlgoritmosGraficos.CohenSutherlandClip(clip, ref start, ref end)) return;

            float depth = DepthFactor(avgZ, scale);
            int coreAlpha = (int)(85 + depth * 170);
            int glowAlpha = (int)(18 + depth * 45);
            float width = Math.Max(1.0f, baseWidth * (0.65f + depth * 0.65f));

            using (Pen glowPen = new Pen(Color.FromArgb(glowAlpha, baseColor), width * 3.1f))
            using (Pen corePen = new Pen(Color.FromArgb(coreAlpha, baseColor), width))
            {
                g.DrawLine(glowPen, start, end);
                g.DrawLine(corePen, start, end);
            }
        }

        private static float DepthFactor(double z, double scale)
        {
            double normalized = scale <= 1.0 ? 0.5 : 0.5 - z / (scale * 2.6);
            return (float)Math.Max(0.05, Math.Min(1.0, normalized));
        }

        private void EnsureRasterSurface(int width, int height)
        {
            if (rasterBitmap != null && rasterWidth == width && rasterHeight == height) return;
            if (rasterBitmap != null) rasterBitmap.Dispose();
            rasterWidth = Math.Max(1, width);
            rasterHeight = Math.Max(1, height);
            rasterBitmap = new Bitmap(rasterWidth, rasterHeight, PixelFormat.Format32bppArgb);
            rasterPixels = new int[rasterWidth * rasterHeight];
        }

        private void PlotPointsToBuffer(IList<Point> points, Color color, int size)
        {
            int argb = color.ToArgb();
            int w = rasterWidth;
            int h = rasterHeight;
            for (int i = 0; i < points.Count; i++)
            {
                Point p = points[i];
                for (int dy = 0; dy < size; dy++)
                {
                    int py = p.Y + dy;
                    if (py < 0 || py >= h) continue;
                    int row = py * w;
                    for (int dx = 0; dx < size; dx++)
                    {
                        int px = p.X + dx;
                        if (px >= 0 && px < w) rasterPixels[row + px] = argb;
                    }
                }
            }
        }

        private void DrawRasterPolygonMulticolorToBuffer(IList<PointF> vertices, RectangleF clip, float phaseOffset, int thickness)
        {
            if (vertices == null || vertices.Count < 2) return;
            for (int i = 0; i < vertices.Count; i++)
            {
                PointF a = vertices[i];
                PointF b = vertices[(i + 1) % vertices.Count];
                if (AlgoritmosGraficos.CohenSutherlandClip(clip, ref a, ref b))
                {
                    Color edgeColor = ObtenerColorPaleta(((float)i / vertices.Count + phaseOffset) % 1f);
                    PlotPointsToBuffer(AlgoritmosGraficos.BresenhamLine(Point.Round(a), Point.Round(b)), edgeColor, thickness);
                }
            }
        }

        private void FlushRasterSurface(Graphics g, Rectangle plot)
        {
            CopyPixelsToBitmap(rasterBitmap, rasterPixels);
            g.DrawImageUnscaled(rasterBitmap, plot.Left, plot.Top);
        }

        private static void RasterizeClosedPolygonToBuffer(int[] pixels, int width, int height, IList<PointF> vertices, Color color)
        {
            int argb = color.ToArgb();
            for (int i = 0; i < vertices.Count; i++)
            {
                Point a = Point.Round(vertices[i]);
                Point b = Point.Round(vertices[(i + 1) % vertices.Count]);
                List<Point> line = AlgoritmosGraficos.BresenhamLine(a, b);
                for (int k = 0; k < line.Count; k++)
                    SetPixelSafe(pixels, width, height, line[k].X, line[k].Y, argb);
            }
        }

        private static void SetPixelSafe(int[] pixels, int width, int height, int x, int y, int argb)
        {
            if (x >= 0 && y >= 0 && x < width && y < height)
                pixels[y * width + x] = argb;
        }

        private static void CopyPixelsToBitmap(Bitmap bitmap, int[] pixels)
        {
            Rectangle rect = new Rectangle(0, 0, bitmap.Width, bitmap.Height);
            BitmapData data = bitmap.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            try
            {
                Marshal.Copy(pixels, 0, data.Scan0, pixels.Length);
            }
            finally
            {
                bitmap.UnlockBits(data);
            }
        }

        private float ObtenerEnergiaBanda(float frecuenciaMinima, float frecuenciaMaxima)
        {
            float[] espectro = frame.Spectrum;
            if (espectro.Length == 0 || frame.SampleRate <= 0) return 0f;

            double frecuenciaNyquist = frame.SampleRate / 2.0;
            int inicio = Math.Max(0, Math.Min(espectro.Length - 1, (int)(frecuenciaMinima / frecuenciaNyquist * espectro.Length)));
            int fin = Math.Max(inicio + 1, Math.Min(espectro.Length, (int)(frecuenciaMaxima / frecuenciaNyquist * espectro.Length)));
            float energia = 0f;
            for (int i = inicio; i < fin; i++) energia = Math.Max(energia, espectro[i]);
            return energia;
        }

        private static float SuavizarAsimetrico(float actual, float objetivo, float ataque, float caida, double dt)
        {
            float factorBase = objetivo > actual ? ataque : caida;
            // Independiente de FPS: calibrado para comportarse igual a 30, 60, 100 o 144 Hz
            float factor = 1f - (float)Math.Pow(1.0 - factorBase, dt * 60.0);
            return actual + (objetivo - actual) * factor;
        }

        private static float Clamp(float value, float min, float max)
        {
            return value < min ? min : (value > max ? max : value);
        }

        private static Color LerpColor(Color a, Color b, float t)
        {
            float clamped = Clamp(t, 0f, 1f);
            return Color.FromArgb(
                (int)(a.A + (b.A - a.A) * clamped),
                (int)(a.R + (b.R - a.R) * clamped),
                (int)(a.G + (b.G - a.G) * clamped),
                (int)(a.B + (b.B - a.B) * clamped));
        }

        private static Color BlendWithDark(Color color, float brightness)
        {
            float b = Clamp(brightness, 0f, 1f);
            return Color.FromArgb(255, (int)(color.R * b), (int)(color.G * b), (int)(color.B * b));
        }

        private bool IsLightTheme { get { return uiTheme == AppTheme.Light; } }
        private Color CurrentBackground { get { return IsLightTheme ? BackgroundLight : BackgroundDark; } }
        private Color CurrentFloodBackground { get { return IsLightTheme ? FloodBgLight : FloodBgDark; } }
        private Color CurrentFloodBorder { get { return IsLightTheme ? FloodBorderLight : FloodBorderDark; } }
        private Color FooterTextColor { get { return IsLightTheme ? Color.FromArgb(195, 72, 88, 114) : Color.FromArgb(165, 180, 198, 220); } }

        private Color PrimaryColor { get { return ObtenerColorPaleta(0.08f); } }
        private Color SecondaryColor { get { return ObtenerColorPaleta(0.42f); } }
        private Color AccentColor { get { return ObtenerColorPaleta(0.72f); } }

        private void DrawText(Graphics g, string text, float x, float y, Color color)
        {
            using (SolidBrush brush = new SolidBrush(color))
                g.DrawString(text, fontFooter, brush, x, y);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (rasterBitmap != null) rasterBitmap.Dispose();
                if (glowCacheBitmap != null) glowCacheBitmap.Dispose();
                floodBitmap.Dispose();
                fontHudTitle.Dispose();
                fontHudBadge.Dispose();
                fontHudRms.Dispose();
                fontMiniMeter.Dispose();
                fontFooter.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
