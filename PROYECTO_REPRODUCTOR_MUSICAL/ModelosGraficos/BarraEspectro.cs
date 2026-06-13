using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace PROYECTO_REPRODUCTOR_MUSICAL.ModelosGraficos
{
    //Simulación visual inspirada en la distribución de frecuencias bajas, medias y altas.
    // Generación de barras reactivas basadas en la intensidad del audio.

    public class BarraEspectro : IEfecto
    {
        private readonly int barras;
        private readonly float[] alturasActuales;
        private readonly float[] alturasObjetivo;
        private readonly Random rnd = new Random();

        public BarraEspectro(int barras = 32)
        {
            this.barras = Math.Max(4, barras);
            alturasActuales = new float[this.barras];
            alturasObjetivo = new float[this.barras];
        }
        // Algoritmo de Descomposición de Frecuencias 
        public void Actualizar(int volumen)
        {
            float magnitudBase = volumen / 100f;

            for (int i = 0; i < barras; i++)
            {
                // Calculamos la posición relativa en el espectro (0.0 a 1.0)
                float fraccionEspectral = (float)i / barras;
                float amplitudFrecuencia = 0f;

                // 1. RANGO DE BAJOS (Frecuencias Graves: 0% - 25% del Espectro)
                if (fraccionEspectral <= 0.25f)
                {
                    // Los bajos tienen mayor impacto físico y picos súbitos de energía
                    float factorBajo = (float)(Math.Sin(fraccionEspectral * Math.PI * 2) * 1.5);
                    amplitudFrecuencia = magnitudBase * (0.7f + (float)rnd.NextDouble() * 0.5f) * factorBajo;
                }
                // 2. RANGO DE MEDIOS (Voces e Instrumentos: 25% - 70% del Espectro)
                else if (fraccionEspectral > 0.25f && fraccionEspectral <= 0.70f)
                {
                    // Los medios son más estables y constantes, siguen una curva armónica suavizada
                    float factorMedio = (float)Math.Cos((fraccionEspectral - 0.25f) * Math.PI);
                    amplitudFrecuencia = magnitudBase * (0.4f + (float)rnd.NextDouble() * 0.4f) * factorMedio;
                }
                // 3. RANGO DE AGUDOS (Frecuencias Altas: 70% - 100% del Espectro)
                else
                {
                    // Los agudos son vibraciones rápidas, de menor amplitud pero alta frecuencia (ruido blanco)
                    float factorAgudo = (float)Math.Pow(1.0f - fraccionEspectral, 2);
                    amplitudFrecuencia = magnitudBase * (0.2f + (float)rnd.NextDouble() * 0.6f) * (1.0f + factorAgudo);
                }

                // Aplicar la restricción de frontera (Clamping matemático)
                if (amplitudFrecuencia > 1.0f) amplitudFrecuencia = 1.0f;
                if (amplitudFrecuencia < 0.0f) amplitudFrecuencia = 0.0f;

                // FILTRO LERP (Interpolación Lineal Dinámica): Evita saltos bruscos en los fotogramas
                // Las barras recuperan su estado original de forma amortiguada imitando la física real
                alturasObjetivo[i] = amplitudFrecuencia;
                alturasActuales[i] += (alturasObjetivo[i] - alturasActuales[i]) * 0.15f;
            }
        }
        public void Dibujar()
        {
            var g = GraphicsContext.Current;
            if (g == null) return;

            int w = GraphicsContext.CanvasSize.Width > 0 ? GraphicsContext.CanvasSize.Width : 400;
            int h = GraphicsContext.CanvasSize.Height > 0 ? GraphicsContext.CanvasSize.Height : 200;

            int lineaTierra = h - 10;
            int spacing = Math.Max(2, w / (barras * 6));
            float barWidth = (w - (barras + 1) * spacing) / (float)barras;

            for (int i = 0; i < barras; i++)
            {
                float x = spacing + i * (barWidth + spacing);
                float barHeight = alturasActuales[i] * (lineaTierra - 20);
                if (barHeight < 4) barHeight = 4;

                float y = lineaTierra - barHeight;

                // DISEÑO ESTILIZADO: Las barras de bajos, medios y agudos tienen tonos neón diferenciados
                Color colorBase = Color.FromArgb(0, 242, 254);  
                Color colorTope = Color.FromArgb(185, 29, 250); 

                float fraccion = (float)i / barras;
                if (fraccion <= 0.25f)
                {
                    colorBase = Color.FromArgb(255, 0, 128); 
                }
                else if (fraccion > 0.25f && fraccion <= 0.70f)
                {
                    colorBase = Color.FromArgb(0, 242, 254); 
                }
                else
                {
                    colorBase = Color.FromArgb(57, 255, 20); 
                }

                using (LinearGradientBrush brush = new LinearGradientBrush(
                    new PointF(x, lineaTierra),
                    new PointF(x, y),
                    colorBase,
                    colorTope
                ))
                {
                    g.FillRectangle(brush, x, y, barWidth, barHeight);
                }

                using (var pen = new Pen(Color.FromArgb(40, Color.Black)))
                {
                    g.DrawRectangle(pen, x, y, barWidth, barHeight);
                }
            }
        }
    }
}