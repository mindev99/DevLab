using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DevLab.Plugins;

namespace DevLab.ViewModels;

/// <summary>管理页保留无法识别的文件，但不向可执行目录注册无效入口。</summary>
internal sealed class PluginRow
{
    public PluginPackage Package { get; }
    public string FileName { get; }
    public System.Windows.Media.ImageSource Icon => Package?.Tools.FirstOrDefault()?.Icon ?? PluginIcon.Default;
    public string Names => Package?.Names ?? FileName;
    public string Groups => Package?.Groups ?? "无法识别插件，请检查文件和依赖。";
    public string VersionText => Package?.VersionText ?? string.Empty;
    public string ActionText => Package?.ActionText;
    public bool Enabled => Package?.Enabled == true;
    public string Status { get; }
    public string Error { get; }
    public bool HasError => !string.IsNullOrEmpty(Error);
    public bool CanManage { get; }

    private PluginRow(PluginPackage package, string file, string scanError)
    {
        Package = package;
        FileName = Path.GetFileName(file);
        CanManage = package != null && scanError == null;
        if (scanError != null)
        {
            Status = package == null ? "不可用" : "更新失败";
            Error = package == null ? scanError : $"未能载入新文件，保留上次识别的版本。\n{scanError}";
            return;
        }

        var failed = package.Tools.Where(t => t.HasError).ToArray();
        Error = string.Join(Environment.NewLine, failed.Select(t => $"{t.Info.Name}：{t.OpenError}"));
        Status = failed.Length == 0 ? package.Status : failed.Length == package.Tools.Length ? "不可用" : "部分不可用";
    }

    public static IEnumerable<PluginRow> From(PluginCatalog catalog)
    {
        var remaining = new Dictionary<string, string>(catalog.FileErrors, StringComparer.OrdinalIgnoreCase);
        foreach (var package in catalog.Packages)
        {
            remaining.TryGetValue(package.CurrentPath, out var error);
            remaining.Remove(package.CurrentPath);
            yield return new PluginRow(package, package.CurrentPath, error);
        }
        foreach (var file in remaining)
            yield return new PluginRow(null, file.Key, file.Value);
    }
}
