using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;

namespace DevLab.Plugins;

internal sealed class PluginEntry : ObservableObject
{
    private readonly string typeName;
    public PluginPackage Package { get; }
    public DevLabPluginAttribute Info { get; }
    public System.Windows.Media.ImageSource Icon { get; }

    public string OpenError { get; private set; }
    public bool HasError => OpenError != null;

    public void SetOpenError(string message)
    {
        OpenError = message;
        Notify(nameof(OpenError));
        Notify(nameof(HasError));
    }

    public PluginEntry(PluginPackage package, PluginMetadata metadata)
    {
        Package = package;
        Info = metadata.Info;
        Icon = PluginIcon.FromResource(metadata.Icon);
        typeName = metadata.TypeName;
    }

    public IDevLabPlugin Create() => (IDevLabPlugin)Activator.CreateInstance(Package.Load().GetType(typeName, true));
}

/// <summary>同一个 DLL 内的所有工具共同启停、卸载。禁用后文件不再匹配 *.dll。</summary>
internal sealed class PluginPackage
{
    internal const string DisabledSuffix = ".disabled";
    private readonly string dllPath;
    private readonly byte[] fingerprint;
    private Assembly assembly;
    internal string CurrentPath => Enabled ? dllPath : dllPath + DisabledSuffix;

    public string FileName => Path.GetFileName(dllPath);
    // 同一个 DLL 的入口共享版本。保留数字类型用于比较，展示时省略末尾为零的修订号。
    public Version Version { get; }
    public string VersionText => Version == new Version(0, 0, 0, 0) ? "未声明版本"
        : "v" + Version.ToString(Version.Revision == 0 ? 3 : 4);
    public bool Enabled { get; private set; }
    public PluginEntry[] Tools { get; }
    public string Names => string.Join("、", Tools.Select(t => t.Info.Name));
    public string Groups => string.Join("、", Tools.Select(t => t.Info.Group).Distinct());
    public string Status => Enabled ? "已启用" : "已停用";
    public string ActionText => Enabled ? "停用" : "启用";

    internal PluginPackage(string file, byte[] bytes, PluginMetadata[] metadata, Version version)
    {
        Version = version;
        Enabled = !file.EndsWith(DisabledSuffix, StringComparison.OrdinalIgnoreCase);
        dllPath = Enabled ? file : file.Substring(0, file.Length - DisabledSuffix.Length);
        using var hash = SHA256.Create();
        fingerprint = hash.ComputeHash(bytes);
        Tools = metadata.Select(m => new PluginEntry(this, m)).ToArray();
    }

    internal bool Matches(byte[] bytes)
    {
        using var hash = SHA256.Create();
        return hash.ComputeHash(bytes).SequenceEqual(fingerprint);
    }

    // 文件在扫描后被其他进程替换时，不能继续执行或删除替换后的文件。
    private byte[] ReadVerified()
    {
        var bytes = File.ReadAllBytes(CurrentPath);
        if (!Matches(bytes))
            throw new IOException("插件文件已更改，请刷新插件列表后重试。");
        return bytes;
    }

    internal Assembly Load()
    {
        if (!Enabled) throw new InvalidOperationException("插件未启用。");
        // 按字节加载，不锁定原始 DLL，以便在运行中停用和卸载。
        return assembly ??= Assembly.Load(ReadVerified());
    }

    internal void SetEnabled(bool enabled)
    {
        if (enabled == Enabled) return;
        ReadVerified();
        File.Move(CurrentPath, enabled ? dllPath : dllPath + DisabledSuffix);
        Enabled = enabled;
    }

    internal void Uninstall()
    {
        ReadVerified();
        File.Delete(CurrentPath);
        Enabled = false;
        assembly = null;
    }
}
