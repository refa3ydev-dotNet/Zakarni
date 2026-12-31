using CommunityToolkit.Mvvm.ComponentModel;
using Zakarni.Core.Models;

namespace Zakarni.UI.ViewModels;

/// <summary>One prayer in the row under the sky.</summary>
public partial class PrayerCardViewModel(PrayerName prayer) : ObservableObject
{
    public PrayerName Prayer { get; } = prayer;

    [ObservableProperty] private string _name = "";
    [ObservableProperty] private string _time = "--:--";
    [ObservableProperty] private bool _isActive;
}
