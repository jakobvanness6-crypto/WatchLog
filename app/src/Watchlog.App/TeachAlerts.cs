using System.IO;
using System.Text.RegularExpressions;
using Watchlog.Core;

namespace Watchlog.App;

/// <summary>Teach the Alert Grid clicks and share them with the team (TeachRun, AlertTeachDone, AskMenuLine, ShareAlertSetup in Watchlog.ahk).</summary>
internal static partial class AlertGrid
{
    private static string MenuLineNow() => System.IO.File.Exists(File) ? Ini.Read(File, "Clicks", "MenuLine", "").Trim() : "";

    public static void TeachClicks() => Teach.Run("Teach Alert Grid", TeachRun);

    private static void TeachRun()
    {
        const string T = "Teach Alert Grid";
        if (Window() == IntPtr.Zero)
        {
            Teach.Box("Open Alert Grid first, with at least one alert in the list.", T, true);
            return;
        }
        if (!Teach.Yes("This takes about a minute and you do it once on each PC (or once for the whole team, if you share it afterwards).\n\nYou will clear the alerts by hand, and at six points hover the mouse over the right spot and press F8, or Ctrl+Alt+Shift+A if F8 needs the Fn key (Ctrl+Alt+Esc cancels).\n\nAlert Grid needs at least one alert in the list. Start?", T))
            return;
        if (!Teach.Wait("1 of 6\nHover over the TOP alert row in Alert Grid and press F8 (or Ctrl+Alt+Shift+A)   (Ctrl+Alt+Esc cancels)"))
            return;
        var (sx, sy) = Hands.Mouse();
        var grid = Window();
        if (grid == IntPtr.Zero)
        {
            Teach.Box("Alert Grid isn't open any more. Nothing saved.", T, true);
            return;
        }
        // inside the window, so the frame (maximised or not) doesn't matter
        var (gx, gy, gw, gh) = Hands.Client(grid);
        int rowx = sx - gx, rowy = sy - gy;
        if (!Teach.Wait("2 of 6\nNow press Ctrl+A, right-click the row, hover over 'Acknowledge as received' and press F8 (or Ctrl+Alt+Shift+A)   (do NOT click it yet)"))
            return;
        var (mx, my) = Hands.Mouse();
        int dx = mx - sx, dy = my - sy;
        if (!Teach.Wait("3 of 6\nClick 'Acknowledge as received'. When the Acknowledge box shows, hover over Submit and press F8 (or Ctrl+Alt+Shift+A)   (do NOT click it yet)"))
            return;
        var (bx, by) = Hands.Mouse();
        var dlg = Win.Of("javaw.exe", new Regex("^Acknowledge$")).FirstOrDefault();
        if (dlg == IntPtr.Zero)
        {
            Teach.Box("The Acknowledge box wasn't open. Nothing saved. Try again.", T, true);
            return;
        }
        var ar = Win.Rect(dlg);
        try
        {
            Ini.Write(File, "Clicks", "RowX", rowx.ToString());
            Ini.Write(File, "Clicks", "RowY", rowy.ToString());
            Ini.Write(File, "Clicks", "MenuDX", dx.ToString());
            Ini.Write(File, "Clicks", "MenuDY", dy.ToString());
            Ini.Write(File, "Clicks", "SubmitX", (bx - ar.X).ToString());
            Ini.Write(File, "Clicks", "SubmitY", (by - ar.Y).ToString());
            Ini.Write(File, "Clicks", "GridW", gw.ToString());
            Ini.Write(File, "Clicks", "GridH", gh.ToString());
            Ini.Write(File, "Clicks", "Basis", "client");
            Ini.Write(File, "Clicks", "DPI", Hands.ScreenDpi().ToString());
            // an older teach's OK and clear button spots don't belong with these
            foreach (var k in new[] { "OkX", "OkY", "ClearX", "ClearY", "NoMoreX", "NoMoreY", "NoMoreBox" })
                Ini.DeleteKey(File, "Clicks", k);
        }
        catch (Exception)
        {
            Teach.Box("Couldn't save the clicks to " + File, T, true);
            return;
        }
        Hands.Activity($"Alert Grid: clicks taught (row {rowx},{rowy}  menu {dx},{dy}  submit {bx - ar.X},{by - ar.Y}  window {gw}x{gh}) (new app)");

        if (!Teach.Wait("4 of 6\nNow click Submit. When the 'Acknowledgement Successful' box shows, hover over its OK button and press F8 (or Ctrl+Alt+Shift+A)   (do NOT click it yet)"))
            return;
        var (kx, ky) = Hands.Mouse();
        var ok = Win.Of("javaw.exe", new Regex("^Alert Grid$")).FirstOrDefault();
        if (ok == IntPtr.Zero)
        {
            Teach.Box("The 'Acknowledgement Successful' box wasn't open. The first three clicks are saved, and Enter will be used for OK.\n\nClick OK now.", T, true);
            return;
        }
        var okr = Win.Rect(ok);
        Ini.Write(File, "Clicks", "OkX", (kx - okr.X).ToString());
        Ini.Write(File, "Clicks", "OkY", (ky - okr.Y).ToString());
        Hands.Activity($"Alert Grid: OK button taught ({kx - okr.X},{ky - okr.Y}) (new app)");

        if (!Teach.Wait("5 of 6\nClick OK. Then hover over the little button that clears the acknowledged alerts and press F8 (or Ctrl+Alt+Shift+A)   (do NOT click it yet)"))
            return;
        var (cx, cy) = Hands.Mouse();
        grid = Window();
        if (grid == IntPtr.Zero)
        {
            Teach.Box("Alert Grid isn't open any more. The first four clicks are saved.", T, true);
            return;
        }
        (gx, gy, gw, gh) = Hands.Client(grid);
        Ini.Write(File, "Clicks", "ClearX", (cx - gx).ToString());
        Ini.Write(File, "Clicks", "ClearY", (cy - gy).ToString());
        Ini.Write(File, "Clicks", "GridW", gw.ToString());
        Ini.Write(File, "Clicks", "GridH", gh.ToString());
        Hands.Activity($"Alert Grid: clear-acknowledged button taught ({cx - gx},{cy - gy}) (new app)");

        // step 6: the box that says there are no more alerts (Ctrl+Alt+Esc skips it)
        if (!Teach.Wait("6 of 6\nNow click that button. When the box about there being no more alerts shows, hover over its button and press F8 (or Ctrl+Alt+Shift+A)   (do NOT click it yet; Ctrl+Alt+Esc skips this step)"))
        {
            Done();
            return;
        }
        var (nx, ny) = Hands.Mouse();
        var nwin = Teach.WindowUnderMouse();
        var nt = nwin == IntPtr.Zero ? "" : Win.Title(nwin);
        if (nt.StartsWith("Alert Grid (", StringComparison.Ordinal))
        {
            // the button is inside Alert Grid itself
            grid = Window();
            (gx, gy, gw, gh) = Hands.Client(grid);
            Ini.Write(File, "Clicks", "NoMoreX", (nx - gx).ToString());
            Ini.Write(File, "Clicks", "NoMoreY", (ny - gy).ToString());
            Ini.DeleteKey(File, "Clicks", "NoMoreBox");
            Hands.Activity($"Alert Grid: no-more-alerts button taught inside the window ({nx - gx},{ny - gy}) (new app)");
        }
        else if (nt != "")
        {
            var wr = Win.Rect(nwin);
            Ini.Write(File, "Clicks", "NoMoreX", (nx - wr.X).ToString());
            Ini.Write(File, "Clicks", "NoMoreY", (ny - wr.Y).ToString());
            Ini.Write(File, "Clicks", "NoMoreBox", nt);
            Hands.Activity($"Alert Grid: no-more-alerts box taught ({nt}, button {nx - wr.X},{ny - wr.Y}) (new app)");
        }
        else
            Teach.Box("That box wasn't open. This step isn't saved.", T, true);
        Done();
    }

