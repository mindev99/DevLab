using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using DevLab.Plugins;

namespace DevLab.Services;

/// <summary>从宿主内置模板导出独立的 .NET Framework 工程，不执行用户代码或构建脚本。</summary>
internal static class PluginProject
{
    private static byte[] Resource(string name)
    {
        using var stream = typeof(PluginProject).Assembly.GetManifestResourceStream("Template." + name)
            ?? throw new InvalidOperationException("缺少插件模板文件：" + name);
        using var reader = new BinaryReader(stream);
        return reader.ReadBytes((int)stream.Length);
    }

    public static string Create(string parent, string id, string name, string group, string description,
        string version, byte[] icon, IEnumerable<string> installedIds)
    {
        id = id.Trim();
        name = name.Trim();
        group = group.Trim();
        if (!Regex.IsMatch(id, @"\A[A-Za-z][A-Za-z0-9_-]*(?:\.[A-Za-z0-9_-]+)*\z") || id.Length > 64
            || id.Equals("Abstractions", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("插件 ID 请用英文字母开头，可含数字、点、下划线和短横线，长度不超过 64。Abstractions 为保留名称。");
        if (installedIds.Contains(id, StringComparer.OrdinalIgnoreCase))
            throw new ArgumentException("已有插件使用此 ID，请更换 ID。");
        if (name.Length == 0 || group.Length == 0 || group == "全部插件")
            throw new ArgumentException("请输入名称和分组，“全部插件”不能用作分组名。");
        if (!Version.TryParse(version.Trim(), out var parsed) || parsed.Build < 0 ||
            new[] { parsed.Major, parsed.Minor, parsed.Build, parsed.Revision }.Any(v => v > 65534))
            throw new ArgumentException("版本号请使用三段或四段数字，例如 1.0.0，每段不能超过 65534。");
        if (string.IsNullOrWhiteSpace(parent) || !Path.IsPathRooted(parent.Trim()))
            throw new ArgumentException("请选择工程的保存目录。");

        string project = "DevLab.Plugin." + id;
        string root = Path.GetFullPath(parent.Trim());
        string target = Path.Combine(root, project);
        if (Directory.Exists(target) || File.Exists(target))
            throw new IOException("目标已存在，请更换 ID 或保存目录。不会覆盖原工程。\n" + target);

        // 名称等字段只用于 C# 逐字字符串；固定格式的 ID 才能用于文件名和脚本。
        var values = new Dictionary<string, string>
        {
            ["ID"] = id, ["PROJECT"] = project, ["GUID"] = Guid.NewGuid().ToString("B").ToUpperInvariant(),
            ["VERSION"] = parsed.Revision < 0 ? parsed + ".0" : parsed.ToString(),
            ["NAME"] = name.Replace("\"", "\"\""), ["GROUP"] = group.Replace("\"", "\"\""),
            ["DESCRIPTION"] = description.Trim().Replace("\"", "\"\"")
        };
        string Render(string file)
        {
            var template = Encoding.UTF8.GetString(Resource(file)).TrimStart('\uFEFF');
            return Regex.Replace(template, "__([A-Z]+)__", m => values[m.Groups[1].Value]);
        }

        icon ??= Resource("Icon.png");
        PluginIcon.Decode(icon);
        string stage = Path.Combine(root, ".devlab-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(stage, "lib"));
        try
        {
            File.Copy(typeof(IDevLabPlugin).Assembly.Location, Path.Combine(stage, "lib", "DevLab.Plugin.Abstractions.dll"));
            File.WriteAllBytes(Path.Combine(stage, "Icon.png"), icon);
            File.WriteAllBytes(Path.Combine(stage, "Panel.xaml"), Resource("Panel.xaml"));
            File.WriteAllText(Path.Combine(stage, "Plugin.cs"), Render("Plugin.cs.txt"), Encoding.UTF8);
            File.WriteAllText(Path.Combine(stage, project + ".csproj"), Render("Plugin.csproj.txt"), Encoding.UTF8);
            File.WriteAllText(Path.Combine(stage, "build.bat"), Render("build.bat"), Encoding.ASCII);
            File.WriteAllText(Path.Combine(stage, "README.md"), Render("README.md"), Encoding.UTF8);
            Directory.Move(stage, target);
            return target;
        }
        catch
        {
            // 仅清理本次生成的临时文件，不触及原有工程。
            if (Directory.Exists(stage)) Directory.Delete(stage, true);
            throw;
        }
    }
}
