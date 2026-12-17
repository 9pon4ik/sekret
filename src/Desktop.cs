using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

// The only window is a tiny per-pixel-alpha sprite. It never acquires focus,
// hooks an input device, changes a cursor position, or receives normal clicks.
internal sealed class Desktop : NativeWindow, IDisposable
{
    const int ExStyles = 0x80000 | 0x20 | 0x8 | 0x80 | 0x08000000;
    const string SignalName = @"Local\Sekret.App.8664.Call.v1";
    static readonly double[] Scales = { .44, .62, .86 };
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    readonly Stopwatch watch = new Stopwatch();
    readonly ApplicationContext loop = new ApplicationContext();
    readonly ToolStripMenuItem[] sizes = new ToolStripMenuItem[3];
    readonly EventWaitHandle signal;
    readonly bool smoke;
    Icon icon;
    NotifyIcon tray;
    ContextMenuStrip menu;
    ToolStripMenuItem pause;
    Art art;
    Game game;
    Layer layer;
    Rectangle area, bounds;
    int scaleIndex = 1;
    double previous, checkFullScreen;
    bool paused, hiddenByApp, visible, quitting;
    Exception failure;
    double Scale { get { return Scales[scaleIndex]; } }

    internal static void Run(bool smoke, string reportPath)
    {
        bool first = true;
        using (var call = smoke ? null : new EventWaitHandle(false, EventResetMode.AutoReset, SignalName, out first))
        {
            if (!first) { call.Set(); return; }
            IntPtr hwnd;
            using (var desktop = new Desktop(smoke, call))
            {
                desktop.Start();
                hwnd = desktop.Handle;
                Application.Run(desktop.loop);
                if (desktop.failure != null)
                    throw new InvalidOperationException("Сбой анимации Секрета.", desktop.failure);
                if (smoke && desktop.smokeStage != 4)
                    throw new InvalidOperationException("Проверка прервана.");
            }
            if (smoke)
            {
                if (IsWindow(hwnd)) throw new InvalidOperationException("Окно не закрылось.");
                File.WriteAllText(reportPath, "PASS\r\nlayered, topmost, no-activate, click-through (opaque pixel), movement, pause, resume, close\r\n");
            }
        }
    }

    Desktop(bool smoke, EventWaitHandle signal)
    {
        this.smoke = smoke;
        this.signal = signal;
    }

    void Start()
    {
        CreateHandle(new CreateParams {
            Caption = "Секрет", Style = unchecked((int)0x80000000), ExStyle = ExStyles,
            Width = 1, Height = 1
        });
        art = new Art();
        SetArea(Screen.FromPoint(Cursor.Position));
        SetUpTray();
        timer.Interval = 15;
        timer.Tick += Tick;
        watch.Start();
        timer.Start();
    }

    void SetUpTray()
    {
        menu = new ContextMenuStrip();
        menu.Items.Add("Позвать Секрета", null, delegate { Wake(); game.Call(); });
        menu.Items.Add("Бросить мячик", null, delegate { Wake(); game.ThrowBall(); });
        menu.Items.Add("Показать трюк", null, delegate { Wake(); game.Trick(); });
        menu.Items.Add(new ToolStripSeparator());
        var calm = new ToolStripMenuItem("Спокойный режим") { CheckOnClick = true };
        calm.CheckedChanged += delegate { game.Calm = calm.Checked; };
        menu.Items.Add(calm);
        var size = new ToolStripMenuItem("Размер");
        string[] labels = { "Маленький", "Обычный", "Большой" };
        for (int i = 0; i < sizes.Length; i++)
        {
            int choice = i;
            sizes[i] = new ToolStripMenuItem(labels[i]) { Checked = i == scaleIndex };
            sizes[i].Click += delegate {
                if (choice == scaleIndex) return;
                sizes[scaleIndex].Checked = false;
                scaleIndex = choice;
                sizes[choice].Checked = true;
                SetArea(Screen.FromPoint(Cursor.Position));
            };
            size.DropDownItems.Add(sizes[i]);
        }
        menu.Items.Add(size);
        pause = new ToolStripMenuItem("Пауза и скрыть");
        pause.Click += delegate { SetPaused(!paused); };
        menu.Items.Add(pause);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Выход", null, delegate { Stop(); });
        icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? (Icon)SystemIcons.Application.Clone();
        tray = new NotifyIcon {
            Icon = icon, Text = "Секрет  •  Двойной щелчок — позвать",
            ContextMenuStrip = menu, Visible = !smoke
        };
        tray.MouseDoubleClick += delegate(object sender, MouseEventArgs e) {
            if (e.Button == MouseButtons.Left) { Wake(); game.Call(); }
        };
    }

