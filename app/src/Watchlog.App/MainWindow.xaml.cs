using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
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
