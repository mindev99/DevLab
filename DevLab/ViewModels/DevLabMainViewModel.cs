using System;
using System.Linq;
using System.Windows.Input;
using DevLab.Plugins;
using DevLab.Services;

namespace DevLab.ViewModels;

internal sealed class NavigationGroup : ObservableObject
{
    public string Name { get; }
    public bool Selected { get; private set; }
    public NavigationGroup(string name) => Name = name;

    public void Select(bool selected)
    {
        if (Selected == selected) return;
        Selected = selected;
        Notify(nameof(Selected));
    }
}

internal sealed class DevLabMainViewModel : ObservableObject, IDisposable
{
    private enum Page { Home, Plugins, Manager }
    private Page page = Page.Home;
    private string searchText = string.Empty;
    private const string All = "全部插件";
    private readonly IPluginDialogs dialogs;
    private readonly PluginSessions sessions = new();
    private readonly PluginMonitor monitor;
    private PluginCatalog catalog;
    private PluginEntry current;
    private string group = All;
    private string lastScanError;
    private bool loading = true;

    public HomeViewModel Home { get; }
    public ICommand HomeCommand { get; }
    public ICommand ClearSearchCommand { get; }
    public ICommand OpenFirstCommand { get; }
    public string SearchHint => group == All ? "搜索全部插件" : $"搜索“{group}”中的插件";
    public string SearchText
    {
        get => searchText;
        set
        {
            value ??= string.Empty;
            if (searchText == value) return;
            searchText = value;
            Filter();
            Notify();
            Notify(nameof(Entries));
            Notify(nameof(IsEmpty));
            Notify(nameof(EmptyText));
        }
    }
    public ICommand SelectGroupCommand { get; }
    public ICommand OpenCommand { get; }
    public ICommand BackCommand { get; }
    public ICommand ManageCommand { get; }
    public ICommand NewPluginCommand { get; }
    public ICommand InstallCommand { get; }
    public ICommand ToggleCommand { get; }
    public ICommand UninstallCommand { get; }
    public ICommand RefreshCommand { get; }
    public ICommand ShowErrorCommand { get; }
    public NavigationGroup[] Groups { get; private set; } = Array.Empty<NavigationGroup>();
    public PluginEntry[] Entries { get; private set; } = Array.Empty<PluginEntry>();
    public PluginRow[] Packages { get; private set; } = Array.Empty<PluginRow>();
    public bool IsHome => page == Page.Home;
    public bool Managing => page == Page.Manager;
    public bool Browsing => page == Page.Plugins && current == null;
    public bool CanGoBack => Managing || HasView;
    public bool HasView => ActiveView != null;
    public object ActiveView { get; private set; }
    public string Title => IsHome ? "主页" : Managing ? "插件管理" : current?.Info.Name ?? group;
    public int ErrorCount => Packages.Count(p => p.HasError);
    public bool HasErrors => ErrorCount != 0;
    public string Summary => $"共 {Packages.Length} 个插件，{Packages.Count(p => p.Enabled && !p.HasError)} 个正常启用"
        + (HasErrors ? $"，{ErrorCount} 个异常" : string.Empty);
    public bool IsEmpty => Managing ? Packages.Length == 0 : Browsing && Entries.Length == 0;
    public string EmptyText => loading ? "正在读取插件…" : Managing ? "尚未安装插件。你可以在右上角安装或新建插件。"
        : !string.IsNullOrWhiteSpace(SearchText) ? "当前分组没有匹配的插件，请换个关键词或清空搜索。"
        : "没有已启用的插件，请在左下角的“插件管理”中安装或启用。";

    public DevLabMainViewModel(string directory, IPluginDialogs dialogs)
    {
        this.dialogs = dialogs;
        catalog = new PluginCatalog(directory);
        Home = new HomeViewModel(dialogs);
        HomeCommand = new RelayCommand(_ => Navigate(Page.Home));
        ClearSearchCommand = new RelayCommand(_ => SearchText = string.Empty);
        OpenFirstCommand = new RelayCommand(_ =>
        {
            if (Browsing && Entries.Length > 0) Open(Entries[0]);
        });
        SelectGroupCommand = new RelayCommand(value => ShowList((string)value));
        BackCommand = new RelayCommand(_ => ShowList(group));
        ManageCommand = new RelayCommand(_ => Navigate(Page.Manager));
        OpenCommand = new RelayCommand(value => Open((PluginEntry)value));
        NewPluginCommand = new RelayCommand(_ => Execute(() => dialogs.NewPlugin(
            catalog.Packages.SelectMany(p => p.Tools).Select(t => t.Info.Id).ToArray())));
        InstallCommand = new RelayCommand(_ => Execute(Install));
        ToggleCommand = new RelayCommand(value => Execute(() => Change((PluginPackage)value, false)));
        UninstallCommand = new RelayCommand(value => Execute(() => Change((PluginPackage)value, true)));
        ShowErrorCommand = new RelayCommand(value =>
        {
            if (value is PluginRow { HasError: true } row)
                dialogs.ShowError($"{row.FileName} · {row.Status}", row.Error);
        });
        monitor = new PluginMonitor(directory, () => catalog.ScanAsync(), Apply, ReportScanError);
        RefreshCommand = new RelayCommand(_ => monitor.Refresh());
        UpdateGroups();
        monitor.Refresh();
    }

