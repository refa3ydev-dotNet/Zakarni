using System;
using System.Threading.Tasks;
using Windows.Devices.Geolocation;
using Zakarni.Core.Interfaces;
using Zakarni.Core.Models;

namespace Zakarni.Core.Services;

public class LocationService : ILocationService
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    private readonly ISettingsService _settings;
    private Task<LocationInfo>? _current;

    public LocationService(ISettingsService settings) => _settings = settings;

    /// <summary>One search is shared by everything that asks at startup.</summary>
    public Task<LocationInfo> GetCurrentLocationAsync() => _current ??= FindAsync();

    private async Task<LocationInfo> FindAsync()
    {
        try
        {
            // Windows sometimes never answers. Without a limit there would be no prayer times and no adhan
            var found = await AskWindowsAsync().WaitAsync(Patience);
            if (found != null)
            {
                _settings.SavedLocation = found;
                _settings.Save();
                return found;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"GPS Failed: {ex.Message}");
        }

        return _settings.SavedLocation ?? new LocationInfo
        {
            Latitude = 21.4225,
            Longitude = 39.8262,
            City = "Mecca (Fallback)",
            Country = "Saudi Arabia"
        };
    }

    private static async Task<LocationInfo?> AskWindowsAsync()
    {
        if (await Geolocator.RequestAccessAsync() != GeolocationAccessStatus.Allowed) return null;

        var geolocator = new Geolocator { DesiredAccuracyInMeters = 1000 };
        var position = await geolocator.GetGeopositionAsync(TimeSpan.FromHours(1), Patience);
        return new LocationInfo
        {
            Latitude = position.Coordinate.Point.Position.Latitude,
            Longitude = position.Coordinate.Point.Position.Longitude,
            City = "GPS Location",
            Country = "Exact"
        };
    }
}
