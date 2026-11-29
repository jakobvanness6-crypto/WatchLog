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
    private const int PickerHotkeyId = 1;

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
        };
        _timer.Start();
        KeyDown += (_, e) =>
        {
            if (e.Key == Key.F5)
                Refresh();
        };
        Loaded += (_, _) => ShowPage(_current, keepData: true);
        SourceInitialized += (_, _) => RegisterPicker();
        Closed += (_, _) =>
        {
            if (_hwnd is not null)
                Native.UnregisterHotKey(_hwnd.Handle, PickerHotkeyId);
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
        PickerText.Text = _pickerKey is { } k
            ? "Quick picker: " + k.Text + " (keep this window open, it can be minimized)"
            : "Quick picker shortcut is taken by another program";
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