    private void Execute(Action action)
    {
        try { action(); }
        catch (Exception ex) { dialogs.ShowError("插件操作失败", ex.GetBaseException().Message); }
    }

    private void ReportScanError(Exception ex)
    {
        loading = false;
        Notify(nameof(EmptyText));
        // 目录级错误没有对应条目，重复的监听重试只提示一次。
        var message = ex.GetBaseException().Message;
        if (message == lastScanError) return;
        lastScanError = message;
        dialogs.ShowError("无法读取插件目录", message);
    }

    private void UpdatePackages() => Packages = PluginRow.From(catalog).OrderBy(p => p.Names).ToArray();
    private void UpdateGroups()
    {
        var names = new[] { All }.Concat(catalog.Entries.Select(t => t.Info.Group).Distinct().OrderBy(g => g)).ToArray();
        if (!names.SequenceEqual(Groups.Select(g => g.Name)))
            Groups = names.Select(name => new NavigationGroup(name)).ToArray();
        if (!names.Contains(group)) { group = All; searchText = string.Empty; }
        UpdatePackages();
        Filter();
    }

    private void Filter()
    {
        Entries = PluginSearch.Filter(catalog.Entries, group == All ? null : group, searchText);
    }

    private void Navigate(Page target, PluginEntry entry = null, object view = null)
    {
        current = entry;
        ActiveView = view;
        page = target;
        foreach (var item in Groups) item.Select(page == Page.Plugins && item.Name == group);
        Notify(string.Empty);
    }

    private void ShowList(string name)
    {
        if (group != name) searchText = string.Empty;
        group = name;
        Filter();
        Navigate(Page.Plugins);
    }

    private void Open(PluginEntry entry, bool automatic = false)
    {
        if (!catalog.Entries.Contains(entry)) return;
        try
        {
            var view = sessions.Open(entry);
            if (entry.HasError)
            {
                entry.SetOpenError(null);
                UpdatePackages();
            }
            Navigate(Page.Plugins, entry, view);
        }
        catch (Exception ex)
        {
            entry.SetOpenError(ex.GetBaseException().Message);
            UpdatePackages();
            Notify(string.Empty);
            if (!automatic) dialogs.ShowError($"无法打开 {entry.Info.Name}", entry.OpenError);
        }
    }
    private void Apply(PluginCatalog next)
    {
        loading = false;
        lastScanError = null;
        catalog = next;
        var previous = current;
        bool replaced = previous != null && !next.Entries.Contains(previous);
        if (replaced)
        {
            ActiveView = null;
            current = null;
            Notify(nameof(ActiveView));
        }
        sessions.Retain(next.Entries);
        UpdateGroups();
        if (replaced)
        {
            var updated = next.Entries.FirstOrDefault(t => string.Equals(t.Info.Id, previous.Info.Id, StringComparison.OrdinalIgnoreCase));
            if (updated != null)
            {
                if (group != All) group = updated.Info.Group;
                Filter();
                Open(updated, automatic: true);
            }
        }
        Navigate(page, current, ActiveView);
    }

    private void Install()
    {
        var file = dialogs.PickPlugin();
        if (file == null || !dialogs.Confirm("安装插件", $"插件将以 DevLab 的权限运行，请只安装可信 DLL。\n\n{file}\n\n确认安装并启用？")) return;
        catalog.Install(file);
        Commit();
    }

    private void Change(PluginPackage package, bool uninstall)
    {
        if (uninstall)
        {
            if (!dialogs.Confirm("卸载插件", $"将删除 {package.FileName}，并移除以下工具：\n\n{package.Names}\n\n未保存的输入将丢失。确定卸载？")) return;
        }
        else if (package.Enabled && sessions.HasSession(package) &&
                 !dialogs.Confirm("停用插件", $"停用将关闭 {package.Names}，未保存的输入将丢失。确定继续？")) return;

        // 对话框期间目录可能变化，不能对已被替换的包执行旧操作。
        if (!catalog.Packages.Contains(package)) throw new InvalidOperationException("插件已更新，请重新选择。");
        if (uninstall) catalog.Uninstall(package);
        else
        {
            package.SetEnabled(!package.Enabled);
            foreach (var entry in package.Tools) entry.SetOpenError(null);
        }
        Commit();
    }

    private void Commit()
    {
        monitor.Schedule();
        Apply(catalog);
    }

    public void Dispose()
    {
        monitor.Dispose();
        sessions.Dispose();
    }
}
