using ComputeSharp;
using Zakarni.Core.Models;

namespace Zakarni.UI.Sky;

/// <summary>Where the sun and moon stand at any hour of one day, for one place.</summary>
public sealed record SkyDay(double Sunrise, double Noon, double Maghrib, double Latitude, double Declination, int HijriDay)
{
    private const double LunarMonth = 29.53;

    /// <summary>Used until the first prayer times arrive.</summary>
    public static SkyDay Default { get; } = new(6.5, 12, 17.5, 30, 0, 15);

    public static SkyDay From(PrayerTimeData data, double latitude) => new(
        data.Sunrise.TimeOfDay.TotalHours,
        data.Dhuhr.TimeOfDay.TotalHours,
        data.Maghrib.TimeOfDay.TotalHours,
        latitude,
        -23.44 * Math.Cos(2 * Math.PI / 365 * (data.Date.DayOfYear + 10)),
        Loc.HijriDay(data.Date));

    /// <summary>Sun altitude in degrees.</summary>
    public double Altitude(double hour)
    {
        double f = double.DegreesToRadians(Latitude), d = double.DegreesToRadians(Declination);
        return double.RadiansToDegrees(Math.Asin(Math.Sin(f) * Math.Sin(d)
            + Math.Cos(f) * Math.Cos(d) * Math.Cos(double.DegreesToRadians((hour - Noon) * 15))));
    }

    /// <summary>Degrees of sky to show, so the noon sun fits in summer too.</summary>
    private double Range => Math.Max(55, Altitude(Noon) * 1.28);

    /// <summary>
    /// Position in 0..1 with y up. The sun rises where the interface's reading direction starts:
    /// on the right in Arabic, on the left in English.
    /// </summary>
    public (double X, double Y) SunPosition(double hour, double horizon)
    {
        double x = 0.88 - 0.76 * (hour - Sunrise) / Math.Max(1, Maghrib - Sunrise);
        return (Loc.IsArabic ? x : 1 - x, horizon + Altitude(hour) / Range * (1 - horizon));
    }

    /// <param name="fixedX">Holds the sun and moon at one horizontal position, for small surfaces.</param>
    internal SkyShader Shader(int width, int height, double hour, float time, double horizon, float zoom = 1, double? fixedX = null)
    {
        double altitude = Altitude(hour);
        var (x, y) = SunPosition(hour, horizon);

        double age = Math.Clamp(HijriDay - 0.5, 0, LunarMonth), phase = 2 * Math.PI * age / LunarMonth;
        double up = ((hour - Sunrise - age / LunarMonth * 24) % 24 + 24) % 24 / 12;
        double moonX = 0.88 - 0.76 * up, moonY = horizon + (1 - horizon) * 0.78 * Math.Sin(Math.PI * up);
        double brightness = up >= 1 || age is < 1 or > 28.5 ? 0
            : (1 - 0.75 * Math.Clamp((altitude + 6) / 9, 0, 1)) * Math.Clamp(Math.Min(up, 1 - up) * 20, 0, 1);

        // Waxing moons are lit from the west, waning ones from the east
        double lx = -Math.Sin(phase) * (Loc.IsArabic ? 1 : -1), ly = -0.3, lz = -Math.Cos(phase);
        double l = Math.Sqrt(lx * lx + ly * ly + lz * lz);

        return new SkyShader(
            new Float2(width, height),
            new Float3((float)(fixedX ?? x), (float)y, (float)double.DegreesToRadians(altitude)),
            new Float3((float)(fixedX ?? (Loc.IsArabic ? moonX : 1 - moonX)), (float)moonY, (float)brightness),
            new Float3((float)(lx / l), (float)(ly / l), (float)(lz / l)),
            time, (float)horizon, (float)Range, zoom);
    }
}
