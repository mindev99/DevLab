using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using DevLab.Interop;
using DevLab.Services;
using DevLab.ViewModels;

namespace DevLab;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var window = new DevLabMain();
        var directory = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Plugins");
        var model = new DevLabMainViewModel(directory, new PluginDialogs(window));
        window.DataContext = model;
        window.SourceInitialized += (_, _) => EnableMica(window);
        window.Closed += (_, _) => model.Dispose();
        window.Show();
    }

    public static void EnableMica(Window window)
    {
        var source = HwndSource.FromHwnd(new WindowInteropHelper(window).Handle);
        if (source == null || SystemParameters.HighContrast) return;
        if (!DwmNativeMethods.TrySetFullWindowBackdrop(source.Handle, DwmNativeMethods.DwmSystemBackdropType.Mica)) return;
        source.CompositionTarget.BackgroundColor = Colors.Transparent;
        window.Background = Brushes.Transparent;
    }
}
