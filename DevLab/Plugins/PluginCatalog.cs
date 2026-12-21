using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DevLab.Plugins;

internal sealed class PluginCatalog
{
    private readonly List<PluginPackage> packages = new();
    private readonly string directory;

    public IReadOnlyList<PluginPackage> Packages => packages;
    public IEnumerable<PluginEntry> Entries => packages.Where(p => p.Enabled).SelectMany(p => p.Tools);
    public Dictionary<string, string> FileErrors { get; } = new(StringComparer.OrdinalIgnoreCase);

    public PluginCatalog(string directory) => this.directory = Path.GetFullPath(directory);

    internal static bool IsPluginFile(string file) => file.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)
        || file.EndsWith(".dll" + PluginPackage.DisabledSuffix, StringComparison.OrdinalIgnoreCase);

    // 快照在 UI 线程捕获，后台只读取旧包的内容指纹，绝不修改已有视图或集合。
    public Task<PluginCatalog> ScanAsync()
    {
        var previous = packages.ToDictionary(p => p.CurrentPath, StringComparer.OrdinalIgnoreCase);
        return Task.Run(() =>
        {
            var result = new PluginCatalog(directory);
            result.Discover(previous);
            return result;
        });
    }

    private void Discover(Dictionary<string, PluginPackage> previous)
    {
        var pending = new List<string>();
        foreach (var file in Directory.GetFiles(directory).Where(IsPluginFile).OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
        {
            if (previous.TryGetValue(file, out var existing))
            {
                try
                {
                    if (existing.Matches(File.ReadAllBytes(file)))
                    {
                        packages.Add(existing);
                        continue;
                    }
                }
                catch (IOException) { /* 文件可能仍在复制，下方统一重试。 */ }
                catch (UnauthorizedAccessException ex)
                {
                    FileErrors[file] = ex.Message;
                    packages.Add(existing);
                    continue;
                }
            }
            pending.Add(file);
        }
        if (pending.Count == 0) return;

        // 优先保留原有包的 ID，避免同名副本替换正常工具。
        PluginInspector.Run(inspector =>
        {
            foreach (var file in pending.OrderByDescending(previous.ContainsKey))
            {
                for (int attempt = 0; ; attempt++)
                {
                    try
                    {
                        packages.Add(Inspect(inspector, file, File.ReadAllBytes(file)));
                        break;
                    }
                    catch (Exception ex) when (attempt < 3 && (ex is IOException or BadImageFormatException))
                    {
                        Thread.Sleep(150 * (attempt + 1));
                    }
                    catch (Exception ex)
                    {
                        FileErrors[file] = ex.GetBaseException().Message;
                        // 覆盖失败时保留已加载的旧视图，后续写入完成后再替换。
                        if (previous.TryGetValue(file, out var old) && File.Exists(file) && CanRegister(old))
                            packages.Add(old);
                        break;
                    }
                }
            }
        });
    }

    private bool CanRegister(PluginPackage package)
    {
        var ids = new HashSet<string>(packages.SelectMany(p => p.Tools).Select(t => t.Info.Id), StringComparer.OrdinalIgnoreCase);
        return !packages.Any(p => string.Equals(p.FileName, package.FileName, StringComparison.OrdinalIgnoreCase))
            && package.Tools.All(t => ids.Add(t.Info.Id));
    }

    private PluginPackage Inspect(PluginInspector inspector, string path, byte[] bytes)
    {
        var metadata = inspector.Inspect(bytes, out var version);
        var package = new PluginPackage(path, bytes, metadata, version);
        if (!CanRegister(package)) throw new InvalidOperationException("插件文件名或工具 ID 与已注册插件冲突。");
        return package;
    }

    public void Install(string source)
    {
        if (!string.Equals(Path.GetExtension(source), ".dll", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("请选择插件 DLL 文件。");
        var target = Path.Combine(directory, Path.GetFileName(source));
        if (File.Exists(target) || File.Exists(target + PluginPackage.DisabledSuffix))
            throw new IOException("同名插件文件已存在，请先卸载旧版本。");

        var bytes = File.ReadAllBytes(source);
        PluginInspector.Run(inspector =>
        {
            var package = Inspect(inspector, target, bytes);
            Directory.CreateDirectory(directory);
            var temp = Path.Combine(directory, Path.GetRandomFileName());
            var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write);
            try
            {
                using (output) output.Write(bytes, 0, bytes.Length);
                File.Move(temp, target);
            }
            catch
            {
                File.Delete(temp);
                throw;
            }
            packages.Add(package);
        });
    }

    public void Uninstall(PluginPackage package)
    {
        if (!packages.Contains(package)) throw new InvalidOperationException("该插件已卸载。");
        package.Uninstall();
        packages.Remove(package);
    }
}
