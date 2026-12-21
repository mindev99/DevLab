using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Management;
using System.Security.Principal;
using System.Windows.Media.Imaging;
using DevLab.Interop;

namespace DevLab.Services;

internal sealed class InfoRow
{
    public string Label { get; }
    public string Value { get; }
    public InfoRow(string label, string value)
    {
        Label = label;
        Value = string.IsNullOrWhiteSpace(value) ? "未获取" : value;
    }
}

internal sealed class HardwareCard
{
    public string Label { get; }
    public string Value { get; }
    public string Detail { get; }
    public HardwareCard(string label, string value, string detail)
    {
        Label = label;
        Value = string.IsNullOrWhiteSpace(value) ? "未获取" : value;
        Detail = detail;
    }
}

internal sealed class SystemSnapshot
{
    public string DisplayName { get; set; } = Environment.UserName;
    public string Account { get; set; } = Environment.MachineName;
    public BitmapSource Avatar { get; set; }
    public List<HardwareCard> Cards { get; } = new();
    public List<InfoRow> Device { get; } = new();
    public List<InfoRow> Windows { get; } = new();
}

/// <summary>只查询本机。单个设备或注册表项不可读时，其余字段仍可显示。</summary>
internal static class SystemInfoReader
{
    private const string WindowsKey = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion";
    private const string LogonKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Authentication\LogonUI";

    public static SystemSnapshot Read()
    {
        var data = new SystemSnapshot();
        ReadUser(data);
        var system = Query("Win32_ComputerSystem", "Manufacturer", "Model", "SystemType").FirstOrDefault();
        var os = Query("Win32_OperatingSystem", "Caption", "InstallDate", "TotalVisibleMemorySize").FirstOrDefault();
        data.Device.Add(new InfoRow("设备名称", Environment.MachineName));
        data.Device.Add(new InfoRow("制造商", system?["Manufacturer"] ?? Reg(@"HARDWARE\DESCRIPTION\System\BIOS", "SystemManufacturer")));
        data.Device.Add(new InfoRow("设备型号", system?["Model"] ?? Reg(@"HARDWARE\DESCRIPTION\System\BIOS", "SystemProductName")));
        ReadProcessor(data);
        ReadMemory(data, Number(os?["TotalVisibleMemorySize"]) * 1024);
        ReadGraphics(data);
        ReadStorage(data);
        data.Device.Add(new InfoRow("设备 ID", Reg(@"SOFTWARE\Microsoft\SQMClient", "MachineId")?.Trim('{', '}')));
        data.Device.Add(new InfoRow("产品 ID", Reg(WindowsKey, "ProductId")));
        var architecture = system?["SystemType"] ?? Environment.GetEnvironmentVariable("PROCESSOR_ARCHITEW6432")
            ?? Environment.GetEnvironmentVariable("PROCESSOR_ARCHITECTURE");
        data.Device.Add(new InfoRow("系统类型", $"{(Environment.Is64BitOperatingSystem ? 64 : 32)} 位操作系统，{architecture}"));
        data.Device.Add(new InfoRow("笔和触控", SystemInfoNative.Digitizer()));
        ReadWindows(data, os);
        return data;
    }

    private static void ReadUser(SystemSnapshot data)
    {
        using var identity = WindowsIdentity.GetCurrent();
        var sid = identity.User?.Value;
        if (sid == null) return;
        // 共享设备上只能使用与当前 SID 一致的登录显示名和账户信息。
        bool same = string.Equals(Reg(LogonKey, "LastLoggedOnUserSID"), sid, StringComparison.OrdinalIgnoreCase);
        var name = (same ? Reg(LogonKey, "LastLoggedOnDisplayName") : null) ?? SystemInfoNative.DisplayName();
        data.DisplayName = string.IsNullOrWhiteSpace(name) ? Environment.UserName : name;
        var login = same ? Reg(LogonKey, "LastLoggedOnUser")?.Split('\\').Last() : null;
        data.Account = login?.Contains("@") == true ? login : $"{Environment.UserDomainName}\\{Environment.UserName}";
        var key = @"SOFTWARE\Microsoft\Windows\CurrentVersion\AccountPicture\Users\" + sid;
        foreach (int size in new[] { 192, 240, 208, 96, 448, 424, 64, 48, 1080 })
        {
            var file = Reg(key, "Image" + size);
            if (string.IsNullOrEmpty(file) || file.StartsWith(@"\\") || !File.Exists(file)) continue;
            try
            {
                using var stream = File.OpenRead(file);
                var photo = new BitmapImage();
                photo.BeginInit();
                photo.StreamSource = stream;
                photo.CacheOption = BitmapCacheOption.OnLoad;
                photo.DecodePixelWidth = 144;
                photo.EndInit();
                photo.Freeze();
                data.Avatar = photo;
                break;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException
                or FormatException or ArgumentException or InvalidOperationException or COMException) { }
        }
    }

