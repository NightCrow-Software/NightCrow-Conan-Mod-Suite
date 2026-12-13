using System.Windows;
using NightCrow.Adapters;
using NightCrow.Domain;

namespace NightCrow.Desktop;

public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (e.Args is ["--self-test"])
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            try
            {
                var window = new MainWindow();
                var input = new Store(1,[new Profile("Test",[new Mod("Ö.pak",Local:true)])]);
                window.Display(Portable.Read(Portable.Encode(input)));
                var ok = window.HasSample && await window.CheckFilesAsync();
                window.Close();
                Shutdown(ok ? 0 : 1);
            }
            catch { Shutdown(2); }
            return;
        }
        new MainWindow().Show();
    }
}
