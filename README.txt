=======================================================================
  WATCHLOG  v3.40.4  -  README
  Shortcuts for surveillance log entries, logins and shift start/end
=======================================================================
Copyright (c) 2026 Jakob Blair Vanness. All rights reserved.
Watchlog is used only with the copyright holder's permission. No
copying, sharing, changing or redistributing it, in whole or in part,
without written permission. Provided "as is", without warranty. The
full licence is in LICENCE.txt (and tray menu > About Watchlog).

=======================================================================
  WATCHLOG 4.0 (2026-12-02): Watchlog is now a new app
=======================================================================
Watchlog 4.1.1 (Watchlog.exe, a C# / .NET 10 program, draft PRs #32, #34,
#35 and #36 (4.1.1: update folder test only; 4.1.0: smoother auto-fill, see READ ME - Watchlog.txt); earlier test builds were called "Watchlog Preview") now does everything this README describes for the
AutoHotkey Watchlog v3.40.4: the quick picker, call pad, typed code words,
iTrak and Audit fills, Alert Grid clear, shift start/end, logins (kept in
Windows Credential Manager), count sheet, incident reports, backups,
updates from the team folder, team setup, tutorial, pause/restart keys.
It reads the same files (settings.ini, templates.txt, itrak.ini,
alertgrid.ini, activity.log), so nothing has to be set up twice.
Jakob has switched the old Watchlog off on his bay; it is kept until he
signs off. Everything below is still correct for the old program and is
the reference for how each feature behaves. Not yet confirmed on a bay:
start/end of shift, logins in general, count sheet, teach screens,
updates, team setup, backups/restore, tutorial. Test list:
"new app/Watchlog Preview - Test list.md". Function-by-function map:
"new app/Watchlog - Every function accounted for.md".
Signing: the exe is unsigned. Jakob is looking at a paid code-signing
service; signing does not remove the Windows "run this file?" prompt
(that came from a OneDrive-targeted Startup shortcut, fixed).



Watchlog (called Log Templates before v3.0.1) runs quietly in the
background: its icon, a white log page with an eye on a teal square,
sits in the tray near the clock. You type a short trigger like ;jack
and it turns into a finished log entry. It also types logins, opens your work apps at the
start of a shift, closes them at the end, and keeps quick notes.

Click the teal icon (or press Ctrl+Alt+M) for the Watchlog home window:
every feature as a button with a picture, each showing its shortcut.
Right-click the icon for the menu (section 11).

Can't remember a trigger?  Ctrl+Alt+Space  finds a template by name,
first letters (cd = Card Destruction) or any word in it, with your
pinned and recent ones on top (see section 3).
Quickest way to see everything on your PC:  Ctrl+Alt+H  (cheat sheet).
The cheat sheet is built from the templates and settings on that PC,
so it always matches what's set up there.

New to it? Read QUICK START.txt first (one page).
A team can share one templates file on SharePoint (section 13), and
tray menu > Security and status shows everything the tool keeps and
where (section 15).


CONTENTS
  1. Files
  2. Hotkeys (Ctrl+Alt + a key)
  3. Typed shortcuts (triggers)
  4. Fill-in forms
  5. Template list
  6. Logins and passwords
  7. Hourly login reminder
  8. Start of shift (Ctrl+Alt+L)
  9. End of shift (Ctrl+Alt+Shift+L)
 10. Shift journal (Ctrl+Alt+J)
 11. Tray menu
 12. Editing templates.txt
 13. Team templates and your own templates
 14. Settings window and settings.ini reference
 15. Security, privacy and the activity log
 16. Setting it up on another PC, or for a new operator (the exe)
 17. Troubleshooting
 18. Rules worth keeping
 19. Newer features (break tracker, safeguards, code words that fill the daily log, call pad)


-----------------------------------------------------------------------
 1. FILES
-----------------------------------------------------------------------
Watchlog.exe installs itself to %LOCALAPPDATA%\Programs\Watchlog and
keeps these files in Documents\Watchlog (on OneDrive). The script
version keeps them next to Watchlog.ahk (for example
Documents\AutoHotkey). Either way:

  Watchlog.exe        The program (or Watchlog.ahk, the script version,
                      which IT can have on request: see section 16).
                      You shouldn't need to edit it.
  Watchlog.ico        The icon. Without it the tray shows a green H.
  templates.txt       The wording of every template. Edit freely. (If
                      the team's shared copy is set up, that one is
                      used instead. See section 13.)
  my-templates.txt    Your own extra templates (optional, section 13).
  incidents.txt       The incident reports for Ctrl+Alt+Shift+N, one per
                      line (v3.33.0, section 19). Edit freely.
  settings.ini        Your personal settings: logins (no passwords),
                      start/end of shift programs, app hotkeys, and the
                      last values you used. Tray menu > Settings changes
                      it for you. Keep it private.
  settings.example.ini  An example with no real usernames, to show others.
  QUICK START.txt     One page for someone new.
  README.txt          This file.
  LICENCE.txt         The licence: who owns Watchlog and how it may be
                      used.

Elsewhere:
  LaunchWork.bat      Opens iTrak facial rec and the Citrix page in Edge, for
                      double-clicking. Ctrl+Alt+L no longer uses it since
                      v3.23.0 (Documents, or the program folder).
  Quick Notes.md      Your quick notes (Documents). Made automatically.
  Shift Journal       A folder in Documents with every log you insert,
                      one file per shift. Made automatically.
  activity.log        What the tool did and when, on this PC only
                      (%LOCALAPPDATA%\Watchlog). See section 15.

MOVING FROM LOG TEMPLATES
  Watchlog was called Log Templates before v3.0.1. Put Watchlog.ahk,
  Watchlog.ico in the folder, then double-click Watchlog.ahk. The first
  time it runs on each PC it moves everything over by itself:
    - closes the old Log Templates if it's still running
    - saved passwords: each one moves to the new name ("Watchlog:
      <username>") the first time it's used, so nobody types them again
    - %LOCALAPPDATA%\Log Templates becomes %LOCALAPPDATA%\Watchlog
    - the Startup shortcut now starts Watchlog
  settings.ini, templates.txt, my-templates.txt, Quick Notes.md and the
  Shift Journal keep their names. Tray menu > Activity log lists what
  was moved. The old Log Templates.ahk isn't needed any more and can be
  deleted.

Save templates.txt, my-templates.txt or settings.ini (or have the team
file change on SharePoint) and the script reloads by itself within a
couple of seconds. No need to press anything.


-----------------------------------------------------------------------
 2. HOTKEYS  (hold Ctrl+Alt and press the key)
-----------------------------------------------------------------------
  Ctrl+Alt+Space    Find a template (the quick picker): type part of its
                    name, its first letters or any word in it, then
                    Enter. Ctrl+P pins one. See section 3.
  Ctrl+Alt+H        Cheat sheet (laid out in three columns since v3.15.0):
                    every template, login, app and hotkey on this PC.
  Ctrl+Alt+M        Watchlog home (v3.10.0): one window with a button for
                    everything (templates, shift, logins, setup) and how
                    this PC is doing. Clicking the tray icon opens it too.

  Ctrl+Alt+L        Start of shift. Opens the Bally apps (AlertGrid,
                    SDS, CMP) first, skips any already open, then opens
                    iTrak facial rec and the Citrix page in Edge.
                    See section 8.
  Ctrl+Alt+Shift+L  End of shift. Asks first (default No), logs you out
                    of SDS properly, then closes all work apps. See
                    section 9.
  Ctrl+Alt+K        Log out of SDS properly (the lock button, then Yes),
                    so the account doesn't get locked. SDS stays open at
                    its login screen.
  Ctrl+Alt+J        Shift journal: how many of each log you've done this
                    shift, with a Copy summary button. See section 10.
  Ctrl+Alt+Shift+D  Shift dashboard (v3.16.0): this shift, the last 7 and 30 days, and
                    break time left (v3.29.0). See SHIFT DASHBOARD in section 10.
  Ctrl+Alt+Shift+S  Save where your windows are right now (window layout).
  Ctrl+Alt+W        Put the windows back where you saved them. See the
                    WINDOW LAYOUT notes in section 16.

  Ctrl+Alt+S        SDS: switch to it, minimise it if it's already in
                    front, or open it if it isn't running.
  Ctrl+Alt+C        CMP: same as above.
  Ctrl+Alt+T        Teams         (same: switch, minimise or open)
  Ctrl+Alt+U        Outlook
  Ctrl+Alt+Y        Spotify
  Ctrl+Alt+G        Edge
                    (SDS and CMP come from [App1]/[App2] in settings.ini.
                    Teams, Outlook, Spotify and Edge are built in. You
                    can change their letters or add more, see section 14.)

  Ctrl+Alt+Q        Quick note. Type a note starting with a tag like
                    #todo, #incident or #idea. It's saved with the date
                    and time in Documents\Quick Notes.md.
  Ctrl+Alt+S, C ... (v3.9.0) The SDS and CMP app keys now also offer to log you in
                    once the program is in front: "Log in to SDS as ...?" Enter =
                    yes, Esc (or 6 seconds) = no. It uses the saved login locked to
                    that program (your ;prd). Only say yes on the login screen.
  Ctrl+Alt+L        (v3.9.0) at the end it asks "Sign in to SDS, CMP, Alert Grid
                    now?" and, on yes, signs into the programs it just opened.
                    [StartOfShift] SignIn=no turns the question off.
  Tray > Advanced > Choose my own update folder   (v3.9.0; also Settings > Updates) a folder of your
                    own, so you can test a build without the team getting it.
  Ctrl+Alt+A        Clear ALL alerts in Alert Grid (v3.8.0). Brings Alert Grid to
                    the front, does Ctrl+A, right-click, Acknowledge as received,
                    Submit and OK, then puts you back where you were. It clears
                    everything in the list, so look first. Never types a password.
  Caps Lock         (v3.9.5) With the Caps Lock guard on, the plain Caps Lock key does
                    nothing, so when Alert Grid is open it clears all the alerts (same
                    as Ctrl+Alt+A). Caps Lock still turns itself off when it is on.
                    [AlertGrid] CapsLockClears=no in settings.ini turns this off.
                    v3.17.1: it waits for you to let go of Ctrl/Alt/Caps Lock first, holds
                    Ctrl+A properly, watches the list turn blue and presses Ctrl+A again
                    if it didn't take, so it no longer clears only the top alert.
                    [AlertGrid] SelectWait= is now the longest it waits for that (ms,
                    default 120). With a single alert (nothing under it
                    to turn blue) it waits only about 0.04 s (v3.17.3). v3.17.4-6 trimmed every wait so a clear
                    stays quick when alerts are arriving many a second.
  Ctrl+Alt+Shift+A  Teach it the clicks, once per PC: clear alerts by hand and press
                    F8 (or Ctrl+Alt+Shift+A again if F8 needs the Fn key) over the top row,
                    the menu item, Submit, the final OK and the little button that clears the
                    acknowledged alerts (Ctrl+Alt+Esc cancels). Last it asks which line
                    of the right-click menu "Acknowledge as received" is (1 = top).
                    v3.18.0: Alert Grid can be anywhere and any size, maximised or not.
                    The spots are measured from inside the Alert Grid window, the
                    clear-acknowledged button keeps up with the edge it sits by when
                    the window is resized, and when Alert Grid is low on the screen
                    (the menu opens upward) it picks the menu line with the arrow keys.
                    A teach from an older version is changed over by itself the first
                    time. If Alert Grid is too small or off the screen it says so and
                    clicks nothing.
                    v3.26.1: fixes v3.24.1, which skipped the final clear-acknowledged click
                    after the fallback below. That button is now always clicked at the end.
                    v3.24.1: if the right-click menu doesn't open because acknowledged
                    alerts are in the list (Alert Grid only allows the menu on unacknowledged
                    ones), the clear-acknowledged button is clicked first (and the no-more-
                    alerts click), then the unacknowledged alerts are cleared as usual. It
                    needs the clear-acknowledged button taught (step 5 of the teach).
                    v3.19.2: after the clear button there's one more click, the box that
                    says there are no more alerts. It's step 6 of the teach (re-teach once:
                    an older teach still works but skips that click).
  Ctrl+Alt+D        (v3.19.0) Opens a NEW DAILY LOG in iTrak. iTrak has no keyboard
                    shortcut for it, so Watchlog brings the iTrak window (the Citrix
                    window, title "iTrak - [Daily Log]") to the front, moves the mouse
                    to the spot you taught and clicks (twice if it takes a button and
                    a menu line), then puts the mouse back. You stay in iTrak, ready
                    to type. It only clicks while iTrak really is in front.
  Ctrl+Alt+Shift+I  Teach it that click, once per PC: it asks if opening a new daily
                    log takes one click or two, then you hover over the button (and
                    the menu line) and press F8 (nothing is clicked for you while
                    teaching). The spot is measured from inside the iTrak window, so
                    the window can be anywhere; a spot near the right or bottom edge
                    follows that edge when the window is resized. If the window is
                    too small or off the screen it says so and clicks nothing.
                    settings.ini [ITrak]: Window= (part of the title, then ahk_exe,
                    default "iTrak ahk_exe wfica32.exe"), Pause= (ms between the two
                    clicks, default 300), RefuseIfResized=yes (don't click if the
                    window isn't the size it was when taught). Numbers only are kept,
                    in %LOCALAPPDATA%\Watchlog\itrak.ini.
  Ctrl+Alt+F        (v3.20.0) FULL-ENTRY DAILY LOGS, for logs that never change (Break,
                    Table Drop, Card Destruction). A short list opens: type the first
                    letters of the log's name (br, ta, ca), press Enter. Watchlog clicks
                    New daily log (the Ctrl+Alt+D click), waits for the new "Daily Log
                    Entry" window to open, then clicks Location, Topic, Reference and
                    Synopsis in turn: Location and Topic are typed in full
                    and accepted with Enter, Reference is typed, the Synopsis is pasted.
                    It asks nothing. It does not touch End Time and does not save: you
                    click Now and Save yourself. Each is counted in Time saved and the
                    shift journal ("Full log: Break"): 5 keystrokes for each drop-down,
                    the full length of the Reference and Synopsis plus 1 for each click,
                    and 2 for the new-log click.
                    The logs are lines in templates.txt (or my-templates.txt):
                      +Name = Location | Topic | Reference | Synopsis
                    e.g. +Break = Surveillance | Duty | NA | Break
                    Five come ready-made: Break, Table Drop, Start (start of shift), End
                    (end of shift) and Card Destruction. Start asks which bay (offering
                    the last one) and keeps it for the shift; End uses it without asking. A line that ends with | end also clicks End Time's
                    Now button once the log is filled (the End log does); {Bay} in a
                    synopsis is the bay entered at the start of shift (v3.20.2); {Bay?} always
                    asks which bay and keeps the answer for the shift (v3.20.3).
  Ctrl+Alt+Shift+E  Click End Time Now in the daily log in front (v3.29.0)
  Ctrl+Alt+T        (v3.39.0) COUNT SHEET: stamp the next soft count line with the time
                    now, typed where the cursor is. Ctrl+Alt+Shift+T shows the sheet.
                    See COUNT SHEET in section 19.
  Ctrl+Alt+Shift+N  Incident report from the open daily log (v3.33.0, section 19)
  Ctrl+Alt+Shift+R  Repeat the last full-entry log (new daily log, same boxes) (v3.28.0)
  Ctrl+Alt+Shift+F  Teach the four spots once per PC: open a new, empty daily log in iTrak,
                    run this, hover over Location, Topic, Reference, Synopsis and End Time's Now button (5 spots) and press F8
                    on each (nothing is clicked for you). The daily log form is its own window
                    (title "Daily Log Entry - N/A - \\Remote"), and the spots are measured from
                    inside it, so it can open anywhere but should stay the same size.
                    settings.ini [ITrak]: EntryWindow= (what to look for, default "Daily Log
                    Entry ahk_exe wfica32.exe"), EntryWait= (most ms to wait for the form after
                    New daily log, default 8000), EntrySettle= (ms to let it draw, default 600).
                    Not shared with the team yet.
  Tray > iTrak > Share my setup with the team   (v3.19.0) puts this PC's iTrak click
                    in itrak.ini in the team folder, filed by screen scaling, for PCs
                    that haven't been taught. A PC's own teach always wins.
  Tray > Alert Grid > Share my setup with the team   (v3.18.0) puts this PC's taught
                    clicks (numbers only) in alertgrid.ini in the team folder, filed by
                    screen scaling. A PC that hasn't been taught uses them, so teammates
                    don't have to teach. A PC's own teach always wins.
  Ctrl+Alt+O        Show all your quick notes in a window that is always up to
                    date (Open in Notepad button inside). v3.7.1
                    (Ctrl+Alt+T used to find notes by tag. It was
                    removed in v2.7 and T is now Teams.)

  Numpad +          The call pad (v3.12.0): a small pad to jot a phone call into with
  (or Ctrl+Alt+N)   one hand. See CALL PAD AND AUTOCORRECT in section 19. The + key on the number
                    pad opens it from any program except Watchlog's own windows;
                    Shift+ or Ctrl+ with it still types a +.
                    [CallPad] Key=off in settings.ini gives the + key back.

  Ctrl+Alt+E        The template editor (v3.10.0): change wording, add
                    templates and boxes, change lists like @tables,
                    without Notepad. See section 12. (Notepad is still
                    there: tray menu > Advanced.)
  Ctrl+Alt+I        Window info. Shows the title, program and class of the
                    window in front, and of the window under the mouse
                    (v3.32.0: for pop-ups that never come to the front),
                    and copies them. Use it when you need a Window= line
                    in settings.ini.

  Ctrl+Alt+P        Pause / resume every shortcut (high beep = on,
  Ctrl+Alt+X        low beep = paused). Same thing, two keys. Handy if
                    a trigger keeps firing where you don't want it.
  Ctrl+Alt+R        Reload the script. Rarely needed now that it reloads
                    on save, but it still works.

Ctrl+Alt+P, X and R keep working while shortcuts are paused.
The login reminder (section 7) still pops up while paused.


-----------------------------------------------------------------------
 3. TYPED SHORTCUTS  (triggers)
-----------------------------------------------------------------------
Every trigger starts with ; (semicolon), which makes it unlikely to
fire inside a normal word. Every trigger fires the moment you finish
typing it, so pause shortcuts (Ctrl+Alt+P) if you need to type one
literally.

  Templates      Just type the trigger, no Space or Enter needed.
                 e.g.  ;interior
                 A Space or Enter pressed out of habit in the next half
                 second is ignored, so it won't add a stray space or
                 submit a form early.
                 Triggers are case sensitive: ;jack works, ;JACK doesn't.

  Stamps         Fire the moment you finish typing (no Space needed):
                   ;t    @21:42              (time)
                   ;dd   2026-10-14          (date)
                   ;dt   2026-10-14 @21:42   (date and time)

  Logins         Fire the moment you finish typing. They type the
                 username, press Tab, type the password and press
                 Enter. Your login triggers are listed on the cheat
                 sheet (Ctrl+Alt+H). See section 6.

Templates paste the text, and your clipboard is put back the way it was
afterwards.

CAN'T REMEMBER A TRIGGER?  Ctrl+Alt+Space  (or tray menu > Find a template)
  A search box opens with every template listed, and the full-entry
  daily logs (the Ctrl+Alt+F list) too. Type part of a name (jack), a
  trigger (;bv), the first letters of a name (cd = Card Destruction,
  td = Table Drop), or any word from the log (ambulance, defective,
  trespass) and the list narrows as you type. The ones you use most
  get a small push up the list.
  With nothing typed (v3.36.0):
    first          your pinned ones, marked with a star
    then           the last 10 you ran, from anywhere (code word, this
                   finder, the call pad, Ctrl+Alt+F), marked "Recent"
    then           the full-entry daily logs (Break, Table Drop ...)
    then           the code word templates
    Up / Down      choose a template (PgUp / PgDn jump 10)
    Enter          insert it where you were typing, exactly as if you'd
                   typed its trigger (a form opens if it has blanks).
                   A full-entry log opens a new daily log in iTrak and
                   fills it in, the same as Ctrl+Alt+F.
                   Double-clicking a template does the same.
    Ctrl+P         pin the one picked, or unpin it
    Esc            close without inserting
  Compact (tick at the bottom): just the box and the list, no preview.
  Remembered on this PC.
  Pins are kept in "picker pins.txt" beside templates.txt, so OneDrive
  takes them to your other bays. The recent list and how often each was
  used are kept on this PC only (%LOCALAPPDATA%\Watchlog\picker.ini).
  Both hold names only (like ;card or Break): never the filled-in text,
  never a password. Logins are never listed, and Watchlog never types
  anything into the search box.
  Below the list it shows the wording, with the blanks in [brackets],
  and the trigger to type next time so you can skip the search.
  Typing a whole trigger in the search box runs it straight away, just
  like anywhere else. Logins never fire in the search box.
  Press Ctrl+Alt+Space again to close it.


-----------------------------------------------------------------------
 4. FILL-IN FORMS
-----------------------------------------------------------------------
A template with blanks in it opens a small form instead of pasting
straight away. Fill it in and it pastes the finished entry where you
were typing.

  Tab / Shift+Tab   next / previous box
  Enter             insert the entry
  Ctrl+Enter        add another (only on forms with an "Add another"
                    button, like ;bv)
  Esc               cancel (nothing is pasted)

  - "How it will look" at the bottom of every form shows the finished
    log as you fill in the boxes. With "Add another", the ones already
    added show above the one you're on.
  - The cursor starts in the first box you'd fill in: the first empty
    box or list. Boxes already filled with a time or a copied number
    are skipped (e.g. ;audit starts on Employee type).
  - A box you leave empty keeps a placeholder like XX or AXXXX. That
    makes a missing detail easy to spot, but it doesn't stop the entry
    being pasted. Check for leftover XX before you save the log.
  - Some boxes do work for you:
      time boxes      2130 becomes 21:30, 930 becomes 09:30
      money boxes     10000 becomes 10,000  (the $ is in the template)
                      In ;player, a decimal point means thousands:
                      3.3 becomes 3,300 and 1.5 becomes 1,500
                      (500 stays 500)
                      In ;jack (v3.33.1), any amount under 10,000 means
                      thousands, since supervisor jackpots are always
                      10,000 or more: 12 becomes 12,000, 12.5 becomes
                      12,500, 11421.11 stays 11,421.11
      percent boxes   67 becomes 67%
      machine boxes   letters come out as capitals: b1410 becomes
                      B1410, nrt2 and nrt4 becomes NRT2 and NRT4
      "now" boxes     already filled with the current time
      "now+20" boxes  filled with the time 20 minutes from now
      clip boxes      if you copied an employee # (4-8 digits) first,
                      it's already filled in (a longer copy works too, if
                      it has just one number like that in it)
      ;audit type     if the text you copied has a job title in it (Pit
                      Manager, Dealer...), the type box opens on it
      ;face           the alert # (8 digits) and the match % you copied
                      from the facial rec page in Edge fill themselves in,
                      in either order. Details under "Facial rec copies".
      list boxes      pick from the list, or type over it, depending
                      on the template. Typing the start of an item fills
                      in the rest (d becomes Dealer, ca becomes Cage
                      Cashier); keep typing to replace it, Backspace
                      to remove it. Typing just the number picks the
                      item ending in it: 202 becomes FB202
      ATM amount      (;mfill) fills in 100,000 when you pick an ATM;
                      type over it if it's different
      Bay box         remembers the bay you typed last time
  - "a/an" in a template picks the right word for what follows it
    ("an employee", "a guest").
  - Several in one log (;bv): fill in the first machine and press
    "Add another" (or Ctrl+Enter). The boxes clear for the next one and
    the form's title counts how many are added. Insert pastes them all
    as one log, one machine per line:
        A1234 #5678 (Full)
        B2345 (Defective)
    If the boxes are empty when you press Insert, that last one is
    skipped. The shift journal counts it as one log.
  - Several tables on one line (;open, ;auto, v3.19.3): pick a table,
    press "Add another" (or Ctrl+Enter) and pick the next. The table box
    starts empty and clears each time; Insert pastes one line:
        BJ205, BJ206 and RO204 Opened.
    A table added twice is only listed once.


-----------------------------------------------------------------------
 5. TEMPLATE LIST  (as of v3.29, from templates.txt)
-----------------------------------------------------------------------
Forms (open a form):
  ;jack         Supervisor jackpot: amount, machine, window #, time paid
  ;audit        Employee audit: type, employee # (clip), from now,
                location, area audited. The end time isn't asked: it is
                always 20 minutes after From (v3.40.1). Fills the
                iTrak Audit window (v3.34.0, see section 19)
  ;medical      Medical: employee/guest, location, what the review
                showed, outcome (pick one)
  ;evict        Trespass: location, reason, length
  ;face         Facial recognition alert: alert #, result, match %
  ;start        Start of shift, Bay (remembers last bay)
  ;end          End of shift, Bay (remembers last bay)
  ;open         Table opened: table (Ctrl+Enter adds another, same line)
  ;auto         Table closed and auto-close started: table (Ctrl+Enter
                adds another, same line)
  ;cards        Card change on a table
  ;fill         Table fill: table and amount (Ctrl+Enter adds another table)
  ;mfill        Machine fill: NRT or ATM and amount (Ctrl+Enter adds another)
  ;player       Player log: player # (or RN if not rated), spot, table,
                buy-in, up/down
  ;bv           Emergency BV pull: machine, asset # (left out if empty),
                reason. Add another for several machines in one log.
  ;abandon      Abandoned credits review: found at, patron found at,
                TITO value
  ;found        Abandoned credits printed off and taken to Security:
                amount, machine
  ;aml          AML alert: alert #, machine, time (now)
  ;firm         NRT firmware check: department/title (starts as Operations Supervisor), location/NRT # (n2 becomes NRT2), DUB # (with the fixed shot note)
  ;maint        Machine maintenance
  ;count        Soft count: opens the count sheet (v3.39.0; Ctrl+Alt+T stamps the
                next line). Replaces ;countstep ;counttables ;countslots ;countpull.
  ;badge        Pass 17-01 to 17-09: contractor employee (type the company over XXXXX) or interview
  ;account      Account review: account # (the # stays if left empty)
  ;refuse       Refused entry: how many patrons (one to 5, or type
                it), the reason (no ID, insufficient ID, expired ID,
                signs of intox) and, if you fill it in, what you
                observed, put in brackets after the reason

Quick (paste straight away):
  ;interior     Interior door check
  ;exterior     Exterior door check
  ;parking      Parking lot patrol
  ;selfex       Self-exclusion: patron taken into PlaySmart
  ;inventory    Inventory transfer, Delta Podium to Main Bank
  ;drop         Table drop
  ;man          Garbage sweep (EVS Attendant escorted into Cage Mantrap)
  ;close        Table closing (tray lids, tokes)
  ;destroy      Card destruction
  ;break        Break (fills the daily log and starts the break time count, v3.29.0)

Code words marked with >> in templates.txt also open (or use) a daily log in iTrak and
fill Location, Topic and Reference: ;cards ;break ;start ;end ;interior ;exterior ;parking
;drop ;man ;destroy ;account ;fill ;open ;auto ;jack ;bv ;mfill. See section 19.

If you add or change templates, the cheat sheet (Ctrl+Alt+H) is always
the up-to-date list. This one is a snapshot.


-----------------------------------------------------------------------
 6. LOGINS AND PASSWORDS
-----------------------------------------------------------------------
Right-click the tray icon > Settings. The Logins list shows each login
shortcut, its username, where it works, its reminder, and whether this
PC has its password saved (never the password itself).
  Add...               shortcut, username, and the password (or leave
                       the password blank and it asks the first time
                       you use the login). Optional: only works in one
                       program's window, and a log-in-again reminder.
  Edit...              change any of it (double-click a login works too)
  Change password...   type the new one. Do this on each PC you use.
  Remove               removes the login, and when you press Save it
                       also deletes its saved password from this PC
Nothing changes until you press Save. The script then reloads.

Typing a login's shortcut types:
  username, Tab, password, Enter

Passwords are NOT in settings.ini. They're kept in Windows Credential
Manager on each PC, named "Watchlog: <username>". They're tied
to your Windows sign-in, so anyone using the PC while you're signed in
could use your login shortcuts. Lock the PC (Win+L) when you step away.
They don't sync through OneDrive, so each other bay PC asks for a
login's password once, the first time you use it there (the box hides
what you type).

