using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Zakarni.Core.Models;
using Zakarni.Core.Services;

namespace Zakarni.UI.ViewModels;

public partial class QuranViewModel : ObservableObject
{
    private readonly QuranService _quranService;
    private readonly HttpClient _httpClient = new();

    [ObservableProperty]
    private QuranSurah? _selectedSurah;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    // Advanced Reading State
    [ObservableProperty]
    private bool _isFetchingDetails;

    [ObservableProperty]
    private bool _isLoadingSurah;

    [ObservableProperty]
    private string _readingErrorMessage = string.Empty;

    [ObservableProperty]
    private QuranAyah? _activeAyah;

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private IReadOnlyList<QuranSurah> _filteredSurahs = Array.Empty<QuranSurah>();

    public bool HasNoMatches => HasNoError && Surahs.Count > 0 && FilteredSurahs.Count == 0;

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);
    public bool HasNoError => !HasError && !IsLoading;

    public ObservableCollection<QuranSurah> Surahs { get; } = new();

    public QuranViewModel(QuranService quranService)
    {
        _quranService = quranService;
        _ = LoadQuranAsync();
    }

    [RelayCommand]
    private async Task LoadQuranAsync()
    {
        IsLoading = true;
        ErrorMessage = string.Empty;
        Surahs.Clear();

        await _quranService.EnsureInitializedAsync();

        if (_quranService.HasError)
        {
            ErrorMessage = _quranService.ErrorMessage;
        }
        else
        {
            foreach (var surah in _quranService.GetSurahs())
            {
                Surahs.Add(surah);
            }
            SelectedSurah = Surahs.FirstOrDefault();
            Filter();
        }

        IsLoading = false;
        OnPropertyChanged(nameof(HasError));
        OnPropertyChanged(nameof(HasNoError));
    }

    partial void OnSearchTextChanged(string value) => Filter();

    private void Filter()
    {
        var query = Normalize(SearchText);
        FilteredSurahs = Surahs.Where(s => query.Length == 0
            || Normalize(s.Name).Contains(query)
            || Normalize(s.EnglishName).Contains(query)
            || s.Number.ToString() == query).ToList();
        OnPropertyChanged(nameof(HasNoMatches));
    }

    /// <summary>Lets "الاسراء" find "الإسراء" and "fatiha" find "Al-Faatiha".</summary>
    private static string Normalize(string text) => Loc.PlainArabic(text).ToLowerInvariant()
        .Replace('أ', 'ا').Replace('إ', 'ا').Replace('آ', 'ا').Replace('ى', 'ي').Replace('ة', 'ه')
        .Replace("aa", "a").Replace("-", "").Replace(" ", "").Replace("'", "");

    /// <summary>
    /// Fetches Tafsir/Translation and Audio URLs for the specified Surah from AlQuran.cloud API
    /// and populates the properties of the Ayahs within that Surah.
    /// </summary>
    public async Task FetchSurahDetailsAsync(QuranSurah surah)
    {
        if (surah == null || surah.Ayahs == null || !surah.Ayahs.Any()) return;

        IsFetchingDetails = true;
        ReadingErrorMessage = string.Empty;

        try
        {
            // Fetch English Translation (e.g., en.asad)
            var translationTask = _httpClient.GetFromJsonAsync<AlQuranApiResponse<AlQuranSurah>>(
                $"https://api.alquran.cloud/v1/surah/{surah.Number}/en.asad");

            // Fetch Audio Recitation (e.g., ar.alafasy)
            var audioTask = _httpClient.GetFromJsonAsync<AlQuranApiResponse<AlQuranSurah>>(
                $"https://api.alquran.cloud/v1/surah/{surah.Number}/ar.alafasy");

            await Task.WhenAll(translationTask, audioTask);

            var translationRes = translationTask.Result;
            var audioRes = audioTask.Result;

            if (translationRes?.Data?.Ayahs != null && audioRes?.Data?.Ayahs != null)
            {
                var translations = translationRes.Data.Ayahs.ToDictionary(a => a.NumberInSurah, a => a.Text);
                var audios = audioRes.Data.Ayahs.ToDictionary(a => a.NumberInSurah, a => a.Audio);

                foreach (var ayah in surah.Ayahs)
                {
                    if (translations.TryGetValue(ayah.NumberInSurah, out var trans))
                    {
                        ayah.Translation = trans;
                    }
                    
                    if (audios.TryGetValue(ayah.NumberInSurah, out var audioUrl))
                    {
                        ayah.AudioUrl = audioUrl ?? string.Empty;
                    }
                }
            }
            else
            {
                ReadingErrorMessage = Loc.T("تعذّر تحميل الترجمة والتلاوة. جرّب تاني بعد شوية.", "The translation and recitation could not be loaded. Try again shortly.");
            }
        }
        catch (Exception)
        {
            ReadingErrorMessage = Loc.T("الترجمة والتلاوة محتاجين إنترنت. اتأكد من الاتصال وافتح السورة تاني.", "Translation and recitation need the internet. Check your connection and open the surah again.");
        }
        finally
        {
            IsFetchingDetails = false;
        }
    }
}