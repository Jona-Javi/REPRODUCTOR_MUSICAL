using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using PROYECTO_REPRODUCTOR_MUSICAL.Calculos_Matematicos; // Conexión con tus fórmulas matemáticas

namespace PROYECTO_REPRODUCTOR_MUSICAL.ModelosGraficos
{
    
    // de la clase Transformaciones (Seno, Coseno y vectores algebraicos).
    public class Circulo_Geometrico : IEfecto
    {
        private float anguloRotacion = 0f;
        private float escalaSuave = 1.0f;
        private int volumenActual = 0;

        public void Actualizar(int volumen)
        {
            volumenActual = volumen;

            // 1. Modulación de velocidad angular según el volumen
            float velocidadGiro = 1.2f + (volumen / 12f);
            anguloRotacion = (anguloRotacion + velocidadGiro) % 360f;

            // 2. Modulación de escala elástica según el volumen
            float escalaObjetivo = 1.0f + (volumen / 160f);
            escalaSuave += (escalaObjetivo - escalaSuave) * 0.12f;
        }

        public void Dibujar()
        {
            var g = GraphicsContext.Current;
            if (g == null) return;

            int w = GraphicsContext.CanvasSize.Width > 0 ? GraphicsContext.CanvasSize.Width : 400;
            int h = GraphicsContext.CanvasSize.Height > 0 ? GraphicsContext.CanvasSize.Height : 200;

            // Definimos el origen centro de coordenadas de la pantalla
            PointF origen = new PointF(w / 2f, h / 2f);
            float radioBase = Math.Min(w, h) / 4f;

            // 1. REQUISITO DE ILUMINACIÓN: Aura Neón difusa en el centro con el uso de  coordenadas directas
            float radioLuz = radioBase + (volumenActual * 2);
            using (PathGradientBrush luzBrush = new PathGradientBrush(ObtenerCaminoCircular(origen.X, origen.Y, radioLuz)))
            {
                luzBrush.CenterPoint = origen;
                luzBrush.CenterColor = Color.FromArgb(Math.Min(160, volumenActual * 2), 185, 29, 250);
                luzBrush.SurroundColors = new Color[] { Color.FromArgb(0, 0, 0, 0) };
                g.FillEllipse(luzBrush, origen.X - radioLuz, origen.Y - radioLuz, radioLuz * 2, radioLuz * 2);
            }

            // 2. DIBUJO GEOMÉTRICO CON TRANSFORMACIONES 
            int lineasEspectrales = 16;
            float pasoAngulo = 360f / lineasEspectrales;

            for (int i = 0; i < lineasEspectrales; i++)
            {
                float longitudRayo = (radioBase + (volumenActual * 0.7f));

                // Punto inicial y final de una línea vertical en estado base (sin transformar)
                PointF pInicioBase = new PointF(origen.X, origen.Y);
                PointF pFinBase = new PointF(origen.X, origen.Y - longitudRayo);

                // APLICAMOS TU FUNCIÓN: Escalar punto relativo al origen
                PointF pFinEscalado = Transformaciones.Escalar(pFinBase, origen, escalaSuave, escalaSuave);

                // APLICAMOS TU FUNCIÓN: Rotar punto manualmente usando Seno y Coseno de tu clase
                float anguloFinal = anguloRotacion + (i * pasoAngulo);
                PointF pFinRotado = Transformaciones.Rotar(pFinEscalado, origen, anguloFinal);

                // Dibujar el rayo transformado matemáticamente a mano
                using (var penRayo = new Pen(Color.FromArgb(220, 0, 242, 254), 2.5f))
                {
                    g.DrawLine(penRayo, pInicioBase, pFinRotado);
                }
            }

            // Cuerpo del anillo del disco (Escalado manualmente con tu función)
            float radioAnilloEscalado = radioBase * escalaSuave;
            using (var penDisco = new Pen(Color.FromArgb(120, 185, 29, 250), 4))
            {
                g.DrawEllipse(penDisco, origen.X - radioAnilloEscalado, origen.Y - radioAnilloEscalado, radioAnilloEscalado * 2, radioAnilloEscalado * 2);
            }

            // Centro del disco
            using (var centerBrush = new SolidBrush(Color.White))
            {
                g.FillEllipse(centerBrush, origen.X - 8, origen.Y - 8, 16, 16);
            }
        }
        private GraphicsPath ObtenerCaminoCircular(float x, float y, float radio)
        {
            GraphicsPath path = new GraphicsPath();
            path.AddEllipse(x - radio, y - radio, radio * 2, radio * 2);
            return path;
        }
    }
}