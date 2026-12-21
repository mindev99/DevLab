using System;
using System.Threading.Tasks;
using System.Windows.Input;
using DevLab.Plugins;
using DevLab.Services;

namespace DevLab.ViewModels;

internal sealed class HomeViewModel : ObservableObject
{
    private static readonly Uri GitHubAddress = new("https://github.com/mindev99/DevLab");
    private readonly IPluginDialogs dialogs;

    public SystemSnapshot Data { get; private set; } = new();
    public bool IsLoading { get; private set; }
    public string LoadMessage { get; private set; }
    public bool ShowMessage => !string.IsNullOrEmpty(LoadMessage);
    public bool HasPhoto => Data.Avatar != null;
    public string Initial => string.IsNullOrWhiteSpace(Data.DisplayName) ? "W" : System.Globalization.StringInfo.GetNextTextElement(Data.DisplayName).ToUpperInvariant();
    public ICommand RefreshCommand { get; }
    public ICommand CopyCommand { get; }
    public ICommand GitHubCommand { get; }

    public HomeViewModel(IPluginDialogs dialogs)
    {
        this.dialogs = dialogs;
        RefreshCommand = new RelayCommand(_ => Refresh());
        CopyCommand = new RelayCommand(value =>
        {
            if (value is not string text || string.IsNullOrEmpty(text)) return;
            try { dialogs.CopyText(text); }
            catch (Exception ex) { dialogs.ShowError("复制失败", ex.Message); }
        });
        GitHubCommand = new RelayCommand(_ =>
        {
            try { dialogs.OpenLink(GitHubAddress); }
            catch (Exception ex) { dialogs.ShowError("无法打开 GitHub", ex.Message); }
        });
        Refresh();
    }

    private async void Refresh()
    {
        if (IsLoading) return;
        IsLoading = true;
        LoadMessage = "正在读取本机信息…";
        Notify(string.Empty);
        try
        {
            Data = await Task.Run(SystemInfoReader.Read);
            LoadMessage = null;
        }
        catch (Exception ex)
        {
            LoadMessage = "未能读取全部信息，请刷新重试。";
            System.Diagnostics.Trace.WriteLine(ex.GetType().Name);
        }
        finally
        {
            IsLoading = false;
            Notify(string.Empty);
        }
    }
}
