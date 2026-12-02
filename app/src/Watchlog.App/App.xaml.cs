using System.Windows;
using System.Windows.Threading;

namespace Watchlog.App;

public partial class App : Application
{
    // A problem shows a plain message instead of closing the window.
    private void OnUnhandled(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(
            "Something went wrong in Watchlog. It keeps running; if something looks wrong, restart it from the tray (Advanced > Restart the app).\n\n" + e.Exception.Message,
            "Watchlog", MessageBoxButton.OK, MessageBoxImage.Warning);
        e.Handled = true;
    }
}
