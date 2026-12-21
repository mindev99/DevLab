using System;
using System.Windows;

namespace DevLab;

public partial class NewPluginWindow : Window
{
    public NewPluginWindow() => InitializeComponent();

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        App.EnableMica(this);
    }
}
