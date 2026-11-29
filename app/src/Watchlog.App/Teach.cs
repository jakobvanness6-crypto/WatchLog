using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;

namespace Watchlog.App;

/// <summary>
/// The teach-the-spots helpers (TeachWait and the boxes around it in Watchlog.ahk). Teaching runs on the
/// hands thread: it shows a prompt, waits for F8 (or Ctrl+Alt+Shift+A when F8 needs the Fn key) while you
/// hover over the right spot, and reads the mouse position. It reads the keys itself, so it works whatever
/// window is in front. Ctrl+Alt+Esc cancels; three minutes with no press gives up. Nothing is saved on cancel.
/// </summary>
internal static class Teach
{
    [DllImport("user32.dll")] private static extern IntPtr WindowFromPoint(Pt p);
    [DllImport("user32.dll")] private static extern IntPtr GetAncestor(IntPtr h, uint flags);
    [StructLayout(LayoutKind.Sequential)] private struct Pt { public int X, Y; }

    public static bool Busy { get; set; }

    /// <summary>Runs a teach once at a time, on the hands thread, and tells you if it stops on an error.</summary>
    public static void Run(string title, Action work)
    {
        if (Busy)
            return;
        Busy = true;
        Runner.OnHands(() =>
        {
            try
            {
                work();
            }
            catch (Exception ex)
            {
                Box("Teaching stopped: " + ex.Message, title, true);
            }
            finally
            {
                Busy = false;
            }
        });
    }

    private static T OnUi<T>(Func<T> f) => Application.Current.Dispatcher.Invoke(f);

    public static void Box(string msg, string title, bool warn = false) =>
        OnUi(() => MessageBox.Show(msg, title, MessageBoxButton.OK, warn ? MessageBoxImage.Warning : MessageBoxImage.Information));

    public static bool Yes(string msg, string title) =>
        OnUi(() => MessageBox.Show(msg, title, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.Yes) == MessageBoxResult.Yes);

    /// <summary>A one-line question box. Null when cancelled.</summary>
    public static string? Ask(string prompt, string title, string start = "") => OnUi(() =>
    {
        var win = new Window
        {
            Title = title, Width = 460, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize, Topmost = true,
            WindowStartupLocation = WindowStartupLocation.CenterScreen, FontFamily = new System.Windows.Media.FontFamily("Segoe UI"),
        };
        win.SetResourceReference(Window.BackgroundProperty, "Surface");
        var p = new StackPanel { Margin = new Thickness(18) };
        p.Children.Add(global::Watchlog.App.Ui.Text(prompt, 13.5));
        var box = global::Watchlog.App.Ui.Input(start);
        box.Margin = new Thickness(0, 10, 0, 10);
        p.Children.Add(box);
        string? result = null;
        var bar = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        bar.Children.Add(global::Watchlog.App.Ui.MakeButton("OK", (_, _) => { result = box.Text; win.Close(); }, on: true));
        bar.Children.Add(global::Watchlog.App.Ui.MakeButton("Cancel", (_, _) => win.Close()));
        p.Children.Add(bar);
        win.Content = p;
        win.Loaded += (_, _) => box.Focus();
        win.ShowDialog();
        return result;
    });

    /// <summary>Waits for F8 or Ctrl+Alt+Shift+A (true), or Ctrl+Alt+Esc / 3 minutes (false).</summary>
    public static bool Wait(string msg)
    {
        Toast.Show(msg, 190000);
        // let go of the key first, so one press can't count twice
        var until = Environment.TickCount64 + 2000;
        while ((Hands.KeyDown(0x77) || Hands.KeyDown(0x41)) && Environment.TickCount64 < until)
            Thread.Sleep(30);
        var stop = Environment.TickCount64 + 180000;
        bool ok = false, gaveUp = false;
        while (Environment.TickCount64 < stop)
        {
            if (Hands.KeyDown(0x77) || (Hands.KeyDown(0x41) && Hands.KeyDown(0x11) && Hands.KeyDown(0x12) && Hands.KeyDown(0x10)))
            {
                ok = true;
                break;
            }
            if (Hands.KeyDown(0x1B) && Hands.KeyDown(0x11) && Hands.KeyDown(0x12))
            {
                gaveUp = true;
                break;
            }
            Thread.Sleep(30);
        }
        Toast.Hide();
        until = Environment.TickCount64 + 2000;
        while ((Hands.KeyDown(0x77) || Hands.KeyDown(0x41)) && Environment.TickCount64 < until)
            Thread.Sleep(30);
        if (!ok)
        {
            Toast.Show(gaveUp ? "Teaching cancelled. Nothing saved." : "Teaching timed out. Nothing saved.", 3000);
            Hands.Activity("Teach: " + (gaveUp ? "cancelled" : "timed out") + " (new app)");
        }
        else
            Hands.Activity("Teach: captured a spot (new app)");
        return ok;
    }

    /// <summary>The top-level window under the mouse.</summary>
    public static IntPtr WindowUnderMouse()
    {
        var (x, y) = Hands.Mouse();
        var h = WindowFromPoint(new Pt { X = x, Y = y });
        return h == IntPtr.Zero ? IntPtr.Zero : GetAncestor(h, 2);
    }
}
