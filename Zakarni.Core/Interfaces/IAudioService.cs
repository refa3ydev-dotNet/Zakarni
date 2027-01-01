using System;
using System.Threading.Tasks;

namespace Zakarni.Core.Interfaces;

public interface IAudioService
{
    bool IsAdhanPlaying { get; }

    /// <summary>Raised when the adhan starts or stops, on any thread.</summary>
    event Action? AdhanChanged;

    Task PlayAdhanAsync();
    Task PlayNotificationSoundAsync();
    void StopAdhan();
    void SetVolume(double volume);
}
