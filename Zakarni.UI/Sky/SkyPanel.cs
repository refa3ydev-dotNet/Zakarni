using System.Diagnostics;
using ComputeSharp;
using ComputeSharp.WinUI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Zakarni.UI.Sky;

/// <summary>The live, full-window sky. Pauses whenever <see cref="IsRunning"/> is false.</summary>
public sealed partial class SkyPanel : Grid
{
    public const double Horizon = 0.34;

    private readonly AnimatedComputeShaderPanel _panel;
    private readonly Runner _runner = new();

    public SkyPanel()
    {
        // The panel must not mirror in Arabic; SkyDay already places the sun by reading direction
        FlowDirection = FlowDirection.LeftToRight;
        _panel = new AnimatedComputeShaderPanel { ShaderRunner = _runner, IsDynamicResolutionEnabled = false, ResolutionScale = 0.8, IsPaused = true };
        _panel.RenderingFailed += (_, _) => DispatcherQueue.TryEnqueue(() => _panel.Visibility = Visibility.Collapsed);
        Children.Add(_panel);
    }

    public bool IsRunning
    {
        get => !_panel.IsPaused;
        set => _panel.IsPaused = !value;
    }

    /// <param name="animate">False holds the water and clouds still.</param>
    public void Show(SkyDay day, double hour, bool animate) =>
        _runner.Current = new Frame(day, animate ? hour : Math.Round(hour * 60) / 60, animate);

    private sealed record Frame(SkyDay Day, double Hour, bool Animate);

    private sealed class Runner : IShaderRunner
    {
        private const int FrameMs = 66; // about 15 frames a second is enough for slow water
        private readonly Stopwatch _sinceDraw = Stopwatch.StartNew();
        private (Frame Frame, int Width, int Height)? _drawn;
        private volatile Frame _current = new(SkyDay.Default, 12, false);

        public Frame Current { set => _current = value; }

        public bool TryExecute(IReadWriteNormalizedTexture2D<Float4> texture, TimeSpan timespan, object? parameter)
        {
            // This runs on the panel's own thread, so waiting here is what limits CPU and GPU use
            while (IsUnchanged() && _sinceDraw.ElapsedMilliseconds < FrameMs) Thread.Sleep(15);

            var frame = _current;
            if (!frame.Animate && IsUnchanged()) return false; // keep showing the last frame

            float time = 40 + (frame.Animate ? (float)(timespan.TotalSeconds % 3600) : 0);
            texture.GraphicsDevice.ForEach(texture, frame.Day.Shader(texture.Width, texture.Height, frame.Hour, time, Horizon));
            _drawn = (frame, texture.Width, texture.Height);
            _sinceDraw.Restart();
            return true;

            bool IsUnchanged() => _drawn is { } d && d.Frame == _current && d.Width == texture.Width && d.Height == texture.Height;
        }
    }
}
