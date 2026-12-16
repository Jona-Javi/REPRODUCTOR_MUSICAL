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
        private const int FloodCanvasWidth = 420;
        private const int FloodCanvasHeight = 260;

        private static readonly Color Background = Color.FromArgb(10, 15, 27);
        private static readonly Color SurfaceBorder = Color.FromArgb(32, 46, 70);
        private static readonly Color FloodBgColor = Color.FromArgb(255, 13, 20, 35);
        private static readonly Color FloodBorderColor = Color.FromArgb(255, 225, 236, 248);

        private readonly Stopwatch relojAnimacion = Stopwatch.StartNew();
        private double ultimoInstanteSegundos;

        private AudioFrame frame = AudioFrame.Empty;
        private VisualizationMode mode;
        private ColorTheme theme;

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
        private VisualizationMode modoAnterior = (VisualizationMode)(-1);

        public VisualizadorGrafico()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            BackColor = Background;
            floodBitmap = new Bitmap(FloodCanvasWidth, FloodCanvasHeight, PixelFormat.Format32bppArgb);
            floodPixels = new int[FloodCanvasWidth * FloodCanvasHeight];
            floodDisplayPixels = new int[FloodCanvasWidth * FloodCanvasHeight];
            ultimoInstanteSegundos = relojAnimacion.Elapsed.TotalSeconds;
        }

        public void UpdateFrame(AudioFrame newFrame, VisualizationMode newMode, ColorTheme newTheme)
        {
            double ahora = relojAnimacion.Elapsed.TotalSeconds;
            double dt = Math.Max(0.004, Math.Min(0.05, ahora - ultimoInstanteSegundos));
            ultimoInstanteSegundos = ahora;

            frame = newFrame ?? AudioFrame.Empty;
            mode = newMode;
            theme = newTheme;

            bool reproduciendo = frame.IsPlaying;
            float objetivoReproduccion = reproduciendo ? 1f : 0f;
            nivelReproduccion += (objetivoReproduccion - nivelReproduccion) * (reproduciendo ? 0.35f : 0.14f);

            float bajaObjetivo = reproduciendo ? ObtenerEnergiaBanda(35, 250) : 0f;
            float mediaObjetivo = reproduciendo ? ObtenerEnergiaBanda(250, 4000) : 0f;
            float altaObjetivo = reproduciendo ? ObtenerEnergiaBanda(4000, 16000) : 0f;
            float rmsObjetivo = reproduciendo ? Math.Min(1f, frame.Amplitude * 2.2f) : 0f;

            energiaBajaSuavizada = SuavizarAsimetrico(energiaBajaSuavizada, bajaObjetivo, 0.45f, 0.16f);
            energiaMediaSuavizada = SuavizarAsimetrico(energiaMediaSuavizada, mediaObjetivo, 0.42f, 0.16f);
            energiaAltaSuavizada = SuavizarAsimetrico(energiaAltaSuavizada, altaObjetivo, 0.48f, 0.18f);
            amplitudSuavizada = SuavizarAsimetrico(amplitudSuavizada, rmsObjetivo, 0.40f, 0.16f);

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
                    energiaBarrasSuavizada[i] = SuavizarAsimetrico(energiaBarrasSuavizada[i], energia, 0.52f, 0.18f);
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
                    energiaCurvaSuavizada[i] = SuavizarAsimetrico(energiaCurvaSuavizada[i], energia, 0.40f, 0.16f);
                }
            }

            // Integración suave de fases y ángulos proporcional a la señal activa y al volumen
            // (si el volumen está en 0% o hay silencio total, las figuras se detienen suavemente)
            double nivelSenal = Math.Min(1.0, amplitudSuavizada * 3.5 + (energiaBajaSuavizada + energiaMediaSuavizada + energiaAltaSuavizada) * 0.7);
            double factorActividad = reproduciendo ? nivelSenal : 0.0;
            faseAnimacion += dt * (0.9 + energiaBajaSuavizada * 2.2) * factorActividad;
            anguloGeometria += dt * (18.0 + energiaMediaSuavizada * 75.0 + energiaAltaSuavizada * 110.0) * factorActividad;
            anguloRecorte += dt * (22.0 + energiaMediaSuavizada * 68.0 + energiaBajaSuavizada * 55.0) * factorActividad;
            anguloFloodFill += dt * (16.0 + energiaMediaSuavizada * 65.0 + energiaAltaSuavizada * 50.0) * factorActividad;

            double velocidad3D = (0.45 + energiaAltaSuavizada * 1.9 + energiaMediaSuavizada * 0.9) * factorActividad;
            angulo3DX += dt * velocidad3D * 0.72;
            angulo3DY += dt * velocidad3D * 1.05;
            angulo3DZ += dt * velocidad3D * 0.38;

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
                case VisualizationMode.Waveform: return "Osciloscopio temporal estabilizado con ventana circular y envolvente RMS";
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
                case VisualizationMode.Waveform: return "DOMINIO TEMPORAL · RMS · TRIGGER";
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
            g.Clear(Background);

            if (ClientSize.Width < 120 || ClientSize.Height < 120) return;

            Color primary = PrimaryColor;
            Color secondary = SecondaryColor;
            Color accent = AccentColor;
            Rectangle bounds = ClientRectangle;

            g.SetClip(bounds);
            DrawAmbientGlow(g, bounds, primary, secondary);
            DrawGrid(g, bounds, Color.FromArgb(16, 120, 160, 200));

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

            using (LinearGradientBrush barBrush = new LinearGradientBrush(
                new PointF(graphArea.Left, baselineY),
                new PointF(graphArea.Left, graphArea.Top),
                primary,
                accent))
            {
                ColorBlend blend = new ColorBlend(3)
                {
                    Colors = new[] { primary, secondary, accent },
                    Positions = new[] { 0f, 0.58f, 1f }
                };
                barBrush.InterpolationColors = blend;

                using (Pen outlinePen = new Pen(Color.FromArgb(65, Color.White), 1f))
                using (SolidBrush peakBrush = new SolidBrush(Color.FromArgb(230, Color.White)))
                {
                    for (int i = 0; i < BandCount; i++)
                    {
                        float valor = Math.Max(0f, Math.Min(1f, energiaBarrasSuavizada[i]));
                        float barHeight = Math.Min(maxBarHeight, Math.Max(3f, valor * maxBarHeight));
                        float x = graphArea.Left + i * (width + gap);
                        float y = baselineY - barHeight;

                        // Barra principal acotada dentro del área de trazado
                        g.FillRectangle(barBrush, x, y, width, barHeight);
                        if (valor > 0.06f)
                            g.DrawRectangle(outlinePen, x, y, width, barHeight);

                        // Reflejo sutil bajo la línea base
                        float reflectionHeight = Math.Min(18f, barHeight * 0.22f);
                        if (reflectionHeight > 1.5f)
                        {
                            Color reflectColor = LerpColor(primary, secondary, (float)i / (BandCount - 1));
                            using (SolidBrush reflectBrush = new SolidBrush(Color.FromArgb(34, reflectColor)))
                                g.FillRectangle(reflectBrush, x, baselineY + 2, width, reflectionHeight);
                        }

                        // Tope de pico flotante
                        float pico = Math.Max(0f, Math.Min(1f, picosBarras[i]));
                        if (pico > 0.02f)
                        {
                            float peakY = baselineY - Math.Min(maxBarHeight, pico * maxBarHeight) - 3f;
                            g.FillRectangle(peakBrush, x, Math.Max(graphArea.Top, peakY), width, 2.2f);
                        }
                    }
                }
            }

            using (Pen basePen = new Pen(Color.FromArgb(95, primary), 1.2f))
                g.DrawLine(basePen, graphArea.Left, baselineY, graphArea.Right, baselineY);

            // Etiquetas de frecuencia logarítmicas
            string[] etiquetas = { "35 Hz", "120 Hz", "400 Hz", "1.5 kHz", "5 kHz", "16 kHz" };
            for (int i = 0; i < etiquetas.Length; i++)
            {
                float frac = (float)i / (etiquetas.Length - 1);
                float tx = graphArea.Left + frac * (graphArea.Width - 42);
                DrawText(g, etiquetas[i], tx, plot.Bottom + 8, Color.FromArgb(165, 180, 198, 220));
            }
        }

        private void DrawWaveform(Graphics g, Rectangle plot, Color primary, Color secondary, Color accent)
        {
            Rectangle area = Rectangle.Inflate(plot, -10, -14);
            DrawHorizontalGuides(g, area, 4);

            float centerY = area.Top + area.Height / 2f;
            float maxAmp = area.Height * 0.43f;

            // Envolvente RMS visual (líneas punteadas +RMS y -RMS)
            float rmsOffset = Math.Min(maxAmp, amplitudSuavizada * maxAmp * 0.9f);
            if (rmsOffset > 2f)
            {
                using (Pen rmsPen = new Pen(Color.FromArgb(85, secondary), 1f) { DashStyle = DashStyle.Dot })
                {
                    g.DrawLine(rmsPen, area.Left, centerY - rmsOffset, area.Right, centerY - rmsOffset);
                    g.DrawLine(rmsPen, area.Left, centerY + rmsOffset, area.Right, centerY + rmsOffset);
                }
            }

            using (Pen centerPen = new Pen(Color.FromArgb(70, Color.White), 1f))
                g.DrawLine(centerPen, area.Left, centerY, area.Right, centerY);

            float[] samples = frame.Waveform;
            int pointCount = Math.Min(512, samples.Length);
            if (pointCount < 4)
            {
                DrawText(g, "Esperando señal de audio...", area.Left + 4, plot.Bottom + 8, Color.FromArgb(160, 180, 198, 220));
                return;
            }

            // Estabilización por cruce por cero ascendente (trigger de osciloscopio)
            int triggerIndex = 0;
            int searchLimit = Math.Min(samples.Length - pointCount, samples.Length / 3);
            for (int i = 1; i < searchLimit; i++)
            {
                if (samples[i - 1] <= 0f && samples[i] > 0f)
                {
                    triggerIndex = i;
                    break;
                }
            }

            PointF[] wavePoints = new PointF[pointCount];
            for (int i = 0; i < pointCount; i++)
            {
                float x = area.Left + (float)i / (pointCount - 1) * area.Width;
                float sample = samples[triggerIndex + i] * nivelReproduccion;
                float y = Clamp(centerY - sample * maxAmp, area.Top + 2, area.Bottom - 2);
                wavePoints[i] = new PointF(x, y);
            }

            // Relleno translúcido entre la onda y la línea central
            using (GraphicsPath areaPath = new GraphicsPath())
            {
                areaPath.AddLine(wavePoints[0].X, centerY, wavePoints[0].X, wavePoints[0].Y);
                areaPath.AddLines(wavePoints);
                areaPath.AddLine(wavePoints[pointCount - 1].X, wavePoints[pointCount - 1].Y, wavePoints[pointCount - 1].X, centerY);
                areaPath.CloseFigure();

                using (LinearGradientBrush fillBrush = new LinearGradientBrush(
                    new PointF(area.Left, area.Top),
                    new PointF(area.Left, area.Bottom),
                    Color.FromArgb(55, primary),
                    Color.FromArgb(55, secondary)))
                {
                    g.FillPath(fillBrush, areaPath);
                }
            }

            Color waveColor = LerpColor(primary, accent, Math.Min(1f, amplitudSuavizada * 1.15f));
            using (Pen outerGlow = new Pen(Color.FromArgb(42, waveColor), 9f) { LineJoin = LineJoin.Round })
            using (Pen midGlow = new Pen(Color.FromArgb(95, waveColor), 4.5f) { LineJoin = LineJoin.Round })
            using (Pen corePen = new Pen(waveColor, 2f) { LineJoin = LineJoin.Round })
            {
                g.DrawLines(outerGlow, wavePoints);
                g.DrawLines(midGlow, wavePoints);
                g.DrawLines(corePen, wavePoints);
            }

            DrawText(g, "Osciloscopio en tiempo real · 1.024 muestras · cruce por cero", plot.Left, plot.Bottom + 8, Color.FromArgb(165, 180, 198, 220));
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

            // Color dinámico reactivo a la intensidad del audio
            Color colorNucleo = LerpColor(primary, accent, Math.Min(1f, bajos * 1.25f));
            Color colorElipse = LerpColor(secondary, primary, Math.Min(1f, medios * 1.1f));
            Color colorPoligono = LerpColor(secondary, accent, Math.Min(1f, agudos * 1.3f));

            // 1. Circunferencias por algoritmo de Punto Medio
            int radioBase = Math.Max(18, (int)(dimensionBase * 0.14 + bajos * dimensionBase * 0.14));
            int radioExterior = Math.Min(dimensionBase / 2 - 12, radioBase + 16 + (int)(amplitudSuavizada * 26));
            PlotPointsToBuffer(AlgoritmosGraficos.MidpointCircle(center, radioBase), colorNucleo, 2);
            PlotPointsToBuffer(AlgoritmosGraficos.MidpointCircle(center, radioExterior), Color.FromArgb(170, colorElipse), 1);

            // 2. Elipses por algoritmo de Punto Medio (horizontal y vertical reactivas a medios/agudos)
            int rx1 = Math.Min(w / 2 - 10, radioBase + 28 + (int)(medios * dimensionBase * 0.18));
            int ry1 = Math.Max(12, radioBase / 2 + (int)(bajos * dimensionBase * 0.10));
            PlotPointsToBuffer(AlgoritmosGraficos.MidpointEllipse(center, rx1, ry1), colorElipse, 2);

            int rx2 = Math.Max(12, radioBase / 2 + (int)(agudos * dimensionBase * 0.12));
            int ry2 = Math.Min(h / 2 - 10, radioBase + 22 + (int)(medios * dimensionBase * 0.15));
            PlotPointsToBuffer(AlgoritmosGraficos.MidpointEllipse(center, rx2, ry2), Color.FromArgb(165, primary), 1);

            // 3. 48 rayos radiales alternando DDA y Bresenham con recorte Cohen–Sutherland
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

                    Color colorRayo = LerpColor(primary, accent, energia);
                    Color rayoConAlpha = Color.FromArgb(100 + (int)(155 * energia), colorRayo);
                    PlotPointsToBuffer(puntos, rayoConAlpha, energia > 0.22f ? 2 : 1);
                }
            }

            // 4. Polígonos con Transformaciones 2D completas: ESCALA + TRASLACIÓN + ROTACIÓN + COLOR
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
            DrawRasterPolygonToBuffer(hexagono, localClip, colorPoligono, 2);

            // Polígono interno contrarrotando con traslación opuesta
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
            DrawRasterPolygonToBuffer(rombo, localClip, colorNucleo, 2);

            FlushRasterSurface(g, plot);
            DrawText(g, "DDA (pares) · Bresenham (impares y polígonos) · Punto Medio · Transform2D (posición, escala, giro y color)", plot.Left, plot.Bottom + 8, Color.FromArgb(165, 180, 198, 220));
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
            using (Pen guide = new Pen(Color.FromArgb(58, 190, 210, 235), 1f) { DashStyle = DashStyle.Dash })
                g.DrawLines(guide, control);

            // Curva armónica secundaria
            if (curveEco.Count > 1)
            {
                using (Pen ecoGlow = new Pen(Color.FromArgb(40, secondary), 6f) { LineJoin = LineJoin.Round })
                using (Pen ecoPen = new Pen(Color.FromArgb(145, secondary), 1.8f) { LineJoin = LineJoin.Round })
                {
                    PointF[] ecoArray = curveEco.ToArray();
                    g.DrawLines(ecoGlow, ecoArray);
                    g.DrawLines(ecoPen, ecoArray);
                }
            }

            // Curva principal con brillo neón y relleno suave hacia el eje central
            if (curve.Count > 1)
            {
                PointF[] curveArray = curve.ToArray();
                Color curveColor = LerpColor(primary, accent, Math.Min(1f, energiaMediaSuavizada * 1.1f));

                using (GraphicsPath ribbon = new GraphicsPath())
                {
                    ribbon.AddLine(curveArray[0].X, centerY, curveArray[0].X, curveArray[0].Y);
                    ribbon.AddLines(curveArray);
                    ribbon.AddLine(curveArray[curveArray.Length - 1].X, curveArray[curveArray.Length - 1].Y, curveArray[curveArray.Length - 1].X, centerY);
                    ribbon.CloseFigure();

                    using (SolidBrush ribbonBrush = new SolidBrush(Color.FromArgb(26, curveColor)))
                        g.FillPath(ribbonBrush, ribbon);
                }

                using (Pen glowOuter = new Pen(Color.FromArgb(38, curveColor), 10f) { LineJoin = LineJoin.Round })
                using (Pen glowInner = new Pen(Color.FromArgb(100, curveColor), 4.5f) { LineJoin = LineJoin.Round })
                using (Pen corePen = new Pen(curveColor, 2.4f) { LineJoin = LineJoin.Round })
                {
                    g.DrawLines(glowOuter, curveArray);
                    g.DrawLines(glowInner, curveArray);
                    g.DrawLines(corePen, curveArray);
                }
            }

            // Nodos de control reactivos a su banda de frecuencia
            for (int i = 0; i < control.Length; i++)
            {
                float r = 3.5f + energiaCurvaSuavizada[i] * 5.5f;
                Color nodeColor = LerpColor(primary, accent, energiaCurvaSuavizada[i]);
                using (SolidBrush halo = new SolidBrush(Color.FromArgb(65, nodeColor)))
                using (SolidBrush core = new SolidBrush(Color.White))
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
                Color.FromArgb(165, 180, 198, 220));
        }

        private void DrawClipping(Graphics g, Rectangle plot, Color primary, Color secondary, Color accent)
        {
            // Ventana de recorte dinámica que pulsa sutilmente con los graves
            float pulso = energiaBajaSuavizada * 14f;
            RectangleF window = new RectangleF(
                plot.Left + plot.Width * 0.24f - pulso * 0.5f,
                plot.Top + plot.Height * 0.21f - pulso * 0.35f,
                plot.Width * 0.52f + pulso,
                plot.Height * 0.58f + pulso * 0.7f);

            // Relleno sutil del viewport de recorte
            using (SolidBrush viewportFill = new SolidBrush(Color.FromArgb(24, primary)))
                g.FillRectangle(viewportFill, window);

            using (Pen borderGlow = new Pen(Color.FromArgb(55, primary), 4f))
            using (Pen border = new Pen(Color.FromArgb(200, primary), 1.6f) { DashStyle = DashStyle.Dash })
            {
                g.DrawRectangle(borderGlow, window.X, window.Y, window.Width, window.Height);
                g.DrawRectangle(border, window.X, window.Y, window.Width, window.Height);
            }

            DrawText(g, "VENTANA DE RECORTE", window.Left + 8, window.Top + 6, Color.FromArgb(190, primary));

            PointF center = new PointF(plot.Left + plot.Width / 2f, plot.Top + plot.Height / 2f);
            float alcance = Math.Max(plot.Width, plot.Height) * 0.46f;

            // 1. Cohen–Sutherland: 8 segmentos dinámicos que giran y cruzan la ventana de recorte
            Color lineColor = LerpColor(primary, accent, Math.Min(1f, energiaAltaSuavizada * 1.25f));
            using (Pen beforePen = new Pen(Color.FromArgb(42, 195, 215, 240), 1f) { DashStyle = DashStyle.Dot })
            using (Pen afterGlow = new Pen(Color.FromArgb(55, lineColor), 6f))
            using (Pen afterPen = new Pen(lineColor, 2.2f))
            using (SolidBrush intersectBrush = new SolidBrush(Color.White))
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
                        g.DrawLine(afterGlow, clippedStart, clippedEnd);
                        g.DrawLine(afterPen, clippedStart, clippedEnd);
                        g.FillEllipse(intersectBrush, clippedStart.X - 3, clippedStart.Y - 3, 6, 6);
                        g.FillEllipse(intersectBrush, clippedEnd.X - 3, clippedEnd.Y - 3, 6, 6);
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
            using (Pen ghostPoly = new Pen(Color.FromArgb(52, secondary), 1.2f) { DashStyle = DashStyle.Dash })
                g.DrawPolygon(ghostPoly, poligonoOriginal);

            // Polígono recortado en vivo con Sutherland–Hodgman
            List<PointF> clipped = AlgoritmosGraficos.SutherlandHodgmanClip(poligonoOriginal, window);
            if (clipped.Count > 2)
            {
                PointF[] clippedArray = clipped.ToArray();
                Color polyColor = LerpColor(secondary, accent, Math.Min(1f, energiaMediaSuavizada * 1.2f));
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(62, polyColor)))
                using (Pen outlineGlow = new Pen(Color.FromArgb(65, polyColor), 5f))
                using (Pen outline = new Pen(polyColor, 2.2f))
                using (SolidBrush vertexBrush = new SolidBrush(Color.White))
                {
                    g.FillPolygon(fill, clippedArray);
                    g.DrawPolygon(outlineGlow, clippedArray);
                    g.DrawPolygon(outline, clippedArray);
                    foreach (PointF vertex in clippedArray)
                        g.FillEllipse(vertexBrush, vertex.X - 2.5f, vertex.Y - 2.5f, 5, 5);
                }
            }

            DrawText(g, "Cohen–Sutherland (líneas) · Sutherland–Hodgman (polígono) · sincronizado con audio", plot.Left, plot.Bottom + 8, Color.FromArgb(165, 180, 198, 220));
        }

        private void DrawWireframe(Graphics g, Rectangle plot, Color primary, Color secondary, Color accent)
        {
            PointF center = new PointF(plot.Left + plot.Width / 2f, plot.Top + plot.Height / 2f);
            RectangleF clip = new RectangleF(plot.Left + 4, plot.Top + 4, plot.Width - 8, plot.Height - 8);

            // Plano de perspectiva sutil en la base para reforzar la sensación de profundidad 3D
            DrawPerspectiveFloor(g, plot, center, clip, Color.FromArgb(28, primary));

            double escalaBase = Math.Min(plot.Width, plot.Height) * 0.21;
            double escalaCubo = escalaBase * (0.90 + energiaBajaSuavizada * 0.58);
            double tx = Math.Sin(faseAnimacion * 1.1) * (12.0 + energiaMediaSuavizada * 28.0);
            double ty = Math.Cos(faseAnimacion * 1.6) * (8.0 + energiaBajaSuavizada * 22.0);
            double tz = Math.Sin(faseAnimacion * 0.9) * 24.0;

            double focal = Math.Min(plot.Width, plot.Height) * 0.72;
            double cameraDistance = Math.Max(340.0, escalaBase * 4.4);

            // 1. Cubo exterior 3D (8 vértices, 12 aristas)
            Vector3D[] cubeVertices = new Vector3D[8];
            PointF[] cubeProjected = new PointF[8];
            for (int i = 0; i < 8; i++)
            {
                Vector3D source = new Vector3D((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1);
                cubeVertices[i] = AlgoritmosGraficos.Transform3D(source, angulo3DX, angulo3DY, angulo3DZ, escalaCubo, tx, ty, tz);
                cubeProjected[i] = AlgoritmosGraficos.PerspectiveProject(cubeVertices[i], center, focal, cameraDistance);
            }

            Color cubeColor = LerpColor(primary, accent, Math.Min(1f, energiaBajaSuavizada * 1.15f));
            for (int i = 0; i < 8; i++)
            {
                for (int bit = 0; bit < 3; bit++)
                {
                    if ((i & (1 << bit)) != 0) continue;
                    int j = i | (1 << bit);
                    DrawDepthCuedEdge(g, clip, cubeProjected[i], cubeProjected[j], (cubeVertices[i].Z + cubeVertices[j].Z) * 0.5, escalaCubo, cubeColor, 2.4f);
                }
            }

            // Vértices luminosos del cubo
            for (int i = 0; i < 8; i++)
            {
                PointF p = cubeProjected[i];
                if (!clip.Contains(p)) continue;
                float depthFactor = DepthFactor(cubeVertices[i].Z, escalaCubo);
                float r = 2.5f + depthFactor * 3.0f;
                using (SolidBrush glow = new SolidBrush(Color.FromArgb((int)(90 * depthFactor), cubeColor)))
                using (SolidBrush dot = new SolidBrush(Color.FromArgb((int)(140 + 115 * depthFactor), Color.White)))
                {
                    g.FillEllipse(glow, p.X - r * 2f, p.Y - r * 2f, r * 4f, r * 4f);
                    g.FillEllipse(dot, p.X - r, p.Y - r, r * 2f, r * 2f);
                }
            }

            // 2. Octaedro interior contrarrotando (6 vértices, 12 aristas)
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
            Color octaColor = LerpColor(secondary, accent, Math.Min(1f, energiaAltaSuavizada * 1.25f));
            for (int e = 0; e < octaEdges.GetLength(0); e++)
            {
                int a = octaEdges[e, 0];
                int b = octaEdges[e, 1];
                DrawDepthCuedEdge(g, clip, octaProjected[a], octaProjected[b], (octaVertices[a].Z + octaVertices[b].Z) * 0.5, escalaOctaedro, octaColor, 1.8f);
            }

            DrawText(g, "Transformaciones 3D (rotación, escala y traslación) · proyección en perspectiva · Cohen–Sutherland", plot.Left, plot.Bottom + 8, Color.FromArgb(165, 180, 198, 220));
        }

        private void ActualizarFloodFillProgresivo(double dt, bool reproduciendo, double nivelSenal)
        {
            if (!floodInicializado || modoAnterior != VisualizationMode.FloodFill || floodUltimaPaleta != theme)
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
            floodOndaUsuario.Reiniciar();

            int fondoArgb = FloodBgColor.ToArgb();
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
            RasterizeClosedPolygonToBuffer(floodPixels, FloodCanvasWidth, FloodCanvasHeight, estrella, FloodBorderColor);

            // 2. Contorno del círculo interior rasterizado con Punto Medio
            int radioInterno = Math.Max(18, (int)(24 + energiaMediaSuavizada * 16));
            foreach (Point pt in AlgoritmosGraficos.MidpointCircle(floodSemillaInterna, radioInterno))
                SetPixelSafe(floodPixels, FloodCanvasWidth, FloodCanvasHeight, pt.X, pt.Y, FloodBorderColor.ToArgb());

            // 3. Semilla exterior dentro del cuerpo de la estrella (fuera del círculo central)
            floodSemillaExterna = new Point(
                (int)Clamp((float)((floodSemillaInterna.X + estrella[0].X) * 0.55f), 2, FloodCanvasWidth - 3),
                (int)Clamp((float)((floodSemillaInterna.Y + estrella[0].Y) * 0.55f), 2, FloodCanvasHeight - 3));
            if (floodPixels[floodSemillaExterna.Y * FloodCanvasWidth + floodSemillaExterna.X] != fondoArgb)
            {
                floodSemillaExterna = new Point(
                    (int)Clamp(floodSemillaInterna.X + (int)((estrella[0].X - floodSemillaInterna.X) * 0.72f), 2, FloodCanvasWidth - 3),
                    (int)Clamp(floodSemillaInterna.Y + (int)((estrella[0].Y - floodSemillaInterna.Y) * 0.72f), 2, FloodCanvasHeight - 3));
            }

            Color fillOuter = BlendWithDark(LerpColor(PrimaryColor, SecondaryColor, Math.Min(1f, energiaBajaSuavizada * 1.15f)), 0.78f);
            Color fillInner = BlendWithDark(LerpColor(SecondaryColor, AccentColor, Math.Min(1f, energiaAltaSuavizada * 1.2f)), 0.94f);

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
            // No borrar las paredes blancas de la figura si el clic cayó justo sobre el borde
            if (clickedArgb == FloodBorderColor.ToArgb()) return;

            Color[] candidatos =
            {
                BlendWithDark(PrimaryColor, 0.85f),
                BlendWithDark(SecondaryColor, 0.90f),
                BlendWithDark(AccentColor, 0.88f),
                FloodBgColor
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
            if (!floodInicializado)
                IniciarNuevoCicloFloodFill();

            // Copiamos el búfer puro y dibujamos encima el frente de onda luminoso para ver claramente la expansión 4-vecinos
            Array.Copy(floodPixels, floodDisplayPixels, floodPixels.Length);
            if (floodOndaUsuario.EstaActivo)
                floodOndaUsuario.PintarFrontera(floodDisplayPixels, Color.White);
            if (floodOndaInterna.EstaActivo)
                floodOndaInterna.PintarFrontera(floodDisplayPixels, Color.White);
            if (floodOndaExterna.EstaActivo)
                floodOndaExterna.PintarFrontera(floodDisplayPixels, accent);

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

            // Marco del lienzo Flood Fill y marcadores visuales de las semillas activas
            using (Pen borderPen = new Pen(Color.FromArgb(130, primary), 1.4f))
                g.DrawRectangle(borderPen, destination);

            if (floodModoManual)
            {
                DrawSeedMarker(g, destination, floodSemillaUsuario, Color.White);
            }
            else
            {
                DrawSeedMarker(g, destination, floodSemillaInterna, Color.White);
                DrawSeedMarker(g, destination, floodSemillaExterna, accent);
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
                Color.FromArgb(175, 192, 212, 232));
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
            // Título de modo y etiqueta de algoritmos activos (arriba a la izquierda)
            string modeName = GetModeTitle(mode).ToUpperInvariant();
            string badge = GetModeAlgorithmsBadge(mode);

            using (Font titleFont = new Font("Segoe UI", 9.5f, FontStyle.Bold))
            using (Font badgeFont = new Font("Segoe UI", 7.5f, FontStyle.Bold))
            using (SolidBrush titleBrush = new SolidBrush(primary))
            using (SolidBrush badgeTextBrush = new SolidBrush(Color.FromArgb(200, 210, 224, 240)))
            using (SolidBrush badgeBg = new SolidBrush(Color.FromArgb(26, primary)))
            using (Pen badgeBorder = new Pen(Color.FromArgb(80, primary), 1f))
            {
                g.DrawString(modeName, titleFont, titleBrush, bounds.Left + 34, bounds.Top + 14);
                SizeF titleSize = g.MeasureString(modeName, titleFont);

                float badgeX = bounds.Left + 44 + titleSize.Width;
                SizeF badgeSize = g.MeasureString(badge, badgeFont);
                if (badgeX + badgeSize.Width + 240 < bounds.Right)
                {
                    RectangleF badgeRect = new RectangleF(badgeX, bounds.Top + 13, badgeSize.Width + 14, 20);
                    g.FillRectangle(badgeBg, badgeRect);
                    g.DrawRectangle(badgeBorder, badgeRect.X, badgeRect.Y, badgeRect.Width, badgeRect.Height);
                    g.DrawString(badge, badgeFont, badgeTextBrush, badgeRect.X + 7, badgeRect.Y + 3);
                }
            }

            // Medidores compactos de energía (Graves / Medios / Agudos) + RMS (arriba a la derecha)
            int rightCursor = bounds.Right - 34;
            string rmsText = "RMS " + (amplitudSuavizada * 100f).ToString("0.0") + "%";
            using (Font hudFont = new Font("Segoe UI", 8.5f, FontStyle.Bold))
            using (SolidBrush rmsBrush = new SolidBrush(Color.FromArgb(215, 225, 238, 250)))
            {
                SizeF rmsSize = g.MeasureString(rmsText, hudFont);
                rightCursor -= (int)Math.Ceiling(rmsSize.Width);
                g.DrawString(rmsText, hudFont, rmsBrush, rightCursor, bounds.Top + 15);
            }

            rightCursor -= 18;
            DrawMiniMeter(g, ref rightCursor, bounds.Top + 16, "AGUDOS", energiaAltaSuavizada, accent);
            DrawMiniMeter(g, ref rightCursor, bounds.Top + 16, "MEDIOS", energiaMediaSuavizada, secondary);
            DrawMiniMeter(g, ref rightCursor, bounds.Top + 16, "GRAVES", energiaBajaSuavizada, primary);
        }

        private static void DrawMiniMeter(Graphics g, ref int rightX, int topY, string label, float value, Color color)
        {
            const int barW = 38;
            const int barH = 6;
            int barX = rightX - barW;

            using (Font f = new Font("Segoe UI", 7f, FontStyle.Bold))
            using (SolidBrush textBrush = new SolidBrush(Color.FromArgb(145, 175, 192, 215)))
            using (SolidBrush trackBrush = new SolidBrush(Color.FromArgb(35, 160, 185, 215)))
            using (SolidBrush fillBrush = new SolidBrush(color))
            {
                SizeF textSize = g.MeasureString(label, f);
                float labelX = barX - textSize.Width - 4;
                g.DrawString(label, f, textBrush, labelX, topY - 1);
                g.FillRectangle(trackBrush, barX, topY + 4, barW, barH);
                g.FillRectangle(fillBrush, barX, topY + 4, Math.Max(0f, Math.Min(1f, value)) * barW, barH);
                rightX = (int)labelX - 12;
            }
        }

        private void DrawAmbientGlow(Graphics g, Rectangle bounds, Color primary, Color secondary)
        {
            int radius = (int)(Math.Min(bounds.Width, bounds.Height) * (0.48 + energiaBajaSuavizada * 0.18));
            if (radius < 40) return;

            PointF center = new PointF(bounds.Left + bounds.Width / 2f, bounds.Top + bounds.Height / 2f);
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(center.X - radius, center.Y - radius, radius * 2, radius * 2);
                using (PathGradientBrush glow = new PathGradientBrush(path))
                {
                    Color glowBase = LerpColor(primary, secondary, 0.35f + energiaMediaSuavizada * 0.45f);
                    int alpha = Math.Min(48, 14 + (int)(energiaBajaSuavizada * 34));
                    glow.CenterPoint = center;
                    glow.CenterColor = Color.FromArgb(alpha, glowBase);
                    glow.SurroundColors = new[] { Color.FromArgb(0, Background) };
                    g.FillEllipse(glow, center.X - radius, center.Y - radius, radius * 2, radius * 2);
                }
            }
        }

        private static void DrawPlotFrame(Graphics g, Rectangle plot)
        {
            using (SolidBrush panelFill = new SolidBrush(Color.FromArgb(72, 14, 21, 36)))
            using (Pen borderPen = new Pen(SurfaceBorder, 1f))
            {
                g.FillRectangle(panelFill, plot);
                g.DrawRectangle(borderPen, plot);
            }
        }

        private static void DrawGrid(Graphics g, Rectangle bounds, Color color)
        {
            using (Pen pen = new Pen(color, 1f))
            {
                for (int x = 0; x < bounds.Width; x += 40) g.DrawLine(pen, x, 0, x, bounds.Height);
                for (int y = 0; y < bounds.Height; y += 40) g.DrawLine(pen, 0, y, bounds.Width, y);
            }
        }

        private static void DrawHorizontalGuides(Graphics g, Rectangle area, int divisions)
        {
            using (Pen pen = new Pen(Color.FromArgb(42, 165, 185, 215), 1f))
            {
                for (int i = 0; i <= divisions; i++)
                {
                    int y = area.Top + i * area.Height / divisions;
                    g.DrawLine(pen, area.Left, y, area.Right, y);
                }
            }
        }

        private static void DrawPerspectiveFloor(Graphics g, Rectangle plot, PointF center, RectangleF clip, Color color)
        {
            float horizonY = plot.Bottom - plot.Height * 0.24f;
            using (Pen pen = new Pen(color, 1f))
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

        private void DrawRasterPolygonToBuffer(IList<PointF> vertices, RectangleF clip, Color color, int thickness)
        {
            if (vertices == null || vertices.Count < 2) return;
            for (int i = 0; i < vertices.Count; i++)
            {
                PointF a = vertices[i];
                PointF b = vertices[(i + 1) % vertices.Count];
                if (AlgoritmosGraficos.CohenSutherlandClip(clip, ref a, ref b))
                    PlotPointsToBuffer(AlgoritmosGraficos.BresenhamLine(Point.Round(a), Point.Round(b)), color, thickness);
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

        private static float SuavizarAsimetrico(float actual, float objetivo, float ataque, float caida)
        {
            float factor = objetivo > actual ? ataque : caida;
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

        private Color PrimaryColor
        {
            get
            {
                return theme == ColorTheme.Sunset
                    ? Color.FromArgb(255, 126, 82)
                    : theme == ColorTheme.Monochrome
                        ? Color.FromArgb(232, 240, 250)
                        : Color.FromArgb(78, 227, 205);
            }
        }

        private Color SecondaryColor
        {
            get
            {
                return theme == ColorTheme.Sunset
                    ? Color.FromArgb(255, 204, 92)
                    : theme == ColorTheme.Monochrome
                        ? Color.FromArgb(132, 156, 188)
                        : Color.FromArgb(145, 122, 255);
            }
        }

        private Color AccentColor
        {
            get
            {
                return theme == ColorTheme.Sunset
                    ? Color.FromArgb(245, 76, 134)
                    : theme == ColorTheme.Monochrome
                        ? Color.FromArgb(255, 255, 255)
                        : Color.FromArgb(255, 96, 178);
            }
        }

        private static void DrawText(Graphics g, string text, float x, float y, Color color)
        {
            using (Font font = new Font("Segoe UI", 8.2f))
            using (SolidBrush brush = new SolidBrush(color))
                g.DrawString(text, font, brush, x, y);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (rasterBitmap != null) rasterBitmap.Dispose();
                floodBitmap.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