To see or delete saved passwords yourself: Control Panel > Credential
Manager > Windows Credentials, entries starting "Watchlog:".

The window lock keeps a login from firing anywhere else. A login can be
locked to one program or to several, separated by | (for example
"SDS ahk_exe javaw.exe | ahk_exe CMPDesktop.exe | AlertGrid"). It types
only while one of them is in front, and checks again just before it
types. In Settings, Add or Edit a login and press Pick window: click the
program you want and its name is filled in (press it again to add
another). Logins without a lock work in any program, so the ; at the
start is their only protection; the Settings list shows "(any program)"
for them and Security and status says so. The Settings window won't save
a shortcut without a ; unless it has a window lock. (Windows' own lock
screen can't be typed into by any program like this.)

Login shortcuts never fire in the template finder or the Settings
window, so typing one there can't type a password. Each time a login is
used, the activity log notes the username and the program it went into
(never the password). See section 15.

If an old settings.ini still has a Password= line, the script moves it
into Credential Manager, deletes it from the file and tells you.


-----------------------------------------------------------------------
 7. HOURLY LOGIN REMINDER
-----------------------------------------------------------------------
SDS SIGNS BACK IN BY ITSELF (v3.10.1)
SDS logs you out an hour after you sign in. When you sign in to SDS with
its saved login (by typing the shortcut, the Yes/No question, or Ctrl+Alt+L),
Watchlog starts a 62-minute countdown. When it runs out and SDS is back on
its login screen, SDS comes to the front, the saved login is typed, and the
window you were in is put back. If SDS still says Welcome it looks again
every minute (up to 6 times). Because of this, the "log in again" pop-up
is not shown for the SDS login. Settings > Logins has the tick box and the
number of minutes (settings.ini: [SDS] ResignMinutes=62, 0 = off). Nothing
is typed unless SDS is really on its login screen.

For an app that signs you out every hour. In tray menu > Settings, edit
that login and put 55 in "remind me to log in again after this many
minutes". (In settings.ini it's a Remind=55 line under that login.)

Each time you use that login, a 55-minute countdown starts. When it runs
out you get a small pop-up in the bottom-right corner
saying it's time to log in again, with the trigger to use. It doesn't
take the keyboard away from the window you're typing in, and it only
makes no sound unless you tick "Beep when the login reminder pops up" in Settings (v3.9.4), so it's easy to miss if you're away. Press
Esc (from any window) or click OK to close it, or just log in again:
using the login closes the pop-up and restarts the countdown.

The countdown survives a reload (the last login time is kept on the PC),
so saving templates.txt doesn't reset it.


-----------------------------------------------------------------------
 8. START OF SHIFT  (Ctrl+Alt+L)
-----------------------------------------------------------------------
What happens, in order (about 20 seconds):
  1. A "Opening work apps..." message shows in the middle of the screen.
  2. The programs in [StartOfShift] open one second apart (AlertGrid,
     SDS, CMP). Any it can see are already open are skipped, so pressing
     it twice normally won't give you two copies. (It spots them by
     window title, so an app still starting up can be missed.)
  3. It waits until those programs have their windows up (LaunchWait
     seconds at most, never less than 20).
  4. It opens two tabs in one Edge window (if Edge is already open, it
     asks first whether to open them again; No is the default, so you
     don't get every tab twice): facial rec (OLG iTrak) first, then the
     Citrix Receiver page, so Citrix is the tab you see and you can
     launch iTrak from there. Since v3.23.0 nothing else is opened and
     no tabs are searched for. The addresses are FaceUrl and CitrixUrl
     in settings.ini (also in Settings); blank FaceUrl = not opened.
  5. It puts your saved window layout back, then brings the Edge window
     with the Citrix page to the front. For 2 minutes after that
     (v3.35.3) it keeps SDS in its saved spot: when SDS swaps its login
     screen for the main screen, opens a new window, or lands on the
     Alert Grid's spot, it is put back. If you drag SDS yourself it is
     left alone. Same for 1 minute after the hourly SDS sign-in.
  6. If anything couldn't be found, a message lists it.

Still manual: launching iTrak itself from the Citrix page (its launch
file only works once, so it can't be automated).

Bally version numbers: paths use * (e.g. AlertGridUI*) so a new
version number in the folder name (15_9 to 15_14) doesn't break the
path. The newest version folder found is used. If an upgrade changes
the folder layout or file names, the path in settings.ini still needs
updating.


-----------------------------------------------------------------------
 9. END OF SHIFT  (Ctrl+Alt+Shift+L, or tray menu)
-----------------------------------------------------------------------
  1. Asks "Log out of SDS and close all work apps?" and reminds you to enter your End of
     Shift log first (Ctrl+Alt+J has your shift summary). Default is
     No, so a stray Enter does nothing. Yes also ends the shift in the
     shift journal.
  2. Logs you out of SDS properly first (closing it while logged in
     locks the account): it clicks the lock button next to the red X
     and answers Yes to "will be logged out". If it can't do that, it
     asks you to log out of SDS yourself and closes nothing until you
     press OK.
  3. Closes every window of the programs in [EndOfShift] Close= the
     normal way, so anything unsaved can still ask you.
     Default list: Outlook (old and new), Teams, the Bally apps, CMP,
     iTrak (Citrix), Spotify, Edge, and File Explorer windows.
  4. Waits 5 seconds. If anything is still open, it lists it and offers
     to force it closed (default No; unsaved work in it would be lost).

File Explorer is special: only its folder windows are closed. It's
never force-closed, because the same program runs the taskbar.


-----------------------------------------------------------------------
 10. SHIFT JOURNAL  (Ctrl+Alt+J)
-----------------------------------------------------------------------
Every log you insert, quick or form, is also saved with the time it
went in. Logins and passwords are never saved.

Ctrl+Alt+J opens the journal window (v3.15.0): the count of each log at
the top, and below it every log of this shift as text you can EDIT. Click
in it, fix a typo or delete a line, then Save changes (Undo edits puts back
what was saved; closing asks if you have unsaved edits). A log inserted
while the window is open is kept: it is added after your text. If the file
was changed by something else meanwhile, nothing is overwritten and the
window tells you (Copy shift text keeps what you typed). Copy summary uses
the edited text.
  Edits count everywhere (v3.17.0): each log in the journal now has a tag
  like [k112] after its title, the keystrokes that log saved. When you
  Save changes, a log you removed comes off Shift count, this shift's
  numbers, Time saved (day, week, month, since the start) and the Shift
  dashboard, with exactly its own keystrokes. Renaming a log's title (keep
  the [k] tag) moves it to the other log type; a log you type in by hand
  counts as one log saving nothing unless you give it a [k] tag. Logs from
  before v3.17.0 have no tag, so they come off at the average for their
  type. Logins, stamps, Alert Grid clears and app switches aren't in the
  journal, so they stay as counted. The tags don't show in the counts or in
  Copy summary.

SHIFT COUNT (tray > Shift count, the Shift count tile on the home window,
or the Shift count button in Time saved)
  An exact tally of one shift, item by item: how many of each template
  (by name), each login, each time stamp (;t ;dd ;dt), each Alert Grid
  clear and each app switch (Ctrl+Alt+T, U, G and so on), with the
  keystrokes each one saved and a total. It starts by itself with the
  first thing you do, starts again after End of shift (or 6 hours of
  nothing), and "Start a new count" restarts it by hand. Copy report
  puts the numbers on the clipboard. Numbers only: never log text or
  passwords. Kept in time saved.ini, same as Time saved.

SHIFT DASHBOARD (Ctrl+Alt+Shift+D, tray > Shift dashboard, or the Dashboard
button in Shift count / Time saved)  -  new in v3.16.0
  Three tabs. This shift: tiles for logs, alert clears, typing saved and
  shift length, then logs by type as bars. Week and Month: one row per day
  (logs, alert clears, typing saved), the top log types, and on Month the
  busiest day and the previous 30 days for comparison. Copy summary puts
  a plain-text shift summary on the clipboard; Save as a sheet writes a
  one-page HTML sheet to Shift Reports (next to settings.ini) and opens it
  to print. The tick box leaves typing saved off the copy and the sheet.
  "Alert clears" counts each Clear all, not each alert. Numbers only: log
  type names and counts, never log text, employee numbers, patron names,
  machine or alert numbers. Kept on this PC in time saved.ini ([DayItems]),
  nothing sent anywhere. Week and Month fill in from the day v3.16.0 is
  installed (older days show logs and typing saved only).

TIME SAVED (tray > Time saved, or the Time saved button in Ctrl+Alt+J)
  Every log, login and time stamp adds up the keystrokes it saved: the
  length of what went in, minus what you typed (the shortcut, what you
  put in the boxes, one Tab or Enter per box). A box left blank saves
  nothing. Time is worked out at 40 words a minute (200 keystrokes).
  Clicks too (v3.35.5): the clicks and menu picks Watchlog does for you
  are counted apart, in a Clicks column, and each one adds half a
  second (settings.ini [TimeSaved] SecondsPerClick=). Only the clicks
  you would make by hand on the normal path: an Alert Grid clear is 5
  to 7 (row, right-click, menu line, Submit, OK, clear button, no more
  alerts box), a new iTrak daily log its taught clicks, a full-entry
  log 1 per box plus Now, an incident 1 for Create Incident plus 1 per
  box, ;audit 1 per box plus each Requested By click, an app switch 1.
  Retries, waiting for windows and the mouse going back aren't counted.
  Earlier days get a cautious estimate once, when v3.35.5 first starts
  (see section 19).
  Autocorrect too (v3.36.1): a word in your autocorrect list that
  expands (at least 3 letters longer than what you typed) counts the
  letters it adds, in every program, the call pad and the forms. Plain
  spelling fixes add nothing. The Autocorrect column counts the words;
  the Autocorrect words button shows which ones pay off.
  The window shows this shift, today, the last 7 and 30 days, and
  everything since the first day, with a Copy report button.
  Ctrl+Alt+J shows this shift's time saved at the top.
  Only the numbers are kept, per day, in
  %LOCALAPPDATA%\Watchlog\time saved.ini on this PC. No log text.

Where: Documents\Shift Journal, one plain text file per shift, named
by the date the shift started (2026-10-15.txt). A night shift that
runs past midnight stays in one file. A new shift starts with the
first log after Ctrl+Alt+Shift+L, or after 6 hours with no logs.

What a file looks like:
  === Shift started Thu Oct 15, 2026  18:02  (BAY3-PC) ===

  18:20  Audit
         Surveillance observed Dealer Employee # 1234567 from ...

  18:41  Jackpot
         Operations Supervisor advised of a $10,000 Supervisor ...

Ctrl+Alt+J (or tray menu > Shift journal) shows this shift's count of
each log, for example 12 Audit, 3 Jackpot, 9 Soft count step.
  Copy summary   copies one line you can paste into your End of
                 Shift log, e.g.
                 Shift summary (18:20 - 05:47): 47 logs. 12 Audit, ...
  Open journal   opens the shift's file in Notepad, so you can copy a
                 log again if iTrak or Citrix lost it.

Settings (tray menu > Settings > Shift journal):
  Save each log's time, name and text      (the default; Save=full)
  Save only the time and template name     (Save=counts)
  Don't keep a shift journal               (Save=off)
  Delete shift files after 7, 14, 30 (the default), 60 or 90 days,
  1 year, or Never  (KeepDays= in settings.ini, 0 = never)
If your manager would rather log text isn't kept outside iTrak, use
"only the time and template name". The summary still works.

Old shift files are deleted automatically once they're older than the
KeepDays setting (checked at start-up and every few hours). Only files
named like 2026-10-15.txt in the journal folders are touched, never one
from the last two days. The activity log notes how many were deleted.
You can also delete any of them yourself at any time.

If OneDrive isn't running, the journal goes to a folder on that PC
instead (%LOCALAPPDATA%\Watchlog\Shift Journal (this PC)) and a
notice says so once.


-----------------------------------------------------------------------
 11. TRAY MENU  (right-click the Watchlog icon near the clock)
-----------------------------------------------------------------------
A plain click on the icon opens the Watchlog home window (Ctrl+Alt+M).
Right-click it for this menu (v3.10.0: each item has a small picture,
and the less-used items sit in sub-menus):

  Watchlog v3.10.0 (date)       Which version is running, whether
                                it's up to date, the program check
                                code, and where the templates come from
  Watchlog home                 Same as Ctrl+Alt+M (bold: a click on
                                the icon does this)
  Call pad                      Same as Numpad + (v3.12.0)
  Find a template               Same as Ctrl+Alt+Space
  Cheat sheet                   Same as Ctrl+Alt+H
  Shift journal                 Same as Ctrl+Alt+J
  Quick notes                   Same as Ctrl+Alt+O
  Time saved                    How much typing Watchlog has saved
                                (see TIME SAVED in section 10)
  Shift count                   Exact tally of this shift, item by item
                                (see SHIFT COUNT in section 10)
  Shift dashboard               Same as Ctrl+Alt+Shift+D (v3.16.0)
  Count sheet                   Same as Ctrl+Alt+Shift+T (v3.39.0)
  Change break time...          Set the break minutes used this shift by
                                hand (v3.33.2). See BREAK TIME TRACKER.
  Start of shift                Same as Ctrl+Alt+L
  End of shift (close apps)     Same as Ctrl+Alt+Shift+L
  iTrak >                       New daily log (Ctrl+Alt+D), Teach the click
                                (Ctrl+Alt+Shift+I), Full-entry log (Ctrl+Alt+F),
                                Teach the daily log fields (Ctrl+Alt+Shift+F),
                                Incident report (Ctrl+Alt+Shift+N), Teach the
                                incident report spots (v3.33.0), Teach the
                                audit spots (v3.34.0), Share my setup
  Alert Grid >                  Clear all alerts (Ctrl+Alt+A), Teach the
                                clicks (Ctrl+Alt+Shift+A), Share my setup
                                with the team (v3.18.0)
  Windows >                     Save window layout, Put windows back,
                                Caps Lock guard, Clock at the bottom left
                                of the taskbar, Hide taskbar window
                                previews (ticked = on; v3.32.0)
  Template editor               Same as Ctrl+Alt+E (section 12)
  Customize Watchlog...         Shortcut keys, shift programs, lists,
                                autocorrect, timing, full-entry logs (v3.21.0)
  Dark look                     Ticked = dark windows (v3.22.1)
  Autocorrect in every program  Ticked = on (v3.33.0, this PC)
  Skip forms that are already   Ticked = a form whose boxes are all filled
  filled in                     in (no pick list) inserts without showing
                                (v3.33.0, off unless ticked)
  Settings                      Section 14
  Tutorial                      The guided tour again
  About Watchlog                Version, copyright and the licence
  Advanced >                    Security and status (15), Activity log
                                (15), Make a copy to share (16), Edit
                                templates / my templates / settings /
                                the autocorrect list in Notepad, Open
                                Watchlog folder, Check start with
                                Windows (v3.35.4), Choose my own update
                                folder, Back up my settings and templates
                                now, Restore from a backup..., Go back to
                                the previous version... (v3.28.0), Pause
                                all shortcuts, Reload
  Exit Watchlog                 Closes it (start it again from the
                                Start menu)

CUSTOMIZE WATCHLOG  (v3.21.0: tray menu > Customize Watchlog, or the Customize button on the home window)
  Screens for the things that used to mean editing a file. Each opens in its own
  window and applies when you save. Nothing here touches your passwords.
  - Full-entry daily logs: a list of the logs Ctrl+Alt+F fills in. Add, Edit, Copy,
    Delete; the Edit box has Name, Location, Topic, Reference, Synopsis and a tick for
    "Click End Time's Now button". "Try it in iTrak" runs the picked log for real. Saved
    as the + lines in templates.txt (or my-templates.txt), the old file kept as .bak.
    A log from the team's shared file can't be changed here (copy it first).
  - Shortcut keys: pick a different key for any Ctrl+Alt shortcut (find a template, the
    call pad, quick note, notes, journal, start and end of shift, home, template editor,
    window info, save/put back layout, log out of SDS, the Alert Grid and iTrak keys, the
    full-entry log and its teach key, the dashboard, the cheat sheet). Click a box and
    press the keys; use Ctrl, Alt or Win with them; two shortcuts can't share a key. Not
    changeable: pause (Ctrl+Alt+P or X), reload (Ctrl+Alt+R), the app keys, the keys
    inside forms. Kept in settings.ini [Hotkeys] (id=key); "Back to the standard keys"
    clears them. Saving restarts Watchlog. The tray menu, home window and cheat sheet show
    the keys you picked; some messages elsewhere may still show the standard names.
  - Start and end of shift: the programs Ctrl+Alt+L opens, in order (Add, Edit, Remove,
    Move up/down; a * in a path means any version; "spot it by" is how it tells a program
    is already open) and the list of programs the end of shift closes. Kept in
    settings.ini [StartOfShift] Run1...Run9, Window1...Window9 and [EndOfShift] Close.
  - Shared lists: opens the template editor on its Shared lists tab (tables, machines...).
  - Autocorrect words: the list in autocorrect.txt as a table: tick = on, Add, Edit,
    Delete, search, "Back to the built-in list", and a switch for autocorrect as a whole.
    The old file is kept as autocorrect.txt.bak.
  - Speed and timing: the waits for Alert Grid (between clicks, for Select All) and iTrak
    (between clicks, for a new log, after the form opens). Standard values are shown;
    "Back to the standard values" clears them. settings.ini [AlertGrid] and [ITrak].
    The overall level (Normal / Fast / Fastest) is tray > iTrak > Speed (v3.38.1): a
    number typed here is used as written at every level.
  - Logins and reminders, Caps Lock, journal, updates: open Settings on the right tab.
  Settings, the template editor and the autocorrect editor all still work as before.

LOOK  (v3.22.0, light by default since v3.22.1)
  Every Watchlog window uses a blue accent (the old teal is gone). The home window
  has three panels at the top: logs this shift, logins this shift and typing saved
  this shift. Tabs (Settings, the template editor, the dashboard) are drawn as a
  row of buttons.
  There is also a dark look: tray menu > Dark look (a tick shows when it is on), or
  Customize Watchlog > the "Dark look" tick box (settings.ini [Look] Dark=yes or no).
  It applies to windows opened from then on. In the dark look, dark text turns light and
  white panels turn dark; on Windows 10/11 the buttons, lists and scroll bars go dark
  too. The Caps Lock banner stays red.

WATCHLOG HOME  (click the icon, or Ctrl+Alt+M)
  Big buttons in three groups: Logs (call pad, find a template, cheat
  sheet, journal, quick notes, time saved, shift count, dashboard), Logins
  (one button per saved login) and Set up (template editor, settings,
  tutorial, security and status, about, save window layout) plus a Customize
  button (see above). The Shift
  buttons (start, end, log out of SDS, clear Alert Grid, new iTrak daily
  log, put windows back) were removed in v3.20.0: use the shortcuts, or the
  cheat sheet (Ctrl+Alt+H) if you forget them. Each button shows its shortcut, so new
  operators learn them as they go. It closes when you press a button,
  and anything that types goes into the window you were in before.
  A login button brings up the program its login is locked to; a login
  that isn't locked asks which window first ("Type the ;jakob login
  into this window?").
  Along the bottom: whether this PC is up to date, the templates and
  wording version, whether Alert Grid is taught, this shift's time
  saved, and ticks for the Caps Lock guard and pausing all shortcuts.

The tray menu is the backup if another program ever grabs a Ctrl+Alt
hotkey. "Change a login password" moved into Settings in v3.0.

WHICH VERSION AM I RUNNING?  AM I UP TO DATE?
  Hover over the icon, or look at the top of the tray menu. Every time
  the script loads it also shows "Watchlog v3.7.0 running" in the
  bottom-right corner for a few seconds.

  The templates file has a line near the top, "# Program version:
  3.4.2", saying which version everyone should be on. With a team
  templates file on SharePoint, whoever hands out a new
  Watchlog.ahk changes that line too, and then any PC still on an
  older version:
    - gets a pop-up saying it's out of date and where the new file goes
    - shows "update needed" on the tray icon and the tray menu
    - says "OUT OF DATE" in the version box and in Security and status
  When it's current, the load note says "(up to date)".

  Click the version line at the top of the tray menu to see whether
  you're up to date and the program check code (like 47E3-2566). The
  same code on two PCs means exactly the same Watchlog.ahk, so
  comparing codes catches a copy that was changed by hand.

UPDATING EVERYONE (with a team templates file on SharePoint)
  Put the new Watchlog.ahk (and Watchlog.ico) in the same SharePoint
  folder as the team templates.txt, and change its "# Program version:"
  line. When OneDrive brings it down, each PC asks "Update now?". Yes
  checks that the new file loads, keeps the old one as a backup in
  %LOCALAPPDATA%\Watchlog, swaps the new one in and reloads. Later asks
  again next time Watchlog starts. It only ever updates from that one
  folder, and a file that doesn't load is refused (the PC stays on its
  version and the activity log says why).


