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
        ["about"] = new AboutPage(),
    };
    private string _current = "home";
    private AppData? _data;
    private HwndSource? _hwnd;
    private Hotkey? _pickerKey;
    private PickerWindow? _picker;
    private const int PickerHotkeyId = 1, PadHotkeyId = 2, PlusHotkeyId = 3;
    private string _padKeyText = "";

    public MainWindow()
    {
        // The look has to be set before the window draws.
        _data = AppData.Load();
        Theme.Apply(_data.DarkLook);
        InitializeComponent();
        foreach (var page in _pages.Values)
            page.Changed += (_, _) => ShowPage(_current, keepData: true);
        _timer.Tick += (_, _) =>
        {
            // Pages you are reading or searching in aren't redrawn under you
            if (_pages[_current].AutoRefresh)
                Refresh();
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
            ShowPage(_current, keepData: true);
            if (KeyHook.TakeOverWanted())
                KeyHook.TakeOver();
            ShowMode();
        };
        SourceInitialized += (_, _) => RegisterPicker();
        Closed += (_, _) =>
        {
            // with the new app closed, your Watchlog gets its code words back
            if (KeyHook.On)
            {
                KeyHook.Stop();
                KeyHook.Unpark();
            }
            if (_hwnd is not null)
            {
                Native.UnregisterHotKey(_hwnd.Handle, PickerHotkeyId);
                Native.UnregisterHotKey(_hwnd.Handle, PadHotkeyId);
                Native.UnregisterHotKey(_hwnd.Handle, PlusHotkeyId);
            }
            Application.Current.Shutdown();
        };
    }

    /// <summary>
    /// Takes the quick picker shortcut: Ctrl+Alt+Space when it is free,
    /// otherwise Ctrl+Alt+Shift+Space while the old Watchlog still holds it.
    /// </summary>
    private void RegisterPicker()
    {
        _hwnd = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
        _hwnd.AddHook(WndProc);
        AddClipboardFormatListener(_hwnd.Handle);
        // Always the standard picker key first. The old Watchlog's own key is
        // its [Hotkeys] find= setting, so moving that one in Customize frees
        // Ctrl+Alt+Space for this app.
        var wanted = new List<string> { "^!Space", "^!+Space" };
        foreach (var text in wanted)
        {
            if (Hotkey.Parse(text) is not { } key)
                continue;
            if (Native.RegisterHotKey(_hwnd.Handle, PickerHotkeyId, key.Modifiers | Native.MOD_NOREPEAT, key.Vk))
            {
                _pickerKey = key;
                break;
            }
        }
        // The call pad: Ctrl+Alt+N, and the + key on the number pad unless [CallPad] Key=off
        _padKeyText = "";
        if (Native.RegisterHotKey(_hwnd.Handle, PadHotkeyId, Native.MOD_CONTROL | Native.MOD_ALT | Native.MOD_NOREPEAT, 0x4E))
            _padKeyText = "Ctrl+Alt+N";
        var padKey = (_data ?? AppData.Load()).Cfg("CallPad", "Key", "NumpadAdd").Trim().ToLowerInvariant();
        if (padKey is not ("off" or "no" or "0" or "false" or "none") && Native.RegisterHotKey(_hwnd.Handle, PlusHotkeyId, 0, 0x6B))
            _padKeyText += (_padKeyText == "" ? "" : " or ") + "Numpad +";
        PickerText.Text = _pickerKey is { } k
            ? "Quick picker: " + k.Text + " (keep this window open, it can be minimized)"
            : "Quick picker shortcut is taken by another program";
        PickerText.Text += _padKeyText != "" ? "\nCall pad: " + _padKeyText : "\nCall pad: its keys are taken (use the button)";
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool AddClipboardFormatListener(IntPtr hwnd);

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == 0x031D)
        {
            try { Copies.ClipboardChanged(); } catch (Exception) { }
            return IntPtr.Zero;
        }
        if (msg == Native.WM_HOTKEY && wParam.ToInt32() == PickerHotkeyId)
        {
            handled = true;
            OpenPicker(Native.GetForegroundWindow());
        }
        else if (msg == Native.WM_HOTKEY && (wParam.ToInt32() == PadHotkeyId || wParam.ToInt32() == PlusHotkeyId))
        {
            handled = true;
            var fore = Native.GetForegroundWindow();
            bool ours = Hands.ExeOf(fore).Equals(System.Diagnostics.Process.GetCurrentProcess().ProcessName + ".exe", StringComparison.OrdinalIgnoreCase);
            if (wParam.ToInt32() == PlusHotkeyId && ours && CallPadWindow.Instance is not { IsActive: true })
            {
                // in the app's own boxes the + key still types a +
                Native.UnregisterHotKey(hwnd, PlusHotkeyId);
                Native.PressKey(0x6B);
                Dispatcher.BeginInvoke(() => Native.RegisterHotKey(hwnd, PlusHotkeyId, 0, 0x6B), DispatcherPriority.Background);
            }
            else
                CallPadWindow.Toggle(ours ? IntPtr.Zero : fore);
        }
        return IntPtr.Zero;
    }

    private void OpenPicker(IntPtr target)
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
            MessageBox.Show("The quick picker couldn't open:\n\n" + ex.Message, "Watchlog", MessageBoxButton.OK, MessageBoxImage.Warning);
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

    /// <summary>Take over typed code words / Give code words back.</summary>
    private void OnTakeOver(object sender, RoutedEventArgs e)
    {
        if (KeyHook.On)
        {
            KeyHook.GiveBack();
            Toast.Show("Code words are back with your Watchlog (it reloads in a couple of seconds).", 3500);
        }
        else
        {
            var msg = "The new app will catch your code words as you type them, in every program, and make the logs itself.\n\n"
                + "Your Watchlog keeps running, but its code words are parked so they don't fire twice. "
                + "Stamps, logins (with the passwords saved on this PC) and the Audit window fill are done here too. The count sheet stays in your Watchlog for now (Ctrl+Alt+T).\n\n"
                + "Code words that don't start with ; stay with your Watchlog. "
                + "If you close the new app, your Watchlog gets its code words back until you open it again. "
                + "Give code words back (the same button) undoes this any time.\n\nTake over now?";
            if (MessageBox.Show(msg, "Take over typed code words", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
            KeyHook.TakeOver();
            Toast.Show(KeyHook.On
                ? "Typed code words are now made by the new app (" + KeyHook.Count + " code words). Give your Watchlog a couple of seconds to reload."
                : "Windows wouldn't let the new app watch typing. Your Watchlog keeps its code words.", 4500);
            if (!KeyHook.On)
                KeyHook.GiveBack();
        }
        ShowMode();
    }

    private void ShowMode()
    {
        TakeOverButton.Content = KeyHook.On ? "Give code words back" : "Take over typed code words";
        ModeText.Text = KeyHook.On
            ? "Logs are made here: the quick picker, the call pad and code words you type. The count sheet is still in your Watchlog."
            : "Logs picked in the quick picker are made here: the form, the paste and the iTrak fill. Code words you type still go through your Watchlog for now.";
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
        LiveText.Text = _data.FoundWatchlog ? "Reading Watchlog" : "Watchlog's files not found";
        LiveDot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, _data.FoundWatchlog ? "Accent" : "Amber");
        UpdatedText.Text = "Updated " + _data.Now.ToString("HH:mm:ss") + "   ·   F5 to refresh";
    }
}
