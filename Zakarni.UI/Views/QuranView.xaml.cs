using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Windows.Media.Core;
using Windows.Media.Playback;
using Zakarni.Core.Models;
using Zakarni.UI.ViewModels;

namespace Zakarni.UI.Views;

/// <summary>Surah list, reading page and recitation in one place.</summary>
public sealed partial class QuranView : UserControl
{
    private readonly MediaPlayer _player = new();
    private QuranAyah? _playing;

    public QuranViewModel ViewModel { get; } = App.Services.GetRequiredService<QuranViewModel>();

    public QuranView()
    {
        InitializeComponent();
        ViewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(QuranViewModel.SelectedSurah)) _ = OpenAsync(ViewModel.SelectedSurah);
            if (e.PropertyName is nameof(QuranViewModel.FilteredSurahs)) SurahList.SelectedItem = ViewModel.SelectedSurah;
        };
        _player.PlaybackSession.PlaybackStateChanged += (_, _) => DispatcherQueue.TryEnqueue(ShowPlayer);
        _player.MediaEnded += (_, _) => DispatcherQueue.TryEnqueue(() => { _playing = null; ShowPlayer(); });
        _ = OpenAsync(ViewModel.SelectedSurah);
        ShowPlayer();
    }

    /// <summary>Appends the ayah-end ornament, which the Quran font draws around the number.</summary>
    public static string WithMarker(string text, int number)
    {
        var digits = string.Concat(number.ToString().Select(c => (char)('٠' + (c - '0'))));
        return $"{text} \u06DD{digits}";
    }

    public Visibility HasText(string text) => string.IsNullOrEmpty(text) ? Visibility.Collapsed : Visibility.Visible;

    public void Refresh()
    {
        Bindings.Update();
        SurahList.ItemsSource = null; // rebuild rows so the surah names change language
        SurahList.ItemsSource = ViewModel.FilteredSurahs;
        SurahList.SelectedItem = ViewModel.SelectedSurah;
        ShowTitle();
        ShowPlayer();
    }

    public void Pause() => _player.Pause();

    private void OnSurahSelected(object sender, SelectionChangedEventArgs e)
    {
        // Filtering clears the selection; keep the open surah in that case
        if (SurahList.SelectedItem is QuranSurah surah) ViewModel.SelectedSurah = surah;
    }

    private async Task OpenAsync(QuranSurah? surah)
    {
        if (surah == null) return;
        _player.Source = null;
        _playing = null;
        ShowTitle();
        Basmalah.Visibility = surah.Number is 1 or 9 ? Visibility.Collapsed : Visibility.Visible;
        AyahList.ItemsSource = surah.Ayahs;
        AyahList.SelectedItem = surah.Ayahs.FirstOrDefault();
        if (AyahList.SelectedItem != null) AyahList.ScrollIntoView(AyahList.SelectedItem);
        ShowPlayer();
        await ViewModel.FetchSurahDetailsAsync(surah);
    }

    private void ShowTitle()
    {
        if (ViewModel.SelectedSurah is { } s) SurahTitle.Text = $"{Loc.T("سورة", "Surah")} {Loc.SurahName(s.Name, s.EnglishName)}";
    }

    private void OnAyahSelected(object sender, SelectionChangedEventArgs e)
    {
        if (AyahList.SelectedItem is not QuranAyah ayah) return;
        ViewModel.ActiveAyah = ayah;
        ShowPlayer();
    }

    private bool IsPlaying => _player.PlaybackSession.PlaybackState is MediaPlaybackState.Playing or MediaPlaybackState.Opening or MediaPlaybackState.Buffering;

    private void OnPlayPause(object sender, RoutedEventArgs e)
    {
        var ayah = ViewModel.ActiveAyah;
        if (IsPlaying && _playing == ayah) _player.Pause();
        else if (_playing != null && _playing == ayah) _player.Play();
        else if (ayah != null && !string.IsNullOrEmpty(ayah.AudioUrl))
        {
            _playing = ayah;
            _player.Source = MediaSource.CreateFromUri(new Uri(ayah.AudioUrl));
            _player.Play();
        }
    }

    private void ShowPlayer()
    {
        bool playing = IsPlaying && _playing != null && _playing == ViewModel.ActiveAyah;
        PlayIcon.Glyph = playing ? "\uE769" : "\uE768";
        AutomationProperties.SetName(PlayButton, playing ? Loc.T("إيقاف التلاوة", "Pause recitation") : Loc.T("تشغيل التلاوة", "Play recitation"));
        PlayerTitle.Text = ViewModel.ActiveAyah is { } a ? $"{Loc.T("الآية", "Ayah")} {Loc.Number(a.NumberInSurah)}" : "";
    }
}