-----------------------------------------------------------------------
 12. EDITING templates.txt
-----------------------------------------------------------------------
THE TEMPLATE EDITOR  (Ctrl+Alt+E, v3.10.0)
  The easy way. At the top, pick the file: the team's templates (or
  templates.txt) or your own my-templates.txt.
  Templates tab: the list on the left (type in the search box to find
  one). Pick one and change its shortcut, name, section or wording on
  the right. The boxes in it are listed underneath: Add a box opens a
  small form (name, what goes in it: text, a list, a shared list,
  steps, the time now, a time, money, a percentage, a copied number,
  remember last time, facial rec alert # or match %, plus extras like
  capitals, what to leave when empty, something in front or after).
  The new box goes where the cursor is in the wording. Double-click a
  box (or Change box) to change it; Remove box takes it out.
  "How it will look" shows the finished log; anything wrong (a clash
  with another shortcut, a missing } or list) shows in red.
  New, Copy and Delete under the list. Several in one log = {repeat}.
  Shared lists tab: pick @tables (or any list), one choice per line.
  Rename changes every template that uses it.
  Save writes the file: it keeps a copy of the old one first
  (%LOCALAPPDATA%\Watchlog\template backups, the last 20) and moves
  the "# Wording version" line on. Saving the team's file asks once,
  since it changes every bay. If someone else saved the file while you
  had it open, it asks before writing over theirs. The new wording
  works as soon as you close the editor. Shortcuts don't fire inside
  the editor, so typing ;jack there is safe.

