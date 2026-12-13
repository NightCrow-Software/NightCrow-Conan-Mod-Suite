using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using NightCrow.Adapters;
namespace NightCrow.Launcher;

internal static class Images
{
    internal static string Name(string profile) =>
        "portrait-" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(profile.Trim().ToLowerInvariant()))) + ".img";
    internal static BitmapSource? Decode(byte[] data, int size = 360)
    {
        if (data.Length is < 8 or > Feed.ImageLimit) return null;
        bool png = data.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        if (!png && (data[0] != 255 || data[1] != 216 || data[2] != 255)) return null;
        try
        {
            using var input = new MemoryStream(data, false);
            var decoder = BitmapDecoder.Create(input, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
            if (decoder is not (PngBitmapDecoder or JpegBitmapDecoder)) return null;
            var frame = decoder.Frames[0];
            if (frame.PixelWidth <= 0 || frame.PixelHeight <= 0 || frame.PixelWidth > 16384 || frame.PixelHeight > 16384 ||
                (long)frame.PixelWidth * frame.PixelHeight > 20_000_000) return null;
            using var source = new MemoryStream(data, false);
            var image = new BitmapImage();
            image.BeginInit();
            image.StreamSource = source;
            image.CacheOption = BitmapCacheOption.OnLoad;
            if (frame.PixelWidth >= frame.PixelHeight) image.DecodePixelWidth = Math.Min(size, frame.PixelWidth);
            else image.DecodePixelHeight = Math.Min(size, frame.PixelHeight);
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception e) when (e is IOException or ArgumentException or FormatException or NotSupportedException or COMException or InvalidOperationException) { return null; }
    }
    internal static byte[] Portrait(byte[] bytes)
    {
        var bitmap = Decode(bytes, 384) ?? throw new InvalidDataException();
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var output = new MemoryStream();
        encoder.Save(output);
        return output.ToArray();
    }
}
