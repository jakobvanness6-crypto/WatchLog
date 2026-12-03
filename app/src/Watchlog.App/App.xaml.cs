using System.Threading;
using System.Windows;
using System.Windows.Threading;

namespace Watchlog.App;

public partial class App : Application
{
    /// <summary>Started by Windows at sign-in (the Startup shortcut): open quietly in the tray.</summary>
    public static bool StartHidden { get; private set; }

    private static Mutex? _mutex;
    private static EventWaitHandle? _show;
    private const string MutexName = @"Local\Watchlog4-running";
    private const string ShowName = @"Local\Watchlog4-show";

    protected override void OnStartup(StartupEventArgs e)
    {
        var args = e.Args.Select(a => a.Trim().ToLowerInvariant()).ToList();

        // The old AutoHotkey Watchlog checks a new Watchlog.exe from the team folder with /selftest
        // before it swaps it in: answer "starts fine" and close at once (no window, no keys taken).
        if (args.Contains("/selftest"))
            Environment.Exit(0);

        // Remove Watchlog from this PC (the Uninstall entry in Windows' Apps list runs this)
        if (args.Contains("/uninstall"))
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            Install.Uninstall();
            Environment.Exit(0);
        }

        // Only one Watchlog at a time. Started again, it just brings the running one's window back
        // (after a restart or an update the new copy waits for the old one to finish closing).
        _show = new EventWaitHandle(false, EventResetMode.AutoReset, ShowName);
        _mutex = new Mutex(false, MutexName);
        bool got;
        try
        {
            got = _mutex.WaitOne(args.Contains("/restart") ? 20000 : 0);
        }
        catch (AbandonedMutexException)
        {
            got = true;     // the last one was killed; it's ours now
        }
        if (!got)
        {
            if (!args.Contains("/startup"))
                _show.Set();
            Environment.Exit(0);
        }
        StartHidden = args.Contains("/startup");

        base.OnStartup(e);
        // signing out or shutting down Windows really closes Watchlog (the X only hides it)
        SessionEnding += (_, _) => global::Watchlog.App.MainWindow.ExitApp();
        var listener = new Thread(() =>
        {
            while (_show!.WaitOne())
                Dispatcher.BeginInvoke(() => (MainWindow as global::Watchlog.App.MainWindow)?.GoTo("home"));
        }) { IsBackground = true, Name = "Watchlog show window" };
        listener.Start();
    }

    // A problem shows a plain message instead of closing the window.
    private void OnUnhandled(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        try
        {
            Msg.Show(
                "Something went wrong in Watchlog. It keeps running; if something looks wrong, restart it from the tray (Advanced > Restart the app).\n\n" + e.Exception.Message,
                "Watchlog", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception)
        {
            MessageBox.Show("Something went wrong in Watchlog:\n\n" + e.Exception.Message, "Watchlog");
        }
        e.Handled = true;
    }
}
