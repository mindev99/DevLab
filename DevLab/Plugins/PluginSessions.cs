using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace DevLab.Plugins;

/// <summary>只缓存已打开的面板；文件内容不变时，扫描保留同一 PluginEntry 和用户输入。</summary>
internal sealed class PluginSessions : IDisposable
{
    private readonly Dictionary<PluginEntry, (IDevLabPlugin Instance, FrameworkElement View)> opened = new();

    public bool HasSession(PluginPackage package) => package.Tools.Any(opened.ContainsKey);

    public FrameworkElement Open(PluginEntry entry)
    {
        if (opened.TryGetValue(entry, out var cached)) return cached.View;
        var instance = entry.Create();
        try
        {
            var view = instance.CreateView();
            if (view == null || view is Window || view.Parent != null)
                throw new InvalidOperationException("插件必须返回未挂载的非窗口视图。");
            opened.Add(entry, (instance, view));
            return view;
        }
        catch
        {
            Release(instance);
            throw;
        }
    }

    public void Retain(IEnumerable<PluginEntry> entries)
    {
        foreach (var entry in opened.Keys.Except(entries).ToArray())
        {
            var instance = opened[entry].Instance;
            opened.Remove(entry);
            Release(instance);
        }
    }

    private static void Release(IDevLabPlugin instance)
    {
        try { (instance as IDisposable)?.Dispose(); }
        catch (Exception ex) { System.Diagnostics.Trace.WriteLine(ex); }
    }

    public void Dispose() => Retain(Array.Empty<PluginEntry>());
}
