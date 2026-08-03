using FinalTick.App.Services;
using Microsoft.UI.Xaml;

namespace FinalTick.App;

/// <summary>应用入口。</summary>
public partial class App : Application
{
    private Window? _window;

    public App()
    {
        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        AppSettings.Load();

        _window = new MainWindow();
        _window.Activate();
    }
}
