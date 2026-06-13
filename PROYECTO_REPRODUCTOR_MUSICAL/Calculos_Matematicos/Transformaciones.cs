using System;
using System.Drawing;

namespace PROYECTO_REPRODUCTOR_MUSICAL.Calculos_Matematicos
{
    public static class Transformaciones
    {
        // Rota un punto alrededor de un origen por grados
        public static PointF Rotar(PointF punto, PointF origen, float grados)
        {
            float rad = grados * (float)(Math.PI / 180.0);
            float s = (float)Math.Sin(rad);
            float c = (float)Math.Cos(rad);

            // trasladar al origen
            float dx = punto.X - origen.X;
            float dy = punto.Y - origen.Y;

            // rotar
            float nx = dx * c - dy * s;
            float ny = dx * s + dy * c;

            // retornar punto rotado en coordenadas originales
            return new PointF(nx + origen.X, ny + origen.Y);
        }

        // Escala un punto relativo a un origen
        public static PointF Escalar(PointF punto, PointF origen, float sx, float sy)
        {
            float dx = punto.X - origen.X;
            float dy = punto.Y - origen.Y;

            float nx = dx * sx;
            float ny = dy * sy;

            return new PointF(nx + origen.X, ny + origen.Y);
        }

        // Traslada un punto
        public static PointF Trasladar(PointF punto, float tx, float ty)
        {
            return new PointF(punto.X + tx, punto.Y + ty);
        }
    }
}
