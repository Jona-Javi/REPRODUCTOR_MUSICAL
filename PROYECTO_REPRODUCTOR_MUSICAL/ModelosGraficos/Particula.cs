using System;
using System.Drawing;

namespace PROYECTO_REPRODUCTOR_MUSICAL.ModelosGraficos
{
    public class Particula : IEfecto
    {
        private float x, y;
        private float vx, vy;
        private float radio;
        private Color color;
        private float velocidadBaseY;

        private static readonly Random rnd = new Random(Guid.NewGuid().GetHashCode());

        public Particula(int canvasWidth, int canvasHeight)
        {
            // Distribución espacial completa
            x = (float)(rnd.NextDouble() * (canvasWidth > 0 ? canvasWidth : 500));
            y = (float)(rnd.NextDouble() * (canvasHeight > 0 ? canvasHeight : 300));

            // Movimiento lateral base
            vx = (float)(rnd.NextDouble() * 2.0 - 1.0);

            // Flotación pasiva muy lenta cuando el volumen sea 0
            velocidadBaseY = (float)(rnd.NextDouble() * -0.8 - 0.2);
            vy = velocidadBaseY;

            radio = (float)(3 + rnd.NextDouble() * 5);

            int tipoColor = rnd.Next(3);
            if (tipoColor == 0) color = Color.FromArgb(180, 185, 29, 250);      // Púrpura Neón
            else if (tipoColor == 1) color = Color.FromArgb(180, 255, 0, 128); // Magenta
            else color = Color.FromArgb(180, 0, 242, 254);                     // Cian Eléctrico
        }

        public void Actualizar(int volumen)
        {
            int w = GraphicsContext.CanvasSize.Width > 0 ? GraphicsContext.CanvasSize.Width : 500;
            int h = GraphicsContext.CanvasSize.Height > 0 ? GraphicsContext.CanvasSize.Height : 300;

    

            // 1. VELOCIDAD REACTIVA: Multiplicamos el volumen por un factor exponencial.
            // Si el volumen es bajo, suben lento. Si hay un golpe de sonido, salen disparadas hacia arriba.
            float factorImpulso = (volumen / 100f);
            float vyTemporal = velocidadBaseY - (factorImpulso * 12.0f);

            // 2. TAMAÑO REACTIVO EXTREMO: Escalado directo según picos de audio.
            // El radio base es pequeño, pero se expande drásticamente con golpes fuertes.
            float targetRadio = 4f + (factorImpulso * 22f);

            // Interpolación elástica suave para que el cambio de tamaño no se vea cortado
            radio += (targetRadio - radio) * 0.15f;

            // 3. AGITACIÓN HORIZONTAL: El sonido fuerte hace que vibren hacia los lados
            float vibracionOnda = (float)(rnd.NextDouble() * 2.0 - 1.0) * (volumen / 30f);

            // Aplicar el cálculo de vectores cinemáticos modificados por el audio
            x += vx + vibracionOnda;
            y += vyTemporal;

            // Control de reciclaje infinito al salir del lienzo
            if (y < -30 || x < -30 || x > w + 30)
            {
                x = (float)(rnd.NextDouble() * w);
                y = h + rnd.Next(10, 30); // Vuelven a nacer abajo
                vx = (float)(rnd.NextDouble() * 2.0 - 1.0);
                velocidadBaseY = (float)(rnd.NextDouble() * -0.8 - 0.2);
            }
        }

        public void Dibujar()
        {
            var g = GraphicsContext.Current;
            if (g == null) return;

            float posX = x - radio / 2f;
            float posY = y - radio / 2f;

            using (var brush = new SolidBrush(color))
            {
                g.FillEllipse(brush, posX, posY, radio, radio);
            }

            using (var pen = new Pen(Color.FromArgb(110, Color.White), 1f))
            {
                g.DrawEllipse(pen, posX, posY, radio, radio);
            }
        }
    }
}