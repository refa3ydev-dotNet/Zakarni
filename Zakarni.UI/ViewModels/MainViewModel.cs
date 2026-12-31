using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Media;
using Zakarni.Core.Interfaces;
using Zakarni.Core.Models;
using Zakarni.Core.Services;
using Zakarni.UI.Sky;

namespace Zakarni.UI.ViewModels;

/// <summary>Prayer times, countdown and sky position, for the Today page and the floating widget.</summary>
public partial class MainViewModel : ObservableObject
{
    private static readonly TimeSpan PrayNow = TimeSpan.FromMinutes(5);

    // Countdown tints, taken from the sky itself: clear day, sunset for the last hour, sunlight at the adhan
    private static readonly SolidColorBrush Ample = new(ColorHelper.FromArgb(255, 0xBF, 0xE6, 0xDC));
    private static readonly SolidColorBrush Soon = new(ColorHelper.FromArgb(255, 0xFF, 0xB3, 0x94));
    private static readonly SolidColorBrush Adhan = new(ColorHelper.FromArgb(255, 0xFF, 0xD5, 0x8A));

    private static DateTime _lastHourReminder = DateTime.MinValue; // shared: the widget and main window both run this

    private readonly ISettingsService _settings;
    private readonly ScheduleTimerService _scheduler;
    private readonly ILocationService _locations;
    private readonly DispatcherQueue _dispatcher;
    private readonly DispatcherQueueTimer _clock;
    private PrayerTimeData? _data;
    private LocationInfo? _location;
    private double? _previewHour;

    public IReadOnlyList<PrayerCardViewModel> Prayers { get; } =
        Enum.GetValues<PrayerName>().Select(p => new PrayerCardViewModel(p)).ToList();

    [ObservableProperty] private string _title = "";
    [ObservableProperty] private string _adhanLine = "";
    [ObservableProperty] private string _remaining = "";
    [ObservableProperty] private Brush _countdownTint = Ample;
    [ObservableProperty] private string _clockLine = "";
    [ObservableProperty] private string _dateLine = "";
    [ObservableProperty] private string _locationText = "";
    [ObservableProperty] private bool _isPreviewing;

    [ObservableProperty] private string _widgetNote = "";
    [ObservableProperty] private string _widgetCountdown = "";

    public SkyDay Day { get; private set; } = SkyDay.Default;

    /// <summary>Hour of day the sky shows: now, or the time being previewed.</summary>
    public double Hour => _previewHour ?? DateTime.Now.TimeOfDay.TotalHours;

    /// <summary>Raised after the texts and <see cref="Hour"/> change.</summary>
    public event Action? Updated;

    public MainViewModel(ILocationService locations, ISettingsService settings, ScheduleTimerService scheduler)
    {
        _locations = locations;
        _settings = settings;
        _scheduler = scheduler;
        _dispatcher = App.UIDispatcher ?? DispatcherQueue.GetForCurrentThread();

        _scheduler.Tick += OnSchedulerTick;
        _clock = _dispatcher.CreateTimer();
        _clock.Interval = TimeSpan.FromSeconds(1);
        _clock.Tick += (_, _) => { Refresh(); RemindOneHourBefore(); };
        _clock.Start();
        _ = LoadLocationAsync();
        Refresh();
    }

    /// <summary>Call when the window closes, so the scheduler lets go of this instance.</summary>
    public void Deactivate()
    {
        _scheduler.Tick -= OnSchedulerTick;
        _clock.Stop();
    }

    /// <param name="hour">Hour of day to preview, or null to return to the present.</param>
    public void Preview(double? hour)
    {
        _previewHour = hour;
        Refresh();
    }

    public double HourOf(PrayerName prayer) => _data?.TimeFor(prayer).TimeOfDay.TotalHours ?? Hour;

    private async Task LoadLocationAsync()
    {
        var location = await _locations.GetCurrentLocationAsync();
        _dispatcher.TryEnqueue(() => { _location = location; UpdateDay(); Refresh(); });
    }

    private void OnSchedulerTick(PrayerTimeData data) => _dispatcher.TryEnqueue(() => { _data = data; UpdateDay(); });

    private void UpdateDay()
    {
        if (_data != null) Day = SkyDay.From(_data, _location?.Latitude ?? SkyDay.Default.Latitude);
    }

