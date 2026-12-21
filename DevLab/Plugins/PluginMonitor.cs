using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace DevLab.Plugins;

/// <summary>合并连续的复制事件，在后台完成扫描，并在 UI 线程提交仍然有效的结果。</summary>
internal sealed class PluginMonitor : IDisposable
{
    private readonly Dispatcher dispatcher = Dispatcher.CurrentDispatcher;
    private readonly DispatcherTimer debounce = new() { Interval = TimeSpan.FromMilliseconds(450) };
    private readonly DispatcherTimer recovery = new() { Interval = TimeSpan.FromSeconds(4) };
    private readonly string directory;
    private readonly Func<Task<PluginCatalog>> scan;
    private readonly Action<PluginCatalog> apply;
    private readonly Action<Exception> report;
    private FileSystemWatcher watcher;
    private bool disposed, scanning, pending;
    private int generation;

    public PluginMonitor(string directory, Func<Task<PluginCatalog>> scan, Action<PluginCatalog> apply, Action<Exception> report)
    {
        this.directory = directory;
        this.scan = scan;
        this.apply = apply;
        this.report = report;
        debounce.Tick += (_, _) => Refresh();
        recovery.Tick += (_, _) => Refresh();
        StartWatcher();
    }

    private void StartWatcher()
    {
        try
        {
            Directory.CreateDirectory(directory);
            watcher = new FileSystemWatcher(directory)
            {
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size
            };
            watcher.Changed += FileChanged;
            watcher.Created += FileChanged;
            watcher.Deleted += FileChanged;
            watcher.Renamed += FileChanged;
            watcher.Error += WatcherError;
            watcher.EnableRaisingEvents = true;
            recovery.Stop();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            watcher?.Dispose();
            watcher = null;
            if (!recovery.IsEnabled) report(ex);
            recovery.Start();
        }
    }

    private void FileChanged(object sender, FileSystemEventArgs e)
    {
        if (PluginCatalog.IsPluginFile(e.FullPath) || e is RenamedEventArgs rename && PluginCatalog.IsPluginFile(rename.OldFullPath))
            dispatcher.BeginInvoke(new Action(Schedule));
    }

    private void WatcherError(object sender, ErrorEventArgs e) => dispatcher.BeginInvoke(new Action(() =>
    {
        if (disposed || sender != watcher) return;
        watcher.Dispose();
        watcher = null;
        Schedule();
    }));

    // 在应用内安装、启停、卸载时也立即使正在运行的旧快照失效。
    public void Schedule()
    {
        if (disposed) return;
        generation++;
        debounce.Stop();
        debounce.Start();
    }

    public async void Refresh()
    {
        if (disposed) return;
        debounce.Stop();
        int current = ++generation;
        if (scanning) { pending = true; return; }
        scanning = true;
        try
        {
            if (watcher == null) StartWatcher();
            var result = await scan();
            if (!disposed && current == generation) apply(result);
        }
        catch (Exception ex)
        {
            if (!disposed && current == generation) report(ex);
        }
        finally
        {
            scanning = false;
            if (pending) { pending = false; Schedule(); }
        }
    }

    public void Dispose()
    {
        disposed = true;
        watcher?.Dispose();
        debounce.Stop();
        recovery.Stop();
    }
}
