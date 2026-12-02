using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Watchlog.App.Pages;

namespace Watchlog.App;

public partial class MainWindow : Window
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(20) };
    private readonly Dictionary<string, IPage> _pages = new()
    {
        ["home"] = new HomePage(),
        ["saved"] = new TimeSavedPage(),
        ["dashboard"] = new DashboardPage(),
        ["templates"] = new TemplatesPage(),
        ["journal"] = new JournalPage(),
        ["logins"] = new LoginsPage(),
        ["security"] = new SecurityPage(),
        ["team"] = new TeamPage(),
        ["settings"] = new SettingsPage(),
        ["keys"] = new KeysPage(),
        ["teach"] = new TeachPage(),
        ["about"] = new AboutPage(),
    };
    private string _current = "home";
    private AppData? _data;
    private HwndSource? _hwnd;
    private PickerWindow? _picker;

    public MainWindow()
    {
        // A new operator's first start: the Watchlog folder and templates.txt, and code words on when there's no old Watchlog
        FirstRun.CloseOtherCopies();
        FirstRun.PutStarterFiles(global::Watchlog.Core.WatchlogPaths.Detect());
        FirstRun.DefaultCodeWords();
        Safety.Check();
        // The look has to be set before the window draws.
        _data = AppData.Load();
        Theme.Apply(_data.DarkLook);
        InitializeComponent();
        VersionText.Text = Updater.Text;
        RestorePlace();
        if (App.StartHidden)
        {
            // opened by Windows at sign-in: stay quietly in the tray
            Opacity = 0;
            ShowInTaskbar = false;
        }
        foreach (var page in _pages.Values)
            page.Changed += (_, _) => ShowPage(_current, keepData: true);
        _timer.Tick += (_, _) =>
        {
            // Pages you are reading or searching in aren't redrawn under you (nor while the window is hidden)
            if (IsVisible && _pages[_current].AutoRefresh)
                Refresh();
            Safety.Check();
            // picks up a change to templates.txt or settings.ini
            if (KeyHook.On)
                KeyHook.Reload();
        };
        _timer.Start();
        KeyDown += (_, e) =>
        {
            if (e.Key == Key.F5)
                Refresh();
        };
        Loaded += (_, _) =>
        {
            if (App.StartHidden)
            {
                Hide();
                Opacity = 1;
                ShowInTaskbar = true;
            }
            ShowPage(_current, keepData: true);
            if (KeyHook.TakeOverWanted())
                KeyHook.TakeOver();
            Tray.Start(this);
            ShowMode();
            Startup.MoveFromPreviewName();
            Taskbar.Start();
            // a daily backup, and an offer when the team folder has a newer exe (a few seconds after start)
            Task.Run(Backups.Daily);
            var upd = new DispatcherTimer { Interval = TimeSpan.FromSeconds(6) };
            upd.Tick += (_, _) => { upd.Stop(); Updater.CheckOnStart(); };
            upd.Start();
            // first run on this PC: offer a team folder found in OneDrive; after an update say which version this is
            var first = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            first.Tick += (_, _) =>
            {
                first.Stop();
                var ini = WinIniStore.Instance;
                var lu = System.IO.Path.Combine(Hands.Data.Paths.Data, "last used.ini");
                // install on this PC (Start menu, Apps list), or update the installed copy: hands over and closes this one
                if (Install.OfferOnStart())
                    return;
                if (ini.Read(lu, "Team", "Offered", "") != "1")
                {
                    ini.Write(lu, "Team", "Offered", "1");
                    Pages.TeamPage.OfferOnFirstRun(Hands.Data, this);
                }
                var seen = ini.Read(lu, "Version", "Seen", "");
                if (seen != Updater.Mine.ToString())
                {
                    ini.Write(lu, "Version", "Seen", Updater.Mine.ToString());
                    if (seen != "")
                        Toast.Show("Watchlog is now " + Updater.Text, 4000);
                }
                // the very first start on this PC: the two-minute tutorial
                if (seen == "" && ini.Read(lu, "Tutorial", "Shown", "") != "1")
                {
                    ini.Write(lu, "Tutorial", "Shown", "1");
                    Tutorial.Show(this, first: true);
                }
                // files still read from Documents\AutoHotkey: offer once to copy them to Documents\Watchlog
                else if (FirstRun.InAutoHotkeyFolder(Hands.Data.Paths) && ini.Read(lu, "Move", "Offered", "") != "1")
                {
                    ini.Write(lu, "Move", "Offered", "1");
                    FirstRun.LeaveAutoHotkeyFolder();
                }
            };
            first.Start();
        };
        SourceInitialized += (_, _) => RegisterPicker();
        // The X (and Alt+F4) only hides the window: Watchlog keeps running in the tray so code words and keys
        // keep working. Exit in the tray menu, a restart, an update or signing out of Windows really closes it.
        Closing += (_, e) =>
        {
            SavePlace();
            if (Exiting)
                return;
            e.Cancel = true;
            Hide();
            if (!_toldHidden)
            {
                _toldHidden = true;
                Toast.Show("Watchlog is still running by the clock. Click its icon to open it; right-click > Exit Watchlog to close it.", 4500);
            }
        };
        Closed += (_, _) =>
        {
            // with the new app closed, an old Watchlog gets its code words back
            if (KeyHook.On)
            {
                KeyHook.Stop();
                KeyHook.Unpark();
            }
            Hotkeys.UnregisterAll();
            Tray.Stop();
            Taskbar.Stop();
            Application.Current.Shutdown();
        };
    }

    /// <summary>True once Watchlog is really closing (Exit, restart, update, Windows signing out).</summary>
    public static bool Exiting { get; private set; }
    private bool _toldHidden;

    /// <summary>Really closes Watchlog (tray > Exit Watchlog, restart, update).</summary>
    public static void ExitApp()
    {
        Exiting = true;
        if (Application.Current.MainWindow is MainWindow w)
            w.Close();
        else
            Application.Current.Shutdown();
    }

    /// <summary>Takes Watchlog's shortcut keys (the ones the new app does), and keeps trying the ones still held.</summary>
    private void RegisterPicker()
    {
        _hwnd = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
        _hwnd.AddHook(WndProc);
        AddClipboardFormatListener(_hwnd.Handle);
        SetupHotkeys();
        Hotkeys.RegisterAll(_hwnd.Handle);
        PickerText.Text = Hotkeys.Summary();
        _keyRetry.Tick += (_, _) =>
        {
            if (Hotkeys.Defs.Any(d => d.Run is not null && !d.Registered))
            {
                Hotkeys.RegisterAll(_hwnd.Handle);
                PickerText.Text = Hotkeys.Summary();
            }
        };
        _keyRetry.Start();
    }

    private readonly DispatcherTimer _keyRetry = new() { Interval = TimeSpan.FromSeconds(3) };

    public void GoTo(string page)
    {
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;
        Show();
        Activate();
        foreach (var rb in Nav.Children.OfType<RadioButton>())
            if (rb.Tag as string == page)
                rb.IsChecked = true;
    }

    /// <summary>What each shortcut does in the new app (the rest stay with your Watchlog for now).</summary>
    private void SetupHotkeys()
    {
        void On(string id, Action a) => Hotkeys.Get(id)!.Run = a;
        On("find", () => OpenPicker(Native.GetForegroundWindow()));
        On("callpad", () => CallPadWindow.Toggle(OwnFront() ? IntPtr.Zero : Native.GetForegroundWindow()));
        Hotkeys.PlusRun = () => { };
        On("home", () => GoTo("home"));
        On("journal", () => GoTo("journal"));
        On("editor", () => GoTo("templates"));
        On("dashboard", () => GoTo("dashboard"));
        On("alertteach", AlertGrid.TeachClicks);
        On("itrakteach", ITrak.TeachClick);
        On("entryteach", ITrak.TeachFields);
        On("pause", Tray.TogglePause);
        On("reload", Updater.Restart);
        Extras.Setup(this);
    }

    private static bool OwnFront() =>
        Hands.ExeOf(Native.GetForegroundWindow()).Equals(System.Diagnostics.Process.GetCurrentProcess().ProcessName + ".exe", StringComparison.OrdinalIgnoreCase);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool AddClipboardFormatListener(IntPtr hwnd);

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == 0x031D)
        {
            try { Copies.ClipboardChanged(); } catch (Exception) { }
            return IntPtr.Zero;
        }
        if (msg == Native.WM_HOTKEY && Hotkeys.IsPlus(wParam.ToInt32()))
        {
            handled = true;
            if (OwnFront() && CallPadWindow.Instance is not { IsActive: true })
                Hotkeys.TypePlus();     // in the app's own boxes the + key still types a +
            else
                CallPadWindow.Toggle(OwnFront() ? IntPtr.Zero : Native.GetForegroundWindow());
        }
        else if (msg == Native.WM_HOTKEY && Hotkeys.Handle(wParam.ToInt32()))
            handled = true;
        return IntPtr.Zero;
    }

    public void OpenPicker(IntPtr target)
    {
        if (_picker is { IsVisible: true })
        {
            _picker.Activate();
            return;
        }
        try
        {
            _picker = new PickerWindow(AppData.Load(), target);
            _picker.Closed += (_, _) => _picker = null;
            _picker.Show();
            _picker.Activate();
        }
        catch (Exception ex)
        {
            Msg.Show("The quick picker couldn't open:\n\n" + ex.Message, "Watchlog", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void OnNav(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { Tag: string tag } && IsLoaded)
        {
            _current = tag;
            ShowPage(tag, keepData: false);
        }
    }

    private void OnPad(object sender, RoutedEventArgs e) => CallPadWindow.Toggle(IntPtr.Zero);

    /// <summary>Take over typed code words / Give code words back (Turn typed code words on / off when there's no old Watchlog).</summary>
    private void OnTakeOver(object sender, RoutedEventArgs e)
    {
        var old = FirstRun.OldWatchlog;
        if (KeyHook.On)
        {
            KeyHook.GiveBack();
            Toast.Show(old ? "Code words are back with your old Watchlog (it reloads in a couple of seconds)."
                : "Typed code words are off. The quick picker and the call pad still work.", 3500);
        }
        else
        {
            if (old)
            {
                var msg = "Watchlog 4.0 will catch your code words as you type them, in every program, and make the logs itself.\n\n"
                    + "Your old Watchlog keeps running, but its code words are parked so they don't fire twice. "
                    + "Stamps, logins (with the passwords saved on this PC), the Audit window fill and the count sheet are done here too.\n\n"
                    + "Code words that don't start with ; stay with your old Watchlog. "
                    + "If you close Watchlog 4.0, your old Watchlog gets its code words back until you open it again. "
                    + "Give code words back (the same button) undoes this any time.\n\nTake over now?";
                if (Msg.Show(msg, "Take over typed code words", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                    return;
            }
            KeyHook.TakeOver();
            _keyRetry.Interval = TimeSpan.FromSeconds(2);
            Toast.Show(KeyHook.On
                ? "Typed code words are on (" + KeyHook.Count + " code words)." + (old ? " Give your old Watchlog a couple of seconds to reload." : "")
                : "Windows wouldn't let Watchlog watch typing, so typed code words are off. The quick picker and the call pad still work.", 4500);
            if (!KeyHook.On)
                KeyHook.GiveBack();
        }
        ShowMode();
    }

    // ---- where the window was (this PC)
    private static string PlaceFile => System.IO.Path.Combine(Hands.Data.Paths.Data, "last used.ini");

    private void SavePlace()
    {
        try
        {
            var b = WindowState == WindowState.Normal ? new Rect(Left, Top, Width, Height) : RestoreBounds;
            if (double.IsNaN(b.Left) || b.Width < 100)
                return;
            var ini = WinIniStore.Instance;
            ini.Write(PlaceFile, "Window", "Rect", string.Join(",", new[] { b.Left, b.Top, b.Width, b.Height }.Select(v => ((int)Math.Round(v)).ToString())));
            ini.Write(PlaceFile, "Window", "Maximized", WindowState == WindowState.Maximized ? "1" : "0");
        }
        catch (Exception) { }
    }

    /// <summary>Opens where it was last time, as long as that is still on a screen.</summary>
    private void RestorePlace()
    {
        try
        {
            var ini = WinIniStore.Instance;
            var p = ini.Read(PlaceFile, "Window", "Rect", "").Split(',');
            if (p.Length != 4 || !p.All(v => int.TryParse(v, out _)))
                return;
            var v = p.Select(int.Parse).ToArray();
            double left = SystemParameters.VirtualScreenLeft, top = SystemParameters.VirtualScreenTop;
            double right = left + SystemParameters.VirtualScreenWidth, bottom = top + SystemParameters.VirtualScreenHeight;
            if (v[2] < MinWidth || v[3] < MinHeight || v[2] > right - left || v[3] > bottom - top)
                return;
            // the title bar must be on a screen so it can be dragged back
            if (v[0] + v[2] < left + 80 || v[0] > right - 80 || v[1] < top - 4 || v[1] > bottom - 60)
                return;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = v[0];
            Top = v[1];
            Width = v[2];
            Height = v[3];
            if (ini.Read(PlaceFile, "Window", "Maximized", "0") == "1")
                WindowState = WindowState.Maximized;
        }
        catch (Exception) { }
    }

    /// <summary>After a shortcut key was changed: take the new key and show it on the left.</summary>
    public void ReloadKeys()
    {
        if (_hwnd is null)
            return;
        Hotkeys.RegisterAll(_hwnd.Handle);
        PickerText.Text = Hotkeys.Summary();
    }

    private void ShowMode()
    {
        if (_hwnd is not null)
        {
            Hotkeys.RegisterAll(_hwnd.Handle);
            PickerText.Text = Hotkeys.Summary();
        }
        var old = FirstRun.OldWatchlog;
        TakeOverButton.Content = KeyHook.On
            ? (old ? "Give code words back" : "Turn typed code words off")
            : (old ? "Take over typed code words" : "Turn typed code words on");
        LiveText.Text = KeyHook.On ? "Code words on" : "Code words off";
        Tray.SetStatus(KeyHook.On ? "Watchlog (code words on)" : "Watchlog (code words off)");
        LiveDot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, KeyHook.On ? "Accent" : "Amber");
        ModeText.Text = KeyHook.On
            ? "Type a code word like ;interior in any program, or use the quick picker and the call pad."
            : "Code words you type aren't caught right now. The quick picker and the call pad still make logs.";
    }

    public void Refresh() => ShowPage(_current, keepData: false);

    private void ShowPage(string key, bool keepData)
    {
        if (!keepData || _data is null)
            _data = AppData.Load();
        var page = _pages[key];
        var element = page.Build(_data, this);
        if (page.Scrolls)
        {
            FixedPage.Content = null;
            FixedPage.Visibility = Visibility.Collapsed;
            Scroller.Visibility = Visibility.Visible;
            var offset = keepData ? Scroller.VerticalOffset : 0;
            ScrollPage.Content = element;
            Scroller.ScrollToVerticalOffset(offset);
        }
        else
        {
            ScrollPage.Content = null;
            Scroller.Visibility = Visibility.Collapsed;
            FixedPage.Visibility = Visibility.Visible;
            FixedPage.Content = element;
        }
    }
}
