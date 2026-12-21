using System;
using System.IO;
using System.Windows.Input;
using System.Windows.Media;
using DevLab.Plugins;
using DevLab.Services;

namespace DevLab.ViewModels;

internal sealed class NewPluginViewModel : ObservableObject
{
    private readonly string[] installedIds;
    private readonly IProjectDialogs dialogs;
    private byte[] icon;
    private string id = "my.tool";
    private string parent = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "DevLab Plugins");

    public string Id
    {
        get => id;
        set { id = value; Notify(); Notify(nameof(ProjectName)); }
    }
    public string Parent
    {
        get => parent;
        set { parent = value; Notify(); }
    }
    public string ProjectName => "DevLab.Plugin." + Id.Trim();
    public string Name { get; set; } = "我的工具";
    public string Group { get; set; } = "自定义工具";
    public string Version { get; set; } = "1.0.0";
    public string Description { get; set; } = "将输入的文本转换为大写";
    public ImageSource Icon { get; private set; } = PluginIcon.Default;
    public string Error { get; private set; } = string.Empty;
    public string Output { get; private set; }
    public bool Created => Output != null;
    public bool Editing => !Created;
    public string CloseText => Created ? "完成" : "取消";
    public ICommand ChooseDirectoryCommand { get; }
    public ICommand ChooseIconCommand { get; }
    public ICommand GenerateCommand { get; }
    public ICommand OpenCommand { get; }

    public NewPluginViewModel(IProjectDialogs dialogs, string[] installedIds)
    {
        this.dialogs = dialogs;
        this.installedIds = installedIds;
        ChooseDirectoryCommand = new RelayCommand(_ => Run(() => Parent = dialogs.PickDirectory(Parent) ?? Parent));
        ChooseIconCommand = new RelayCommand(_ => Run(ChooseIcon));
        GenerateCommand = new RelayCommand(_ => Run(Create));
        OpenCommand = new RelayCommand(_ => Run(() => dialogs.OpenDirectory(Output)));
    }

    private void ChooseIcon()
    {
        var file = dialogs.PickIcon();
        if (file == null) return;
        if (new FileInfo(file).Length > PluginIcon.MaxBytes) throw new InvalidDataException("请选择不超过 1 MB 的 PNG 文件。");
        var bytes = File.ReadAllBytes(file);
        Icon = PluginIcon.Decode(bytes);
        icon = bytes;
        Notify(nameof(Icon));
    }

    private void Create()
    {
        if (Created) return;
        Output = PluginProject.Create(Parent, Id, Name, Group, Description, Version, icon, installedIds);
        Notify(nameof(Output));
        Notify(nameof(Created));
        Notify(nameof(Editing));
        Notify(nameof(CloseText));
    }

    private void Run(Action action)
    {
        Error = string.Empty;
        try { action(); }
        catch (Exception ex) { Error = ex.Message; }
        Notify(nameof(Error));
    }
}
