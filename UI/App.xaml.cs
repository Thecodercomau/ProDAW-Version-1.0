using System.Windows;
using ProDAW.UI.Services;
using ProDAW.UI.ViewModels;

namespace ProDAW.UI;

public partial class App : Application
{
    public static DawServices Services { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Services = new DawServices();
        Services.Initialize();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Services.Dispose();
        base.OnExit(e);
    }
}
