using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace PROYECTO_REPRODUCTOR_MUSICAL.Modelos
{
    public struct Vector3D
    {
        public Vector3D(double x, double y, double z) { X = x; Y = y; Z = z; }
        public double X { get; private set; }
        public double Y { get; private set; }
        public double Z { get; private set; }
    }

    public static class AlgoritmosGraficos
    {
        private const int Left = 1, Right = 2, Bottom = 4, Top = 8;

        public static List<Point> DdaLine(Point start, Point end)
        {
            int dx = end.X - start.X, dy = end.Y - start.Y;
            int steps = Math.Max(Math.Abs(dx), Math.Abs(dy));
            List<Point> points = new List<Point>(steps + 1);
            if (steps == 0) { points.Add(start); return points; }

            double x = start.X, y = start.Y;
            double xStep = (double)dx / steps;
            double yStep = (double)dy / steps;
            for (int i = 0; i <= steps; i++)
            {
                points.Add(new Point((int)Math.Round(x), (int)Math.Round(y)));
                x += xStep;
                y += yStep;
            }
            return points;
        }

        public static List<Point> BresenhamLine(Point start, Point end)
        {
            int dx = Math.Abs(end.X - start.X);
            int dy = -Math.Abs(end.Y - start.Y);
            List<Point> points = new List<Point>(Math.Max(dx, -dy) + 1);

            int x = start.X, y = start.Y;
            int sx = x < end.X ? 1 : -1;
            int sy = y < end.Y ? 1 : -1;
            int error = dx + dy;

            while (true)
            {
                points.Add(new Point(x, y));
                if (x == end.X && y == end.Y) break;
                int twiceError = 2 * error;
                if (twiceError >= dy) { error += dy; x += sx; }
                if (twiceError <= dx) { error += dx; y += sy; }
            }
            return points;
        }

        public static List<Point> MidpointCircle(Point center, int radius)
        {
            List<Point> points = new List<Point>();
            if (radius < 0) return points;
            if (radius == 0) { points.Add(center); return points; }

            int x = radius, y = 0, decision = 1 - radius;
            while (x >= y)
            {
                AddCircleSymmetry(points, center, x, y);
                y++;
                if (decision < 0) decision += 2 * y + 1;
                else { x--; decision += 2 * (y - x) + 1; }
            }
            return points;
        }

        public static List<Point> MidpointEllipse(Point center, int radiusX, int radiusY)
        {
            List<Point> points = new List<Point>();
            if (radiusX < 0 || radiusY < 0) return points;
            if (radiusX == 0 || radiusY == 0)
                return BresenhamLine(new Point(center.X - radiusX, center.Y - radiusY), new Point(center.X + radiusX, center.Y + radiusY));

            double rx2 = (double)radiusX * radiusX;
            double ry2 = (double)radiusY * radiusY;
            double x = 0, y = radiusY;
            double dx = 0, dy = 2 * rx2 * y;
            double decision1 = ry2 - rx2 * radiusY + 0.25 * rx2;

            while (dx < dy)
            {
                AddEllipseSymmetry(points, center, (int)Math.Round(x), (int)Math.Round(y));
                if (decision1 < 0) { x++; dx += 2 * ry2; decision1 += dx + ry2; }
                else { x++; y--; dx += 2 * ry2; dy -= 2 * rx2; decision1 += dx - dy + ry2; }
            }

            double decision2 = ry2 * (x + 0.5) * (x + 0.5) + rx2 * (y - 1) * (y - 1) - rx2 * ry2;
            while (y >= 0)
            {
                AddEllipseSymmetry(points, center, (int)Math.Round(x), (int)Math.Round(y));
                if (decision2 > 0) { y--; dy -= 2 * rx2; decision2 += rx2 - dy; }
                else { y--; x++; dx += 2 * ry2; dy -= 2 * rx2; decision2 += dx - dy + rx2; }
            }
            return points;
        }

        /// <summary>
        /// Relleno iterativo por inundación (conectividad de 4 vecinos mediante líneas de escaneo)
        /// operando directamente sobre la memoria del Bitmap con LockBits para permitir 60 FPS.
        /// </summary>
        public static void FloodFill(Bitmap bitmap, Point seed, Color replacement)
        {
            if (bitmap == null) throw new ArgumentNullException("bitmap");
            if (seed.X < 0 || seed.Y < 0 || seed.X >= bitmap.Width || seed.Y >= bitmap.Height) return;

            Rectangle rect = new Rectangle(0, 0, bitmap.Width, bitmap.Height);
            BitmapData data = bitmap.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            try
            {
                int pixelCount = bitmap.Width * bitmap.Height;
                int[] pixels = new int[pixelCount];
                Marshal.Copy(data.Scan0, pixels, 0, pixelCount);
                FloodFillBuffer(pixels, bitmap.Width, bitmap.Height, seed, replacement);
                Marshal.Copy(pixels, 0, data.Scan0, pixelCount);
            }
            finally
            {
                bitmap.UnlockBits(data);
            }
        }

        /// <summary>
        /// Relleno iterativo por inundación (conectividad de 4 vecinos) sobre un búfer ARGB de 32 bits.
        /// </summary>
        public static int FloodFillBuffer(int[] pixels, int width, int height, Point seed, Color replacement)
        {
            if (pixels == null || width <= 0 || height <= 0) return 0;
            if (seed.X < 0 || seed.Y < 0 || seed.X >= width || seed.Y >= height) return 0;

            int targetArgb = pixels[seed.Y * width + seed.X];
            int replacementArgb = replacement.ToArgb();
            if (targetArgb == replacementArgb) return 0;

            int filled = 0;
            Stack<Point> pending = new Stack<Point>(256);
            pending.Push(seed);

            while (pending.Count > 0)
            {
                Point point = pending.Pop();
                int py = point.Y;
                int rowOffset = py * width;
                if (pixels[rowOffset + point.X] != targetArgb) continue;

                int left = point.X;
                while (left > 0 && pixels[rowOffset + left - 1] == targetArgb) left--;

                bool aboveQueued = false;
                bool belowQueued = false;
                for (int x = left; x < width && pixels[rowOffset + x] == targetArgb; x++)
                {
                    pixels[rowOffset + x] = replacementArgb;
                    filled++;

                    if (py > 0)
                    {
                        bool isTarget = pixels[(py - 1) * width + x] == targetArgb;
                        if (isTarget && !aboveQueued) pending.Push(new Point(x, py - 1));
                        aboveQueued = isTarget;
                    }
                    if (py + 1 < height)
                    {
                        bool isTarget = pixels[(py + 1) * width + x] == targetArgb;
                        if (isTarget && !belowQueued) pending.Push(new Point(x, py + 1));
                        belowQueued = isTarget;
                    }
                }
            }
            return filled;
        }

        public static bool CohenSutherlandClip(RectangleF bounds, ref PointF start, ref PointF end)
        {
            int codeStart = OutCode(bounds, start);
            int codeEnd = OutCode(bounds, end);

            for (int iteration = 0; iteration < 12; iteration++)
            {
                if ((codeStart | codeEnd) == 0) return true;
                if ((codeStart & codeEnd) != 0) return false;

                int outside = codeStart != 0 ? codeStart : codeEnd;
                float x = start.X, y = start.Y;
                float dx = end.X - start.X;
                float dy = end.Y - start.Y;

                if ((outside & Top) != 0)
                {
                    y = bounds.Top;
                    x = Math.Abs(dy) < 1e-6f ? start.X : start.X + dx * (bounds.Top - start.Y) / dy;
                }
                else if ((outside & Bottom) != 0)
                {
                    y = bounds.Bottom;
                    x = Math.Abs(dy) < 1e-6f ? start.X : start.X + dx * (bounds.Bottom - start.Y) / dy;
                }
                else if ((outside & Right) != 0)
                {
                    x = bounds.Right;
                    y = Math.Abs(dx) < 1e-6f ? start.Y : start.Y + dy * (bounds.Right - start.X) / dx;
                }
                else
                {
                    x = bounds.Left;
                    y = Math.Abs(dx) < 1e-6f ? start.Y : start.Y + dy * (bounds.Left - start.X) / dx;
                }

                if (outside == codeStart)
                {
                    start = new PointF(x, y);
                    codeStart = OutCode(bounds, start);
                }
                else
                {
                    end = new PointF(x, y);
                    codeEnd = OutCode(bounds, end);
                }
            }
            return (codeStart | codeEnd) == 0;
        }

        public static List<PointF> SutherlandHodgmanClip(IList<PointF> polygon, RectangleF bounds)
        {
            List<PointF> output = polygon == null ? new List<PointF>() : new List<PointF>(polygon);
            for (int edge = 0; edge < 4 && output.Count > 0; edge++)
            {
                List<PointF> input = output;
                output = new List<PointF>();
                PointF previous = input[input.Count - 1];
                bool previousInside = IsInside(previous, bounds, edge);
                for (int i = 0; i < input.Count; i++)
                {
                    PointF current = input[i];
                    bool currentInside = IsInside(current, bounds, edge);
                    if (currentInside)
                    {
                        if (!previousInside) output.Add(Intersect(previous, current, bounds, edge));
                        output.Add(current);
                    }
                    else if (previousInside)
                    {
                        output.Add(Intersect(previous, current, bounds, edge));
                    }
                    previous = current;
                    previousInside = currentInside;
                }
            }
            return output;
        }

        public static List<PointF> Bezier(IList<PointF> controlPoints, int segments)
        {
            List<PointF> result = new List<PointF>();
            if (controlPoints == null || controlPoints.Count < 2) return result;
            segments = Math.Max(2, segments);
            PointF[] work = new PointF[controlPoints.Count];

            for (int step = 0; step <= segments; step++)
            {
                double t = (double)step / segments;
                for (int i = 0; i < work.Length; i++) work[i] = controlPoints[i];
                for (int level = work.Length - 1; level > 0; level--)
                {
                    for (int i = 0; i < level; i++)
                    {
                        work[i] = new PointF(
                            (float)(work[i].X * (1.0 - t) + work[i + 1].X * t),
                            (float)(work[i].Y * (1.0 - t) + work[i + 1].Y * t));
                    }
                }
                result.Add(work[0]);
            }
            return result;
        }

        public static List<PointF> BSpline(IList<PointF> controlPoints, int segmentsPerSpan)
        {
            List<PointF> result = new List<PointF>();
            if (controlPoints == null || controlPoints.Count < 4) return result;
            segmentsPerSpan = Math.Max(2, segmentsPerSpan);

            for (int i = 0; i <= controlPoints.Count - 4; i++)
            {
                for (int step = 0; step <= segmentsPerSpan; step++)
                {
                    if (i > 0 && step == 0) continue;
                    double t = (double)step / segmentsPerSpan;
                    double t2 = t * t;
                    double t3 = t2 * t;
                    double b0 = (1 - 3 * t + 3 * t2 - t3) / 6.0;
                    double b1 = (4 - 6 * t2 + 3 * t3) / 6.0;
                    double b2 = (1 + 3 * t + 3 * t2 - 3 * t3) / 6.0;
                    double b3 = t3 / 6.0;

                    result.Add(new PointF(
                        (float)(b0 * controlPoints[i].X + b1 * controlPoints[i + 1].X + b2 * controlPoints[i + 2].X + b3 * controlPoints[i + 3].X),
                        (float)(b0 * controlPoints[i].Y + b1 * controlPoints[i + 1].Y + b2 * controlPoints[i + 2].Y + b3 * controlPoints[i + 3].Y)));
                }
            }
            return result;
        }

        public static PointF Transform2D(PointF point, PointF origin, double translateX, double translateY, double scaleX, double scaleY, double angleDegrees)
        {
            double radians = angleDegrees * Math.PI / 180.0;
            double cos = Math.Cos(radians);
            double sin = Math.Sin(radians);
            double x = (point.X - origin.X) * scaleX;
            double y = (point.Y - origin.Y) * scaleY;
            return new PointF(
                (float)(origin.X + x * cos - y * sin + translateX),
                (float)(origin.Y + x * sin + y * cos + translateY));
        }

        public static Vector3D Transform3D(Vector3D point, double angleX, double angleY, double angleZ, double scale)
        {
            return Transform3D(point, angleX, angleY, angleZ, scale, 0.0, 0.0, 0.0);
        }

        public static Vector3D Transform3D(Vector3D point, double angleX, double angleY, double angleZ, double scale, double translateX, double translateY, double translateZ)
        {
            double x = point.X * scale;
            double y = point.Y * scale;
            double z = point.Z * scale;

            double cx = Math.Cos(angleX), sx = Math.Sin(angleX);
            double cy = Math.Cos(angleY), sy = Math.Sin(angleY);
            double cz = Math.Cos(angleZ), sz = Math.Sin(angleZ);

            double y1 = y * cx - z * sx;
            double z1 = y * sx + z * cx;
            double x2 = x * cy + z1 * sy;
            double z2 = -x * sy + z1 * cy;
            double x3 = x2 * cz - y1 * sz;
            double y3 = x2 * sz + y1 * cz;

            return new Vector3D(x3 + translateX, y3 + translateY, z2 + translateZ);
        }

        public static PointF PerspectiveProject(Vector3D point, PointF center, double focalLength, double cameraDistance)
        {
            double depth = cameraDistance + point.Z;
            if (depth < 1.0) depth = 1.0;
            return new PointF(
                (float)(center.X + point.X * focalLength / depth),
                (float)(center.Y - point.Y * focalLength / depth));
        }

        private static int OutCode(RectangleF bounds, PointF point)
        {
            int code = 0;
            if (point.X < bounds.Left) code |= Left;
            else if (point.X > bounds.Right) code |= Right;
            if (point.Y < bounds.Top) code |= Top;
            else if (point.Y > bounds.Bottom) code |= Bottom;
            return code;
        }

        private static bool IsInside(PointF point, RectangleF bounds, int edge)
        {
            if (edge == 0) return point.X >= bounds.Left;
            if (edge == 1) return point.X <= bounds.Right;
            if (edge == 2) return point.Y >= bounds.Top;
            return point.Y <= bounds.Bottom;
        }

        private static PointF Intersect(PointF start, PointF end, RectangleF bounds, int edge)
        {
            if (edge < 2)
            {
                float x = edge == 0 ? bounds.Left : bounds.Right;
                float denominator = end.X - start.X;
                float y = Math.Abs(denominator) < 0.0001f ? start.Y : start.Y + (end.Y - start.Y) * (x - start.X) / denominator;
                return new PointF(x, y);
            }
            float yBoundary = edge == 2 ? bounds.Top : bounds.Bottom;
            float yDenominator = end.Y - start.Y;
            float xBoundary = Math.Abs(yDenominator) < 0.0001f ? start.X : start.X + (end.X - start.X) * (yBoundary - start.Y) / yDenominator;
            return new PointF(xBoundary, yBoundary);
        }

        private static void AddCircleSymmetry(List<Point> points, Point center, int x, int y)
        {
            points.Add(new Point(center.X + x, center.Y + y));
            points.Add(new Point(center.X - x, center.Y + y));
            points.Add(new Point(center.X + x, center.Y - y));
            points.Add(new Point(center.X - x, center.Y - y));
            points.Add(new Point(center.X + y, center.Y + x));
            points.Add(new Point(center.X - y, center.Y + x));
            points.Add(new Point(center.X + y, center.Y - x));
            points.Add(new Point(center.X - y, center.Y - x));
        }

        private static void AddEllipseSymmetry(List<Point> points, Point center, int x, int y)
        {
            points.Add(new Point(center.X + x, center.Y + y));
            points.Add(new Point(center.X - x, center.Y + y));
            points.Add(new Point(center.X + x, center.Y - y));
            points.Add(new Point(center.X - x, center.Y - y));
        }
    }

    /// <summary>
    /// Flood Fill progresivo iterativo (conectividad de 4 vecinos mediante cola BFS)
    /// que permite avanzar N píxeles por fotograma para visualizar la expansión desde la semilla.
    /// </summary>
    public sealed class FloodFillProgresivo
    {
        private static readonly int[] Dx = { 1, -1, 0, 0 };
        private static readonly int[] Dy = { 0, 0, 1, -1 };

        private readonly Queue<Point> frontera = new Queue<Point>();
        private int targetArgb;
        private int replacementArgb;
        private int width;
        private int height;

        public Point Semilla { get; private set; }
        public int PixelesRellenados { get; private set; }
        public bool EstaActivo { get { return frontera.Count > 0; } }
        public int CantidadFrontera { get { return frontera.Count; } }

        public void Reiniciar()
        {
            frontera.Clear();
            PixelesRellenados = 0;
        }

        public bool Iniciar(int[] pixels, int ancho, int alto, Point semilla, Color reemplazo)
        {
            frontera.Clear();
            PixelesRellenados = 0;
            if (pixels == null || ancho <= 0 || alto <= 0) return false;
            if (semilla.X < 0 || semilla.Y < 0 || semilla.X >= ancho || semilla.Y >= alto) return false;

            width = ancho;
            height = alto;
            Semilla = semilla;
            targetArgb = pixels[semilla.Y * width + semilla.X];
            replacementArgb = reemplazo.ToArgb();

            if (targetArgb == replacementArgb) return false;

            pixels[semilla.Y * width + semilla.X] = replacementArgb;
            PixelesRellenados = 1;
            frontera.Enqueue(semilla);
            return true;
        }

        public int Avanzar(int[] pixels, int maxPixeles)
        {
            if (pixels == null || frontera.Count == 0 || maxPixeles <= 0) return 0;

            int procesados = 0;
            while (frontera.Count > 0 && procesados < maxPixeles)
            {
                Point actual = frontera.Dequeue();
                for (int dir = 0; dir < 4; dir++)
                {
                    int nx = actual.X + Dx[dir];
                    int ny = actual.Y + Dy[dir];
                    if (nx < 0 || ny < 0 || nx >= width || ny >= height) continue;

                    int idx = ny * width + nx;
                    if (pixels[idx] == targetArgb)
                    {
                        pixels[idx] = replacementArgb;
                        frontera.Enqueue(new Point(nx, ny));
                        PixelesRellenados++;
                        procesados++;
                    }
                }
            }
            return procesados;
        }

        public void PintarFrontera(int[] pixels, Color colorFrontera)
        {
            if (pixels == null || frontera.Count == 0) return;
            int argb = colorFrontera.ToArgb();
            foreach (Point p in frontera)
            {
                if (p.X >= 0 && p.Y >= 0 && p.X < width && p.Y < height)
                    pixels[p.Y * width + p.X] = argb;
            }
        }
    }
}
