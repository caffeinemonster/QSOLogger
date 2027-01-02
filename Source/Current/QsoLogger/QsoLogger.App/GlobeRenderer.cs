using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace QsoLogger.App;

/// <summary>
/// Turns two small static maps (land mask and elevation) into a lit globe image.
/// The slow trigonometry runs only when the view rotates. Moving the sun afterwards
/// is one dot product per pixel, which keeps the CPU load very low.
/// </summary>
internal sealed class GlobeRenderer : IDisposable
{
    private const int Size = 640;          // bitmap width and height in pixels
    private const int W = 1024, H = 512;   // map width and height
    private const double Margin = 1.08;    // space around the globe for the atmosphere

    private readonly byte[] _land = Load("land.png"), _height = Load("height.png");
    private readonly int[] _pixels = new int[Size * Size];

    // Per-pixel cache for the current view: direction from Earth's centre and unlit colour.
    private readonly (float X, float Y, float Z, float R, float G, float B, float Rim)[] _cache = new (float, float, float, float, float, float, float)[Size * Size];
    private (double Lat, double Lon, double Extent) _view = (double.NaN, double.NaN, Margin);

    public Bitmap Image { get; } = new(Size, Size, PixelFormat.Format32bppArgb);

    /// <summary>Reads an embedded greyscale map into a flat byte array.</summary>
    private static byte[] Load(string name)
    {
        using var stream = typeof(GlobeRenderer).Assembly.GetManifestResourceStream(name)!;
        using var source = new Bitmap(stream);
        using var map = new Bitmap(source, W, H);
        var bytes = new byte[W * H];
        for (var y = 0; y < H; y++)
            for (var x = 0; x < W; x++)
                bytes[y * W + x] = map.GetPixel(x, y).R;
        return bytes;
    }

    /// <summary>
    /// Redraws the globe for a view centre and the point under the sun. Extent is the
    /// half-width of the bitmap in globe radii: below 1 when zoomed in, which keeps it sharp.
    /// </summary>
    public void Render((double Lat, double Lon, double Extent) view, (double Lat, double Lon) sun)
    {
        if (view != _view) BuildCache(view);
        var (sx, sy, sz) = Vector(sun.Lat, sun.Lon);

        Parallel.For(0, Size * Size, i =>
        {
            var p = _cache[i];
            if (p.Rim < 0) return;   // outside the globe: the halo is already in _pixels

            var facing = p.X * sx + p.Y * sy + p.Z * sz;                   // 1 = sun overhead
            var day = Math.Clamp((facing + 0.12f) / 0.3f, 0f, 1f);         // soft terminator
            var light = 0.16f + (0.29f + 0.6f * Math.Max(0, facing)) * day;
            var dusk = Math.Max(0, 1 - Math.Abs(facing) / 0.14f);          // warm twilight band

            var r = p.R * light + 70 * dusk + 60 * p.Rim;
            var g = p.G * light + 28 * dusk + 120 * p.Rim;
            var b = p.B * light + 14 * (1 - day) + 220 * p.Rim;
            _pixels[i] = unchecked((int)0xFF000000) | Byte(r) << 16 | Byte(g) << 8 | Byte(b);
        });

        var data = Image.LockBits(new Rectangle(0, 0, Size, Size), ImageLockMode.WriteOnly, Image.PixelFormat);
        Marshal.Copy(_pixels, 0, data.Scan0, _pixels.Length);
        Image.UnlockBits(data);
    }

    private void BuildCache((double Lat, double Lon, double Extent) view)
    {
        _view = view;
        double s0 = Math.Sin(view.Lat * Sky.Rad), c0 = Math.Cos(view.Lat * Sky.Rad);

        Parallel.For(0, Size, py =>
        {
            for (var px = 0; px < Size; px++)
            {
                var i = py * Size + px;
                double x = ((px + 0.5) / Size * 2 - 1) * view.Extent, y = (1 - (py + 0.5) / Size * 2) * view.Extent;
                var rr = x * x + y * y;
                if (rr > 1)
                {
                    var halo = Math.Max(0, 1 - (Math.Sqrt(rr) - 1) / (Margin - 1));
                    _cache[i].Rim = -1;
                    _pixels[i] = (int)(150 * halo * halo) << 24 | 0x50A0FF;
                    continue;
                }

                // Screen point back to latitude and longitude (orthographic projection).
                var z = Math.Sqrt(1 - rr);
                var lat = Math.Asin(Math.Clamp(z * s0 + y * c0, -1, 1)) / Sky.Rad;
                var lon = view.Lon + Math.Atan2(x, z * c0 - y * s0) / Sky.Rad;

                var mx = (((lon + 180) / 360 * W) % W + W) % W;
                var my = (90 - lat) / 180 * H;
                var land = Sample(_land, mx, my) / 255;
                var height = Sample(_height, mx, my) / 255;

                // Hill shading: slopes facing north-west are brighter.
                var relief = 1 + land * (Sample(_height, mx + 1.5, my + 1.5) - Sample(_height, mx - 1.5, my - 1.5)) / 70;
                var peak = Math.Clamp(height * 1.8, 0, 1);                  // green, then brown, then pale
                var ice = land * Math.Clamp((Math.Abs(lat) - 62) / 12, 0, 1);

                double Shade(double sea, double low, double high) =>
                    Mix(Mix(sea, Mix(low, high, peak) * relief, land), 232, ice);

                var (vx, vy, vz) = Vector(lat, lon);
                _cache[i] = (vx, vy, vz, (float)Shade(12, 52, 190), (float)Shade(62, 118, 160), (float)Shade(130, 68, 130),
                    (float)Math.Pow(1 - z, 3));
            }
        });
    }

    /// <summary>Smooth (bilinear) read from a map, wrapping east to west.</summary>
    private static double Sample(byte[] map, double x, double y)
    {
        x = (x - 0.5 + W) % W;
        y = Math.Clamp(y - 0.5, 0, H - 1.001);
        int x0 = (int)x, y0 = (int)y, x1 = (x0 + 1) % W;
        double fx = x - x0, fy = y - y0;
        return Mix(Mix(map[y0 * W + x0], map[y0 * W + x1], fx), Mix(map[(y0 + 1) * W + x0], map[(y0 + 1) * W + x1], fx), fy);
    }

    private static (float, float, float) Vector(double lat, double lon)
    {
        double p = lat * Sky.Rad, l = lon * Sky.Rad;
        return ((float)(Math.Cos(p) * Math.Cos(l)), (float)(Math.Cos(p) * Math.Sin(l)), (float)Math.Sin(p));
    }

    private static double Mix(double a, double b, double t) => a + (b - a) * t;
    private static int Byte(float value) => (int)Math.Clamp(value, 0, 255);

    public void Dispose() => Image.Dispose();
}
