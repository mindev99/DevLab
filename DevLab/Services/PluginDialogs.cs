using System;
using System.Windows;
using Forms = System.Windows.Forms;
using Microsoft.Win32;

namespace DevLab.Services;

internal interface IPluginDialogs
{
    string PickPlugin();
    void NewPlugin(string[] installedIds);
    bool Confirm(string title, string message);
    void ShowError(string title, string message);
    void OpenLink(Uri address);
    void CopyText(string text);
}

internal interface IProjectDialogs
{
    string PickDirectory(string current);
    string PickIcon();
    void OpenDirectory(string path);
}

internal sealed class PluginDialogs : IPluginDialogs, IProjectDialogs, Forms.IWin32Window
{
    private readonly Window owner;
    public PluginDialogs(Window owner) => this.owner = owner;

    IntPtr Forms.IWin32Window.Handle => new WindowInteropHelper(owner).Handle;

    public void NewPlugin(string[] installedIds)
    {
        var window = new NewPluginWindow { Owner = owner };
        window.DataContext = new ViewModels.NewPluginViewModel(new PluginDialogs(window), installedIds);
        window.ShowDialog();
    }

    public string PickDirectory(string current)
    {
        using var picker = new Forms.FolderBrowserDialog { Description = "选择插件工程的上级目录", SelectedPath = current };
        return picker.ShowDialog(this) == Forms.DialogResult.OK ? picker.SelectedPath : null;
    }

    public string PickIcon()
    {
        var picker = new OpenFileDialog { Title = "选择插件图标", Filter = "PNG 图标 (*.png)|*.png" };
        return picker.ShowDialog(owner) == true ? picker.FileName : null;
    }

    public void OpenDirectory(string path) => System.Diagnostics.Process.Start(
        new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true });

    public string PickPlugin()
    {
        var picker = new OpenFileDialog { Title = "选择 DevLab 插件", Filter = "DevLab 插件 (*.dll)|*.dll" };
        return picker.ShowDialog(owner) == true ? picker.FileName : null;
    }

    public void OpenLink(Uri address) => System.Diagnostics.Process.Start(
        new System.Diagnostics.ProcessStartInfo(address.AbsoluteUri) { UseShellExecute = true });

    public void CopyText(string text)
    {
        var data = new Forms.DataObject();
        data.SetText(text, Forms.TextDataFormat.UnicodeText);
        try
        {
            // 剪贴板被其他应用短时占用时，等待后重试，而不是立即弹出错误。
            Forms.Clipboard.SetDataObject(data, true, 6, 60);
        }
        catch (System.Runtime.InteropServices.ExternalException ex) when (ex.ErrorCode == unchecked((int)0x800401D0))
        {
            throw new InvalidOperationException("剪贴板被其他程序占用，请稍后重试。", ex);
        }
    }

    public void ShowError(string title, string message) =>
        MessageBox.Show(owner, message, title, MessageBoxButton.OK, MessageBoxImage.Error);

    public bool Confirm(string title, string message) => MessageBox.Show(owner, message, title,
        MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes;
}
