using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Zakarni.Core.Models;
using Zakarni.Core.Services;

namespace Zakarni.UI.ViewModels;

/// <summary>Shows one thikr at a time and counts it down. Counts start over each day.</summary>
public partial class AthkarViewModel : ObservableObject
{
    private static readonly string[] Filters = { "All", "Fajr", "Dhuhr", "Asr", "Maghrib", "Isha" };

    private readonly AthkarService _athkar;
    private readonly Dictionary<string, int> _done = new();
    private DateTime _day = DateTime.Today;
    private List<AthkarItem> _items = new();
    private int _index;

    [ObservableProperty] private int _tab = DateTime.Now.Hour < 12 ? 0 : 1;
    [ObservableProperty] private int _filterIndex;
    [ObservableProperty] private string _text = "";
    [ObservableProperty] private string _description = "";
    [ObservableProperty] private string _count = "";
    [ObservableProperty] private string _countLabel = "";
    [ObservableProperty] private string _progress = "";
    [ObservableProperty] private bool _isDone;
    [ObservableProperty] private bool _hasPrevious;
    [ObservableProperty] private bool _hasNext;
    [ObservableProperty] private IReadOnlyList<ThikrMark> _marks = Array.Empty<ThikrMark>();

    public AthkarViewModel(AthkarService athkar)
    {
        _athkar = athkar;
        Load();
    }

    partial void OnTabChanged(int value) => Load();
    partial void OnFilterIndexChanged(int value) => Load();

    private void Load()
    {
        var filter = Filters[Math.Clamp(FilterIndex, 0, Filters.Length - 1)];
        _items = (Tab switch
        {
            0 => _athkar.GetMorningAthkar(),
            1 => _athkar.GetEveningAthkar(),
            _ => _athkar.GetAfterPrayerAthkar().Where(a => filter == "All" || a.SubCategory == "All" || a.SubCategory == filter)
        }).OrderBy(a => a.Order).ToList();
        _index = 0;
        Refresh();
    }

    private int Done(AthkarItem item) => _done.GetValueOrDefault(item.Text);

    public void Refresh()
    {
        if (_day != DateTime.Today)
        {
            _day = DateTime.Today;
            _done.Clear();
        }

        var item = _items[_index];
        int left = item.Count - Done(item);
        Text = item.Text;
        Description = item.Description;
        IsDone = left <= 0;
        Count = IsDone ? Loc.T("تم", "Done") : Loc.Number(left);
        CountLabel = IsDone ? "" : Loc.T("متبقي", "left");
        Progress = Loc.T($"الذكر {Loc.Number(_index + 1)} من {Loc.Number(_items.Count)}", $"Thikr {_index + 1} of {_items.Count}");
        HasPrevious = _index > 0;
        HasNext = _index < _items.Count - 1;
        Marks = _items.Select((a, i) => new ThikrMark(Done(a) >= a.Count, i == _index)).ToList();
    }

    [RelayCommand]
    private void Tap()
    {
        var item = _items[_index];
        if (Done(item) < item.Count) _done[item.Text] = Done(item) + 1;
        Refresh();
    }

    [RelayCommand]
    private void Next()
    {
        if (HasNext) _index++;
        Refresh();
    }

    [RelayCommand]
    private void Previous()
    {
        if (HasPrevious) _index--;
        Refresh();
    }
}

public sealed record ThikrMark(bool IsDone, bool IsCurrent);
