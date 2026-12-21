using System;
using System.Windows;

namespace DevLab.Plugins;

/// <summary>插件入口必须是带有 DevLabPlugin 特性的公开类，并提供公共无参构造函数。</summary>
public interface IDevLabPlugin
{
    /// <summary>用户打开工具时在 UI 线程创建独立视图。需要清理资源的插件可实现 IDisposable。</summary>
    FrameworkElement CreateView();
}

/// <summary>宿主在启动时读取的元数据，不需要实例化插件即可显示分组和工具列表。</summary>
[Serializable]
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class DevLabPluginAttribute : Attribute
{
    public string Id { get; }
    public string Group { get; }
    public string Name { get; }
    public string Description { get; }

    /// <summary>DLL 内的 PNG 逻辑资源名。多工具 DLL 可为各入口指定不同图标。</summary>
    public string IconResource { get; set; } = "Icon.png";

    public DevLabPluginAttribute(string id, string group, string name, string description = "")
    {
        Id = id?.Trim();
        Group = group?.Trim();
        Name = name?.Trim();
        Description = description ?? string.Empty;
    }
}