    private static void ReadProcessor(SystemSnapshot data)
    {
        var cpu = Query("Win32_Processor", "Name", "MaxClockSpeed", "NumberOfCores", "NumberOfLogicalProcessors");
        const string key = @"HARDWARE\DESCRIPTION\System\CentralProcessor\0";
        var name = cpu.FirstOrDefault()?["Name"] ?? Reg(key, "ProcessorNameString");
        long mhz = Number(cpu.FirstOrDefault()?["MaxClockSpeed"] ?? Reg(key, "~MHz"));
        string speed = mhz > 0 ? $"{mhz / 1000.0:0.00} GHz" : null;
        long cores = cpu.Sum(c => Number(c["NumberOfCores"]));
        long threads = cpu.Sum(c => Number(c["NumberOfLogicalProcessors"]));
        data.Cards.Add(new HardwareCard("处理器", name, speed ?? $"{Environment.ProcessorCount} 个逻辑处理器"));
        data.Device.Add(new InfoRow("处理器", string.Join("、", cpu.Select(c => c["Name"]).DefaultIfEmpty(name))));
        if (speed != null) data.Device.Add(new InfoRow("处理器频率", speed));
        if (cores > 0) data.Device.Add(new InfoRow("处理器核心", $"{cores} 核心，{threads} 个逻辑处理器"));
    }

    private static void ReadMemory(SystemSnapshot data, long visible)
    {
        var modules = Query("Win32_PhysicalMemory", "Capacity", "ConfiguredClockSpeed", "Speed");
        long installed = SystemInfoNative.InstalledBytes();
        if (installed == 0) installed = modules.Sum(m => Number(m["Capacity"]));
        var speeds = modules.Select(m => Number(m["ConfiguredClockSpeed"]) > 0 ? m["ConfiguredClockSpeed"] : m["Speed"])
            .Where(speed => Number(speed) > 0).Distinct().ToArray();
        var speed = speeds.Length > 0 ? string.Join(" / ", speeds) + " MT/s" : null;
        var capacity = installed > 0 ? $"{installed / 1073741824.0:0.0} GB" : null;
        data.Cards.Add(new HardwareCard("机带 RAM", capacity, speed ?? (visible > 0 ? $"系统可用 {Size(visible)}" : null)));
        data.Device.Add(new InfoRow("机带 RAM", capacity));
        if (visible > 0) data.Device.Add(new InfoRow("系统可用内存", Size(visible)));
        if (speed != null) data.Device.Add(new InfoRow("内存速度", speed));
    }