    public void Refresh()
    {
        IsPreviewing = _previewHour != null;
        LocationText = DescribeLocation();

        var today = _data?.Date ?? DateTime.Today;
        var now = _previewHour is { } h ? today.AddSeconds(Math.Round(h * 3600)) : DateTime.Now;
        ClockLine = $"{(IsPreviewing ? Loc.T("معاينة الساعة", "Preview at") : Loc.T("الوقت الآن", "Now"))} {Loc.Time(now)}";
        DateLine = Loc.HijriDate(today);
        foreach (var card in Prayers) card.Name = Loc.Prayer(card.Prayer);

        if (_data == null)
        {
            Title = Loc.T("ذكرني", "Zakarni");
            AdhanLine = Loc.T("جارٍ تحميل المواقيت", "Loading prayer times");
            Remaining = WidgetCountdown = "";
            WidgetNote = AdhanLine;
            Updated?.Invoke();
            return;
        }

        var (previous, previousTime, next, nextTime) = Around(_data, now);
        bool isNow = previous != PrayerName.Sunrise && now - previousTime < PrayNow;
        var shown = isNow ? previous : next;
        var shownTime = isNow ? previousTime : nextTime;
        var left = nextTime - now;

        Title = Loc.Prayer(shown);
        AdhanLine = shown == PrayerName.Sunrise
            ? Loc.T($"الساعة {Loc.Time(shownTime)}", $"At {Loc.Time(shownTime)}")
            : isNow ? CalledAt(shownTime) + Loc.T($"، و{Loc.Prayer(next)} بعد {Loc.Duration(left)}", $", {Loc.Prayer(next)} in {Loc.Duration(left)}")
            : Loc.T($"الأذان الساعة {Loc.Time(shownTime)}", $"Adhan at {Loc.Time(shownTime)}");
        Remaining = isNow
            ? AdhanNow
            : Loc.T($"باقي {Loc.Duration(left)}", $"{Loc.Duration(left)} left");

        WidgetNote = isNow ? CalledAt(shownTime)
            : left < TimeSpan.FromHours(1) && previous != PrayerName.Sunrise
                ? Loc.T($"صليت {Loc.Prayer(previous)}؟", $"Did you pray {Loc.Prayer(previous)}?")
                : Loc.Time(shownTime);
        WidgetCountdown = isNow ? AdhanNow : Loc.Duration(left);
        CountdownTint = isNow ? Adhan : left < TimeSpan.FromHours(1) ? Soon : Ample;

        foreach (var card in Prayers)
        {
            card.Time = Loc.ShortTime(_data.TimeFor(card.Prayer));
            card.IsActive = card.Prayer == shown;
        }
        Updated?.Invoke();
    }

    private static string AdhanNow => Loc.T("الأذان الآن", "Adhan now");

    /// <summary>Past tense, so a prayer that has just come in does not read as still ahead.</summary>
    private static string CalledAt(DateTime time) => Loc.T($"أذّن الساعة {Loc.Time(time)}", $"Called at {Loc.Time(time)}");

    /// <summary>The prayers on either side of a moment, crossing midnight where needed.</summary>
    private static (PrayerName Previous, DateTime PreviousTime, PrayerName Next, DateTime NextTime) Around(PrayerTimeData data, DateTime now)
    {
        var previous = (PrayerName.Isha, data.Isha.AddDays(-1));
        foreach (var prayer in Enum.GetValues<PrayerName>())
        {
            var time = data.TimeFor(prayer);
            if (time > now) return (previous.Item1, previous.Item2, prayer, time);
            previous = (prayer, time);
        }
        return (previous.Item1, previous.Item2, PrayerName.Fajr, data.Fajr.AddDays(1));
    }

    private string DescribeLocation() => _location?.City switch
    {
        null => "",
        "GPS Location" => Loc.T("موقعك الحالي", "Your location"),
        "Mecca (Fallback)" => Loc.T("مكة (تعذّر تحديد موقعك)", "Mecca (your location is unavailable)"),
        var city => city
    };

    private void RemindOneHourBefore()
    {
        if (_data == null) return;
        var now = DateTime.Now;
        var (previous, _, next, nextTime) = Around(_data, now);
        var left = (nextTime - now).TotalMinutes;
        if (previous == PrayerName.Sunrise || left is > 60 or <= 59 || (now - _lastHourReminder).TotalMinutes < 2) return;

        _lastHourReminder = now;
        _scheduler.TriggerReminder(
            Loc.T("تذكير بالصلاة", "Prayer Reminder"),
            Loc.T($"هل صليت {Loc.Prayer(previous)}؟ باقي أقل من ساعة على {Loc.Prayer(next)}.",
                  $"Did you pray {Loc.Prayer(previous)}? Less than an hour left until {Loc.Prayer(next)}."));
    }

    [RelayCommand]
    private void ShowApp() => App.ShowMainWindow();

    [RelayCommand]
    private void MuteNextAdhan() => _scheduler.MuteNextAdhan = true;

    [RelayCommand]
    private void ExitApp() => App.ExitApplication();
}