    private static void Done()
    {
        const string T = "Teach Alert Grid";
        Teach.Box("Saved. Now click that button yourself to finish.", T);
        AskMenuLine();
        Teach.Box("All done. From now on Ctrl+Alt+A does all of it, wherever Alert Grid is and whatever its size.\n\nSo teammates' PCs don't have to be taught: tray > Alert Grid > Share my setup with the team.", T);
    }

    /// <summary>Which line of the right-click menu "Acknowledge as received" is (used with the arrow keys when the menu opens upward).</summary>
    private static void AskMenuLine()
    {
        const string T = "Teach Alert Grid";
        var r = Teach.Ask("Last question. In Alert Grid's right-click menu, which line is 'Acknowledge as received'? Count from the top (1 = the top line).\n\nIt's used with the arrow keys when Alert Grid is near the bottom of the screen and the menu opens upward. Leave it blank if you're not sure.", T, MenuLineNow());
        if (r is null)
            return;
        var n = r.Trim();
        if (n == "")
        {
            Ini.DeleteKey(File, "Clicks", "MenuLine");
            return;
        }
        if (!int.TryParse(n, out var line) || line < 1 || line > 20)
        {
            Teach.Box("That isn't a line number, so the arrow keys won't be used. You can type it later in Settings.", T, true);
            return;
        }
        Ini.Write(File, "Clicks", "MenuLine", line.ToString());
        Hands.Activity("Alert Grid: menu line set to " + line + " (new app)");
    }

    /// <summary>Puts this PC's taught clicks in alertgrid.ini in the team folder under this PC's screen scaling. Numbers only.</summary>
    public static void ShareSetup() => Teach.Run("Share Alert Grid setup", () =>
    {
        const string T = "Share Alert Grid setup";
        var f = TeamFile();
        if (f == "")
        {
            Teach.Box("There's no team folder set up (the team templates file in Settings), so there's nowhere to share it.", T, true);
            return;
        }
        if (Taught() != "here")
        {
            Teach.Box("Alert Grid isn't taught on this PC, so there's nothing of this PC's to share. Teach it first (Ctrl+Alt+Shift+A).", T, true);
            return;
        }
        var c = Load();
        if (c is null || c["Basis"] != "client")
        {
            Teach.Box("This PC's numbers were taught by an older version. Teach again (Ctrl+Alt+Shift+A), then share.", T, true);
            return;
        }
        int scale = (int)Math.Round(Hands.ScreenDpi() / 96.0 * 100);
        if (!Teach.Yes($"Share this PC's Alert Grid clicks with the team?\n\nThey go in {f} for screens at {scale}% scaling. PCs that haven't been taught use them; a PC that has been taught keeps its own.\n\nOnly click positions are saved (numbers): no names, logins or passwords.", T))
            return;
        try
        {
            foreach (var k in Keys)
            {
                if (c[k] != "")
                    Ini.Write(f, TeamSection, k, c[k]);
                else
                    Ini.DeleteKey(f, TeamSection, k);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Teach.Box("Couldn't write to the team folder:\n" + ex.Message + "\n\nIf OneDrive is syncing, try again in a moment.", T, true);
            return;
        }
        Hands.Activity($"Alert Grid: shared this PC's clicks with the team ({scale}% scaling) (new app)");
        Teach.Box("Shared. PCs that haven't been taught now clear alerts with these clicks (once OneDrive has synced the team folder).\n\nA PC with different screen scaling still needs its own teach, and can share it the same way.", T);
    });
}
