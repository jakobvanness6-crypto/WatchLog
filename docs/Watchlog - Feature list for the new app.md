# Watchlog: feature list for the new app

Started Nov 28, 2026, from Watchlog v3.40.4 (the script's sections, its hotkey list, templates.txt and the README).

Jakob's rule: **keep absolutely everything.** The AutoHotkey version is only retired once every line below is ticked in the new app and has worked on a bay. This list grows as each stage looks closer at its part. If something is missing here, it still counts.

Column "Stage" is when it is planned to move (see "Watchlog - Moving beyond AutoHotkey.md", section 5). "Hands" means it types into or clicks in another program; those stay with the AutoHotkey part until Stage 4.

---

## 1. Hotkeys (Ctrl+Alt + ...)

All hotkeys stay on the same keys, and stay changeable in Customize.

| Keys | What it does | Stage |
|---|---|---|
| Ctrl+Alt+Space | Quick picker (find a template; pins, recent, first letters, Compact, numpad 1-9) | 3 |
| Ctrl+Alt+N, Numpad + | Call pad | 3 |
| Ctrl+Alt+Q / O | Add a quick note / open notes | 3 |
| Ctrl+Alt+J | Shift journal | 1 (view), 2 (edit) |
| Ctrl+Alt+L / Shift+L | Start of shift / end of shift | 4 (hands) |
| Ctrl+Alt+M | Watchlog home | 1 |
| Ctrl+Alt+E | Template editor | 2 |
| Ctrl+Alt+I | Window info (window under mouse + class) | 4 |
| Ctrl+Alt+Shift+S / Ctrl+Alt+W | Save window layout / put windows back | 4 (hands) |
| Ctrl+Alt+K | Log out of SDS | 4 (hands) |
| Ctrl+Alt+A / Shift+A | Clear all Alert Grid alerts / teach the clicks | 4 (hands) |
| Ctrl+Alt+D / Shift+I | New daily log in iTrak / teach the click | 4 (hands) |
| Ctrl+Alt+F / Shift+F | Full-entry log / teach the daily log fields | 3 (form), 4 (hands) |
| Ctrl+Alt+Shift+R | Repeat the last full-entry log | 3, 4 |
| Ctrl+Alt+Shift+N | Incident report from the open daily log | 3, 4 |
| Ctrl+Alt+Shift+E | End Time Now in the open daily log | 4 (hands) |
| Ctrl+Alt+T / Shift+T | Count sheet: stamp next line / show it | 3 |
| Ctrl+Alt+Shift+D | Shift dashboard | 1 |
| Ctrl+Alt+H | Cheat sheet | 1 |
| Ctrl+Alt+P / X / R | Pause, exit, reload (work even while paused) | 1 |
| App hotkeys from settings (Teams, Outlook, Spotify, Chrome, SDS, CMP...) | Switch to or open the app | 4 |
| Caps Lock | Caps Lock guard; clears Alert Grid | 4 (hands) |

## 2. Typed shortcuts

- [ ] All 33 code words, same names and wording: ;jack ;audit ;medical ;evict ;face ;start ;end ;interior ;exterior ;parking ;refuse ;selfex ;inventory ;account ;drop ;man ;close ;oc ;open ;auto ;cards ;break ;fill ;mfill ;player ;bv ;abandon ;found ;aml ;maint ;firm ;destroy ;badge
- [ ] Code-word prefix setting ([Triggers] Prefix=, default `;`)
- [ ] Stamps ;t ;dd ;dt (fire instantly), and the rule that no trigger may start with them
- [ ] Logins ([LoginN]): fire instantly, user + Tab + password + Enter, optional Window= (several programs with |), warnings for unsafe triggers
- [ ] Passwords only in Windows Credential Manager ("Watchlog: <user>"), asked once masked, change from tray; never typed into Notepad, Outlook, Teams, Word, Excel, OneNote, Slack and the rest of the safe list
- [ ] Hourly login reminder (Remind= per login)
- [ ] Autocorrect in every program (retypes, no clipboard) and in forms/pad; autocorrect.txt; expanding words counted in time saved
- [ ] @aliases from templates.txt (count=countstep, ct=counttables, cc=cards, med=medical...)

## 3. Templates and forms

- [ ] templates.txt, my-templates.txt, team templates file; same file format, read as is (no retyping)
- [ ] `{blanks}` become a form; Tab / Shift+Tab / Shift+Enter / Esc behaviour as today; Esc keeps the form 10 minutes
- [ ] Every box option: now, now+N, after <Box> [+N], time, money, under10k, percent, clip, last, next, pick, blank=, auto, only <Box>=<start>, {repeat}, lists (first is default), pick-or-type lists
- [ ] a/an article, `\n` new lines
- [ ] `>> Location | Topic | Reference` daily-log fill; @pit, @slots, @areas lookups; if options
- [ ] Remembered boxes (remembered.ini), bay per PC ([Bays]), open tables for the shift
- [ ] Form paste only into the window it started from; Alert Grid front check
- [ ] Skip forms already filled in (tray switch, off)
- [ ] Facial rec copies (alert # and match % from Edge), ;face rules (Reference NA, `| end | new`, auto when SAME/LOWER not copied)
- [ ] ;jack cash/cheque question, Time paid now+10; ;evict Length from Reason; ;audit fills the iTrak Audit window (Detail tab, Console #, Area Audited, Pit #N text, Start, End = From + 20 wrapping midnight, Remarks, Requested By route)
- [ ] Auto-reload when templates/settings change (every 2 s)

## 4. Call pad, picker, journal, notes

- [ ] Call pad: shorthand lines for every code word (positional fill), fill/open/auto/jack/bv/mfill/account..., several machine fills on one line = one log each, Numpad Enter setting, editable journal
- [ ] Quick picker: pins (picker pins.txt), recent 10 + use boost (picker.ini), first letters, full-entry logs listed, Compact
- [ ] Shift journal: one file per shift in Documents\Shift Journal, editable, edits count everywhere
- [ ] Quick Notes (Documents\Quick Notes.md) and the notes window
- [ ] Cheat sheet built from templates and settings

## 5. iTrak, Alert Grid, SDS and other programs (hands)

- [ ] New daily log; full-entry daily logs (teach fields, pick, repeat last); End Time Now; Save after fill (off, teach the Save button, 2 s Esc)
- [ ] Incident reports (incidents.txt, teach spots)
- [ ] Speed Normal / Fast / Fastest scaling every iTrak wait
- [ ] Alert Grid clear all at any window position and size; teach 5 spots; team copy per screen scaling; Caps Lock clear; acknowledged fallback
- [ ] SDS signs back in after 62 min ([SDS] ResignMinutes), hourly sign-in fallback, log out hotkey, keep SDS out of Alert Grid's spot for 2 min at start of shift
- [ ] Start of shift: Run1..9 2 s apart, wildcard version paths (newest wins), one Edge window with facial rec tab then Citrix tab, iTrak to front, list what wasn't found
- [ ] End of shift: confirm, normal close, offer force close, File Explorer special case
- [ ] Window layout save / put back per bay
- [ ] Taskbar clock (24 h + seconds + date, click-through), hide taskbar previews

## 6. Shift numbers

- [ ] Time saved (keystrokes, clicks at 0.5 s, autocorrect column, list of words; backfill rules)
- [ ] Shift count (seconds each, [ShiftTimes]), per-log timing
- [ ] Shift dashboard
- [ ] Break time tracker (m/s, editable break time: '45' or '15 left')
- [ ] Count sheet (replaces the 4 soft count code words)

## 7. Settings, team and safety

- [ ] Settings window (also first-run setup), Customize screens, light look default + dark look switch
- [ ] Settings order: own settings.ini > team-settings.ini > built in; [Modules] defaults; [User] NewOperator; [Paths] Browser, Chrome account, Citrix tab/URL
- [ ] Team setup (team folder), updates from the team folder, Make a copy to share
- [ ] Daily backups (14 days), Restore, Go back a version
- [ ] Activity log (%LOCALAPPDATA%\Watchlog\activity.log); failed saves logged
- [ ] Security and status window; display-scale warning; friendly error box
- [ ] Installs itself to %LOCALAPPDATA%\Programs\Watchlog; Start with Windows (shortcut to installed copy, strips the web mark, 30 s delay, Check start with Windows)
- [ ] OneDrive missing / conflict-copy warnings; moving from Log Templates
- [ ] Tutorial, About (version, owner, licence), tray menu, home window, icon

---

## Files the new app must read and write as they are today

templates.txt, my-templates.txt, incidents.txt, autocorrect.txt, picker pins.txt, settings.ini, team-settings.ini, remembered.ini, picker.ini, count sheet.ini, alertgrid.ini, itrak.ini and the other spot files, time saved files, Shift Journal folder, Quick Notes.md, activity.log, backups. Exact keys and formats get written down in Stage 0 (the "file rule book") before any of them changes hands.
