using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Zakarni.Core.Models;
using Zakarni.UI.Sky;
using Zakarni.UI.ViewModels;

namespace Zakarni.UI.Views;

/// <summary>Today: the live sky, the next prayer, and a slider that previews the rest of the day.</summary>
public sealed partial class HomeView : UserControl
{
    private static readonly TimeSpan GlideTime = TimeSpan.FromSeconds(1.8);
    private static readonly SolidColorBrush White = new(Colors.White);
    private static readonly SolidColorBrush Night = new(ColorHelper.FromArgb(255, 0x12, 0x28, 0x3D));
    private static readonly SolidColorBrush Clear = new(Colors.Transparent);

    private readonly Windows.UI.ViewManagement.UISettings _uiSettings = new();
    private readonly DispatcherQueueTimer _glide;
    private readonly List<Button> _cells = new();
    private DateTime _glideStart;
    private double _glideFrom, _glideTo;
    private bool _glideToNow, _syncingSlider, _isFront = true;
    private SkyDay? _pathDay;

    public MainViewModel ViewModel { get; } = App.Services.GetRequiredService<MainViewModel>();

    public HomeView()
    {
        InitializeComponent();
        _glide = DispatcherQueue.CreateTimer();
        _glide.Interval = TimeSpan.FromMilliseconds(16);
        _glide.Tick += (_, _) => GlideStep();

        foreach (var prayer in ViewModel.Prayers)
        {
            var cell = new Button
            {
                Content = prayer,
                ContentTemplate = (DataTemplate)Resources["PrayerTemplate"],
                Style = (Style)Application.Current.Resources["PlainButton"],
                Foreground = White,
                Padding = new Thickness(4, 6, 4, 8),
                HorizontalAlignment = HorizontalAlignment.Stretch
            };
            cell.Click += (_, _) => GlideTo(ViewModel.HourOf(prayer.Prayer), toNow: false);
            Grid.SetColumn(cell, _cells.Count);
            PrayerRow.ColumnDefinitions.Add(new ColumnDefinition());
            PrayerRow.Children.Add(cell);
            _cells.Add(cell);
        }

        ViewModel.Updated += Show;
        Show();
    }

    public static Brush CellText(bool active) => active ? Night : White;

    /// <summary>Stops drawing while the page or window cannot be seen.</summary>
    public bool IsLive
    {
        set => Sky.IsRunning = value;
    }

    /// <summary>Water and clouds hold still while the user works in another window.</summary>
    public bool IsFront
    {
        set
        {
            _isFront = value;
            Show();
        }
    }

    public void Refresh()
    {
        _pathDay = null;
        ViewModel.Refresh();
        Bindings.Update();
    }

    private void Show()
    {
        Sky.Show(ViewModel.Day, ViewModel.Hour, _isFront && _uiSettings.AnimationsEnabled);

        _syncingSlider = true;
        TimeSlider.Value = ViewModel.Hour;
        _syncingSlider = false;

        for (int i = 0; i < _cells.Count; i++)
        {
            var prayer = ViewModel.Prayers[i];
            _cells[i].Background = prayer.IsActive ? White : Clear;
            _cells[i].Foreground = CellText(prayer.IsActive);
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(_cells[i], $"{prayer.Name} {prayer.Time}");
        }
        if (_pathDay != ViewModel.Day) DrawPath();
    }

    private void OnPathSizeChanged(object sender, SizeChangedEventArgs e) => DrawPath();

    private void DrawPath()
    {
        if (PathLayer.ActualWidth < 1) return;
        var day = _pathDay = ViewModel.Day;

        var points = new PointCollection();
        for (int i = 0; i <= 80; i++) points.Add(At(day.Sunrise + (day.Maghrib - day.Sunrise) * i / 80));
        SunPath.Points = points;
        Place(DhuhrDot, day.Noon);
        Place(AsrDot, ViewModel.HourOf(PrayerName.Asr));

        Point At(double hour)
        {
            var (x, y) = day.SunPosition(hour, SkyPanel.Horizon);
            return new Point(x * PathLayer.ActualWidth, (1 - Math.Max(y, SkyPanel.Horizon)) * PathLayer.ActualHeight);
        }

        void Place(FrameworkElement dot, double hour)
        {
            var p = At(hour);
            Canvas.SetLeft(dot, p.X - dot.Width / 2);
            Canvas.SetTop(dot, p.Y - dot.Height / 2);
        }
    }

    private void OnTimeSliderChanged(object sender, RangeBaseValueChangedEventArgs e)
    {
        if (_syncingSlider) return;
        _glide.Stop();
        ViewModel.Preview(e.NewValue);
    }

    private void OnBackToNow(object sender, RoutedEventArgs e) => GlideTo(DateTime.Now.TimeOfDay.TotalHours, toNow: true);

    private void GlideTo(double hour, bool toNow)
    {
        (_glideFrom, _glideTo, _glideToNow, _glideStart) = (ViewModel.Hour, hour, toNow, DateTime.UtcNow);
        if (_uiSettings.AnimationsEnabled) _glide.Start();
        else ViewModel.Preview(toNow ? null : hour);
    }

    private void GlideStep()
    {
        double k = Math.Min(1, (DateTime.UtcNow - _glideStart) / GlideTime);
        if (k < 1)
        {
            ViewModel.Preview(_glideFrom + (_glideTo - _glideFrom) * k * k * (3 - 2 * k));
            return;
        }
        _glide.Stop();
        ViewModel.Preview(_glideToNow ? null : _glideTo);
    }
}
