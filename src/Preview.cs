using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;

// Offline replay. All pointer coordinates and the backdrop are synthetic.
static class Preview
{
    const int Width = 760, Height = 360, Count = 225;
    const float Scale = 0.6f;
    const int Baseline = 337;

    static Color C(int rgb)
    {
        return Color.FromArgb(255, Color.FromArgb(rgb));
    }

    static void Rect(Graphics g, int color, float x, float y, float width, float height)
    {
        using (Brush b = new SolidBrush(C(color))) g.FillRectangle(b, x, y, width, height);
    }

    static void Line(Graphics g, int color, float weight, float x, float y, float endX, float endY)
    {
        using (Pen p = new Pen(C(color), weight)) g.DrawLine(p, x, y, endX, endY);
    }

    static void Dot(Graphics g, Color color, float x, float y, float radius)
    {
        using (Brush b = new SolidBrush(color))
            g.FillEllipse(b, x - radius, y - radius, radius * 2, radius * 2);
    }

    static void Tower(Graphics g)
    {
        // A tapering lattice, with a pair of observation decks and a lit mast.
        int[] levels = { 124, 146, 174, 193, 214, 235, 254, 273 };
        int[] widths = { 2, 4, 6, 8, 11, 16, 23, 32 };
        const int x = 138;
        const int steel = 0x653F69, fire = 0xF57C73, lamp = 0xFFD8B6;
        for (int i = 1; i < levels.Length; ++i)
        {
            int y = levels[i - 1], bottom = levels[i];
            int w = widths[i - 1], next = widths[i];
            Line(g, steel, 1.8f, x - next, bottom, x + next, bottom);
            for (int side = -1; side <= 1; side += 2)
            {
                Line(g, steel, 4, x + side * w, y, x + side * next, bottom);
                Line(g, fire, 1.7f, x + side * w, y, x + side * next, bottom);
                Line(g, steel, 1.8f, x + side * w, y, x - side * next, bottom);
                Line(g, fire, 0.8f, x + side * w, y, x - side * next, bottom);
            }
        }
        for (int y = 93; y < 129; y += 6)
            Rect(g, ((y - 93) % 12 == 0) ? fire : lamp, x - 1, y, 2, 6);
        Rect(g, steel, x - 5, 120, 10, 7);
        Rect(g, lamp, x - 5, 121, 10, 2);
        Rect(g, steel, x - 12, 168, 24, 10);
        Rect(g, fire, x - 12, 168, 24, 2);
        Rect(g, lamp, x - 10, 171, 20, 2);
        Dot(g, Color.FromArgb(43, C(fire)), x, 93, 6);
        Dot(g, C(lamp), x, 93, 1.7f);
    }

    static void Cloud(Graphics g, float x, float y, float size)
    {
        using (Brush b = new SolidBrush(Color.FromArgb(49, C(0xE2D9FF))))
        {
            g.FillEllipse(b, x, y, size, 2.4f);
            g.FillEllipse(b, x + size * .29f, y - 2, size * .53f, 3.2f);
            g.FillEllipse(b, x + size * .56f, y - 4.6f, size * .19f, 4.5f);
            g.FillEllipse(b, x + size * .7f, y + 5.5f, size * .55f, 1.6f);
        }
    }

    static void City(Graphics g, Random random, int top, int baseY, int minWidth, int color, bool lights)
    {
        int[] windows = { 0x9097C4, 0x8176A1, 0xCE949A, 0xF8C190, 0x629BB4 };
        for (int x = -10; x < Width;)
        {
            int w = random.Next(minWidth, minWidth * 3);
            int y = random.Next(top, baseY);
            Rect(g, color, x, y, w, Height - y);
            if (random.Next(3) != 0)
                Rect(g, color, x + w / 4, y - 4, w / 3, 5);
            if (random.Next(5) == 1)
            {
                Rect(g, color, x + w * .5f, y - 15, 1.5f, 15);
                if (lights) Dot(g, C(0xFF858C), x + w * .5f, y - 15, 1.2f);
            }
            if (lights)
            {
                int tint = windows[random.Next(windows.Length)];
                for (int j = 5; j < w - 4; j += 7)
                    for (int row = y + 6; row < 310; row += 8)
                        if (random.Next(4) == 0) Rect(g, tint, x + j, row, 3, 2);
            }
            x += w;
        }
    }

