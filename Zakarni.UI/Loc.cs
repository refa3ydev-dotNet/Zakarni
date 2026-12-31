using System.Globalization;
using System.Text;
using Zakarni.Core.Models;

namespace Zakarni.UI;

/// <summary>
/// Interface text in Arabic and English. XAML calls <see cref="T"/> through x:Bind,
/// so Bindings.Update() switches a view's language without restarting.
/// </summary>
public static class Loc
{
    private static readonly CultureInfo ArabicCulture = new("ar-EG");
    private static readonly CultureInfo EnglishCulture = new("en-US");

    public static bool IsArabic { get; set; } = true;

    public static CultureInfo Culture => IsArabic ? ArabicCulture : EnglishCulture;

    public static string T(string ar, string en) => IsArabic ? ar : en;

    /// <summary>Writes digits the way the current language does.</summary>
    public static string Digits(string text)
    {
        if (!IsArabic) return text;
        var sb = new StringBuilder(text.Length);
        foreach (var c in text) sb.Append(c is >= '0' and <= '9' ? (char)('٠' + (c - '0')) : c);
        return sb.ToString();
    }

    public static string Number(int n) => Digits(n.ToString(CultureInfo.InvariantCulture));

    /// <summary>12-hour time without the AM/PM mark.</summary>
    public static string ShortTime(DateTime t) => Digits(t.ToString("h:mm", CultureInfo.InvariantCulture));

    public static string Time(DateTime t) => $"{ShortTime(t)} {(t.Hour < 12 ? T("ص", "AM") : T("م", "PM"))}";

    public static string Duration(TimeSpan span)
    {
        int minutes = Math.Max(1, (int)Math.Ceiling(span.TotalMinutes));
        int h = minutes / 60, m = minutes % 60;
        if (!IsArabic) return h == 0 ? $"{m} min" : m == 0 ? $"{h} h" : $"{h} h {m} min";

        string hours = h switch { 0 => "", 1 => "ساعة", 2 => "ساعتين", < 11 => $"{Number(h)} ساعات", _ => $"{Number(h)} ساعة" };
        string mins = m switch { 0 => "", 1 => "دقيقة", 2 => "دقيقتين", < 11 => $"{Number(m)} دقايق", _ => $"{Number(m)} دقيقة" };
        return h > 0 && m > 0 ? $"{hours} و{mins}" : hours + mins;
    }

    public static string Prayer(PrayerName prayer) => prayer switch
    {
        PrayerName.Fajr => T("الفجر", "Fajr"),
        PrayerName.Sunrise => T("الشروق", "Sunrise"),
        PrayerName.Dhuhr => T("الظهر", "Dhuhr"),
        PrayerName.Asr => T("العصر", "Asr"),
        PrayerName.Maghrib => T("المغرب", "Maghrib"),
        _ => T("العشاء", "Isha")
    };

    private static readonly UmAlQuraCalendar Hijri = new();
    private static readonly string[] MonthsAr =
        { "محرم", "صفر", "ربيع الأول", "ربيع الآخر", "جمادى الأولى", "جمادى الآخرة", "رجب", "شعبان", "رمضان", "شوال", "ذو القعدة", "ذو الحجة" };
    private static readonly string[] MonthsEn =
        { "Muharram", "Safar", "Rabi' al-Awwal", "Rabi' al-Thani", "Jumada al-Awwal", "Jumada al-Thani", "Rajab", "Sha'ban", "Ramadan", "Shawwal", "Dhu al-Qi'dah", "Dhu al-Hijjah" };

    public static int HijriDay(DateTime date) => Hijri.GetDayOfMonth(date);

    public static string HijriDate(DateTime date) =>
        $"{date.ToString("dddd", Culture)} {Number(Hijri.GetDayOfMonth(date))} {(IsArabic ? MonthsAr : MonthsEn)[Hijri.GetMonth(date) - 1]} {Number(Hijri.GetYear(date))}";

    /// <summary>"سُورَةُ ٱلْفَاتِحَةِ" becomes "الفاتحة", for lists and search.</summary>
    public static string PlainArabic(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (var c in text.Normalize(NormalizationForm.FormC)) // keeps the madda of "آل عمران"
        {
            if (c is 'ٱ') sb.Append('ا');
            else if (c != 'ـ' && CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
        }
        var plain = sb.ToString().Trim();
        return plain.StartsWith("سورة ") ? plain[5..] : plain;
    }

    public static string SurahName(string name, string englishName) => IsArabic ? PlainArabic(name) : englishName;

    public static string AyahCount(int n) => IsArabic
        ? n is >= 3 and <= 10 ? $"{Number(n)} آيات" : $"{Number(n)} آية"
        : $"{n} ayahs";
}