    private static void ReadGraphics(SystemSnapshot data)
    {
        var cards = Query("Win32_VideoController", "Name", "PNPDeviceID", "AdapterRAM");
        foreach (var card in cards)
        {
            // AdapterRAM 只有 32 位，较大的显存优先读取显示驱动的 64 位值。
            var driver = Reg(@"SYSTEM\CurrentControlSet\Enum\" + card["PNPDeviceID"], "Driver");
            long memory = driver == null ? 0 : Number(Reg(@"SYSTEM\CurrentControlSet\Control\Class\" + driver, "HardwareInformation.qwMemorySize"));
            if (memory <= 0) memory = Number(card["AdapterRAM"]);
            string size = memory > 0 && memory != uint.MaxValue ? Size(memory) : null;
            string name = card["Name"];
            if (card == cards[0]) data.Cards.Add(new HardwareCard("图形卡", size ?? name, size == null ? null : name));
            string label = cards.Count == 1 ? "图形卡" : $"图形卡 {cards.IndexOf(card) + 1}";
            data.Device.Add(new InfoRow(label, size == null ? name : $"{name}（{size}）"));
        }
        if (cards.Count == 0)
        {
            data.Cards.Add(new HardwareCard("图形卡", null, null));
            data.Device.Add(new InfoRow("图形卡", null));
        }
    }

    private static void ReadStorage(SystemSnapshot data)
    {
        long total = 0, free = 0;
        foreach (var disk in DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed))
        {
            try
            {
                if (!disk.IsReady) continue;
                var capacity = disk.TotalSize;
                var available = disk.TotalFreeSpace;
                total += capacity;
                free += available;
                data.Device.Add(new InfoRow($"本地磁盘 {disk.Name.TrimEnd('\\')}", $"共 {Size(capacity)}，可用 {Size(available)}"));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        data.Cards.Add(new HardwareCard("存储", Size(total), total > 0 ? $"已使用 {Size(total - free)}" : null));
        data.Device.Add(new InfoRow("本地磁盘总容量", Size(total)));
    }

    private static void ReadWindows(SystemSnapshot data, Dictionary<string, string> os)
    {
        string build = Reg(WindowsKey, "CurrentBuildNumber");
        string revision = Reg(WindowsKey, "UBR");
        string caption = os?["Caption"] ?? Reg(WindowsKey, "ProductName");
        if (Number(build) >= 22000) caption = caption?.Replace("Windows 10", "Windows 11");
        var installed = Number(Reg(WindowsKey, "InstallDate"));
        string date = installed is > 0 and < 253402300799
            ? DateTimeOffset.FromUnixTimeSeconds(installed).ToLocalTime().ToString("yyyy/MM/dd") : null;
        if (date == null && os?["InstallDate"] is string wmiDate && wmiDate.Length >= 8 &&
            DateTime.TryParseExact(wmiDate.Substring(0, 8), "yyyyMMdd", null, System.Globalization.DateTimeStyles.None, out var parsed))
            date = parsed.ToString("yyyy/MM/dd");
        data.Windows.Add(new InfoRow("版本", caption?.Replace("Microsoft ", "")));
        data.Windows.Add(new InfoRow("版本号", Reg(WindowsKey, "DisplayVersion") ?? Reg(WindowsKey, "ReleaseId")));
        data.Windows.Add(new InfoRow("安装日期", date));
        data.Windows.Add(new InfoRow("操作系统版本", revision == null ? build : $"{build}.{revision}"));
        data.Windows.Add(new InfoRow("Windows 功能体验包", SystemInfoNative.ExperiencePack()));
    }

    private static string Size(long bytes) => bytes switch
    {
        <= 0 => bytes == 0 ? "0 B" : "未获取",
        >= 1L << 40 => $"{bytes / (double)(1L << 40):0.##} TB",
        >= 1L << 30 => $"{bytes / (double)(1L << 30):0.##} GB",
        _ => $"{bytes / (double)(1L << 20):0.##} MB"
    };

    private static long Number(string text) => long.TryParse(text, out var value) ? value : 0;

    private static string Reg(string key, string name)
    {
        try
        {
            using var root = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
            using var subKey = root.OpenSubKey(key);
            return subKey?.GetValue(name)?.ToString()?.Trim();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException) { return null; }
    }

    private static List<Dictionary<string, string>> Query(string table, params string[] fields)
    {
        var rows = new List<Dictionary<string, string>>();
        try
        {
            using var searcher = new ManagementObjectSearcher($"SELECT {string.Join(",", fields)} FROM {table}");
            searcher.Options.Timeout = TimeSpan.FromSeconds(4);
            using var results = searcher.Get();
            foreach (ManagementObject item in results)
                using (item) rows.Add(fields.ToDictionary(field => field, field => item[field]?.ToString()?.Trim()));
        }
        catch (Exception ex) when (ex is ManagementException or COMException or UnauthorizedAccessException or TimeoutException) { }
        return rows;
    }
}
