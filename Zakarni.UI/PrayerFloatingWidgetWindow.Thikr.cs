using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Windows.Foundation;
using Windows.Graphics;
using WinRT.Interop;
using Zakarni.UI.Sky;

namespace Zakarni.UI;

/// <summary>The widget opening up for a few seconds to show a thikr, then closing again.</summary>
public sealed partial class PrayerFloatingWidgetWindow
{
    private const int OpenWidth = 560, TextWidth = 500;
    private const int ContentWidth = 620, ContentHeight = 360; // room for the longest thikr and the spring
    private const double OpenSeconds = 0.7, CloseSeconds = 0.45;

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("shell32.dll")]
    private static extern int SHQueryUserNotificationState(out int state);

    private const uint SWP_ORDER_ONLY = 0x0001 | 0x0002 | 0x0010; // keep size, place, focus

    private readonly DispatcherQueueTimer _closeTimer;
    private readonly Stopwatch _elapsed = new();
    private bool _open, _animating, _dragging, _hovering;
    private RectInt32 _from, _to;
    private SizeInt32 _smallSize;
    private PointInt32 _shift; // from the small widget's corner to the open one's

    /// <summary>Does nothing over a full-screen game, film or presentation.</summary>
    public void ShowThikr()
    {
        if (_open || _animating || _dragging) return;
        if (SHQueryUserNotificationState(out int state) == 0 && state is 2 or 3 or 4) return;

        var thikr = Thikr.Next();
        ThikrText.Text = thikr.Text;
        ThikrMeaning.Text = thikr.Meaning;
        ThikrMeaning.Visibility = Loc.IsArabic ? Visibility.Collapsed : Visibility.Visible;
        ThikrPanel.Width = TextWidth;
        ThikrPanel.Visibility = Visibility.Visible;
        EvenLines(ThikrText);
        EvenLines(ThikrMeaning);
        ThikrPanel.Measure(new Size(TextWidth, double.PositiveInfinity));
        int height = (int)ThikrPanel.DesiredSize.Height + 22; // the desired size includes the top margin

        OpenSky.Width = OpenShade.Width = ContentWidth;
        OpenSky.Height = OpenShade.Height = height + 12;
        OpenSky.Source = SkyImage.Render(ContentWidth * 2, (height + 12) * 2,
            (w, h) => ViewModel.Day.Shader(w, h, ViewModel.Hour, 40, horizon: 0.2, zoom: 1.6f, fixedX: 0.52));
        OpenSky.Visibility = Visibility.Visible;

        double scale = App.ScaleOf(this);
        var small = new RectInt32(AppWindow.Position.X, AppWindow.Position.Y, AppWindow.Size.Width, AppWindow.Size.Height);
        int openWidth = (int)(OpenWidth * scale), openHeight = (int)(height * scale);
        var area = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Nearest).WorkArea;
        int x = Fit(small.X - (openWidth - small.Width) / 2, area.X, area.Width - openWidth);
        int y = Fit(small.Y, area.Y, area.Height - openHeight);

        _smallSize = new SizeInt32(small.Width, small.Height);
        _shift = new PointInt32(x - small.X, y - small.Y);
        _open = true;
        SetWindowPos(WindowNative.GetWindowHandle(this), new IntPtr(-1), 0, 0, 0, 0, SWP_ORDER_ONLY); // in front, without taking focus
        Animate(small, new RectInt32(x, y, openWidth, openHeight));

        int words = thikr.Text.Split(' ').Length;
        _closeTimer.Interval = TimeSpan.FromSeconds(Loc.IsArabic ? 6 + words * 0.4 : 7 + words * 0.7);
        _closeTimer.Start();
    }

    /// <summary>Narrows the text as far as it goes without another line, so no word is left alone on the last one.</summary>
    private static void EvenLines(TextBlock text)
    {
        double Height(double width)
        {
            text.MaxWidth = width;
            text.Measure(new Size(width, double.PositiveInfinity));
            return text.DesiredSize.Height;
        }

        double width = TextWidth, height = Height(width);
        while (width > TextWidth / 2 && Height(width - 20) <= height) width -= 20;
        text.MaxWidth = width;
    }

    private static int Fit(int value, int start, int room) => Math.Clamp(value, start, start + Math.Max(0, room));

    /// <summary>Waits while the pointer rests on the widget, unless the person clicked to close it.</summary>
    private void CloseThikr(bool force = false)
    {
        if (!_open || _animating) return;
        if (!force && (_hovering || _dragging))
        {
            _closeTimer.Interval = TimeSpan.FromSeconds(2);
            _closeTimer.Start();
            return;
        }
        _closeTimer.Stop();
        _open = false;
        var at = AppWindow.Position; // it may have been dragged while open
        Animate(new RectInt32(at.X, at.Y, AppWindow.Size.Width, AppWindow.Size.Height),
            new RectInt32(at.X - _shift.X, at.Y - _shift.Y, _smallSize.Width, _smallSize.Height));
    }

    private void Animate(RectInt32 from, RectInt32 to)
    {
        (_from, _to) = (from, to);
        _animating = true;
        _elapsed.Restart();
        CompositionTarget.Rendering += OnFrame;
    }

    private void OnFrame(object? sender, object e)
    {
        double t = new Windows.UI.ViewManagement.UISettings().AnimationsEnabled
            ? Math.Min(1, _elapsed.Elapsed.TotalSeconds / (_open ? OpenSeconds : CloseSeconds)) : 1;
        // Opening is a soft spring that passes its size slightly and settles; closing just eases in
        double p = t >= 1 ? 1 : _open
            ? 1 - Math.Exp(-7 * t) * (Math.Cos(6 * t) + 7.0 / 6 * Math.Sin(6 * t))
            : 1 - Math.Pow(1 - t, 4);

        AppWindow.MoveAndResize(new RectInt32(
            Mix(_from.X, _to.X, p), Mix(_from.Y, _to.Y, p), Mix(_from.Width, _to.Width, p), Mix(_from.Height, _to.Height, p)));

        double scale = App.ScaleOf(this);
        Strip.Width = AppWindow.Size.Width / scale;
        Strip.Height = AppWindow.Size.Height / scale;

        double open = Math.Clamp(_open ? p : 1 - p, 0, 1);
        SkyPicture.Opacity = RowShade.Opacity = Math.Clamp(1 - open * 2.5, 0, 1);
        OpenShade.Opacity = open;
        ThikrPanel.Opacity = Math.Clamp((open - 0.5) * 2, 0, 1);

        if (t < 1) return;
        CompositionTarget.Rendering -= OnFrame;
        _animating = false;
        if (_open) return;
        ThikrPanel.Visibility = OpenSky.Visibility = Visibility.Collapsed;
        OpenSky.Source = null;
        StepBack();
    }

    private delegate IntPtr SubclassProc(IntPtr hwnd, uint msg, IntPtr w, IntPtr l, IntPtr id, IntPtr data);

    [DllImport("comctl32.dll")]
    private static extern bool SetWindowSubclass(IntPtr hwnd, SubclassProc proc, IntPtr id, IntPtr data);

    [DllImport("comctl32.dll")]
    private static extern IntPtr DefSubclassProc(IntPtr hwnd, uint msg, IntPtr w, IntPtr l);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string className, string? title);

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowPos { public IntPtr Window, After; public int X, Y, Width, Height; public uint Flags; }

    private SubclassProc? _holdContent; // kept so it is not collected while Windows still calls it

    /// <summary>
    /// Keeps the content at one size, centred behind the window. Content that resizes with the window
    /// draws a frame late, which shows as a black edge while the widget opens.
    /// </summary>
    private void HoldContent()
    {
        var content = FindWindowEx(WindowNative.GetWindowHandle(this), IntPtr.Zero, "Microsoft.UI.Content.DesktopChildSiteBridge", null);
        if (content == IntPtr.Zero) return;
        _holdContent = (hwnd, msg, w, l, _, _) =>
        {
            const uint WM_WINDOWPOSCHANGING = 0x0046, NoSizeNoMove = 0x0003;
            if (msg == WM_WINDOWPOSCHANGING)
            {
                var pos = Marshal.PtrToStructure<WindowPos>(l);
                double scale = App.ScaleOf(this);
                pos.Width = (int)(ContentWidth * scale);
                pos.Height = (int)(ContentHeight * scale);
                pos.X = (AppWindow.Size.Width - pos.Width) / 2;
                pos.Y = 0;
                pos.Flags &= ~NoSizeNoMove;
                Marshal.StructureToPtr(pos, l, false);
            }
            return DefSubclassProc(hwnd, msg, w, l);
        };
        SetWindowSubclass(content, _holdContent, 1, IntPtr.Zero);
        SetWindowPos(content, IntPtr.Zero, 0, 0, 0, 0, 0x0004 | 0x0010);
    }

    private static int Mix(int a, int b, double p) => (int)Math.Round(a + (b - a) * p);

    /// <summary>Unless it is kept above other windows, the widget goes back behind the one in use.</summary>
    private void StepBack()
    {
        if (AppWindow.Presenter is OverlappedPresenter { IsAlwaysOnTop: true }) return;
        var hwnd = WindowNative.GetWindowHandle(this);
        var front = GetForegroundWindow();
        SetWindowPos(hwnd, new IntPtr(-2), 0, 0, 0, 0, SWP_ORDER_ONLY);
        if (front != IntPtr.Zero && front != hwnd) SetWindowPos(hwnd, front, 0, 0, 0, 0, SWP_ORDER_ONLY);
    }

    private void OnShowThikr(object sender, RoutedEventArgs e) => ShowThikr();

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out PointInt32 point);

    private PointInt32 _grabbedAt, _windowAt;
    private bool _moved;

    private void OnPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (_animating || !e.GetCurrentPoint(Root).Properties.IsLeftButtonPressed) return;
        GetCursorPos(out _grabbedAt);
        _windowAt = AppWindow.Position;
        _moved = false;
        _dragging = Root.CapturePointer(e.Pointer);
    }

    private void OnPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (!_dragging) return;
        GetCursorPos(out var now);
        int dx = now.X - _grabbedAt.X, dy = now.Y - _grabbedAt.Y;
        _moved |= Math.Abs(dx) > 4 || Math.Abs(dy) > 4;
        if (_moved) AppWindow.Move(new PointInt32(_windowAt.X + dx, _windowAt.Y + dy));
    }

    private void OnPointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (!_dragging) return;
        Root.ReleasePointerCapture(e.Pointer);
        if (!_moved) CloseThikr(force: true); // a click, not a drag
    }

    private void OnPointerCaptureLost(object sender, PointerRoutedEventArgs e) => _dragging = false;

    private void OnPointerEntered(object sender, PointerRoutedEventArgs e) => _hovering = true;

    private void OnPointerExited(object sender, PointerRoutedEventArgs e) => _hovering = false;
}
