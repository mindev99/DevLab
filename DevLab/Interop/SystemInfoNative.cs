using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace DevLab.Interop;

internal static class SystemInfoNative
{
    [DllImport("kernel32.dll")]
    private static extern bool GetPhysicallyInstalledSystemMemory(out ulong kilobytes);

    [DllImport("secur32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.U1)]
    private static extern bool GetUserNameEx(int format, StringBuilder name, ref uint size);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int GetPackagesByPackageFamily(string family, ref uint count,
        [Out] IntPtr[] names, ref uint length, [Out] char[] buffer);

    public static long InstalledBytes() => GetPhysicallyInstalledSystemMemory(out var kb) ? (long)kb * 1024 : 0;

    public static string DisplayName()
    {
        var name = new StringBuilder(256);
        uint length = (uint)name.Capacity;
        return GetUserNameEx(3, name, ref length) ? name.ToString() : null; // NameDisplay
    }

    public static string Digitizer()
    {
        const int smDigitizer = 94, smMaximumTouches = 95;
        int flags = WindowNativeMethods.GetSystemMetrics(smDigitizer);
        bool pen = (flags & 12) != 0;
        if ((flags & 3) == 0) return pen ? "支持笔输入" : "未检测到笔或触控输入";
        int contacts = WindowNativeMethods.GetSystemMetrics(smMaximumTouches);
        return (pen ? "支持笔和触控输入" : "支持触控输入") + (contacts > 0 ? $"（{contacts} 个触控点）" : "");
    }

    public static string ExperiencePack()
    {
        const string family = "MicrosoftWindows.Client.CBS_cw5n1h2txyewy";
        uint count = 0, length = 0;
        try
        {
            if (GetPackagesByPackageFamily(family, ref count, null, ref length, null) != 122 || count == 0) return null;
            var buffer = new char[length];
            if (GetPackagesByPackageFamily(family, ref count, new IntPtr[count], ref length, buffer) != 0) return null;
            return new string(buffer).Split('\0').Select(s => s.Split('_')).Where(parts => parts.Length > 1)
                .Select(parts => Version.TryParse(parts[1], out var version) ? version : null)
                .OrderByDescending(v => v).FirstOrDefault()?.ToString();
        }
        catch (EntryPointNotFoundException) { return null; }
    }
}
