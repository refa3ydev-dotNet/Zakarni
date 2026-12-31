using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using System;
using System.Runtime.InteropServices;
using Windows.Graphics;
using WinRT.Interop;
using Zakarni.Core.Interfaces;
using Zakarni.UI.Sky;

namespace Zakarni.UI
{
    public sealed partial class PrayerFloatingWidgetWindow : Window
    {
        public ViewModels.MainViewModel ViewModel { get; }

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private const uint WM_NCLBUTTONDOWN = 0x00A1;
        private const uint HTCAPTION = 2;

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);

        private const uint SWP_REFRESH_FRAME = 0x0020 | 0x0001 | 0x0002 | 0x0004 | 0x0010; // frame changed; keep size, place, order, focus

        private const int GWL_STYLE = -16;
        private const int WS_FRAMES = 0x00400000 | 0x00800000 | 0x00040000;
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TOOLWINDOW = 0x00000080;

        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWA_BORDER_COLOR = 34;

        private const int WidgetWidth = 450, WidgetHeight = 72;
        private (SkyDay, int)? _drawnFor;

        private const int DWMWCP_DEFAULT = 0;
        private const int DWMWCP_DONOTROUND = 1;
        private const int DWMWCP_ROUND = 2;
        private const int DWMWCP_ROUNDSMALL = 3;

        public PrayerFloatingWidgetWindow()
        {
            ViewModel = App.Services.GetRequiredService<ViewModels.MainViewModel>();
            var settings = App.Services.GetRequiredService<ISettingsService>();
            InitializeComponent();

            ExtendsContentIntoTitleBar = true;

            ConfigureWindowChrome(settings.KeepFloatingWidgetAlwaysOnTop);
            ResizeWindow();
            SetWindowIcon();
            PositionAtTopCenter();
            ApplySettings();
            ViewModel.Updated += DrawSky;

            Closed += (s, e) => ViewModel.Deactivate();
        }

        public void ApplySettings()
        {
            Root.FlowDirection = Loc.IsArabic ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
            ViewModel.Refresh();
            Bindings.Update();
            if (AppWindow.Presenter is OverlappedPresenter presenter)
                presenter.IsAlwaysOnTop = App.Services.GetRequiredService<ISettingsService>().KeepFloatingWidgetAlwaysOnTop;
            RemoveFrame();
            _drawnFor = null;
            DrawSky();
        }

        /// <summary>SetBorderAndTitleBar leaves a white dialog frame behind, so clear its style bits too.</summary>
        private void RemoveFrame()
        {
            IntPtr hwnd = WindowNative.GetWindowHandle(this);
            SetWindowLong(hwnd, GWL_STYLE, GetWindowLong(hwnd, GWL_STYLE) & ~WS_FRAMES);
            SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0, SWP_REFRESH_FRAME);
        }

        /// <summary>One still picture a minute is enough here, and costs nothing in between.</summary>
        private void DrawSky()
        {
            var minute = (ViewModel.Day, (int)(ViewModel.Hour * 60));
            if (_drawnFor == minute || !AppWindow.IsVisible && _drawnFor != null) return;
            _drawnFor = minute;
            SkyPicture.Source = SkyImage.Render(WidgetWidth * 2, WidgetHeight * 2,
                (w, h) => ViewModel.Day.Shader(w, h, ViewModel.Hour, 40, horizon: 0.2, zoom: 3, fixedX: 0.52));
        }

        private void ConfigureWindowChrome(bool alwaysOnTop)
        {
            IntPtr hwnd = WindowNative.GetWindowHandle(this);
            var windowId = Win32Interop.GetWindowIdFromWindow(hwnd);
            var appWindow = AppWindow.GetFromWindowId(windowId);

            if (appWindow.Presenter is OverlappedPresenter presenter)
            {
                presenter.SetBorderAndTitleBar(false, false);
                presenter.IsResizable = false;
                presenter.IsMaximizable = false;
                presenter.IsMinimizable = false;
                presenter.IsAlwaysOnTop = alwaysOnTop;
            }

            int exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
            SetWindowLong(hwnd, GWL_EXSTYLE, exStyle | WS_EX_TOOLWINDOW);

            int darkMode = 1;
            DwmSetWindowAttribute(
                hwnd,
                DWMWA_USE_IMMERSIVE_DARK_MODE,
                ref darkMode,
                Marshal.SizeOf<int>());

            int cornerPreference = DWMWCP_ROUND;
            DwmSetWindowAttribute(
                hwnd,
                DWMWA_WINDOW_CORNER_PREFERENCE,
                ref cornerPreference,
                Marshal.SizeOf<int>());

            int borderColor = unchecked((int)0xFFFFFFFE); // DWMWA_COLOR_NONE
            DwmSetWindowAttribute(
                hwnd,
                DWMWA_BORDER_COLOR,
                ref borderColor,
                Marshal.SizeOf<int>());
        }

        private void ResizeWindow()
        {
            double scale = App.ScaleOf(this);
            AppWindow.Resize(new SizeInt32((int)(WidgetWidth * scale), (int)(WidgetHeight * scale)));
        }

        private void SetWindowIcon()
        {
            try
            {
                var iconPath = System.IO.Path.Combine(
                    AppContext.BaseDirectory,
                    "Assets",
                    "Zakarni.ico");

                if (System.IO.File.Exists(iconPath))
                {
                    AppWindow.SetIcon(iconPath);
                }
            }
            catch
            {
            }
        }

        private void PositionAtTopCenter()
        {
            try
            {
                var display = DisplayArea.Primary;
                var workArea = display.WorkArea;

                const int margin = 16;

                int x = workArea.X + (workArea.Width - AppWindow.Size.Width) / 2;
                int y = workArea.Y + margin;

                AppWindow.Move(new PointInt32(x, y));
            }
            catch
            {
            }
        }

        private void OnPointerPressed(object sender, PointerRoutedEventArgs e)
        {
            var properties = e.GetCurrentPoint(Content).Properties;

            if (properties.IsLeftButtonPressed)
            {
                var hwnd = WindowNative.GetWindowHandle(this);
                ReleaseCapture();
                SendMessage(hwnd, WM_NCLBUTTONDOWN, (IntPtr)HTCAPTION, IntPtr.Zero);
            }
        }
    }
}
