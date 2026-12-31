using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Graphics;
using Zakarni.UI.Sky;

namespace Zakarni.UI
{
    public sealed partial class MainWindow : Window
    {
        private const int DefaultWidth = 1280, DefaultHeight = 860, MinWidth = 980, MinHeight = 680;
        private string _page = "Home";

        public MainWindow()
        {
            InitializeComponent();

            var icon = System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "Zakarni.ico");
            if (System.IO.File.Exists(icon)) AppWindow.SetIcon(icon);

            ExtendsContentIntoTitleBar = true;
            SetTitleBar(DragArea);
            // The strip behind the caption buttons is always dark sky, in both themes
            var bar = AppWindow.TitleBar;
            bar.ButtonForegroundColor = bar.ButtonHoverForegroundColor = bar.ButtonPressedForegroundColor = Colors.White;
            bar.ButtonInactiveForegroundColor = ColorHelper.FromArgb(255, 0xCC, 0xD9, 0xE4);
            bar.ButtonHoverBackgroundColor = ColorHelper.FromArgb(0x33, 255, 255, 255);
            bar.ButtonPressedBackgroundColor = ColorHelper.FromArgb(0x22, 255, 255, 255);

            SizeToScreen();
            AppWindow.Closing += OnClosing;
            Activated += (_, e) => Home.IsFront = e.WindowActivationState != WindowActivationState.Deactivated;
            VisibilityChanged += (_, _) => UpdateSkyActivity();
            AppWindow.Changed += (_, args) => { if (args.DidPresenterChange || args.DidVisibilityChange || args.DidSizeChange) UpdateSkyActivity(); };

            ApplyLanguage();
            HomeNav.IsChecked = true;
        }

        /// <summary>Re-reads every text after a language change.</summary>
        public void ApplyLanguage()
        {
            var direction = Loc.IsArabic ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
            if (Root.FlowDirection != direction)
            {
                // Remount: flipping direction in place leaves some already drawn text mirrored
                Content = null;
                Root.FlowDirection = direction;
                Content = Root;
                SetTitleBar(DragArea);
            }
            Title = Loc.T("ذكرني", "Zakarni");
            Bindings.Update();
            Home.Refresh();
            Quran.Refresh();
            Athkar.Refresh();
            Habits.Refresh();
            Settings.Refresh();
            DrawStrip();
        }

        private void SizeToScreen()
        {
            double scale = App.ScaleOf(this);
            var area = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Primary).WorkArea;
            int width = Math.Min((int)(DefaultWidth * scale), area.Width), height = Math.Min((int)(DefaultHeight * scale), area.Height);
            AppWindow.MoveAndResize(new RectInt32(area.X + (area.Width - width) / 2, area.Y + (area.Height - height) / 2, width, height));
            if (AppWindow.Presenter is OverlappedPresenter presenter)
            {
                presenter.PreferredMinimumWidth = Math.Min((int)(MinWidth * scale), area.Width);
                presenter.PreferredMinimumHeight = Math.Min((int)(MinHeight * scale), area.Height);
            }
        }

        private void OnNavigate(object sender, RoutedEventArgs e)
        {
            _page = (string)((FrameworkElement)sender).Tag;
            Home.Visibility = Show("Home");
            Pages.Visibility = _page == "Home" ? Visibility.Collapsed : Visibility.Visible;
            Quran.Visibility = Show("Quran");
            Athkar.Visibility = Show("Athkar");
            Habits.Visibility = Show("Habits");
            Settings.Visibility = Show("Settings");
            if (_page == "Athkar") Athkar.Refresh(); // a new day clears the counts
            UpdateSkyActivity();
            DrawStrip();

            Visibility Show(string page) => _page == page ? Visibility.Visible : Visibility.Collapsed;
        }

        private void UpdateSkyActivity()
        {
            bool minimized = AppWindow.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Minimized };
            Home.IsLive = _page == "Home" && AppWindow.IsVisible && !minimized;
        }

        private void OnStripSizeChanged(object sender, SizeChangedEventArgs e) => DrawStrip();

        private void DrawStrip()
        {
            if (Pages.Visibility == Visibility.Collapsed || Pages.ActualWidth < 1) return;
            var home = Home.ViewModel;
            StripSky.Source = SkyImage.Render((int)Pages.ActualWidth, 88, (w, h) => home.Day.Shader(w, h, home.Hour, 40, horizon: -0.3, zoom: 1.6f));
        }

        private void OnClosing(AppWindow sender, AppWindowClosingEventArgs args)
        {
            // Closing always falls back to the widget; the window is kept because WinUI cannot safely recreate it
            args.Cancel = true;
            Quran.Pause();
            AppWindow.Hide();
            App.ShowFloatingWidget();
        }
    }
}
