using System;
using System.Collections.Generic;
using System.Reflection;

namespace DevLab.Plugins;

[Serializable]
internal sealed class PluginMetadata
{
    public string TypeName;
    public DevLabPluginAttribute Info;
    public byte[] Icon;
}

/// <summary>只在临时应用程序域读取入口信息，扫描结束后卸载该域，不在主域预加载工具。</summary>
internal sealed class PluginInspector : MarshalByRefObject
{
    public PluginMetadata[] Inspect(byte[] bytes, out Version version)
    {
        var tools = new List<PluginMetadata>();
        var assembly = Assembly.Load(bytes);
        version = assembly.GetName().Version;
        foreach (var type in assembly.GetExportedTypes())
        {
            if (!type.IsClass || type.IsAbstract || !typeof(IDevLabPlugin).IsAssignableFrom(type)) continue;
            var info = type.GetCustomAttribute<DevLabPluginAttribute>();
            if (type.ContainsGenericParameters || type.GetConstructor(Type.EmptyTypes) == null ||
                info == null || string.IsNullOrWhiteSpace(info.Id) || string.IsNullOrWhiteSpace(info.Name) ||
                string.IsNullOrWhiteSpace(info.Group) || info.Group == "全部插件")
                throw new InvalidOperationException($"{type.FullName}：请检查入口特性和公共无参构造函数。");
            tools.Add(new PluginMetadata { TypeName = type.FullName, Info = info, Icon = ReadIcon(assembly, info.IconResource) });
        }
        if (tools.Count == 0) throw new InvalidOperationException("未找到实现 IDevLabPlugin 的公开入口。");
        return tools.ToArray();
    }

    private static byte[] ReadIcon(Assembly assembly, string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        using var stream = assembly.GetManifestResourceStream(name);
        if (stream == null || stream.Length > PluginIcon.MaxBytes) return null;
        using var reader = new System.IO.BinaryReader(stream);
        return reader.ReadBytes((int)stream.Length);
    }

    public static void Run(Action<PluginInspector> scan)
    {
        var assembly = typeof(PluginInspector).Assembly;
        var setup = new AppDomainSetup { ApplicationBase = System.IO.Path.GetDirectoryName(assembly.Location) };
        var domain = AppDomain.CreateDomain("DevLab.PluginInspection", null, setup);
        try
        {
            var inspector = (PluginInspector)domain.CreateInstanceFromAndUnwrap(assembly.Location, typeof(PluginInspector).FullName);
            scan(inspector);
        }
        finally { AppDomain.Unload(domain); }
    }
}
