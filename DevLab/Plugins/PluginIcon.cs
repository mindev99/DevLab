using System;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DevLab.Plugins;

internal static class PluginIcon
{
    public const int MaxBytes = 1024 * 1024;
    public static ImageSource Default { get; } = LoadDefault();

    private static ImageSource LoadDefault()
    {
        using var stream = typeof(PluginIcon).Assembly.GetManifestResourceStream("Template.Icon.png");
        using var reader = new BinaryReader(stream);
        return Decode(reader.ReadBytes((int)stream.Length));
    }

    // 在扫描线程完成解码并冻结图片，使视图可安全复用且不占用文件句柄。
    public static BitmapSource Decode(byte[] bytes)
    {
        if (bytes == null || bytes.Length > MaxBytes) throw new InvalidDataException("图标大小不能超过 1 MB。");
        using var stream = new MemoryStream(bytes, false);
        var decoder = new PngBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnDemand);
        var frame = decoder.Frames[0];
        if (frame.PixelWidth > 1024 || frame.PixelHeight > 1024)
            throw new InvalidDataException("图标尺寸不能超过 1024 × 1024。");
        var bitmap = new CachedBitmap(frame, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        bitmap.Freeze();
        return bitmap;
    }

    public static ImageSource FromResource(byte[] bytes)
    {
        if (bytes == null) return Default;
        try { return Decode(bytes); }
        catch (Exception ex) when (ex is IOException or NotSupportedException or InvalidDataException
            or ArgumentException or FormatException or InvalidOperationException or System.Runtime.InteropServices.COMException)
        {
            return Default;
        }
    }
}
