using System.Windows;
using System.Windows.Threading;

namespace Watchlog.App;

public partial class App : Application
{
    // The old AutoHotkey Watchlog checks a new Watchlog.exe from the team folder with /selftest
    // before it swaps it in: answer "starts fine" and close at once (no window, no keys taken).
    protected override void OnStartup(StartupEventArgs e)
    {
        if (e.Args.Any(a => a.Equals("/selftest", StringComparison.OrdinalIgnoreCase)))
        {
            Environment.Exit(0);
        }
        base.OnStartup(e);
        // signing out or shutting down Windows really closes Watchlog (the X only hides it)
        SessionEnding += (_, _) => global::Watchlog.App.MainWindow.ExitApp();
    }

    // A problem shows a plain message instead of closing the window.
    private void OnUnhandled(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(
            "Something went wrong in Watchlog. It keeps running; if something looks wrong, restart it from the tray (Advanced > Restart the app).\n\n" + e.Exception.Message,
            "Watchlog", MessageBoxButton.OK, MessageBoxImage.Warning);
        e.Handled = true;
    }
}
