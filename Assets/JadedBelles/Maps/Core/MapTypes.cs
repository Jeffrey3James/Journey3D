using System;

namespace Maps
{
    /// <summary>
    /// A point or direction on the map plane. X is east, Y is north. A 2D game maps its (x, y) straight in;
    /// a 3D game maps its (x, z). The Unity layer does that conversion (MapPlane), so nothing in here knows about axes.
    /// </summary>
    [Serializable]
    public struct MapVec
    {
        public float X;
        public float Y;

        public MapVec(float x, float y) { X = x; Y = y; }

        public static readonly MapVec Zero = new MapVec(0f, 0f);

        public float SqrLength { get { return X * X + Y * Y; } }
        public float Length { get { return (float)Math.Sqrt(SqrLength); } }

        public static MapVec operator +(MapVec a, MapVec b) { return new MapVec(a.X + b.X, a.Y + b.Y); }
        public static MapVec operator -(MapVec a, MapVec b) { return new MapVec(a.X - b.X, a.Y - b.Y); }
        public static MapVec operator *(MapVec a, float s) { return new MapVec(a.X * s, a.Y * s); }
        public static MapVec operator /(MapVec a, float s) { return new MapVec(a.X / s, a.Y / s); }

        /// <summary>Rotated counter-clockwise by this many degrees (north towards west).</summary>
        public MapVec RotatedCcw(float degrees)
        {
            float r = degrees * (float)Math.PI / 180f;
            float c = (float)Math.Cos(r);
            float s = (float)Math.Sin(r);
            return new MapVec(X * c - Y * s, X * s + Y * c);
        }

        public override string ToString() { return "(" + X.ToString("0.##") + ", " + Y.ToString("0.##") + ")"; }
    }

    /// <summary>An axis-aligned rectangle. X, Y is the south-west corner.</summary>
    [Serializable]
    public struct MapRect
    {
        public float X;
        public float Y;
        public float Width;
        public float Height;

        public MapRect(float x, float y, float width, float height) { X = x; Y = y; Width = width; Height = height; }

        public static MapRect FromCenter(MapVec center, float width, float height)
        {
            return new MapRect(center.X - width * 0.5f, center.Y - height * 0.5f, width, height);
        }

        public float MaxX { get { return X + Width; } }
        public float MaxY { get { return Y + Height; } }
        public MapVec Center { get { return new MapVec(X + Width * 0.5f, Y + Height * 0.5f); } }

        public bool Contains(MapVec p) { return p.X >= X && p.X <= MaxX && p.Y >= Y && p.Y <= MaxY; }

        public MapVec Clamp(MapVec p)
        {
            return new MapVec(Math.Max(X, Math.Min(MaxX, p.X)), Math.Max(Y, Math.Min(MaxY, p.Y)));
        }
    }

    /// <summary>An engine-free colour, each channel 0..1.</summary>
    [Serializable]
    public struct MapColor
    {
        public float R, G, B, A;

        public MapColor(float r, float g, float b, float a = 1f) { R = r; G = g; B = b; A = a; }

        public static readonly MapColor White = new MapColor(1f, 1f, 1f);
    }

    /// <summary>
    /// Names one map area (a zone, a dungeon, an interior). It is a typed number, never text.
    /// The Unity layer uses your SceneId as the number, so a scene and its map area are the same thing:
    /// MapAreaId.FromInt((int)SceneId.OpenWorld). Zero means "none".
    /// </summary>
    [Serializable]
    public struct MapAreaId : IEquatable<MapAreaId>
    {
        public int Value;

        public MapAreaId(int value) { Value = value; }

        public static readonly MapAreaId None = new MapAreaId(0);

        public static MapAreaId FromInt(int value) { return new MapAreaId(value); }

        public bool IsValid { get { return Value != 0; } }

        public bool Equals(MapAreaId other) { return Value == other.Value; }
        public override bool Equals(object obj) { return obj is MapAreaId && Equals((MapAreaId)obj); }
        public override int GetHashCode() { return Value; }
        public override string ToString() { return "Area#" + Value; }

        public static bool operator ==(MapAreaId a, MapAreaId b) { return a.Value == b.Value; }
        public static bool operator !=(MapAreaId a, MapAreaId b) { return a.Value != b.Value; }
    }
}