BY HAND IN NOTEPAD
Tray menu > Advanced > Edit templates in Notepad opens it. Save and the
script reloads by itself. The same rules apply to my-templates.txt and
to the team's shared file. The top of templates.txt has the full
instructions; the short version:

  ;trigger (Name) = the text that gets pasted

  - Start every trigger with ; and use no spaces in it.
  - No trigger can be the start of another one, because it would fire
    before you finish typing the longer one (that's why the soft count
    step used to be ;countstep, not ;count). The script tells you if two clash.
  - Don't start a trigger with ;t ;dd or ;dt (those are the stamps).
    The script skips such lines and tells you.
  - (Name) is optional. It shows on the form and the cheat sheet.
  - Lines starting with # are notes and are ignored.
  - \n makes a new line.

Blanks (any of these makes the template a form):
  {Machine}                    plain box
  {Who: employee | guest}      list you can pick from or type over
  {Outcome: pick | A | B}      list you must pick from
  {From: now}                  time box filled with the time now
  {To: now+20}                 time box filled with now + 20 minutes
  {To: after From}             not asked: From + 20 minutes (settings.ini
                               [ITrak] AuditMinutes), past midnight too (v3.40.1)
  {Time paid: time}            time box (2130 becomes 21:30)
  {Amount: money}              10000 becomes 10,000
  {Match: percent}             67 becomes 67%
  {Employee #: clip}           fills in a copied employee #
  {Type: fromcopy | A | B}     opens the list on the item found in the
                               copied text
  {Alert #: alertcopy}         the 8-digit alert # copied in Edge (used
                               by ;face), checked against the last one
  {Match: matchcopy}           the match % copied in Edge (used by ;face)
  {Bay: last}                  remembers what you typed last time
  {Bay: saved}                 like last, but a bay entered in the last 14
                               hours (at the start of shift) is used without
                               asking; asks as usual if there isn't one (v3.20.2)
  {Step: next | A | B | C}     opens on the step after last time's
  {Machine: blank=AXXXX}       what to leave if the box is empty
                               (otherwise it leaves XX)
  {Asset #: prefix=# | blank=} adds # in front only if you fill it in;
                               blank= leaves nothing if empty
  {Signs: prefix=( | suffix=) | blank=}
                               adds ( ) around it only if you fill it in
  {Machine: caps}              capitals in machine numbers
                               (b1410 becomes B1410; in a Machine or
                               NRT box n3 becomes NRT3, a1 ATM1)
  {Note: tidy}                 bvs becomes BVs, bvs divert BVs/Divert
  {Table: @tables}             uses the @tables list (see below)
  {repeat}                     at the end of a form: adds an "Add
                               another" button (several in one log,
                               one per line)
  {Table: @tables | several}   with {repeat}: Add another adds to this
                               box instead, all on one line
                               ("BJ205, BJ206 and RO204 Opened.")
  Combine options with |, e.g. {Employee #: clip | blank=XXXXXXX}
  The same blank used twice in one template is one box that fills both.

Shared lists: a line starting with @ near the top of the file is a list
any blank can use. The table list is written once:
  @tables = UT201 | FB202 | UT203 | RO204 | BJ205 | BJ206 | RY301 | MP302 | BJ303 | BJ304 | BJ305 | RO306
and ;fill, ;cards, ;auto and ;player all use it, so adding a table is
one edit. If a template uses a list that doesn't exist, the script
tells you which line.

If a line has a mistake, a message tells you which file and line number
was skipped. The rest still work.

Wording version: the line "# Wording version: Oct 16, 2026" near the
top is shown in Security and status and on the cheat sheet. Change it
whenever you change the wording, so anyone can tell which version they
have.


-----------------------------------------------------------------------
 13. TEAM TEMPLATES AND YOUR OWN TEMPLATES
-----------------------------------------------------------------------
TEAM TEMPLATES (one shared file for everyone)
  The team keeps one templates.txt in a SharePoint document library.
  Whoever looks after the wording (a supervisor) can edit it; everyone
  else can read it. SharePoint keeps every earlier version of the file
  and who saved it (in SharePoint: the file's ... menu > Version
  history), so any change can be checked or rolled back.

  Each PC syncs that library through OneDrive (on SharePoint, press
  Sync, or "Add shortcut to My files"). Then in tray menu > Settings >
  Templates, press Browse and pick the templates.txt in the synced
  folder. Settings saves it as Shared= under [Templates] in settings.ini.

  From then on:
  - Everyone's Watchlog uses that file. When it changes and
    OneDrive syncs it, every PC reloads by itself and shows "The team's
    templates were updated". The activity log records the change.
  - A copy is kept on each PC (%LOCALAPPDATA%\Watchlog\team
    templates (last good copy).txt). If SharePoint can't be reached
    (OneDrive not running, not synced yet), that copy is used, a notice
    says so, and it switches back by itself once the file can be read.
  - Security and status shows the wording version and a check code
    (like 47E3-2566). Two PCs with the same check code have exactly the
    same wording, which makes "is everyone on the new wording?" a quick
    check.
  - The template editor (Ctrl+Alt+E) can change the team file; saving it
    asks first, and SharePoint's permissions decide whether you can.
    Tray menu > Advanced > Edit team templates in Notepad opens it too.
  Tip: right-click the synced folder > "Always keep on this device".

TEAM SETUP AND team-settings.ini  (v3.37.0)
  Tray menu > Advanced > Team setup shows, with green, amber and red
  dots, what this PC has from the team: the team folder reachable, the
  team templates and team-settings.ini found, Alert Grid and iTrak spots
  (taught here, or shared for this screen scaling), saved passwords, the
  screen scaling and the version.
  - Pick the team folder: one button sets the shared templates and the
    shared update folder together (Shared= in settings.ini). If a
    folder with a templates.txt and "Watchlog" in its name, or a
    team-settings.ini next to it, is in OneDrive, Watchlog offers it
    (a new operator is offered it on first run).
  - Set up a team folder (supervisor): pick an empty folder (a SharePoint
    folder added to OneDrive); Watchlog puts templates.txt (the wording
    this PC uses now), a team-settings.ini to fill in and Watchlog.exe
    there. Nothing already in the folder is replaced, and your own
    settings, logins and passwords are never copied.
  - team-settings.ini sits next to the team templates.txt. It holds what is
    the same for the whole team: [Paths] Browser (edge or chrome),
    FaceUrl, CitrixUrl, CitrixTab, LaunchWait; [StartOfShift] Run1 to
    Run9; [EndOfShift] Close; [SDS] ResignMinutes; [Break] Minutes; the
    waits and date formats in [ITrak] and [AlertGrid]; and [Modules].
    From v3.37.1 also [Journal], [Triggers] Prefix, [Layout], [Look],
    [Forms], [CallPad], [Reminder], [TimeSaved], [Clock], [Taskbar] and
    the [App1] to [App9] hotkeys (used when you have none of your own). A
    line in your own settings.ini always wins over the team's, and a
    value left out uses the one built into Watchlog.
  - [Modules] (yes or no): CapsLockClears, NumpadCall, AutoEverywhere,
    Clock, Previews, LayoutAfterStart. These extras start OFF for a NEW
    operator (settings.ini made by v3.37.0 or later has NewOperator=yes
    under [User]) unless the team file says yes. People who were already
    using Watchlog keep everything on as before. Anyone can switch any of
    them in the tray menu or Settings.
  - Taught spots (Alert Grid, iTrak) are still per PC, and the passwords
    too (Windows keeps them on that PC only). Sharing the spots for a
    whole bay is planned for the next version.

YOUR OWN TEMPLATES (my-templates.txt)
  In the template editor, pick "My own templates" at the top (or tray
  menu > Advanced > Edit my templates in Notepad). It makes
  my-templates.txt in the program folder the first time. Same format as templates.txt. These are added
  on top of the team's (or your templates.txt), for you only:
  - A trigger the team file already uses is skipped (and you're told),
    so the team wording always wins.
  - You can use the team's shared lists, like {Table: @tables}, and add
    your own @lists.
  - They show as "(mine)" in the template finder and the cheat sheet.
  - Make a copy to share never includes it.


-----------------------------------------------------------------------
 14. SETTINGS WINDOW AND settings.ini REFERENCE
-----------------------------------------------------------------------
Tray menu > Settings covers the everyday settings without editing the
file. It's also the Welcome window the first time Watchlog runs on
a PC. Since v3.10.0 it has tabs:
  Logins          add, edit, remove, change password (section 6), and
                  the reminder beep
  Templates       the team's shared file: Browse / Clear (section 13),
                  and a button for the template editor
  Start / end of shift
                  sign in to the Bally programs after Ctrl+Alt+L (SignIn),
                  put the windows back after it (AfterStart), how long it
                  waits for the programs (LaunchWait), the Edge pages
                  (FaceUrl, CitrixUrl), and what end of
                  shift closes ([EndOfShift] Close)
  Alert Grid      taught on this PC, using the team's setup, or not; Teach
                  and Share buttons, Caps Lock clears (CapsLockClears), wait
                  between clicks (Pause), the menu line of "Acknowledge as
                  received" (for the arrow keys)
  Updates         your own update folder ([Updates] Folder), and what
                  version is waiting there
  General         shift journal (what's saved, when old files go), the
                  Caps Lock guard, start Watchlog with Windows
Save writes settings.ini and reloads. Cancel changes nothing. Settings
you didn't change aren't written, so settings.ini stays short.

Everything else is in settings.ini (tray menu > Advanced > Edit
settings file).
Save it and it reloads itself.

[Templates]
  Shared=    the team's shared templates file. Blank = templates.txt
             in the program folder.

[Login1] ... [Login9]
  Trigger=   what you type, starting with ;
  User=      the username it types
  Window=    optional: only works while this program is in front. Several
             programs: separate them with |  (Settings > Pick window
             fills this in for you)
  Remind=    optional: minutes until the login reminder pops up
  (No password here. See section 6.)

[Paths]
  LaunchWait=     the most seconds Ctrl+Alt+L waits for the programs'
                  windows before opening the Edge pages (default 20, never less)
  FaceUrl=        the iTrak facial rec page Ctrl+Alt+L opens in Edge first
                  (blank = not opened)
  CitrixUrl=      the Citrix Receiver page it opens last in Edge
  CitrixTab=      words from the Citrix page's window title, split with |,
                  so Ctrl+Alt+L can bring that Edge window to the front. A
                  page still opening is named after its address, so
                  apps.gcgaming.com is always tried too (default:
                  Citrix|apps.gcgaming.com)
  (LaunchWork= and ChromeAccount= from older versions are ignored.)

[StartOfShift]
  Run1= ... Run9=        programs Ctrl+Alt+L opens. * = any version.
  Window1= ... Window9=  optional: how to spot it already open. The
                         three Bally apps are recognised automatically.
  (If this section is missing, it opens AlertGrid, SDS and CMP.)

[Journal]
  Save=      full (default), counts or off. See section 10.
  KeepDays=  days before old shift files are deleted (default 30,
             0 = keep them all)

[EndOfShift]
  Close=   program names to close, separated by commas

[App1] ... [App9]   Ctrl+Alt + Key switches to the app or opens it
  Name=    shown on the cheat sheet
  Key=     one letter not used by Watchlog's own Ctrl+Alt keys. With the
           standard keys these are taken: A D E F H I J K L M N O P Q R W X
           (plus S and C if you keep SDS and CMP). A key changed in
           Customize > Shortcut keys frees its old letter. Key=none turns
           an app off.
  Path=    the program or .bat that opens it (* = any version), or a
           link like msteams: for Microsoft Store apps
  Built in: T Teams, U Outlook, Y Spotify, G Edge. To give one a
  different letter, add an [AppN] with the same Name and a new Key.
  Window=  how to find its window (Ctrl+Alt+I shows a window's info)

[AlertGrid]
  Pause=           ms between clicks (default 40)
  SelectWait=      longest wait in ms for Ctrl+A to select the list (default 120)
  CapsLockClears=  no = plain Caps Lock doesn't clear alerts (default yes)

[ITrak]
  Window=          how to find iTrak (default: iTrak ahk_exe wfica32.exe)
  EntryWindow=     how to find a daily log (default: Daily Log Entry ahk_exe wfica32.exe)
  Pause=           ms after each click in the daily log (default 300)
  EntryWait=       ms to wait for a new daily log to open (default 8000)
  EntrySettle=     ms to let a new daily log finish drawing (default 600)
  RefuseIfResized= yes = don't click if iTrak is a different size than when
                   taught (default no)
  SaveWarn=        ms of "Saving the log..." warning before Save after fill
                   clicks Save (default 2000; Esc during it stops the save)

[Speed]  (v3.38.1; tray > iTrak > Speed sets Level)
  Level=           normal = the v3.38.0 waits, fast = built-in waits at 60%
                   (default), fastest = at 40%. A number you set in [ITrak]
                   is used as written at every level.
  TypeDelay=       ms between keys when typing into iTrak (level: 20/12/8)
  TypePress=       ms a key is held when typing into iTrak (level: 10/6/4)

[SDS]
  ResignMinutes=   minutes after an SDS login before it signs back in
                   (default 62, 0 = off)

[Bays]
  PCNAME=          the bay of a PC, by its Windows name (v3.40.0). Filled in when
                   you answer the bay question once; also read from
                   team-settings.ini. Tray > Advanced > This PC's bay.

[Tables]
  OpenWord=        the word that means a table opened in a log (default Opened)
  CloseWord=       ... and closed (default Closed). See section 19, v3.40.0.

[Count]
  NewLine=         before (default: a new line before each count sheet line
                   but the first) or none. See COUNT SHEET in section 19.

[Break]
  Minutes=         break time allowed per shift (default 60). See BREAK TIME
                   TRACKER in section 19.

[Triggers]
  Prefix=          what goes in front of code words on this PC (default ;)

[CallPad]
  Key=             the key that opens the call pad (default NumpadAdd, off = none)
  Autocorrect=     no = no casino autocorrect on the pad (default yes)

[Reminder]
  Beep=            yes = the login reminder beeps (default no)

[Layout]
  AfterStart=      no = Ctrl+Alt+L doesn't put the windows back (default yes)
  SdsWatchSeconds= how long after Ctrl+Alt+L SDS is kept in its spot
                   (default 120, 0 = off; v3.35.3)
  SdsSpot=         x,y,w,h for SDS instead of the saved layout's SDS spot
                   (blank = use the saved layout; v3.35.3)

[Look]
  Dark=            yes = dark windows (default no; also tray > Dark look)

[Updates]
  Folder=          your own update folder (blank = the team templates folder)

[Hotkeys]
  id=key           shortcut keys changed in Customize > Shortcut keys

[LastUsed]
  From before v3.3. The last bay and soft count step are now kept on
  each PC (%LOCALAPPDATA%\Watchlog\last used.ini), so OneDrive doesn't
  sync a change to settings.ini every time you use ;start. Old values
  here are still read until the new file has them.


-----------------------------------------------------------------------
 15. SECURITY, PRIVACY AND THE ACTIVITY LOG
-----------------------------------------------------------------------
Tray menu > Security and status shows all of this for the PC you're on,
checked live. Since v3.15.0 it opens with green/amber/red lights (no password
in settings.ini, version up to date, OneDrive running, nothing sent anywhere)
and one tab per part: Passwords, Templates, Journal, Kept on this PC, Never.
Copy full report (to paste into an email to IT
or a supervisor) copies the whole thing as text. It never shows a password.

WHAT IT KEEPS, AND WHERE
  Passwords        Windows Credential Manager on that PC only, as
                   "Watchlog: <username>". Never in a file, never
                   synced, never in the journal or activity log. Removing
                   a login in Settings deletes its password from the PC.
  settings.ini     Login shortcuts and usernames, app paths and journal
                   options. No passwords. Security and status checks
                   the file has none in it.
  Last used        The last value typed in boxes that remember one
                   (like the bay), on this PC only.
  Templates        Wording only. The team file on SharePoint, plus a
                   copy on each PC for when SharePoint can't be reached.
  Shift journal    A copy of each log you insert (or only the time and
                   name, or nothing), in Documents\Shift Journal.
                   Deleted after 30 days by default.
  Quick notes      Only what you type with Ctrl+Alt+Q, in
                   Documents\Quick Notes.md, until you delete it.
  Call pad         The text on the call pad and the last 8 calls, on that PC
                   only, wiped at end of shift (see CALL PAD above).
  Activity log     See below. On that PC only.
  Registry         The time of the last login per username, for the
                   log-in-again reminder (HKCU\Software\Watchlog).

WHAT IT NEVER DOES
  - It makes no internet connections and sends nothing anywhere itself.
    Files reach other PCs only through your own OneDrive and SharePoint
    sync, under your Microsoft 365 permissions. (Ctrl+Alt+L opens two
    work pages in Edge, the same as clicking their links.)
  - It doesn't keep what you type. It only watches for its own
    shortcuts.
  - It types a password only when you type that login's shortcut, and
    never in the template finder or the Settings window.

THE ACTIVITY LOG  (tray menu > Activity log)
  %LOCALAPPDATA%\Watchlog\activity.log, on that PC only. One line
  per event, with the date and time:
    - started (version, PC name, Windows user, program folder)
    - where the templates came from (team file or local, how many,
      wording version, check code), and any lines that were skipped
    - team templates changed (old and new check code), or the saved copy
      being used because SharePoint couldn't be reached
    - settings saved (login shortcuts and usernames, team file, journal
      options, start with Windows)
    - a password saved, moved out of settings.ini, or deleted (the
      username only)
    - each login used: the shortcut, the username and the program it
      was typed into (never the password)
    - shift journal files deleted by the clean-up
    - a copy made to share, and where
    - errors (line number and message)
  It never holds a password or the text of a log. It trims itself once
  it passes 200 KB, so it stays small.


-----------------------------------------------------------------------
 16. SETTING IT UP ON ANOTHER PC, OR FOR A NEW OPERATOR
-----------------------------------------------------------------------
WINDOW LAYOUT (v3.7.0)
  Arrange your windows the way you like them, press Ctrl+Alt+Shift+S, and
  Ctrl+Alt+W puts them back any time (tray menu: Save window layout / Put
  windows back). Ctrl+Alt+L also puts them back by itself at the end of
  the start of shift, once everything is open; the window you were in
  stays in front. If you never saved a layout, it does nothing.
  - Add  [Layout]  AfterStart=no  to settings.ini to stop the automatic
    part (Ctrl+Alt+W still works).
  - What is kept: the program name, position and size of each window, as
    numbers, in %LOCALAPPDATA%\Watchlog\layout.ini. This PC only: it is
    not synced, because each bay's screens are different. No titles and no
    contents.
  - Windows are matched by program, in the order they sit on the screen, so
    two Edge windows go back to the first and second spots saved.
    Minimised windows and Watchlog's own windows are left alone.
  - SDS and Alert Grid are the same program (Java), so since v3.19.3 the
    layout also notes which one each window is (from the start of its
    title; the title itself isn't kept) and they can't swap spots. A
    layout saved before v3.19.3 asks once to be saved again.
  - SDS after start of shift (v3.35.3): putting the layout back happens
    before SDS has finished signing in, and SDS then opens its main screen
    wherever Java likes (it landed on the Alert Grid's spot). So for 2
    minutes Watchlog puts SDS back in its saved spot whenever it opens a
    new window, changes screens, or sits over the Alert Grid's spot.
    Needs a layout saved with BOTH SDS and Alert Grid open where you want
    them. If the saved layout itself has SDS on the Alert Grid's spot, it
    says so once: fix the windows and press Ctrl+Alt+Shift+S again.
    The Activity log shows each move ("SDS spot: ...").
  - W is no longer free for an app hotkey ([AppN] Key=W is skipped).

CAPS LOCK GUARD (v3.7.0)
  Plain Caps Lock can't turn Caps Lock ON by accident: Shift+Caps Lock
  turns it on. Plain Caps Lock still turns it off (when it's already off it
  just shows a short reminder). While it's on, a red "CAPS LOCK ON" tag sits
  at the top right of the screen. No sounds. Tray menu > Caps Lock guard
  (ticked = on) turns the whole thing off on this PC; Ctrl+Alt+P pauses it
  along with the other shortcuts. Nothing is stored except that on/off
  choice (last used.ini).

FACIAL REC COPIES (v3.6.0)
  The facial rec page won't copy the alert # and the match % together, so
  Watchlog remembers your last copy of each. Copy the alert # (8 digits),
  copy the match (65%), in either order, then type ;face.
  - Only an 8-digit number or a percentage, copied in Edge, is remembered.
  - It is kept in memory only: never written to a file, forgotten after
    2 minutes or as soon as the log is inserted, and gone when Watchlog
    closes.
  - Alert numbers count up, so the last alert # logged is kept on this PC
    (last used.ini, a number only). The alert # box says if the copied one
    is the SAME as, or LOWER than, the last one logged.
  - Copies in other programs (like Citrix) are never read.

THE EXE (Watchlog.exe, v3.5.0 and later)
  Double-click Watchlog.exe on any PC. It asks "Install Watchlog on this
  PC?". Yes copies it to %LOCALAPPDATA%\Programs\Watchlog (no
  administrator rights), adds a Start menu entry and the Start with
  Windows shortcut, and lists it under Settings > Apps. A tutorial opens
  the first time. Your settings, templates and journal go in
  Documents\Watchlog, which OneDrive syncs between your bays. If the
  script version ran on that PC before (settings in Documents\AutoHotkey),
  it offers to copy your logins and your own templates across.
  Running a newer Watchlog.exe later offers to update the installed one.
  With a team folder set up, put the new Watchlog.exe next to the team
  templates.txt: each PC asks "Update now?", checks the new file starts,
  keeps the old one as a backup in %LOCALAPPDATA%\Watchlog, and restarts.
  To remove it: Settings > Apps > Watchlog > Uninstall. It asks whether
  to delete the saved passwords too, and keeps your settings and journal.
  It isn't code-signed, so Windows may say "Windows protected your PC"
  the first time: More info > Run anyway (or ask IT to allow it).

THE SCRIPT VERSION (for IT, on request)
  From v3.19.1 the release zip has only Watchlog.exe and its guides.
  The readable script (Watchlog.ahk, with the icon, the two build files
  and settings.example.ini) isn't handed out with it any more. If IT
  wants to read or check it, ask Jakob: he sends it to them directly as
  a separate "Watchlog vX script for IT" zip of the same version, under
  the same licence. Don't post it in the team folder.

YOUR OWN OTHER BAY PCs (script version)
  1. AutoHotkey v2 must be installed on that PC.
  2. Make sure OneDrive has synced the AutoHotkey folder.
  3. Double-click Watchlog.ahk. Then tray menu > Settings: tick
     "Start Watchlog when I sign in to Windows" and Save. (The
     Startup folder doesn't sync, so each PC needs this once.)
     With the exe, the shortcut opens the installed copy on that PC,
     never one in OneDrive (v3.35.4).
  4. Sign in to Edge with your work account once on that PC.
  5. The first time you use each login there, type its password once.

A NEW OPERATOR
  1. Tray menu > Advanced > Make a copy to share. Pick a folder (a SharePoint or
     Teams folder works). It makes a "Watchlog v3.7.0" folder with
     only: the program (Watchlog.exe, or Watchlog.ahk for the script
     version), the templates (the team's, if that's in use),
     QUICK START.txt, README.txt and LaunchWork.bat (the script version
     also gets the icon and settings.example.ini). It never copies your
     settings.ini, my-templates.txt, shift journal, notes, activity log
     or passwords, and it lists what it left out. The activity log
     records the copy.
  2. The new operator double-clicks Watchlog.exe and presses Yes. The
     tutorial asks only for their logins; the team templates are set in
     Settings. QUICK START.txt walks them through it. (With the script
     version they copy the folder to their own Documents and
     double-click Watchlog.ahk instead.)


-----------------------------------------------------------------------
 17. TROUBLESHOOTING
-----------------------------------------------------------------------
"There's no settings.ini in this folder"
  OneDrive may still be syncing, or it renamed the file to something
  like settings-PCNAME.ini (it does that when two PCs save it at once).
  Press Yes to check again. If it finds a settings-PCNAME.ini, it offers
  to use it, which puts your logins back. Tip: avoid changing settings
  on two PCs at the same time. Security and status lists any of these
  copies still lying around.

A login typed the wrong password
  Tray menu > Settings > pick the login > Change password, on that PC.

"The team templates file isn't there" / "couldn't be opened"
  Start OneDrive and let it sync. The last good copy is used meanwhile,
  so every template keeps working, and it switches back by itself.

A trigger fires somewhere it shouldn't
  Ctrl+Alt+P pauses everything. For a login, give it a window lock in
  Settings.

A Ctrl+Alt hotkey does nothing
  Another program may have grabbed it. Use the tray menu instead.

Apps open twice at the start of shift
  Something old is in shell:startup on that PC (e.g. an old
  LaunchWork). Remove it; only the Watchlog shortcut belongs there.

Ctrl+Alt+L says a Bally app wasn't found
  Check the path in [StartOfShift]. Keep the * in place of the version.

Ctrl+Alt+L opens Edge but not the Citrix page
  Check CitrixUrl in Settings (Start / end of shift).

"Some templates weren't loaded"
  The message gives the file and line numbers. Usually a missing = or a
  space in the trigger, or a trigger that's in the file twice.

Notepad opened behind other windows
  Windows 11 Notepad opens files as tabs. The script tries to bring it
  forward; if not, check the Notepad window on the taskbar.

Something else broke
  Take a screenshot of the error (it shows a line number) and send it
  to Claude. The activity log also has the line number.


-----------------------------------------------------------------------
 18. RULES WORTH KEEPING
-----------------------------------------------------------------------
  - Start every trigger with ; (or the prefix set on this PC: Settings > General).
  - Never make a login trigger the same as your real username, or it
    would type your password inside an email address. The script warns
    you at startup about any login trigger with no ; and no window lock.
  - Don't share settings.ini. To give the tool to someone, use tray
    menu > Advanced > Make a copy to share.
  - Never put passwords in templates.txt, settings.ini or a note.
  - Before sharing the tool with the team, get the surveillance
    manager's and IT's OK.


-----------------------------------------------------------------------
 19. NEWER FEATURES  (v3.12 to v3.40, newest first)
-----------------------------------------------------------------------
FACE WITH NO FORM  (v3.40.4)
  - ;face goes straight in when the alert # and match % were both copied in the last
    two minutes: new daily log, everything filled, End Time Now clicked, no form.
  - The form still opens when something is missing, or when the copied alert # is the
    SAME as or LOWER than the last one logged (so a stale copy can't go in by mistake).
  - For template writers: the box option  auto  makes a form go in by itself when
    every box is already filled.
  - New templates.txt (wording Nov 28, 2026 (5)).
  Built, NOT run (the sandbox can't run AutoHotkey).

FACE OPENS A NEW DAILY LOG  (v3.40.3)
  - ;face always opens a new daily log in iTrak, fills Location, Topic, Reference (NA)
    and the Synopsis, then clicks End Time's Now. A daily log already open is left alone.
  - For template writers: add  | new  after the three boxes of a >> line to always open
    a new daily log ( >> Location | Topic | Reference | end | new ).
  - New templates.txt (wording Nov 28, 2026 (4)): copy it with the new Watchlog.
  Built, NOT run (the sandbox can't run AutoHotkey).

SMARTER FORMS  (v3.40.2)
  - ;jack: Time paid starts at the time now + 10 minutes (paying is the end of the
    jackpot procedure). Type over it if it was different.
  - ;evict: Length picks itself from the Reason: intoxication or verbally abusive =
    24 hour, violation of their trespass = indefinite. Change it if needed.
  - ;refuse: the Signs observed box only shows when the Reason is showing signs of intox.
  - ;player: the Reason box only shows when you pick Up.
  - ;badge: Add another (Ctrl+Enter), for several passes called up at once. One line each.
  - For template writers: a box option  only <box>=<start>  shows the box only while
    that other box starts with the text ({Signs observed: only Reason=showing signs}).
    A hidden box is left empty.
  - New templates.txt (wording Nov 28, 2026 (2)): copy it with the new Watchlog.
  Built, NOT run (the sandbox can't run AutoHotkey).

AUDIT END TIME WORKED OUT FOR YOU  (v3.40.1)
  - The ;audit form no longer has a To box. The end is always 20 minutes after
    the start, so Watchlog works it out from From: From 21:30 = To 21:50, in the
    wording and in iTrak's Audit End. Change From and the end follows.
  - Past midnight works: From 23:50 ends at 00:10, and in iTrak Audit End is the
    next day's date (it is worked out from Audit Start's full date and time).
  - Audits a different length one day? settings.ini [ITrak] AuditMinutes=20
    (the number of minutes). Start time typing, Area Audited, Console # and the
    Requested By route are the same as before.
  - For template writers: a box option  after <box>  is never asked; it is the
    time in that box plus AuditMinutes ({To: after From}), or plus a number of
    your own ({To: after From +15}).
  - New templates.txt (wording Nov 28, 2026): copy it with the new Watchlog,
    or the form still shows the old To box.
  Built, NOT run (the sandbox can't run AutoHotkey).

BOXES FILLED FROM WHAT WATCHLOG ALREADY KNOWS  (v3.40.0)
  Three of the Nov 15 automation ideas (docs: Automation ideas - Nov 15, 2026).

  1. BOXES THAT REMEMBER THEIR PARTNER (recall)
  - A box marked  recall <other box>  keeps one answer for each value of the
    other box and fills it in next time. Type over it to change it; what you
    type becomes the new answer for that table, machine or place.
  - Reference (monitor and cameras) now has a box on ;jack ;fill ;mfill ;bv
    ;aml ;abandon ;found, remembered for each machine or table, and on
    ;medical (with the daily log Location) for each place. Type the Reference
    once for BJ205 and every later BJ205 fill has it.
  - ;bv: the Asset # is remembered for each machine.
  - To teach one: type the code word (like ;fill), pick the table, type the
    Reference, Enter. Call pad shorthand (fill 205 5.5) still goes straight
    in: it uses the Reference when one is remembered and leaves it empty when
    not, as before.
  - Kept in remembered.ini beside templates.txt, so OneDrive takes it to
    every bay you sign in on. A remembered.ini in the team folder is read
    when yours has nothing for that table or machine. Tray > Advanced >
    Remembered boxes opens the file to fix or delete a line. It is in the
    daily backups. Tables, machines, places and cameras only: nothing about
    people.
  - In templates.txt:  {Reference: recall Table | blank=}

  2. THE BAY OF THIS PC
  - Watchlog asks the bay once on each PC and keeps it for that PC
    (settings.ini [Bays] PCNAME=2, which follows you across the bays). After
    that ;start, ;end and the Start and End full-entry logs never ask.
  - Tray > Advanced > This PC's bay... changes it (empty = ask each shift).
  - A supervisor can list every PC under [Bays] in team-settings.ini so no
    operator is asked at all.

  3. OPEN TABLES ARE KNOWN FOR THE SHIFT
  - Every log that says a table Opened or Closed (;open ;oc ;auto, pad
    shorthand too) updates the list.
  - ;auto and the Closed box of ;oc list the open tables first, with
    "All open (BJ205, RO204)" as the first choice when two or more are open.
    ;open and the Opened box list the ones not open yet first.
  - ;cards ;fill ;player list open tables first. A table you logged closed
    this shift gets a note on the form ("you logged BJ205 closed at 03:10");
    it is only a note.
  - The list shows on the home window, the shift dashboard and the tray icon
    hover text. It only knows the tables YOU logged this shift: tables open
    since before your shift are simply in the normal order.
  - Cleared 14 hours after the first table, or at Start of shift when it is
    8 hours old or more. settings.ini [Tables] OpenWord= / CloseWord= if the
    wording of your open and close logs ever changes.
  - In templates.txt:  {Table: @tables | openfirst}  or  closedfirst
  Built, NOT run (the sandbox can't run AutoHotkey).

COUNT SHEET: THE SOFT COUNT AS ONE CHECKLIST  (v3.39.0)
  Jakob (Nov 15): the four count code words were messy to use. They are
  gone (;countstep ;counttables ;countslots ;countpull); the count is one
  sheet now, built around a real count day.
  - New count: press Ctrl+Alt+T (or Ctrl+Alt+Shift+T, ;count, tray > Count
    sheet). Two questions: Tables and slots, or Slots only? Pod 1 or Pod 2
    first? (Alt+T / Alt+S, Alt+1 / Alt+2, Enter.) It remembers your last
    answers. The sheet then holds the day's lines in order:
      Tables day (12 lines): entered, Tables Soft Count started, the tables
      total ("Nov, 13th; $70,385. Starting Pod 2 Soft Count."), first pod
      total and Partial Buy, banker in, partial complete and break, back
      from break and second pod, its total and Buy, banker in, buy complete
      and calling for sweep, officer in, sweep complete.
      Slots only (8 lines): no tables lines, no partial buy, the break after
      the first pod, then ONE total: "Pod 1 and 2 Total; $...".
  - Each line: reopen the count log in iTrak, click at the end of the
    Synopsis, press Ctrl+Alt+T. The next line is typed there on a new line
    as "10:03 - Tables Soft Count started." A line with a total asks only
    for the amount: 70385, 70,385, 1144.005k and 1.2m all work; empty
    leaves $XXX,XXX to fill in later. Esc in that box stamps nothing.
    "count" alone on the call pad (Ctrl+Enter) does the same.
  - The sheet (Ctrl+Alt+Shift+T): every line with its time, NEXT marked.
      Stamp           (Enter) stamps the picked line, or the next one, and
                      copies it (Ctrl+V into the log). Pick a later line to
                      do it early: it moves up so the log stays in time order.
      Skip / unskip   leaves a line out today, or brings it back
      Undo last       un-stamps the last line (take it out of iTrak yourself)
      Edit...         change a line's time or wording
      Copy whole log  every stamped line, to paste in one go
      Add: Tables Buy (the rare tables-only buy: three lines added as the
      next ones), Emergency pull (asks the machine, stamped now), Note...
      (a line of your own, stamped now)
      New count       clears the sheet and asks the two questions again
  - The sheet is kept on this PC (count sheet.ini, next to last used.ini),
    so a reload or restart mid-count loses nothing. It clears with New
    count, 14 hours after it was started, or at Start of shift when it is
    8 hours old or more.
  - Wording: the @count-tables, @count-slots and @count-tablesbuy lines in
    templates.txt. [first] [second] = the pod numbers, [date] = today like
    Nov, 13th, $___ = ask for the amount. No new version needed to change
    them. Without those lines the built-in wording (the same) is used.
  - settings.ini [Count] NewLine=none if you'd rather start the new line
    yourself (default: Watchlog starts a new line before every line but
    the first). Both keys can be changed in Customize > Shortcut keys.
  - Each stamped line goes in the shift journal and Time saved as "Soft
    count step", as before.
  Built, NOT run (the sandbox can't run AutoHotkey).

BREAK TIME TRACKER SHOWS SECONDS  (v3.38.3)
  - Break time is now shown as minutes and seconds, like "12 m 05 s", on the home window,
    the shift dashboard, the tray icon hover text, the Break started/ended pop-ups and the
    activity journal. While you're on break the tray text counts up every couple of seconds.
  - Change break time... (tray menu, dashboard Change... button) still takes plain minutes
    (45 or 15 left) and now also minutes:seconds (45:30 or 14:55 left).
  - Nothing stored changed: the count was always kept in seconds, and [Break] Minutes=60
    works as before.
  Built, NOT run (the sandbox can't run AutoHotkey).

MACHINE FILLS: SEVERAL MACHINES ON ONE PAD LINE  (v3.38.2)
  Jakob (Nov 14) typed several machines on one call pad line and the log
  came out as one garbled line. Now a line holding several machines is cut
  up, one piece per machine, so each machine is its own line in the log:
      mfill n1 100000 n2 50000 bvs a1 20000
    makes NRT1 $100,000 / NRT2 $50,000 (BVs) / ATM1 $20,000, one per line.
  Commas, "and", "&" or "+" between machines are fine (n1 100k, n2 50k and
  a1 20000). One machine per line, as before, still works, and so does a
  mix of both. A new machine starts at n1-n4, nrt1-4, a1-a5 or atm1-5
  followed by an amount; anything else after an amount is its note.

SPEED: THE ITRAK FILLS RUN QUICKER  (v3.38.1)
  Jakob (Nov 14): "make sure everything that's automated and run for me is
  being executed as quick as possible." Every wait on the per-log path now
  follows one knob, tray > iTrak > Speed:
  - Normal  = every wait exactly as it was in v3.38.0.
  - Fast    = the built-in waits at 60% and typing into iTrak a third
              quicker (the standard from v3.38.1).
  - Fastest = the built-in waits at 40% and typing twice as quick.
  What it covers: the clicks that open a new daily log, the wait once the
  form is open (EntrySettle), the wait after each click (Pause), the
  "let the list narrow down" wait before Enter in Location and Topic,
  the pause before a paste into Citrix, End Time Now, the Save after fill
  warning (2 s at Normal, 1.2 s at Fast, 0.8 s at Fastest), the incident
  fill (IncidentSettle, the Specific wait) and the audit fill (tab, Area
  Audited, the Requested By route, the time parts). Watchlog also looks
  for the new window every 30 ms instead of every 100 ms.
  What it does NOT touch: the Alert Grid clear (it already watches the list
  turn blue instead of waiting), logins, start and end of shift (once a
  shift), and anything you time yourself.
  Floors: each wait has a lowest value it never goes under, whatever the
  level, so Citrix still gets the moment it needs: 150 ms before a paste
  (or the old clipboard could paste), 120 ms before Enter in a list,
  300 ms before Enter in Area Audited (the Pit #1 for Pit #2 mix-up came
  from Enter arriving too soon).
  Your own numbers still win: a value you set in Customize > Speed and
  timing, in settings.ini or in team-settings.ini is used exactly as
  written at every level. New keys: [Speed] Level=normal|fast|fastest,
  TypeDelay= and TypePress= (ms per key when typing into iTrak; the level
  sets 20/10, 12/6 or 8/4), [ITrak] SaveWarn= (ms of Save after fill
  warning, standard 2000).
  If a log ever picks the wrong Location or Topic, or a field is missed,
  go back to Normal in the tray (no new version needed) and tell Jakob
  which step it was; the "Seconds each" column in Shift count shows what
  each level actually saves. The activity log says the level on every fill.

SHORTHAND FOR EVERY CODE WORD, SAVE AFTER FILL, NUMPAD, SECONDS  (v3.38.0)
  Batch 1 of the overhaul plan (docs/Watchlog - Overhaul plan.md): fewer
  forms, fewer clicks, and numbers that show where the time goes.
  - Shorthand for EVERY code word on the call pad. Start the first line
    with any code word (no ;) and the words after it fill that log's
    boxes in order:  cards 205   medical guest buffet   interior sup
    refuse 2   aml 123 b1410   badge 3 jsmith   destroy
    Rules: a number picks the list item ending in it (205 = BJ205); the
    start of an item, or of a word in it, is enough (sup = Supervisor);
    2 = the second item; the last plain box takes all the words left
    ("... main entrance"). Boxes that already have something (a time
    that is now, the next soft count step, a copied number) are skipped.
    Every box filled = the log goes in with no form. A word that doesn't
    fit (a pick-only list, a money or time box) opens the form with what
    fitted so far. The code word alone still opens the form, filled from
    the pad as before. fill/open/auto/jack/bv/mfill/account/oc keep their
    own smarter shorthand.
  - @alias in templates.txt: your own short names, like
    @alias = cc=cards | med=medical
    so "cc" runs ;cards. Change the list, no new version needed.
    (Since v3.39.0 "count" on the pad stamps the next count sheet line.)
  - Save after fill (OFF until you switch it on: tray > iTrak > Save after
    fill; team-settings.ini [ITrak] SaveAfterFill=yes for PCs that haven't
    chosen). Teach the Save button once (tray > iTrak > Teach the Save
    button). Then a daily log whose Location, Topic, Reference and
    Synopsis were all filled in shows "Saving in 2 seconds... Esc stops
    it" and clicks Save. A log that leaves a box for you (fill, jack, bv,
    mfill: Reference) is never saved for you. Counted as a click saved.
  - Numpad: in the finder (Ctrl+Alt+Space) with the box empty, the first
    nine rows show a number and Numpad 1-9 runs that row (your pins first,
    then recent). settings.ini [CallPad] NumpadEnterMakesLog=yes makes
    Numpad Enter alone on the pad the same as Ctrl+Enter (off by default,
    so a Numpad Enter while jotting still starts a new line).
  - Seconds each: Shift count has a "Seconds each" column (average /
    slowest) per item, from the code word, pad or finder to the log pasted
    or filled in iTrak. The activity log line of a full-entry log says
    how long it took and how much of that was waiting for the new log
    window. Numbers only. Those numbers decide which waits get tuned next.

FOUNDATION CLEANUP, EVERY SETTING CAN COME FROM THE TEAM  (v3.37.1)
  - Nothing you use changes. This version tidies the program for the
    team version and the time-saving work that follows (see docs/Watchlog
    - Overhaul plan.md).
  - team-settings.ini can now set every site-type setting, not only the
    ones listed under v3.37.0: [Paths] LaunchWork, [Journal] Save and
    KeepDays, [Triggers] Prefix, [Layout] SdsWatchSeconds and SdsSpot,
    [StartOfShift] SignIn, [Look] Dark, [Forms] QuickInsert, [CallPad]
    Autocorrect, [Reminder] Beep, [TimeSaved] SecondsPerClick, [Clock]
    Seconds, Date, Monitor, OffsetX, OffsetY, and [Taskbar]
    PreviewClasses. The order is the same for all of them: a line in your
    own settings.ini, then the team's, then the value built in. Someone
    with the setting already in their own file sees no change.
  - App hotkeys ([App1] to [App9], Ctrl+Alt + a letter) come from
    team-settings.ini when your own settings.ini has none, so a new
    operator gets the Bally apps without typing the paths.
  - A save that fails (settings, layout, spots, time saved, the Caps Lock
    or clock switch) now writes one line to the activity log instead of
    disappearing. Before, a OneDrive hiccup could lose a setting without
    a trace.
  - The Caps Lock check and the taskbar-preview check only run while
    their switch is on (they used to tick every 150 ms regardless).
  - Three leftovers removed that nothing used any more (the old finder
    list, the old Audit End text, a duplicate of the "I wrote this
    myself" note for the file watcher).
  - Logins, passwords, the team folder pointer, your update folder and
    your hotkeys stay personal-only; the team file can't set them.

TEAM FOLDER, TEAM SETTINGS AND A SAFE START FOR NEW OPERATORS  (v3.37.0)
  - Tray > Advanced > Team setup: pick the team folder (offered when found
    in OneDrive), set up a new team folder (supervisor), and a status
    list. See section 13.
  - team-settings.ini beside the team templates.txt: browser (edge or
    chrome instead of Edge only), the web pages, start and end of shift
    lists, SDS and break minutes, iTrak waits and formats, and which extras
    a new operator starts with. Your own settings.ini wins.
  - A new operator starts with the extras off (Caps Lock clears alerts,
    Numpad + call pad, autocorrect in every program, taskbar clock and
    hidden previews, putting windows back after start of shift) and
    without Jakob's start and end of shift lists. Nothing changes for
    anyone already using Watchlog.

AUTOCORRECT WORDS THAT EXPAND COUNT IN TIME SAVED  (v3.36.1)
  - Your own short words in the autocorrect list now count in Time
    saved, in every program, the call pad and the log forms. Only words
    that EXPAND count: the fix has to be at least 3 letters longer than
    what you typed, and only the letters it adds are counted (shrd =
    Shred-it saves 4 keystrokes). A plain spelling fix (ram = RAM,
    shredit = Shred-it) adds nothing.
  - Time saved has an Autocorrect column (how many words expanded); the
    keystrokes they saved are in Keystrokes and in the time.
  - New Autocorrect words button in Time saved: each word you type, how
    many times it fired and what it saved (last 30 days and in all), so
    you can see which of your words pay off. Shift count lists them too
    as "Autocorrect: <word>". The dashboard doesn't count them as logs.
  - Only the short word you type is kept, with a count. Never what you
    were writing. In other programs a quiet key watcher spots the words
    (it blocks nothing and keeps only the last 40 letters in memory).
  - The call pad and the forms aren't counted twice: they count the box
    as what you typed, and the word's extra letters come only from here.
  - Counted from v3.36.1 on; earlier days stay as they were. Ctrl+Z on
    a fixed word doesn't take the count back off.
  Built, NOT run (the sandbox can't run AutoHotkey).

QUICK PICKER: PINS, RECENT, FIRST LETTERS  (v3.36.0)
  - The template finder (Ctrl+Alt+Space) is now a quick picker. With
    the box empty it shows your pinned ones first (star), then the last
    10 you ran from anywhere ("Recent"), then the full-entry daily
    logs, then the code word templates. When two match equally well
    while you type, the full-entry log comes first.
  - Ctrl+P pins or unpins the one picked. Pins are in "picker pins.txt"
    beside templates.txt (shared with your other bays by OneDrive).
  - First letters work: cd = Card Destruction, td = Table Drop. The
    ones you use most get a small push up the list.
  - Full-entry daily logs (the Ctrl+Alt+F list) are in the same list:
    Enter opens a new daily log in iTrak and fills it in.
  - Compact tick: just the box and the list, no preview (this PC).
  - Names only are kept (recent and how often: this PC only, in
    picker.ini). Logins are never listed; nothing is typed into the
    search box. The hotkey is still Ctrl+Alt+Space.
  - Daily backups now include picker pins.txt.

TIME SAVED COUNTS CLICKS AND MENU PICKS TOO  (v3.35.5)
  - Time saved, Shift count and the dashboard now count the clicks and
    menu picks Watchlog does for you, apart from keystrokes, in a new
    Clicks column. Time saved = keystrokes at 40 words a minute, plus
    half a second a click. Half a second is on purpose: about half the
    usual research figure for pointing and clicking (about 1.2 s), so
    the number stays cautious. Change it with settings.ini [TimeSaved]
    SecondsPerClick=.
  - Counted: Alert Grid clear all (5 to 7 clicks), iTrak new daily log,
    each box in full-entry logs, incident reports and ;audit, End Time
    Now, every Requested By click (a double-click counts as one), app
    switches (one taskbar click). Not counted: retries, waiting for
    windows, the mouse going back.
  - The few clicks that used to be counted as made-up keystrokes (new
    log, Now, Create Incident, Requested By, part of an Alert Grid
    clear) are now only in Clicks, so nothing is counted twice.
  - Copy report shows typing time and click time apart.
  - Earlier days: the first time this version starts, it gives the days
    already counted their clicks the best it can, from the per-item
    counts kept since v3.16.0, at the low end of what each one clicks
    now: Alert Grid clear 5, new daily log 1, app switch 1, full-entry
    log 3, incident 6. ;audit and pasted logs get 0, because the old
    counts can't tell them apart. The old made-up click keystrokes come
    off at the same time. Days before v3.16.0 stay at 0 clicks. It runs
    once (time saved.ini [Info] ClicksBackfilled=) and says what it did
    in the Activity log.
  Built, NOT run (the sandbox can't run AutoHotkey).

START WITH WINDOWS: NO MORE "DO YOU WANT TO RUN THIS FILE?"  (v3.35.4)
  - Windows asked "Do you want to run this file?" at every sign-in, and
    unticking "Always ask" never stuck. The cause: the Startup shortcut
    opened a Watchlog.exe in OneDrive. Windows treats OneDrive (and
    network folders) like the internet, so it asks every time.
  - Now the Startup shortcut always opens the installed copy on this
    PC's own drive (%LOCALAPPDATA%\Programs\Watchlog\Watchlog.exe).
    Each time Watchlog starts it fixes a Watchlog.exe Startup shortcut
    that points anywhere else, and says so in the Activity log.
  - Watchlog also removes Windows' "downloaded from the internet" mark
    from its own exe when it starts, and after it installs, updates or
    goes back a version (that mark is the other thing that makes
    Windows ask).
  - Tray menu > Advanced > Check start with Windows: shows where
    Watchlog runs from and where the Startup shortcut points, flags
    OneDrive or network paths, and offers to fix the shortcut.
  - Faster start at sign-in: the shortcut passes /startup, and then
    the daily backup and the team-folder update check wait 30 seconds
    (OneDrive is often still starting). Shortcuts work straight away.
  - Code signing isn't needed for this.
  Built, NOT run (the sandbox can't run AutoHotkey).

START OF SHIFT: SDS STAYS OUT OF THE ALERT GRID'S SPOT  (v3.35.3)
  - Ctrl+Alt+L put the windows back before SDS had finished signing in.
    SDS then opened its main screen on the Alert Grid's spot. Now, for 2
    minutes after Ctrl+Alt+L (and 1 minute after the hourly SDS sign-in),
    SDS is put back in its saved spot whenever it opens a new window,
    changes screens (login to Welcome) or sits over the Alert Grid's spot.
    Dragging SDS yourself is left alone.
  - Needs a saved layout with SDS and Alert Grid both open where you want
    them (Ctrl+Alt+Shift+S). If the saved layout has SDS on the Alert
    Grid's spot, it tells you once to fix it and save again.
  - settings.ini [Layout] SdsWatchSeconds= (default 120, 0 = off) and
    SdsSpot=x,y,w,h (blank = the saved layout's SDS spot).

AUDIT: PIT #2 / #3 AND START TIME  (v3.35.2)
  - Area Audited: iTrak's list writes the pits as "Pit #1", "Pit #2", "Pit #3". Watchlog
    typed "Pit 2", which stopped matching at the 2 and left Pit #1. Now "Pit 2" on the form
    is typed as "Pit #2" (and Pit 3 as "Pit #3"). Dealers and pit staff are pre-picked as
    Pit 2: pick Pit 3 on the form when it's a Pit 3 table. If iTrak ever writes them
    without the #, settings.ini [ITrak] AuditPitText=Pit {n}  (default Pit #{n}).
  - Audit Start: on a PC that taught the audit spots before v3.35.0, Start has no spot yet
    and was skipped (only a quick tip said so). Now ;audit asks at the end: Yes, hover over
    the time in Audit Start and press F8, and Start is typed straight away, then on every
    audit after. Already taught? Nothing changes.
  - The Activity log now shows what was typed in Area Audited, Start and End.
  Built, NOT run (the sandbox can't run AutoHotkey).

OPEN AND CLOSE TABLES IN ONE LOG  (v3.35.1)
  - New code word ;oc: two boxes, Opened and Closed. Each takes several tables (Add
    another / Ctrl+Enter adds one at a time). Fill in one or both: "UT202 Opened. UT204
    Closed and Auto-Close started." A box left empty is left out of the wording.
  - Call pad: "open 202 closing 204" (or "auto 204 open 202") + Ctrl+Enter makes that log
    straight away. Several tables work: "open 202 203 closing 204". "opening" works
    too. ;open and ;auto are unchanged for one kind only.
  - For template writers: text in [square brackets] is left out when every box inside it is empty.
  - New templates.txt (wording Nov 6, 2026): copy it with the new Watchlog.
  Built, NOT run (the sandbox can't run AutoHotkey).

AUDIT TIMES, PIT 2, NA ONCE  (v3.35.0)
  - ;audit now types Audit Start as well as Audit End: the form's From and To (seconds
    00), so the Duration is exactly 20:00 with From now / To now+20. Each date part
    (month, day, year, hour, minute, second, AM/PM) is typed on its own, because iTrak's
    date box ignores letters like "Nov": that is why End always said October. Settings.ini
    [ITrak] AuditTimeParts=MM dd yyyy hh mm ss t (the order of the parts; "off" = the old
    one-go typing) and AuditTimePause=80 (ms between parts).
  - Once: tray menu > iTrak > Teach the audit Start spot (one F8 over the time in Audit Start,
    on an open audit). Until then only End is typed. New teaches ask for Start too.
  - Area Audited: the box is cleared and ;audit waits longer before Enter (AuditAreaWait=800
    ms) so "Pit 2" is picked, not the first "Pit" in iTrak's list. There is no Pit 1 in
    Watchlog's list.
  - NA twice: a full-entry log or code word now clears the Reference box before typing,
    so redoing a log in the same open form doesn't add a second NA.
  - ;face has an Add another button (Ctrl+Enter): several facial rec alerts go into one log, with a blank line between alerts.
  - New templates.txt (wording Nov 5, 2026 (3)): copy it with the new Watchlog.
  Built, NOT run (the sandbox can't run AutoHotkey).

;AUDIT FILLS THE ITRAK AUDIT WINDOW  (v3.34.0)
  An audit is its own window in iTrak (Audit - GA...), not a daily log.
  - Once per PC: open a new audit, then tray menu > iTrak > Teach the audit spots.
    Part 1: hover over the Detail tab (top left), Console #, the Area Audited drop-down
    (the box, not Add), the time in Audit End, and Audit Remarks (the big box in the
    middle of the Detail tab), and press F8 over each. (v3.34.1 added the Detail tab: you're
    still on the Audit tab after picking the employee. Teach again if you taught v3.34.0.) Part 2, your route to put
    yourself in Requested By: before EACH click, hover over the spot and press F8
    (Shift+F8 if that click is a double-click), then do the click yourself. Press F9 once
    your name is in. Keep the Audit window the same size and place afterwards.
  - Every audit: open it, pick the employee on its Audit tab and copy their number, then
    type ;audit. The form fills the Employee # from the copy, and Area audited from the
    Employee type (Dealer, Pit Supervisor/Manager = Pit 2, Security = Security, Ops and
    General Manager = Operations Management, Cage Cashier = Cage, Main Banker = Main Bank,
    F&B = Food & Beverage, Count Team = Count Room, Slots = Slots, EVS = Housekeeping,
    Maintenance/Facilities = Maintenance). Change it if needed.
  - Enter clicks the Detail tab, then fills Console # (the monitor), Area Audited, Audit End (the form's To time,
    20 minutes after From) and Audit Remarks, then clicks your Requested By route.
    Audit Start (iTrak sets it), Review Method, Section and Save are left to you.
  - No Audit window open (or spots not taught)? The wording is pasted where you typed,
    like before. Shift+Enter on the form always just pastes the wording.
  - The Area choices are the @areas list in templates.txt. settings.ini [ITrak]:
    AuditEndFormat=MMM dd yyyy hh:mm:ss tt (how the End time is typed), AuditRoutePause=500
    (ms between the Requested By clicks), AuditDoubleWait=200 (extra wait before a
    double-click, so the name list has loaded), AuditDoubleGap=120 (ms between the two
    clicks of a double-click), AuditWindow=^Audit -  (the window title).
  - v3.34.2: the Requested By double-click is slower and more deliberate (it was missed
    on the name). No need to teach again. v3.34.3 made it quicker again (it worked but was
    slow); if a click gets missed, raise AuditRoutePause in settings.ini.
  - New templates.txt (wording Nov 3, 2026 (2)): copy it with the new Watchlog.
  Built, NOT run (the sandbox can't run AutoHotkey).

SHRED-IT AUTOCORRECT, CHANGE THE BREAK TIME BY HAND  (v3.33.2)
  - Autocorrect: shredit and shreddit become Shred-it. If you already have your own
    autocorrect.txt, Watchlog adds the two lines to it once (under "# Added by Watchlog").
    Put # in front of a line to switch it off, as usual.
  - Break time: tray menu > Change break time... (or the Change... button beside the break
    line on the shift dashboard). Type the minutes used so far, like 45, or the minutes
    left, like 15 left. 0 starts the shift's break time fresh. If you're on break right
    now, the open break keeps counting on from the number you typed.
  Built, NOT run (the sandbox can't run AutoHotkey).

JACKPOT AMOUNTS UNDER 10,000 MEAN THOUSANDS  (v3.33.1)
  - Supervisor jackpots are always $10,000 or more, so in ;jack and in a jack line on
    the call pad an amount under 10,000 is read as thousands: 12 = $12,000,
    12.5 = $12,500, 11421.11 stays $11,421.11, 12k still means $12,000.
  - It's the "under10k" option on the Amount box in templates.txt
    ({Amount: money | under10k}); take it out to switch it off. It can go on any
    money box.

INCIDENT REPORTS, MORE CODE WORDS FILL THE DAILY LOG, AUTOCORRECT EVERYWHERE  (v3.33.0)
  - Incident reports opened on behalf of Security: with the daily log open, press
    Ctrl+Alt+Shift+N, pick the report (type the first letters, Enter) and fill any boxes.
    Watchlog clicks Create Incident, waits for the Incident File, types Incident Type,
    Specific, Category and Risk (each + Enter), Custom 3 (the Reference Watchlog typed in that
    daily log; asked when it doesn't know) and the Executive Brief, then clicks into Secondary
    Operator and stops so you type your supervisor. Dates, Narrative, Checklist, Closing
    Remarks and Save stay yours. If an Incident File is already in front, it's filled as it is.
    First time on each PC: tray > iTrak > Teach the incident report spots (Create Incident on
    the daily log, then 7 boxes in the Incident File, F8 on each).
    The reports are lines in incidents.txt beside templates.txt:
      Name = Incident Type | Specific | Category | Risk | Executive Brief
    Shipped: Refusal - signs of intox, General (on behalf of Security), Trespass - 24 hours,
    Trespass - indefinite, Trespass - violation. settings.ini [ITrak] IncidentWindow=,
    IncidentWait=10000, IncidentSettle=900.
  - Code words that now fill the whole daily log (Location | Topic | Reference):
    ;player (pit of the table | Player Update | NA), ;refuse (Security Desk - Main Lobby |
    Call / Phone | NA), ;evict (Security Desk - Main Lobby | Trespass), ;face (Security Desk -
    Main Lobby | Facial Recognition Alert Rejected | NA), ;aml (slots area | AML Alert), ;abandon
    (slots area | Request for Review), ;found (slots area | Lost & Found), ;maint (ABM/NRT |
    AJM/CTR Fill), ;close (pit | Table Opening/Closing | NA), ;selfex (Security Office |
    Self-Exclusion), ;inventory (Cash Cage | Security Escort), ;badge (Security Main entrance |
    Visitor Pass | NA), ;medical (Location left for you | Medical). Shift+Enter still pastes
    just the wording.
  - ;jack asks how it was paid (all cash / by cheque). On the call pad, cash or cheque (chq)
    on the jack line fills it: jack c2102 11421.11 w3 cheque 2130
  - Autocorrect in every program: your autocorrect.txt words are fixed as you type in any
    program, iTrak in Citrix too. The fix is typed, never put on the clipboard. On/off: tray >
    Autocorrect in every program (this PC); Settings > Autocorrect off turns it off too.
  - Skip forms that are already filled in: tray switch, off unless ticked (settings.ini
    [Forms] QuickInsert=yes). A form whose boxes are all filled in and has no pick list
    waiting inserts without showing.
  - Taskbar previews: also hidden by a check every 0.15 s, in case Windows reuses the preview
    window without showing it again.
  Built, NOT run (the sandbox can't run AutoHotkey).

TASKBAR CLOCK AND NO MORE TASKBAR PREVIEWS  (v3.32.0)
  - Clock: Windows 11 can't move its clock, so Watchlog shows one at the left end of the
    taskbar on your main monitor: 24-hour time with seconds, the date under it
    (e.g. 01:15:21 / Sat Nov 1). Clicks go straight through it to the taskbar. It follows
    the taskbar's light/dark colour, comes back on top when you click the taskbar, and
    hides while a full-screen window covers that monitor, like the taskbar does.
    On/off: tray > Windows > Clock at the bottom left of the taskbar (this PC only).
    settings.ini [Clock]: Seconds=no, Date=no, Monitor=2 (another monitor), OffsetX=60 /
    OffsetY=0 (nudge it right or down in pixels, e.g. if it covers the Widgets button).
    To hide the Windows clock on the right (newer Windows 11): Settings > Time & language >
    Date & time > turn off "Show time and date in the System tray".
  - Taskbar previews: the window pictures that pop up when the mouse rests on a taskbar
    button are hidden the moment they show. On/off: tray > Windows > Hide taskbar window
    previews (this PC only). If a preview still shows, the Activity log has a line
    "Taskbar pop-up seen: class ..."; add that class to settings.ini [Taskbar]
    PreviewClasses=TaskListThumbnailWnd|<that class> (no new version needed).
  - Ctrl+Alt+I also shows the window under the mouse, with its class.
  Built, NOT run (the sandbox can't run AutoHotkey).

BREAK TIME TRACKER  (v3.29.0)
  You get 60 minutes of break a shift, split however you like. Watchlog keeps count:
  - ;break (or the Break full-entry log) starts the clock when it fills the daily log. The
    break ends when you Save & Close that Daily Log Entry window. Nothing else to press.
  - Break time left shows on the home window, the shift dashboard ("This shift" tab) and when
    you hover over the tray icon, e.g. "Break: 41 m 05 s left (18 m 55 s of 60 m used)" or
    "On break 12 m 05 s, 30 m 00 s left" (seconds since v3.38.3).
  - Ctrl+Alt+Shift+E clicks End Time's Now button in the daily log in front (or the break
    log). It uses the spot taught with Ctrl+Alt+Shift+F.
  - The count starts over at Start of shift (Ctrl+Alt+L), or 14 hours after the first break.
  - settings.ini [Break] Minutes=60 sets the allowance. If you close a break log by mistake,
    only the first one counts.
  - Count wrong? Tray menu > Change break time... (v3.33.2) sets the minutes used by hand.
  Built, NOT run (the sandbox can't run AutoHotkey).

MORE SAFEGUARDS  (v3.28.0)
  - Repeat the last log: Ctrl+Alt+Shift+R opens a new daily log in iTrak and fills it in with
    the same boxes as the last full-entry log (code word, call pad shorthand or Ctrl+Alt+F).
    Change the key in Customize > Shortcut keys.
  - Backups: the first start of each day Watchlog copies your templates.txt, my-templates.txt,
    settings.ini, autocorrect list and the taught click files (no passwords: Windows keeps
    those) to %LOCALAPPDATA%\Watchlog\Backups\<date>. The last 14 are kept. Tray > Advanced >
    Back up my settings and templates now makes one by hand.
  - templates.txt empty, missing or cut short (half-synced by OneDrive: fewer than half the
    templates it had last time): Watchlog uses the newest good backup instead and says so,
    and switches back by itself once templates.txt is right again (v3.29.2). The team file
    works the same way with its saved copy.
  - Tray > Advanced > Restore from a backup... puts a backup back (what you have now is
    backed up first) and reloads.
  - Tray > Advanced > Go back to the previous version... puts back the copy Watchlog kept
    when it last updated and restarts on it. That newer version isn't offered again until
    you choose "Offer the skipped update again" (same menu).
  - Alert Grid (v3.27.3): the check that Alert Grid is in front now retries for 2 seconds, and
    the "no more alerts" click waits at least 250 ms for its box.
  Built, NOT run (the sandbox can't run AutoHotkey).

SDS SIGN-IN FIX  (v3.27.1)
  The hourly SDS sign-in could stop with "no saved login is locked to SDS" when something else
  took the keyboard a moment after SDS came to the front. It now brings SDS back and tries
  again, then uses the login whose Only in names SDS (or the one last typed into SDS), even
  without a ; in front. If it still can't, the Activity log lists your logins and the program
  each is locked to (no passwords).

SAFEGUARDS  (v3.27.0)
  Things Watchlog now refuses or warns about, instead of failing quietly:
  - A login with no program set (no Window= / Only in) is never typed into Notepad,
    Outlook, Teams, Word, Excel, OneNote, Slack, WhatsApp, Discord, Watchlog's own windows
    or the iTrak Daily Log Entry window. It says so on screen. Set Only in for a login to
    lock it to its program. A refused login of any kind (wrong window in front) now also
    shows a message, not just an Activity log line.
  - A form's log is pasted only if the window you started it in comes back to the front
    (it waits up to 2 seconds). If not, nothing is pasted, it beeps, and the log stays on the
    clipboard: click where it goes and press Ctrl+V.
  - Alert Grid clearing stops if a pop-up takes the front before the first click or the
    right-click (it gets one second to bring Alert Grid back).
  - At start-up Watchlog compares the Windows display scale with the one the iTrak and Alert
    Grid clicks were taught at, and warns if it changed. Alert Grid clicks taught before
    v3.27.0 have no scale saved: teach once (Ctrl+Alt+Shift+A) to get the warning.
  - A form closed with Esc keeps what you typed for 10 minutes: opening the same log again
    puts it back (Esc again, without changing anything, throws it away). Kept in memory only.
  - An unexpected error now shows a short plain box ("That didn't finish, but Watchlog is
    still running") with the line number, instead of AutoHotkey's error window.

CALL PAD AND AUTOCORRECT  (Numpad +, v3.12.0; shorthand v3.13.0)
Most of what goes into a log arrives on a phone call. The call pad is a
small window to jot it into while you talk, so it replaces the paper
notepad. It opens with the cursor in the box (one key, no mouse), stamps
the time of your first key, and keeps the text if you press Esc.

  Esc               Hides the pad. The text stays until New call.
  Ctrl+Enter        Make a log (v3.13.0): copies the call to the clipboard,
                    hides the pad and takes you back to the window you were
                    in. Then type any log's trigger (like ;jack): its boxes
                    are already filled in from the saved call, marked
                    "(from your call pad)". When that log is inserted the
                    call moves to Earlier calls and the next Numpad + opens
                    a fresh, empty pad (one call is one log).
                    (Cancelling the form keeps the call on the pad.)
                    What it picks up:
                      machine   B1410, NRT2, ATM3 (a letter and 3 to 5 digits)
                      table     any table in the @tables list, like UT201
                      amount    $4,000 or 4k  (not in ;player, which has Buy-in)
                      alert #   an 8-digit number (;aml)
                    A box is only filled when the pad holds exactly one of
                    that kind. Two different machines leaves the box empty.
                    Lists you pick from are only set to an item that exists.

SHORTHAND ON THE PAD  (v3.13.0), one per line (v3.38.2: several machine
fills on one line also work, each becomes its own line in the log):
  n3 190800 bvs         machine fill: NRT3 $190,800 (BVs)   (n1-n4 or nrt1-4)
  a1 100000             ATM1 $100,000                        (a1-a5 or atm1-5)
  n1 5000 bvs/divert    NRT1 $5,000 (BVs/Divert)   (any text with "div" in it)
  n2 90k                NRT2 $90,000        (k = thousand)
    Type ;mfill: the first fill is in the boxes and the form adds the
    others by itself (Add another), so the log has one line per machine.
    The new Note box on ;mfill is the text in brackets after the amount.
    Words after the amount other than bvs or divert go in the brackets as
    typed. Typing bvs straight into the Note box works the same (v3.14.0). (templates.txt wording Oct 25, 2026 (3) has the Note box: copy
    the new templates.txt into Documents\Watchlog, or the team folder.)
  c2102 11421.11 win 3 cash
                    a jackpot: type ;jack and the machine (C2102), the
                    amount ($11,421.11, cents kept) and the window (#3) are
                    filled in. The wording already says "paid all cash".
                    Time paid is not filled in (jot-time shorthand is not built).
  Copy all          Copies the pad text. Paste into window puts it where you
                    were typing.
  New call          Puts this call under "Earlier calls this shift" (the
                    last 8) and starts a fresh pad.

Time saved (v3.13.1): the keys you type on the pad for a call (and the + key and
Ctrl+Enter) count as typed when that call's log is inserted. The boxes the
pad filled are not counted a second time, so the saving is the log's length
minus what you actually typed on the pad.

The pad text and the earlier calls are kept on this PC only
(%LOCALAPPDATA%\Watchlog\call pad.txt and call pad history.txt), never in
settings.ini, the shared folder or the activity log. They are wiped at end
of shift (Ctrl+Alt+Shift+L) and are ignored after 14 hours.

Casino autocorrect fixes slang and acronyms as you type in the call pad and
in the log form boxes (typed boxes and boxes with a list, v3.14.0), when you
finish the word with a space, Enter or punctuation (tito becomes TITO,
handpay becomes hand pay, titos becomes TITOs). Ctrl+Z puts the old
word back. The built-in list comes from the SOP glossary acronyms: ABM AGCO AJM
APC CCOM CVT CFE CPU XVU CTR EPROM GMS GBHC IOC OLG PTM PMGR ROMSIG TITO MEAL RAM
WAN GM, plus handpay, cashbox, softcount, mainbank and shortpay.
Tray menu > Advanced > Edit the autocorrect list saves the list as
autocorrect.txt in the Watchlog folder and opens it in Notepad. That file is
then the whole list: add lines like  wrong = right, or put # in front of one
to switch it off. A saved change is used within a second (v3.14.1).
[CallPad] Autocorrect=no turns it off. (From v3.33.0 it also runs in other
programs: tray > Autocorrect in every program. From v3.36.1 words that expand
count in Time saved: see TIME SAVED in section 10.)

SHORTHAND LINES ON THE CALL PAD  (v3.26.0; every code word from v3.38.0, see section 19)
  Start the first line on the pad with a code word (no ; needed), press Ctrl+Enter, and
  the log is made. If the line has everything it goes in with no form; if something is
  missing the form opens with what it found already filled in.
      fill 205 5.5            table fill BJ205 $5,500  (5.5 and 5 mean thousands, 5k = $5,000,
                              500 = $500; two fills: fill 205 5.5 303 10)
      open 201 202 203        tables opened, on one line (a number is enough: 201 = UT201)
      201 auto                tables auto-closed (auto can come first or last: 201 202 auto)
      jack c2102 11421.11 w3 cash 2130      jackpot: machine, amount, window, time paid (military
                              time, optional; cash is the default wording; v3.33.1: an amount
                              under 10,000 means thousands, so jack c2102 12.5 w3 = $12,500)
      bv c2102 4471 full      emergency BV pull (full or def, for defective)
      mfill n3 190800 bvs     machine fill (v3.26.3), one fill per line or several on one line; the older
                              n3 190800 bvs and c2102 11421.11 win 3 cash, with no code word,
                              now also make the log when you press Ctrl+Enter
      account 123456          account under review: fills the iTrak daily log (Guest
                              Services | Account under review | M6 (417))
  Any other code word first (cards ry301, aml 123 b1410) opens that log's form with the
  pad filled in as before. The older way still works: jot, Ctrl+Enter, then type the
  trigger. Careful: a call that starts with one of your code words as its first word will
  open that log's form when you press Ctrl+Enter.

DAILY LOG FILLS FOR THE SHORTHAND LOGS  (v3.26.2)
  ;fill, ;open, ;auto, ;jack, ;bv and ;mfill (and so the call pad shorthand for them) now also
  open a new daily log in iTrak, or use the one already open, and fill Location, Topic and
  Reference, like ;cards and ;break. Reference is left empty on purpose where you fill it
  yourself (fill, jack, bv, mfill). Shift+Enter on the form still pastes just the wording.
      ;cards  Pit | Card Change | NA  (the pit comes from the table, v3.29.2)
      ;fill   Pit | Table Fill |            ;open, ;auto   Pit | Table Opening/Closing | NA
      ;jack   Slots | Jackpot |   ;bv   Slots | Emergency Pull |
      ;mfill  ABM/NRT | ATM/NRT/CTR fill |
  The Pit and Slots come from the log itself: %pit% in a code word's Location is the pit of
  the first table (2xx = Pit 2, 3xx = Pit 3) and %slots% the area of the first machine (the
  letter: C2102 = Charlie Slots). They are looked up in two lists near the top of templates.txt
  that you can change or extend (a new letter, a new pit) without a new program version:
      @pit = 2=Pit 2 | 3=Pit 3
      @slots = A=Alpha Slots | B=Bravo Slots | C=Charlie Slots | D=Delta Slots
  If it can't tell, that box is left empty and a short message says so.

CHANGING THE ; IN FRONT OF CODE WORDS  (v3.25.0)
  Settings > General > "Type this in front of code words and logins" (settings.ini
  [Triggers] Prefix=). Use 1 to 3 symbols, no letters, digits, spaces or colons (for
  example . or // or \). After you Save, Watchlog reloads and every code word, login
  shortcut that starts with ; and the time and date stamps (;t ;dd ;dt) are typed with
  your prefix instead: with . you type .jack, .t, .dd. It is per PC (settings.ini), so
  each operator picks their own. templates.txt, my-templates.txt and the shared team
  file keep the ; in them, so they work the same everywhere. The cheat sheet (Ctrl+Alt+H),
  the template finder and the login list show your prefix. Pick one you don't type in
  normal writing, because a code word fires the moment it is typed. Messages in the
  template editor still show the ; from the file.

CODE WORDS THAT FILL THE DAILY LOG  (v3.24.0)
  A code word can fill a whole iTrak daily log instead of pasting text. In templates.txt
  (or my-templates.txt) put  >> Location | Topic | Reference  at the end of its line:
      ;cards (Card change) = Card change on {Table: @tables}. >> Pit 2 | Card Change | NA
  Type ;cards and answer the boxes. Watchlog then fills the daily log that is open in
  iTrak (the one in front if several), or clicks New daily log and opens one if none is
  open, and fills Location, Topic, Reference and the Synopsis (the wording before >>).
  {Boxes} work in Location, Topic and Reference too. End Time and Save are left to you,
  or add  | end  last to click End Time's Now. It works from any window, uses the same
  taught spots as Ctrl+Alt+F, stops if iTrak loses the front, and counts in Time saved.
  To paste just the wording where you are instead, press Shift+Enter on the form (or hold
  Shift when a code word with no boxes fires). A line with >> but fewer than three parts
  after it is reported in the problems list.
