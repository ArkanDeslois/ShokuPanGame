using System;

namespace ShokuPan.Core
{
    /// <summary>Vector 2D en unidades de mundo (1 unidad = 1 tile de 16 px). Sin dependencias de Unity.</summary>
    [Serializable]
    public struct Vec2
    {
        public float x;
        public float y;

        public Vec2(float x, float y)
        {
            this.x = x;
            this.y = y;
        }

        public static Vec2 Zero { get { return new Vec2(0f, 0f); } }

        public float Length { get { return (float)Math.Sqrt(x * x + y * y); } }

        public Vec2 Normalized
        {
            get
            {
                float len = Length;
                return len > 1e-6f ? new Vec2(x / len, y / len) : Zero;
            }
        }

        public static Vec2 operator +(Vec2 a, Vec2 b) { return new Vec2(a.x + b.x, a.y + b.y); }
        public static Vec2 operator -(Vec2 a, Vec2 b) { return new Vec2(a.x - b.x, a.y - b.y); }
        public static Vec2 operator *(Vec2 a, float k) { return new Vec2(a.x * k, a.y * k); }

        public static float Distance(Vec2 a, Vec2 b) { return (a - b).Length; }

        public override string ToString() { return "(" + x.ToString("0.00") + ", " + y.ToString("0.00") + ")"; }
    }

    /// <summary>Rectángulo alineado a los ejes en unidades de mundo (y hacia arriba).</summary>
    [Serializable]
    public struct RectF
    {
        public float xMin;
        public float yMin;
        public float xMax;
        public float yMax;

        public RectF(float xMin, float yMin, float xMax, float yMax)
        {
            this.xMin = xMin;
            this.yMin = yMin;
            this.xMax = xMax;
            this.yMax = yMax;
        }

        public float Width { get { return xMax - xMin; } }
        public float Height { get { return yMax - yMin; } }
        public Vec2 Center { get { return new Vec2((xMin + xMax) * 0.5f, (yMin + yMax) * 0.5f); } }

        public bool Contains(Vec2 p)
        {
            return p.x >= xMin && p.x <= xMax && p.y >= yMin && p.y <= yMax;
        }

        public Vec2 Clamp(Vec2 p)
        {
            return new Vec2(
                Math.Max(xMin, Math.Min(xMax, p.x)),
                Math.Max(yMin, Math.Min(yMax, p.y)));
        }

        public static RectF FromCenter(Vec2 center, float width, float height)
        {
            return new RectF(center.x - width * 0.5f, center.y - height * 0.5f,
                             center.x + width * 0.5f, center.y + height * 0.5f);
        }
    }

    /// <summary>
    /// Conversión entre píxeles de la pantalla base (180 × 320, origen arriba-izquierda, y hacia abajo)
    /// y unidades de mundo (origen en el centro de la pantalla, y hacia arriba, 16 px por unidad).
    /// </summary>
    public static class PixelSpace
    {
        public const int ScreenWidth = 180;
        public const int ScreenHeight = 320;
        public const float PixelsPerUnit = 16f;

        public static Vec2 Point(float px, float py)
        {
            return new Vec2((px - ScreenWidth * 0.5f) / PixelsPerUnit, (ScreenHeight * 0.5f - py) / PixelsPerUnit);
        }

        /// <summary>Rectángulo dado por su esquina superior izquierda en píxeles y su tamaño.</summary>
        public static RectF Rect(float px, float py, float w, float h)
        {
            Vec2 topLeft = Point(px, py);
            Vec2 bottomRight = Point(px + w, py + h);
            return new RectF(topLeft.x, bottomRight.y, bottomRight.x, topLeft.y);
        }
    }
}
