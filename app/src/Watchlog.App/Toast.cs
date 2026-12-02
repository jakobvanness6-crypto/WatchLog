using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Watchlog.App;

/// <summary>A short note in the middle of the screen that clears itself (Watchlog's Tip), safe to call from any thread.</summary>
internal static class Toast
{
    private static Window? _win;
    private static TextBlock? _text;
    private static DispatcherTimer? _timer;

    private static Dispatcher Ui => Application.Current.Dispatcher;

    public static void Show(string message, int ms = 2000)
    {
        if (!Ui.CheckAccess())
        {
            Ui.BeginInvoke(() => Show(message, ms));
            return;
        }
        if (_win is null)
        {
            _text = new TextBlock { FontSize = 14, TextWrapping = TextWrapping.Wrap, MaxWidth = 520, Foreground = Brushes.White };
            var border = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0x1F, 0x29, 0x33)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0x0E, 0x76, 0x6E)),
                BorderThickness = new Thickness(0, 0, 0, 3),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(18, 12, 18, 12),
                Child = _text,
            };
            _win = new Window
            {
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = Brushes.Transparent,
                Topmost = true,
                ShowInTaskbar = false,
                ShowActivated = false,
                Focusable = false,
                IsHitTestVisible = false,
                SizeToContent = SizeToContent.WidthAndHeight,
                ResizeMode = ResizeMode.NoResize,
                Content = border,
            };
            _timer = new DispatcherTimer();
            _timer.Tick += (_, _) => { _timer!.Stop(); _win?.Hide(); };
        }
        _text!.Text = message;
        _win.Show();
        _win.UpdateLayout();
        var area = SystemParameters.WorkArea;
        _win.Left = area.Left + (area.Width - _win.ActualWidth) / 2;
        _win.Top = area.Top + area.Height * 0.42 - _win.ActualHeight / 2;
        _timer!.Stop();
        if (ms > 0)
        {
            _timer.Interval = TimeSpan.FromMilliseconds(ms);
            _timer.Start();
        }
    }

    public static void Hide()
    {
        if (!Ui.CheckAccess())
        {
            Ui.BeginInvoke(Hide);
            return;
        }
        _timer?.Stop();
        _win?.Hide();
    }

    private static readonly System.Text.RegularExpressions.Regex Trouble = new(
        @"couldn't|can't|isn't|aren't|wasn't|weren't|haven't|hasn't|not found|failed|stopped|nothing saved|no team folder|problem|doesn't|didn't|won't|no earlier|no backups|not taught|hasn't been",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    /// <summary>A message box, safe from any thread (waits for OK). A warning sign when it says something went wrong, an "i" when it doesn't.</summary>
    public static void Box(string message, string title)
    {
        if (!Ui.CheckAccess())
        {
            Ui.Invoke(() => Box(message, title));
            return;
        }
        Msg.Show(message, "Watchlog - " + title, MessageBoxButton.OK, Trouble.IsMatch(message) ? MessageBoxImage.Warning : MessageBoxImage.Information);
    }
}
