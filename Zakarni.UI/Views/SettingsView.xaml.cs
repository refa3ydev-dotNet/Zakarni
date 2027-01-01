using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Zakarni.Core.Interfaces;
using Zakarni.UI.ViewModels;

namespace Zakarni.UI.Views;

public sealed partial class SettingsView : UserControl
{
    public SettingsViewModel ViewModel { get; } = App.Services.GetRequiredService<SettingsViewModel>();

    private readonly IAudioService _audio = App.Services.GetRequiredService<IAudioService>();

    public SettingsView()
    {
        InitializeComponent();
        _audio.AdhanChanged += () => DispatcherQueue.TryEnqueue(NameListenButton);
        NameListenButton();
        ViewModel.PropertyChanged += (_, _) => SavedNote.Text = "";
    }

    public void Refresh()
    {
        Bindings.Update();
        NameListenButton();
        RedrawSelections(Body);
    }

    /// <summary>A ComboBox keeps showing its selected item's old text until it is selected again.</summary>
    private static void RedrawSelections(Panel panel)
    {
        foreach (var child in panel.Children)
        {
            if (child is Panel inner) RedrawSelections(inner);
            if (child is not ComboBox box) continue;
            int selected = box.SelectedIndex;
            box.SelectedIndex = -1;
            box.SelectedIndex = selected;
        }
    }

    private void NameListenButton() => ListenButton.Content = _audio.IsAdhanPlaying ? Loc.T("إيقاف", "Stop") : Loc.T("اسمع الأذان", "Play adhan");

    private void OnListen(object sender, RoutedEventArgs e)
    {
        if (_audio.IsAdhanPlaying) { _audio.StopAdhan(); return; }
        _audio.SetVolume(ViewModel.Volume / 100);
        _audio.PlayAdhanAsync();
    }

    private void OnVolumeChanged(object sender, RangeBaseValueChangedEventArgs e) => _audio.SetVolume(e.NewValue / 100);

    private void OnSave(object sender, RoutedEventArgs e)
    {
        ViewModel.Save();
        App.ApplySettings();
        SavedNote.Text = Loc.T("تم الحفظ", "Saved");
    }
}