    void SetArea(Screen screen)
    {
        bounds = screen.Bounds;
        area = screen.WorkingArea;
        if (area.Width <= 0 || area.Height <= 0) area = bounds;
        double width = area.Width / Scale, height = area.Height / Scale;
        if (game == null) game = new Game(width, height, smoke ? 123 : Environment.TickCount);
        else game.Resize(width, height);
        if (layer == null || layer.Scale != Scale)
        {
            if (layer != null) layer.Dispose();
            layer = new Layer(Scale);
        }
        checkFullScreen = 0;
    }

    void Wake()
    {
        if (paused) SetPaused(false);
    }

    void SetPaused(bool value)
    {
        paused = value; if(!value)game.ResetPointer();
        pause.Text = value ? "Продолжить" : "Пауза и скрыть";
        if (value) Hide();
        previous = watch.Elapsed.TotalSeconds;
        timer.Interval = value ? 150 : 15;
    }

    void Hide()
    {
        if (visible) ShowWindow(Handle, 0);
        visible = false;
    }

    void Tick(object sender, EventArgs e)
    {
        if (quitting) return;
        try
        {
            if (signal != null && signal.WaitOne(0)) { Wake(); game.Call(); }
            double now = watch.Elapsed.TotalSeconds;
            double dt = Math.Min(.066, now - previous);
            previous = now;
            if (smoke && now > 5) throw new TimeoutException("Таймаут проверки окна, шаг " + smokeStage);
            if (paused)
            {
                if (smoke) CheckPause(now);
                return;
            }

            Point p = Cursor.Position;
            if (!smoke && (!bounds.Contains(p) || now >= checkFullScreen))
            {
                Screen screen = Screen.FromPoint(p);
                if (bounds != screen.Bounds || area != screen.WorkingArea) SetArea(screen);
                bool covered = CoversMonitor(bounds); if (hiddenByApp && !covered) game.ResetPointer(); hiddenByApp = covered;
                checkFullScreen = now + .25;
            }
            if (hiddenByApp) { Hide(); timer.Interval = 200; return; }
            double mx = (p.X - area.X) / Scale;
            double my = (p.Y - area.Y) / Scale;
            if (smoke) { mx = area.Width * .78 / Scale; my = area.Height * .66 / Scale; }
            game.Step(dt, mx, my);
            Point dest = new Point(
                area.X + (int)Math.Round((game.X - 240) * Scale),
                area.Y + (int)Math.Round((game.Y - 340) * Scale));
            layer.Render(Handle, dest, art, game);
            if (!visible)
            {
                // HWND_TOPMOST, no reposition, no resize, no activation, show.
                if (!SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x53))
                    throw new Win32Exception();
                visible = true;
            }
            timer.Interval = game.Resting && !smoke ? 40 : 15;
            if (smoke) CheckFrame(now, dest);
        }
        catch (Exception ex) { failure = ex; Stop(); }
    }

    // Test the foreground client area, not extended frame bounds. A maximized
    // window with a title bar or a visible taskbar leaves monitor pixels free.
    static bool CoversMonitor(Rectangle monitor)
    {
        IntPtr fg = GetForegroundWindow();
        if (fg == IntPtr.Zero || fg == GetShellWindow()) return false;
        var name = new StringBuilder(128);
        GetClassName(fg, name, name.Capacity);
        switch (name.ToString())
        {
            case "Progman": case "WorkerW": case "Shell_TrayWnd": case "Shell_SecondaryTrayWnd":
                return false;
        }
        Rect client;
        Point start = Point.Empty;
        if (!GetClientRect(fg, out client) || !ClientToScreen(fg, ref start)) return false;
        return start.X <= monitor.Left && start.Y <= monitor.Top &&
               start.X + client.Right >= monitor.Right && start.Y + client.Bottom >= monitor.Bottom;
    }

    int smokeStage;
    Point initial;
    double stageAt;
    double frozenX, frozenY;

    void CheckFrame(double now, Point dest)
    {
        Rect rect;
        if (!IsWindowVisible(Handle) || !GetWindowRect(Handle, out rect) ||
            dest.X != rect.Left || dest.Y != rect.Top)
            throw new InvalidOperationException("Положение окна не совпадает с моделью.");
        if (smokeStage == 0)
        {
            if ((GetWindowLong(Handle, -20) & ExStyles) != ExStyles)
                throw new InvalidOperationException("Флаги прозрачного окна не установлены.");
            initial = dest;
            smokeStage = 1;
            game.Call();
        }
        else if (smokeStage == 1 && now >= .85)
        {
            if (Math.Abs(dest.X - initial.X) + Math.Abs(dest.Y - initial.Y) < 3) return;
            Point pt = layer.OpaquePoint(dest, bounds);
            if (WindowFromPoint(pt) == Handle) throw new InvalidOperationException("Окно перехватывает мышь.");
            frozenX = game.X; frozenY = game.Y;
            stageAt = now;
            smokeStage = 2;
            pause.PerformClick();
        }
        else if (smokeStage == 3 && now - stageAt >= .55)
        {
            smokeStage = 4;
            Stop();
        }
    }

    void CheckPause(double now)
    {
        if (smokeStage != 2 || IsWindowVisible(Handle) || game.X != frozenX || game.Y != frozenY)
            throw new InvalidOperationException("Пауза не скрыла либо не остановила питомца.");
        if (now - stageAt >= .25)
        {
            smokeStage = 3;
            stageAt = now;
            pause.PerformClick();
        }
    }

    protected override void WndProc(ref Message m)
    {
        switch (m.Msg)
        {
            case 0x84: m.Result = new IntPtr(-1); return; // HTTRANSPARENT
            case 0x21: m.Result = new IntPtr(3); return;  // MA_NOACTIVATE
            case 0x10: Stop(); return;
            case 0x11: m.Result = new IntPtr(1); return;
            case 0x16: if (m.WParam != IntPtr.Zero) Stop(); return;
            case 0x7E: case 0x1A: case 0x2E0: checkFullScreen = 0; break;
        }
        base.WndProc(ref m);
    }

    void Stop()
    {
        if (quitting) return;
        quitting = true;
        timer.Stop();
        loop.ExitThread();
    }

    public void Dispose()
    {
        timer.Dispose();
        if (tray != null) { tray.Visible = false; tray.Dispose(); }
        if (menu != null) menu.Dispose();
        if (icon != null) icon.Dispose();
        if (Handle != IntPtr.Zero) DestroyHandle();
        if (layer != null) layer.Dispose();
        if (art != null) art.Dispose();
        loop.Dispose();
    }

    // One top-down PArgb DIB is shared between GDI+ and UpdateLayeredWindow.
    // Only the small sprite surface is uploaded; no screen pixels are read.
    sealed class Layer : IDisposable
    {
        public readonly double Scale;
        readonly Size size;
        IntPtr dc, dib, original, bits;
        Bitmap bitmap;
        Graphics g;

        public Layer(double scale)
        {
            Scale = scale;
            size = new Size((int)Math.Ceiling(480 * scale), (int)Math.Ceiling(440 * scale));
            try
            {
                dc = CreateCompatibleDC(IntPtr.Zero);
                if (dc == IntPtr.Zero) throw new Win32Exception();
                var header = new DibHeader { Length = 40, Width = size.Width, Height = -size.Height,
                    Planes = 1, Bits = 32 };
                dib = CreateDIBSection(dc, ref header, 0, out bits, IntPtr.Zero, 0);
                if (dib == IntPtr.Zero || bits == IntPtr.Zero) throw new Win32Exception();
                original = SelectObject(dc, dib);
                if (original == IntPtr.Zero) throw new Win32Exception();
                bitmap = new Bitmap(size.Width, size.Height, size.Width * 4, PixelFormat.Format32bppPArgb, bits);
                g = Graphics.FromImage(bitmap);
                g.PageUnit = GraphicsUnit.Pixel;
                g.ScaleTransform((float)Scale, (float)Scale);
            }
            catch { Dispose(); throw; }
        }

        public void Render(IntPtr hwnd, Point dest, Art art, Game game)
        {
            g.Clear(Color.Transparent);
            GraphicsState state = g.Save();
            try { art.Paint(g, game); }
            finally { g.Restore(state); }
            g.Flush(FlushIntention.Sync);
            var blend = new Blend { ConstantAlpha = 255, AlphaFormat = 1 };
            Point origin = Point.Empty;
            Size extent = size;
            if (!UpdateLayeredWindow(hwnd, IntPtr.Zero, ref dest, ref extent, dc,
                                     ref origin, 0, ref blend, 2)) throw new Win32Exception();
        }

        public Point OpaquePoint(Point dest, Rectangle bounds)
        {
            for (int y = (int)(210 * Scale); y < 332 * Scale; y += 2)
                for (int x = (int)(175 * Scale); x < 305 * Scale; x += 2)
                {
                    if (Marshal.ReadByte(bits, (y * size.Width + x) * 4 + 3) < 230) continue;
                    Point pt = new Point(dest.X + x, dest.Y + y);
                    if (bounds.Contains(pt)) return pt;
                }
            throw new InvalidOperationException("Нет видимых пикселей питомца в тестовом кадре.");
        }

        public void Dispose()
        {
            if (g != null) { g.Dispose(); g = null; }
            if (bitmap != null) { bitmap.Dispose(); bitmap = null; }
            if (original != IntPtr.Zero) { SelectObject(dc, original); original = IntPtr.Zero; }
            if (dib != IntPtr.Zero) { DeleteObject(dib); dib = IntPtr.Zero; }
            if (dc != IntPtr.Zero) { DeleteDC(dc); dc = IntPtr.Zero; }
        }
    }

    [StructLayout(LayoutKind.Sequential)] struct Rect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] struct Blend { public byte Op, Flags, ConstantAlpha, AlphaFormat; }
    [StructLayout(LayoutKind.Sequential)] struct DibHeader
    {
        public int Length, Width, Height;
        public short Planes, Bits;
        public int Compression, ImageSize, XRes, YRes, Used, Important;
    }
    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd, int cmd);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point pt);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd, out Rect rect);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr hwnd, out Rect rect);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr hwnd, ref Point pt);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hwnd, int index);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int GetClassName(IntPtr hwnd, StringBuilder name, int capacity);
    [DllImport("user32.dll", SetLastError = true)]
    static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int w, int h, int flags);
    [DllImport("user32.dll", SetLastError = true)]
    static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr target, ref Point dst, ref Size size,
        IntPtr dc, ref Point origin, int key, ref Blend blend, int flags);
    [DllImport("gdi32.dll", SetLastError = true)]
    static extern IntPtr CreateDIBSection(IntPtr dc, ref DibHeader header, int usage, out IntPtr bits,
        IntPtr section, int offset);
    [DllImport("gdi32.dll", SetLastError = true)] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll", SetLastError = true)] static extern IntPtr SelectObject(IntPtr dc, IntPtr bmp);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
}
