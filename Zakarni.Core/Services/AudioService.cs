using System;
using System.IO;
using System.Threading.Tasks;
using Windows.Media.Core;
using Windows.Media.Playback;
using Zakarni.Core.Interfaces;

namespace Zakarni.Core.Services;

public class AudioService : IAudioService
{
    // Two players, so a notification sound cannot replace an adhan that is playing
    private readonly MediaPlayer _adhan = new();
    private readonly MediaPlayer _notice = new();

    public bool IsAdhanPlaying { get; private set; }
    public event Action? AdhanChanged;

    public AudioService()
    {
        // Keeps media keys and other players from pausing the adhan
        _adhan.CommandManager.IsEnabled = false;
        _notice.CommandManager.IsEnabled = false;
        _adhan.MediaEnded += (_, _) => SetPlaying(false);
        _adhan.MediaFailed += (_, _) => SetPlaying(false);
    }

    public Task PlayAdhanAsync()
    {
        try
        {
            string filePath = Path.Combine(AppContext.BaseDirectory, "Assets", "allah akbar.mp3");
            if (File.Exists(filePath))
            {
                _notice.Pause();
                SetPlaying(true);
                _adhan.Source = MediaSource.CreateFromUri(new Uri(filePath, UriKind.Absolute));
                _adhan.Play();
            }
        }
        catch { SetPlaying(false); /* No usable audio hardware */ }

        return Task.CompletedTask;
    }

    public Task PlayNotificationSoundAsync()
    {
        if (IsAdhanPlaying) return Task.CompletedTask;
        try
        {
            _notice.Source = MediaSource.CreateFromUri(new Uri("ms-winsoundevent:Notification.Default"));
            _notice.Play();
        }
        catch { /* No usable audio hardware */ }

        return Task.CompletedTask;
    }

    public void StopAdhan()
    {
        _adhan.Pause();
        SetPlaying(false);
    }

    public void SetVolume(double volume) => _adhan.Volume = Math.Clamp(volume, 0.0, 1.0);

    private void SetPlaying(bool playing)
    {
        if (IsAdhanPlaying == playing) return;
        IsAdhanPlaying = playing;
        AdhanChanged?.Invoke();
    }
}
