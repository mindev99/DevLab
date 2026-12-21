using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Markup;

namespace DevLab.Plugins;

/// <summary>从当前插件实例所属的 DLL 读取面板，避免同名程序集更新后仍解析到旧版资源。</summary>
public abstract class XamlPlugin : ObservableObject, IDevLabPlugin
{
    protected virtual string ResourceName => "Panel.xaml";

    public FrameworkElement CreateView()
    {
        using var stream = GetType().Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"缺少嵌入的 XAML 面板：{ResourceName}");
        if (XamlReader.Load(stream) is not FrameworkElement view || view is Window)
            throw new InvalidOperationException("XAML 根节点必须是可嵌入的 WPF 元素。");
        view.DataContext = this;
        return view;
    }
}

/// <summary>为宿主和插件提供轻量属性通知，不依赖外部 MVVM 库。</summary>
public abstract class ObservableObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler PropertyChanged;

    protected void Notify([CallerMemberName] string property = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
}

/// <summary>将绑定命令转发给视图模型。</summary>
public sealed class RelayCommand : ICommand
{
    private readonly Action<object> execute;
    public RelayCommand(Action<object> execute) => this.execute = execute ?? throw new ArgumentNullException(nameof(execute));
    public bool CanExecute(object parameter) => true;
    public void Execute(object parameter) => execute(parameter);
    public event EventHandler CanExecuteChanged { add { } remove { } }
}
