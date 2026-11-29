using System.IO;
using System.Windows;
using System.Windows.Controls;
using Watchlog.Core;

namespace Watchlog.App.Pages;

/// <summary>
/// Logins and the shared templates file (the Logins and Templates tabs of
/// ShowSettings, plus LoginBox, WriteLogins, RemovePasswords, LoginProblem and
/// CopyLogins in Watchlog.ahk). Logins go in settings.ini as [Login1] to
/// [Login9] without passwords; passwords only go to Windows Credential Manager
/// on this PC. Nothing changes until Save.
/// </summary>
public sealed class LoginsPage : IPage
{
    public event EventHandler? Changed { add { } remove { } }
    public bool AutoRefresh => false;

    private sealed class Row
    {
        public string Trig = "", User = "", Win = "", Pw = "";
        public int Remind;
    }

    public UIElement Build(AppData d, MainWindow window)
    {
        var ini = WinIniStore.Instance;
        var file = d.Paths.Settings;
        var rows = Logins.All().Select(l => new Row { Trig = l.Trig, User = l.User, Win = l.Win, Remind = l.Remind }).ToList();
        var oldUsers = rows.Select(r => r.User).ToList();
        var shared = d.Cfg("Templates", "Shared", "").Trim(' ', '\t', '"');
        var set = TemplateParser.Load(d.Paths, d.Settings);
        var templateTrigs = set.Templates.Select(t => t.Trigger).ToList();

        var page = new StackPanel { MaxWidth = 760, HorizontalAlignment = HorizontalAlignment.Left };
        page.Children.Add(Ui.Header("Logins and shared templates", "Type a login's shortcut and it types the username, Tab, the password and Enter. Passwords are kept in Windows Credential Manager on this PC only, never in a file."));

        var list = new StackPanel();
        var loginCard = new StackPanel();
        loginCard.Children.Add(list);
        var status = Ui.Text("", 13, brush: "TextDim");

        string? Problem(Row r, int self)
        {
            var trig = r.Trig.Trim();
            if (trig is "" or ";")
                return "Type the shortcut, like ;me";
            if (trig.Contains(' '))
                return "The shortcut can't have spaces in it.";
            if (trig[0] != ';' && r.Win.Trim() == "")
                return "Start the shortcut with ; (like ;me). Without it, it could fire in a chat or an email and type your password there. (Or fill in the window box, so it only works in that one program.)";
            if (System.Text.RegularExpressions.Regex.IsMatch(trig, "^(;t|;dd|;dt)", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                return trig + " starts like a time/date stamp (;t ;dd ;dt), so it would never fire. Pick another shortcut.";
            for (int i = 0; i < rows.Count; i++)
                if (i != self && (rows[i].Trig.StartsWith(trig, StringComparison.OrdinalIgnoreCase) || trig.StartsWith(rows[i].Trig, StringComparison.OrdinalIgnoreCase)))
                    return trig + " and the login " + rows[i].Trig + " start the same way, so the shorter one would fire before you finish typing the longer one. Pick another shortcut.";
            foreach (var t in templateTrigs)
                if (t.StartsWith(trig, StringComparison.OrdinalIgnoreCase) || trig.StartsWith(t, StringComparison.OrdinalIgnoreCase))
                    return trig + " and the template " + t + " start the same way, so the shorter one would fire before you finish typing the longer one. Pick another shortcut.";
            if (r.User.Trim() == "")
                return "Type the username.";
            if (r.User.Contains(' '))
                return "The username can't have spaces in it.";
            if (r.Remind is < 0 or > 600)
                return "The reminder is in minutes, up to 600 (like 55).";
            return null;
        }

        void Render()
        {
            list.Children.Clear();
            if (rows.Count == 0)
                list.Children.Add(Ui.Empty("No logins yet. Press Add to make one."));
            for (int i = 0; i < rows.Count; i++)
            {
                int at = i;
                var r = rows[i];
                var line = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
                var btns = new StackPanel { Orientation = Orientation.Horizontal };
                DockPanel.SetDock(btns, Dock.Right);
                btns.Children.Add(Ui.MakeButton("Edit", (_, _) => Edit(at, false)));
                btns.Children.Add(Ui.MakeButton("Change password", (_, _) => Edit(at, true)));
                btns.Children.Add(Ui.MakeButton("Remove", (_, _) => { rows.RemoveAt(at); Render(); }));
                line.Children.Add(btns);
                var pw = r.Pw != "" ? "new one, saved on Save" : Logins.HasPassword(r.User) ? "password saved on this PC" : "no password yet (asks once)";
                var txt = new StackPanel();
                txt.Children.Add(Ui.Text(r.Trig + "   " + r.User, 14, FontWeights.SemiBold));
                txt.Children.Add(Ui.Text((r.Win != "" ? "Only in: " + r.Win : "Any program") + (r.Remind > 0 ? "   Reminder: " + r.Remind + " min" : "") + "   " + pw, 12.5, brush: "TextDim"));
                line.Children.Add(txt);
                list.Children.Add(line);
            }
        }

        void Edit(int at, bool pwOnly)
        {
            var cur = at >= 0 ? rows[at] : new Row { Trig = ";" };
            var win = new Window
            {
                Title = at >= 0 ? "Login " + cur.Trig : "Add a login", Width = 460, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize,
                WindowStartupLocation = WindowStartupLocation.CenterOwner, Owner = Window.GetWindow(page), Topmost = true,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI"),
            };
            win.SetResourceReference(Window.BackgroundProperty, "Surface");
            var p = new StackPanel { Margin = new Thickness(18) };
            var trig = Ui.Input(cur.Trig);
            var user = Ui.Input(cur.User);
            var pw = new PasswordBox { Padding = new Thickness(9, 7, 9, 7), FontSize = 14 };
            var wn = Ui.Input(cur.Win);
            var rem = Ui.Input(cur.Remind > 0 ? cur.Remind.ToString() : "");
            p.Children.Add(Ui.Field("Shortcut you'll type (start it with ;)", trig));
            p.Children.Add(Ui.Field("Username", user));
            p.Children.Add(Ui.Field(Logins.HasPassword(cur.User) && at >= 0 ? "New password (leave blank to keep the saved one)" : "Password (kept in Windows Credential Manager on this PC)", pw));
            p.Children.Add(Ui.Field("Only in this program (blank = anywhere)", wn, "A window title or ahk_exe name, like  ahk_exe javaw.exe"));
            p.Children.Add(Ui.Field("Remind me to log in again after this many minutes (blank = no reminder)", rem));
            var err = Ui.Text("", 12.5, brush: "Amber");
            p.Children.Add(err);
            var bar = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 6, 0, 0) };
            bar.Children.Add(Ui.MakeButton("OK", (_, _) =>
            {
                var r = new Row { Trig = trig.Text.Trim(), User = user.Text.Trim(), Win = wn.Text.Trim(), Pw = pw.Password != "" ? pw.Password : cur.Pw };
                int.TryParse(rem.Text.Trim(), out r.Remind);
                if (at < 0 && rows.Count >= 9)
                {
                    err.Text = "There's room for 9 logins.";
                    return;
                }
                var save = at >= 0 ? at : rows.Count;
                var tmp = rows.ToList();
                if (at >= 0)
                    tmp[at] = r;
                else
                    tmp.Add(r);
                var backup = rows.ToList();
                rows.Clear();
                rows.AddRange(tmp);
                if (Problem(r, save) is { } prob)
                {
                    rows.Clear();
                    rows.AddRange(backup);
                    err.Text = prob;
                    return;
                }
                win.Close();
                Render();
            }, on: true));
            bar.Children.Add(Ui.MakeButton("Cancel", (_, _) => win.Close()));
            p.Children.Add(bar);
            win.Content = p;
            if (pwOnly)
                win.Loaded += (_, _) => pw.Focus();
            win.ShowDialog();
        }

        loginCard.Children.Add(Ui.MakeButton("Add...", (_, _) => Edit(-1, false)));
        page.Children.Add(Ui.Section("Logins", loginCard));

        // ---- shared templates file
        var sh = new StackPanel();
        var shBox = Ui.Input(shared);
        shBox.IsReadOnly = true;
        sh.Children.Add(Ui.Field("The team's shared templates file (in SharePoint, synced by OneDrive). Blank = templates.txt in the Watchlog folder.", shBox));
        var info = Ui.Text("", 13, brush: "TextDim");
        void ShowInfo()
        {
            try
            {
                if (shared == "")
                    info.Text = "Using templates.txt in the Watchlog folder (" + set.Templates.Count + " templates).";
                else
                {
                    var body = File.ReadAllText(shared);
                    var m = System.Text.RegularExpressions.Regex.Match(body, @"(?im)^#\s*Wording version\s*:\s*(.*?)\s*$");
                    info.Text = "Found it" + (m.Success ? ", wording version " + m.Groups[1].Value : "") + ". A copy is kept on this PC in case SharePoint can't be reached.";
                }
            }
            catch (IOException)
            {
                info.Text = "Can't open that file right now (is OneDrive running and synced?). The last good copy on this PC is used until it can be.";
            }
        }
        ShowInfo();
        var shBtns = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        shBtns.Children.Add(Ui.MakeButton("Browse...", (_, _) =>
        {
            var dlg = new Microsoft.Win32.OpenFileDialog { Title = "Pick the team's templates file", Filter = "Templates (*.txt)|*.txt|All files|*.*" };
            if (shared != "" && File.Exists(shared))
                dlg.InitialDirectory = Path.GetDirectoryName(shared);
            if (dlg.ShowDialog() == true)
            {
                shared = dlg.FileName;
                shBox.Text = shared;
                ShowInfo();
            }
        }));
        shBtns.Children.Add(Ui.MakeButton("Clear", (_, _) => { shared = ""; shBox.Text = ""; ShowInfo(); }));
        sh.Children.Add(shBtns);
        sh.Children.Add(info);
        page.Children.Add(Ui.Section("Shared templates", sh));

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 24) };
        buttons.Children.Add(Ui.MakeButton("Save", (_, _) =>
        {
            try
            {
                foreach (var k in new[] { "LoginTrigger", "LoginUser", "LoginPassword" })
                    ini.DeleteKey(file, "User", k);
                for (int i = 1; i <= 9; i++)
                {
                    var sec = "Login" + i;
                    if (i > rows.Count)
                    {
                        ini.DeleteSection(file, sec);
                        continue;
                    }
                    var r = rows[i - 1];
                    ini.Write(file, sec, "Trigger", r.Trig);
                    ini.Write(file, sec, "User", r.User);
                    if (r.Win != "") ini.Write(file, sec, "Window", r.Win); else ini.DeleteKey(file, sec, "Window");
                    if (r.Remind > 0) ini.Write(file, sec, "Remind", r.Remind.ToString()); else ini.DeleteKey(file, sec, "Remind");
                    ini.DeleteKey(file, sec, "Password");
                    if (r.Pw != "" && !Logins.Save(r.User, r.Pw))
                        status.Text += "Couldn't save the password for " + r.User + ". ";
                    r.Pw = "";
                }
                // a removed login's password goes too (unless another login uses the same username)
                var keep = new HashSet<string>(rows.Select(r => r.User), StringComparer.OrdinalIgnoreCase);
                foreach (var u in oldUsers.Distinct(StringComparer.OrdinalIgnoreCase))
                    if (!keep.Contains(u) && Logins.HasPassword(u) && Logins.Remove(u))
                        Hands.Activity("Password deleted from this PC for " + u + " (login removed) (new app)");
                oldUsers = rows.Select(r => r.User).ToList();
                if (shared != "") ini.Write(file, "Templates", "Shared", shared); else ini.DeleteKey(file, "Templates", "Shared");
                Hands.Data = AppData.Load();
                Hands.Activity("Logins and shared templates file saved (new app)");
                Render();
                status.Text = "Saved. Your Watchlog picks the changes up by itself within a few seconds. " + status.Text;
            }
            catch (Exception ex)
            {
                status.Text = "Couldn't save: " + ex.Message;
            }
        }, on: true));
        buttons.Children.Add(Ui.MakeButton("Cancel", (_, _) => window.GoTo("home")));
        page.Children.Add(buttons);
        page.Children.Add(status);
        Render();
        return page;
    }
}
