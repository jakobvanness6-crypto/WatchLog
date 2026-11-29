using System.Windows;
using System.Windows.Threading;

namespace Watchlog.App;

public partial class App : Application
{
    // A problem shows a plain message instead of closing the window.
    private void OnUnhandled(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(
            "Something went wrong in the Watchlog preview. Your Watchlog is not affected.\n\n" + e.Exception.Message,
            "Watchlog preview", MessageBoxButton.OK, MessageBoxImage.Warning);
        e.Handled = true;
    }
}
