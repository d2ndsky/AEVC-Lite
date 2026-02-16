using System.Configuration;
using System.Data;
using System.Windows;

namespace AEVC.App;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : System.Windows.Application
{
    private static System.Threading.Mutex _mutex = null;

    protected override void OnStartup(StartupEventArgs e)
    {
        const string appName = "AEVC_Unique_App_Mutex_2026";
        bool createdNew;

        _mutex = new System.Threading.Mutex(true, appName, out createdNew);

        if (!createdNew)
        {
            System.Windows.MessageBox.Show("¡Ærakon Voice Commander ya está en ejecución!", "Instancia duplicada", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            System.Windows.Application.Current.Shutdown();
            return;
        }

        base.OnStartup(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_mutex != null)
        {
            _mutex.ReleaseMutex();
            _mutex.Dispose();
        }
        base.OnExit(e);
    }
}

