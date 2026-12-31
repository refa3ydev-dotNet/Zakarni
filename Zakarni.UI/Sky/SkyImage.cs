using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using ComputeSharp;
using Microsoft.UI.Xaml.Media.Imaging;

namespace Zakarni.UI.Sky;

/// <summary>Draws one still frame of the sky, for surfaces that only change every minute.</summary>
internal static class SkyImage
{
    /// <returns>Null when the PC has no usable graphics device; the caller keeps its plain background.</returns>
    public static WriteableBitmap? Render(int width, int height, Func<int, int, SkyShader> shader)
    {
        if (width < 1 || height < 1) return null;
        try
        {
            var device = GraphicsDevice.GetDefault();
            using var texture = device.AllocateReadWriteTexture2D<Bgra32, Float4>(width, height);
            device.ForEach(texture, shader(width, height));

            var pixels = new Bgra32[width * height];
            texture.CopyTo(pixels);

            var bitmap = new WriteableBitmap(width, height);
            MemoryMarshal.AsBytes(pixels.AsSpan()).ToArray().CopyTo(bitmap.PixelBuffer);
            bitmap.Invalidate();
            return bitmap;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Sky image failed: {ex.Message}");
            return null;
        }
    }
}