    static Bitmap Backdrop()
    {
        Bitmap backdrop = new Bitmap(Width, Height, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(backdrop))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(C(0x0F1938));
            using (LinearGradientBrush sky = new LinearGradientBrush(new Point(0, 0), new Point(0, 278),
                C(0x111931), C(0xEEA890)))
            {
                sky.InterpolationColors = new ColorBlend {
                    Colors = new Color[] { C(0x0F1938), C(0x35467E), C(0x7466A4), C(0xDD889D), C(0xFAC18F) },
                    Positions = new float[] { 0, .35f, .62f, .84f, 1 }
                };
                g.FillRectangle(sky, 0, 0, Width, Height);
            }
            Random random = new Random(91);
            for (int i = 0; i < 92; ++i)
            {
                int x = random.Next(Width), y = random.Next(4, 168);
                Dot(g, Color.FromArgb(random.Next(93, 218), C(0xDFE7FF)), x, y, i % 9 == 0 ? 1.2f : .7f);
                if (i % 19 == 0)
                {
                    Line(g, 0xC5CAFF, 1, x - 2, y, x + 2, y);
                    Line(g, 0xC5CAFF, 1, x, y - 3, x, y + 3);
                }
            }
            for (int radius = 72; radius >= 31; radius -= 2)
                Dot(g, Color.FromArgb(5, C(0xFFDEC1)), 617, 78, radius);
            Dot(g, C(0xFFF0CF), 617, 78, 28);
            Cloud(g, 546, 94, 70);
            Cloud(g, 650, 62, 92);
            Cloud(g, 23, 127, 83);
            Cloud(g, 227, 71, 72);
            // Fuji in the distance.
            using (GraphicsPath slope = new GraphicsPath())
            using (LinearGradientBrush ridge = new LinearGradientBrush(new Point(0, 149),
                new Point(0, 264), C(0x675E99), C(0xA4729C)))
            {
                slope.AddBezier(198, 259, 331, 229, 366, 207, 435, 149);
                slope.AddLine(435, 149, 461, 149);
                slope.AddBezier(461, 149, 526, 210, 609, 239, 755, 261);
                slope.CloseFigure();
                g.FillPath(ridge, slope);
                using (Brush snow = new SolidBrush(C(0xC3ADD0)))
                    g.FillPolygon(snow, new Point[] { new Point(395,182),new Point(435,149),
                        new Point(461,149),new Point(504,185),new Point(466,163),new Point(470,174),
                        new Point(450,159),new Point(445,168),new Point(437,161),new Point(421,175),
                        new Point(428,164) });
            }
            Cloud(g, 324, 171, 91);
            Cloud(g, 492, 200, 125);
            City(g, random, 213, 258, 8, 0x655988, false);
            Tower(g);
            City(g, random, 234, 281, 15, 0x393F6A, true);
            City(g, random, 262, 301, 24, 0x222944, true);
            // Short parapet and a cool blue roof.
            Rect(g, 0x151E39, 0, 306, Width, 16);
            Rect(g, 0x636797, 0, 306, Width, 2);
            Rect(g, 0x343959, 0, 313, Width, 1);
            Rect(g, 0x303A5F, 0, 322, Width, Height - 322);
            for (int x = -100; x < 860; x += 74)
                Line(g, 0x222B4A, 1, x, 322, x + (x - 380) * .19f, Height);
            Rect(g, 0x252F4E, 0, 333, Width, 1);
            Rect(g, 0x202B4C, 0, 350, Width, 10);
            Rect(g, 0x737EA6, 0, 350, Width, 1);
        }
        return backdrop;
    }

    static double Ease(double value)
    {
        double u = Math.Max(0, Math.Min(1, value));
        return u * u * (3 - 2 * u);
    }

    static readonly double[,] PathKeys = {
        {0, 360, 208}, {0.32, 372, 206}, {1.24, 555, 243},
        {1.7, 602, 205}, {2.45, 210, 146}, {3.35, 210, 146},
        {4.65, 342, 182}, {5.65, 342, 182},
        {6.33, 438, 216}, {7.0, 584, 162}, {7.7, 421, 177}, {8.56, 363, 209}
    };

    static PointF Pointer(double t, Game game)
    {
        if (t >= 4.65 && t <= 5.65)
        {
            double u = Math.PI * 6 * (t - 4.65);
            return new PointF((float)(428 - 86 * Math.Cos(u)), (float)(182 + 9 * Math.Sin(u)));
        }
        int i = 1;
        while (i < PathKeys.GetLength(0) - 1 && t > PathKeys[i, 0]) ++i;
        double k = Ease((t - PathKeys[i - 1, 0]) / (PathKeys[i, 0] - PathKeys[i - 1, 0]));
        double x = PathKeys[i - 1, 1] * (1 - k) + PathKeys[i, 1] * k;
        double y = PathKeys[i - 1, 2] * (1 - k) + PathKeys[i, 2] * k;
        if (t >= 3.35 && t < 4.65)
        {
            double pat = Ease((t - 3.35) / .27) * Ease((4.65 - t) / .42);
            x += pat * (game.X * Scale + game.Face * 19 + 10 * Math.Sin(t * 15) - x);
            y += pat * (game.Y * Scale - 90 - y);
        }
        return new PointF((float)x, (float)y);
    }

    static void DrawPointer(Graphics g, PointF p)
    {
        g.TranslateTransform(p.X, p.Y);
        Point[] shape = { new Point(0,0), new Point(1,21), new Point(6,16),
            new Point(10,25), new Point(15,23), new Point(11,14), new Point(18,14) };
        using (Pen edge = new Pen(C(0x111625), 2f))
        {
            edge.LineJoin = LineJoin.Round;
            g.FillPolygon(Brushes.White, shape);
            g.DrawPolygon(edge, shape);
        }
        g.ResetTransform();
    }

    static void WriteFrame(Bitmap image, byte[] rgba, Stream stream)
    {
        Rectangle box = new Rectangle(0, 0, Width, Height);
        BitmapData data = image.LockBits(box, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            if (data.Stride != Width * 4) throw new InvalidDataException("Unexpected pixel stride");
            Marshal.Copy(data.Scan0, rgba, 0, rgba.Length);
        }
        finally { image.UnlockBits(data); }
        for (int i = 0; i < rgba.Length; i += 4)
        {
            byte blue = rgba[i];
            rgba[i] = rgba[i + 2];
            rgba[i + 2] = blue;
        }
        stream.Write(rgba, 0, rgba.Length);
    }

    public static void Render(string dir)
    {
        Directory.CreateDirectory(dir);
        Game game = new Game(Width / Scale, Baseline / Scale + 10, 8664);
        byte[] rgba = new byte[Width * Height * 4];
        using (Art art = new Art())
        using (Bitmap backdrop = Backdrop())
        using (Bitmap image = new Bitmap(Width, Height, PixelFormat.Format32bppArgb))
        using (Bitmap first = new Bitmap(Width, Height, PixelFormat.Format32bppArgb))
        using (FileStream raw = File.Create(Path.Combine(dir, "frames.rgba.deflate")))
        using (DeflateStream stream = new DeflateStream(raw, CompressionLevel.Fastest))
        {
            int ticks = 0;
            PointF mouse = Pointer(0, game);
            for (int frame = 0; frame < Count; ++frame)
            {
                while (ticks < frame * 4)
                {
                    mouse = Pointer(++ticks / 100.0, game);
                    game.Step(.01, mouse.X / Scale, mouse.Y / Scale);
                    if (ticks == 245) game.Call();
                    if (ticks == 685) game.ThrowBall();
                }
                using (Graphics g = Graphics.FromImage(image))
                {
                    g.DrawImageUnscaled(backdrop, 0, 0);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    GraphicsState state = g.Save();
                    g.TranslateTransform((float)(game.X - 240) * Scale, (float)(game.Y - 340) * Scale);
                    g.ScaleTransform(Scale, Scale);
                    art.Paint(g, game);
                    g.Restore(state);
                    DrawPointer(g, mouse);
                    // The loop opens on a fully visible dog. At the end, dissolve
                    // to the empty roof and bring the first pose back in.
                    if (frame >= Count - 12)
                    {
                        int k = frame - (Count - 12);
                        if (k >= 6) g.DrawImageUnscaled(first, 0, 0);
                        if (k != 11) using (ImageAttributes blend = new ImageAttributes())
                        {
                            ColorMatrix alpha = new ColorMatrix();
                            alpha.Matrix33 = (float)Ease((k < 6 ? k + 1 : 11 - k) / 6.0);
                            blend.SetColorMatrix(alpha);
                            g.DrawImage(backdrop, new Rectangle(0, 0, Width, Height),
                                0, 0, Width, Height, GraphicsUnit.Pixel, blend);
                        }
                    }
                }
                if (frame == 0)
                    using (Graphics g = Graphics.FromImage(first)) g.DrawImageUnscaled(image, 0, 0);
                image.Save(Path.Combine(dir, frame.ToString("D3") + ".png"), ImageFormat.Png);
                WriteFrame(image, rgba, stream);
            }
        }
    }
}
