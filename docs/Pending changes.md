# Watchlog: Pending changes

Suggestions collected for the next version. Nothing here is built yet.
When Jakob says to build, all of these go into one new version and this list is cleared.

## AUTOMATION FROM CONTEXT: 32 ideas (Nov 15, 2026), waiting on Jakob's picks and "build it"
Full list: docs/Automation ideas - Nov 15, 2026.md. Suggested first: recall boxes (Reference per table/machine, Asset # per machine), bay from the PC name, daily log to incident carry-over, open tables for the shift, count sheet finds the log. Part 2 needs his camera/reference lists.

## OVERHAUL PLAN (Nov 14, 2026; planning only, NOT built). Full write-up: docs/Watchlog - Overhaul plan.md
Jakob (Nov 14): "bring it to its maximum potential. I need it to save as much time as possible throughout a shift and make the workflow effortless."
Where a shift still costs time: a form for 29 of 37 code words (only fill/open/auto/jack/bv/mfill/account/oc have shorthand lines), a Save click per log, soft count = 9 forms with Location/Topic/Reference by hand (the count code words have no >>), nothing measures which steps are slow.
Part A, ranked: (1) shorthand for EVERY code word by one rule (first word = code word or alias, the rest fill the boxes in order; missing = form opens prefilled); (2) Save after fill, opt-in switch OFF by default, only when every box was filled, Esc stops it; (3) soft count as one guided run with >> on the four count code words; (4) numpad mode while the pad/picker is open (Numpad 1-9 = pins, Numpad Enter = Ctrl+Enter); (5) time each log code word -> pasted (no content) and show slow steps in Shift count; (6) tune waits from those numbers, one at a time; (7) reminders with a Log it button (patrols, audit end) if he does these by the clock; (8) incident Checklist/Custom Forms when shown.
BATCH 1 = v3.38.0: items 1, 3, 4, 5 + item 2 as a switch starting off, together with the v3.37.1 safe cleanup (3 dead functions, Activity() on silent saves, timers stop when a module is off).
Part B (foundation, small safe versions): all 57 settings keys through CfgRead (today 32; team-settings.ini is ignored for the rest), Jakob's defaults out of code, iTrak spots measured from inside the window + paste-with-tip when untaught (RISKY, prerequisite for bay sharing), split Watchlog.ahk into ~12 #Include parts with file+line in the error box, break up the ten giant functions one at a time, docs: CHANGELOG out of README and Pending changes split Waiting/Built/Dropped.
Jakob (Nov 14) picked "Foundation cleanup first", then "just go ahead with option A once you're done with c". Step 1 BUILT as v3.37.1, BATCH 1 BUILT as v3.38.0 (both below). Next foundation steps, each after the previous one is confirmed on his bay: #Include split, window-relative iTrak spots, giant-function breakup, docs split; then Part A items 6-8 (waits tuned from the Seconds column, reminders with Log it, incident tabs). Still useful from him: his Shift count list from 2-3 shifts and the three slowest things in a shift.

## TEAM ROLLOUT SETUP (v4.0 direction, planned Nov 5, 2026; waiting on "build it")
Jakob (Nov 5): chasing a promotion, so start the shared team version. Chosen order: rollout setup first, then the approval pack for the manager.
What already exists (no new work): one shared templates.txt on SharePoint that reloads on every bay; exe self-update from the team folder; Alert Grid and iTrak spots shared through the team folder; my-templates.txt per person; Make a copy to share; backups and rollback; password safeguards (Credential Manager, per PC).
Gaps to build (proposal):
1. Team setup screen (first run, and tray > Advanced): one "Pick the team folder" button that sets the shared templates, the shared spots and the update check together, then shows a green/red checklist (folder reachable, templates readable, spots found for this screen scale, passwords saved).
2. New-operator first run: ask the operator's name (display only, kept on this PC, never sent anywhere) and bay, then walk through the teach steps that are missing (Alert Grid, new log, daily log fields, audit) one after another instead of hunting through the tray menu.
3. "Is everyone on the same version" check for a supervisor: version and wording check code are in the team folder as a small status line per PC (no names, no passwords), shown in tray > Security and status.
4. Team-wide settings file (team-settings.ini beside templates.txt): defaults the supervisor sets once (login reminder minutes, prefix, which features are on); each PC's own settings.ini still wins.
5. Short operator guide (one page) and a supervisor guide (how to change wording, how to roll out a new exe).
Not included: code signing (needs IT/money, Jakob's step), reading data out of other programs, anything that logs on its own.
Open questions for Jakob: how many bays and operators at first; who is the wording supervisor; is a SharePoint library already available; does the manager want a pilot with one other operator first.

### TEAM READINESS AUDIT (Nov 11, 2026; planning only, NOT built). Full write-up: docs/Team readiness audit.md
Jakob (Nov 11): too much is built around his own workflow; it has to be general before the team gets it. Each operator has their OWN Windows account (Jakob, Nov 11), so logins, passwords, Requested By, pins, journal and time saved are already separate. The problem is the other way: everything a bay needs (team folder, Alert Grid/new log/daily log/audit/incident spots, layout) is taught per person, so a new operator starts empty on every bay, with Jakob's defaults (Edge only, Caps Lock clears alerts, Numpad + call pad, autocorrect everywhere, clock/previews).
Proposed fix: three layers, person beats bay beats team: team-settings.ini (browser, links, Bally paths, SDS/break minutes, iTrak formats, new-operator defaults), bay spots shared in the team folder per PC name + scale (first person to teach a bay shares it), person (own settings, as now; Requested By never shared).
Order: v3.37.0 team folder on first run + team settings + safe defaults; v3.38.0 bay sharing + bay checklist with Teach buttons, untaught bays paste instead of fail; v3.39.0 new-operator walk-through + version check; then supervisor wording pass and guides; pilot with one operator; v4.0.
Jakob Nov 12 (later): operators organise windows, programs, shortcuts and even log/incident methods differently. Plan change: every feature is an opt-in module with a small core for new operators; window layout is personal (not forced per bay); bay-shared spots need spots measured from inside the iTrak windows first. See audit section 'Everyone works differently'.
Jakob Nov 12: team SharePoint folder not set up yet (needs manager/IT or a SharePoint site owner); supervisor bay = same but one monitor (own bay spots); pilot = Michael. Pilot can start before SharePoint with Make a copy to share or a OneDrive folder shared to Michael.
Still asked: does anyone work differently? who pilots, which bay? is the team SharePoint folder set up?

### AUTOCORRECT IN TIME SAVED: BUILT in v3.36.1 (Nov 12, 2026), built NOT run. Jakob: "could you add it?" then "only expanding words for that build", so item 2's 2-key credit for a plain typo fix is OUT (a fix must be 3+ letters longer; only the added letters count). Item 5 Ctrl+Z take-back not done (count stays). Per-word list: Time saved > Autocorrect words.
Today a fixed or expanded word adds nothing to Time saved (in other programs the swap isn't counted; in forms and the call pad the corrected text counts as keys you typed). Jakob now adds his own short words that expand, so the saving should show.
Plan (one small version, third digit):
1. Every autocorrect swap, in every program and in the call pad/form boxes, is counted once when it fires.
2. Keys saved per swap = letters in the replacement minus letters typed, when the replacement is at least 3 longer (a short word that expands: "shrd" -> "Shred-it" saves 4). A spelling fix counts nothing (Jakob, Nov 12: only expanding words count).
3. Counted as keystrokes in Time saved and Shift count, with a new "Autocorrect" row (swaps and keys) so the manager can see it apart; per-word counts feed the Time saved list so he can see which custom words pay off.
4. Forms and the call pad: don't count the swap twice (the expanded letters already count as typed there, so the swap adds only the difference).
5. Ctrl+Z undo of a swap takes the count back off. No word text is stored, only the word's trigger and a count (same privacy as the recent list).
6. Earlier days stay as they are (no backfill; nothing was recorded).
DECIDED (Jakob, Nov 12): only expanding words count; typo fixes add nothing.


Current version: v3.40.4 (Nov 28, 2026): ;face goes in with no form when the alert # and match % were copied (built, NOT run). Before that v3.40.3 (Nov 28, 2026): ;face opens a new daily log, fills it and clicks End Time Now (built, NOT run). Before that v3.40.2 (Nov 28, 2026): smarter forms: ;jack Time paid now + 10, ;evict Length from the Reason, ;refuse Signs and ;player Reason only shown when needed, ;badge Add another (built, NOT run). Before that v3.40.1 (Nov 28, 2026): ;audit form has no To box, the end is worked out as 20 minutes after From, past midnight too ([ITrak] AuditMinutes=20) (built, NOT run). Before that v3.40.0 (Nov 15, 2026): recall boxes, the bay of this PC, open tables for the shift (built, NOT run). Before that v3.39.0 (Nov 15, 2026): count sheet (built, NOT run). Before that v3.38.1 (Nov 14, 2026): speed pass: tray > iTrak > Speed (Normal / Fast / Fastest) scales every wait on the iTrak fill path, Fast is the standard, floors keep Citrix safe, own numbers still win (built, NOT run). Before that v3.38.0 (Nov 14, 2026): overhaul batch 1: shorthand for every code word on the call pad (@alias), Save after fill (off, tray > iTrak), Numpad 1-9 in the finder, Seconds each in Shift count (built, NOT run). Before that v3.37.1 (Nov 14, 2026): foundation cleanup: every site setting can come from team-settings.ini (own file still wins), team [AppN] hotkeys for people with none, failed saves logged, Caps Lock and preview checks only while on, three dead functions out (built, NOT run). Before that v3.37.0 (Nov 12, 2026): team setup: tray > Advanced > Team setup (pick the team folder, set up a team folder), team-settings.ini (browser, links, start/end lists, defaults for a new operator), new operators start with the extras off, Edge or Chrome (built, NOT run). Before that v3.36.1 (Nov 12, 2026): autocorrect words that expand count in Time saved (only the letters they add, 3+ longer than typed; plain spelling fixes add nothing), Autocorrect column and an Autocorrect words list in Time saved (built, NOT run). Before that v3.36.0 (Nov 11, 2026): quick picker: the Ctrl+Alt+Space finder shows pinned (Ctrl+P) and the last 10 used first, matches first letters (cd = Card Destruction), boosts the ones used most, lists the full-entry daily logs too, and has a Compact tick (built, NOT run). Before that v3.35.5 (Nov 8, 2026): Time saved counts the clicks and menu picks Watchlog does, half a second each, with a cautious estimate for earlier days (built, NOT run). Before that v3.35.4 (Nov 8, 2026): Start with Windows opens the installed copy, no more "Do you want to run this file?" at sign-in (built, NOT run). Before that v3.35.3 (Nov 7, 2026): start of shift keeps SDS in its saved spot for 2 minutes, so it can't open over the Alert Grid (built, NOT run). Before that v3.35.2 (Nov 7, 2026): ;audit types Pit #2 / Pit #3 the way iTrak's list has them (it got Pit #1) and asks to teach the Start spot if it's missing, then types Start (built, NOT run). Before that v3.35.1 (Nov 6, 2026): new ;oc code word, opening and closing tables in one log (built, NOT run). Before that v3.35.0 (Nov 5, 2026): ;audit types real Start and End dates (exactly 20:00 apart), Area Audited waits longer (Pit 2, never Pit 1), Reference cleared before typing so NA is not doubled (built, NOT run). Before that v3.34.3 (Nov 3): quicker Requested By clicks for ;audit (CONFIRMED on Jakob's bay, Nov 3). Before that v3.34.2 (Nov 3): ;audit WORKS on Jakob's bay (confirmed Nov 3), but slow. Before that v3.34.1 (Nov 3): ;audit clicks the Detail tab first (built, NOT run). Before that v3.34.0 (Nov 3): ;audit fills the iTrak Audit window (built, NOT run). Before that v3.33.2 (Nov 3): Shred-it autocorrect and break time you can change by hand (built, NOT run). Before that v3.33.1 (Nov 3): jackpot amounts under 10,000 mean thousands (built, NOT run). Before that v3.33.0 (Nov 1): incident reports (Ctrl+Alt+Shift+N), 13 more code words fill the daily log, autocorrect in every program, cheque on ;jack, skip-filled-forms switch.

## Waiting to be built

## QUICK PICKER: BUILT in v3.36.0 (Nov 11, 2026; Jakob: "Let's work on a quick picker"). Built, NOT run. Items 1-5 below all in; no second numpad hotkey (ask Jakob if he wants one).
Jakob wants a Flow Launcher-style picker. Ctrl+Alt+Space (ShowPicker / FindTemplates) already does search + live filter + Enter runs in the previous window. Planned additions, one version (v3.36.0):
1. Pinned favourites at the top when the box is empty; Ctrl+P pins/unpins the selected row (marked with a star). Saved next to templates.txt on OneDrive so every bay shares them.
2. Recent: last 10 templates run from anywhere (code word, finder, call pad), under the pins. Kept per PC, template names only, never the filled-in text.
3. Smarter matching: initials ("cd" = Card Destruction) and a small boost for the ones used most.
4. Full-entry daily logs (Ctrl+Alt+F list) in the same results.
5. Optional compact look (box + list, no preview).
Hotkey stays Ctrl+Alt+Space (avoid Alt+Space and Ctrl+Space); optional second one-hand numpad key if Jakob wants one.
Safety: logins never listed; nothing typed into the search box; template runs only in the window he came from, same password rules as code words.


### Test results v3.33.0 (Jakob, Nov 1) and follow-ups. NOT built
- Works: clock, Ctrl+Alt+I, code words fill the whole log, incident teach + fill (stops in Secondary Operator as designed), call pad cheque, autocorrect everywhere.
- Taskbar previews still show. Activity log saw Xaml_WindowedPopupClass and XamlExplorerHostIslandWindow (Windows 11 XAML taskbar). Suggested to Jakob: add Xaml_WindowedPopupClass to settings.ini [Taskbar] PreviewClasses= (no new version), test right-click menus and Start afterwards. Do NOT add XamlExplorerHostIslandWindow (it hosts Start, search and the flyouts).
- Supervisor jackpot amounts under 10,000 read as thousands: BUILT in v3.33.1 (see below).

### Incident reports: next steps (after v3.33.0). NOT built
- Checklist button and Custom Forms tab: Jakob will show what goes in them ("ask me about it").
- Closing Remarks: his supervisor fills it (Watchlog leaves it).
- Phase 2: supplemental helper for reports where surveillance writes one (his example still to come). Medicals and self-exclusion incidents later.
- Trespass - violation: Specific left empty for Jakob to pick; ask which Specific he uses.

### Info From: type the name instead of the department: option 1 BUILT in v3.30.2 (Oct 31). Option 2 (name box on the form) DROPPED (Jakob, Oct 31): he types a few letters into Look For and that's enough; option 2 would add privacy worry for no gain.
- v3.30.1 works on his bay, but a department search (dealer) lists every dealer past and present, so he still scrolls. He'd rather type the name.
- Option 1 (suggested): Watchlog clicks Info From > Personnel, clicks into Look For and STOPS; he types part of the name and presses Enter. Works for any department.
- Option 2: an optional name box on the code word form (for example ;open asks Table and Dealer last name); Watchlog types it into Look For; blank = option 1.
- Option 2 privacy (Jakob worried, Oct 31): proposed safeguards: name box never remembered (no last used), never in journal/activity log/backups, typed not pasted (no clipboard), blank = v3.30.2 behaviour. NO saved name lists or recent-names memory (iTrak's own arrow already shows recent names). Asked: Look For matches start of last name? which code words ask for a name (;open/;auto dealer; ;fill cage+security known at start?). Waiting on answers + "build it".
- No names stored between logs. Asked: does Look For match the start of the LAST name? Option 1, 2 or both? Waiting on his answer and "build it".

### Info From people search: REMOVED in v3.31.0 (Jakob, Oct 31)
- Built in v3.30.0, fixed in v3.30.1 (it clicks the Info From button, not the arrow), changed in v3.30.2 (opens the search and stops in Look For). It worked, but Jakob types a few letters into iTrak's own Info From search anyway, so the automation was clutter. Everything was removed: the clicks, tray > iTrak > Teach Info From, `| from ...` on code word lines (ignored if an old templates.txt still has them), settings.ini [ITrak] PersonnelWindow= and InfoFromTypeDept=. Leftover itrak.ini [InfoFrom] numbers are harmless. Name box on the form: dropped too (privacy). Do not rebuild without his word.

### Idea: paste instead of type in the daily log boxes (Jakob, Oct 31): DROPPED. Jakob tested: iTrak's drop-down boxes don't accept pastes. Keep typing them.
Synopsis is already pasted; Location, Topic, Reference and the Info From Look For box are typed key by key (EntryType, 20 ms a key). Option to test on one bay: settings.ini [ITrak] PasteFields=reference,lookfor (and maybe location,topic). Risks: Location/Topic are search drop-downs that may not narrow on a paste; every paste goes through the Citrix clipboard (has stuck before). Waiting on Jakob's word.

- **More full-entry logs** (Jakob, Oct 30): rule: only logs needing NO extra input; fixed-except-one-detail logs (tables, cards, maint...) keep their code word and are NOT in the list; no table closing. Added in templates.txt (no new version): Garbage Sweep (Cage ManTrap, Security Escort, M6 (972,973), synopsis as ;man, no End Time click). Interior / Exterior / Parking: approved, but officer vs supervisor varies; proposal: separate entries (Interior Supervisor, Interior Officer, Exterior Supervisor, ...), type the first letters + Enter. Those six were added later (templates.txt only, see the end of this file).
- **Not doing** (Jakob, Oct 30): sharing the daily log field spots to Bay 2/3 (monitors differ, spots would break); safety stop (iTrak already will not overwrite an open log).


- Shorthand for other logs: see the original plan under "Done in v3.26.0".

## Done Nov 9, 2026 (templates.txt only, wording Nov 9, 2026, program stays v3.35.5)
- ;face: the daily log Reference is now NA (Jakob: "fill it with NA, not the alert #"). This replaces the Nov 7 guess below. Built, NOT run.

## Done in v3.40.1 (Nov 28, 2026): audit end time worked out (Jakob: "it will always be 20 minutes after the start time ... remove that from the fill form"), built NOT run
- ;audit form: To box gone; `{To: after From}` = From + [ITrak] AuditMinutes (20); Audit End in iTrak = Start's full date and time + 20, so past midnight gets the next day.

## Done in v3.40.0 (Nov 15, 2026): context batch 1 (Jakob: "go ahead with Idea 2, then Idea 1 ... idea 3 as well. build it"), built NOT run
- Idea 2: `recall <Box>` option, remembered.ini beside templates.txt; Reference boxes on ;jack ;fill ;mfill ;bv ;aml ;abandon ;found ;medical, Asset # per machine on ;bv. Not put on ;audit Location (a dealer's monitor changes with the table); one word in templates.txt if he wants it.
- Idea 1: bay per PC ([Bays] PCNAME=), asked once, tray > Advanced > This PC's bay.
- Idea 3: open tables for the shift (openfirst / closedfirst, All open choice, closed-table note, home/dashboard/tray text).
- Held: idea 5 (daily log to incident) until explained to Jakob. Part 2 ideas wait for his lists.

## Done in v3.39.0 (Nov 15, 2026): COUNT SHEET (Jakob: "build it"), built NOT run
- Jakob hated the four count code words. Redesigned around his Nov 13 count log: one sheet, two questions at the start (tables and slots / slots only; which pod first), Ctrl+Alt+T stamps the next line at the cursor in the reopened count log, totals ask only for the amount, tables line reads "Nov, 13th; $X". Partial buy only on tables days (after the first pod); slots-only days: break after the first pod, one "Pod 1 and 2 Total". Extras: Tables Buy (rare, new banker training), Emergency pull, Note. ;countstep ;counttables ;countslots ;countpull removed from templates.txt; wording in @count-* lists.
- This also closes the open item "soft count >> daily log fill": the count is one log he reopens, so there is nothing to fill per step.

## Done in v3.38.3 (Nov 15, 2026): break tracker shows minutes and seconds, built NOT run
- Jakob: "make the breaks tracker track the seconds as well as the minutes". Everything that shows break time now reads like 12 m 05 s (home, dashboard, tray text, pop-ups, journal). Change break time also accepts 45:30 and 14:55 left. Storage unchanged (seconds).

## Done in v3.38.2 (Nov 14, 2026): machine fills on one pad line, built NOT run
- Jakob typed several machines on one call pad line for a machine fill and the log came out as one merged line (the first machine, everything else as its note). A pad line that starts with a fill machine is now cut into one piece per machine (PadSplitFills), so `mfill n1 100000 n2 50000 bvs a1 20000` gives three lines: NRT1 $100,000 / NRT2 $50,000 (BVs) / ATM1 $20,000. Commas, "and", "&", "+" between machines are dropped. One machine per line still works.

## Done in v3.38.1 (Nov 14, 2026): SPEED PASS (Jakob: "make sure everything that's automated and run for me is being executed as quick as possible"), built NOT run
Part A item 6 of the overhaul plan, done as one knob instead of one setting at a time (Jakob asked for it before the Seconds each numbers were in):
- tray > iTrak > Speed: Normal (every wait as in v3.38.0) / Fast (built-in waits at 60%, typing into iTrak a third quicker; the standard) / Fastest (40%, typing twice as quick). settings.ini [Speed] Level=, TypeDelay=, TypePress=.
- Covers: new daily log clicks, EntrySettle, Pause, the list-narrow wait before Enter (Location/Topic), the Citrix paste pause, End Time Now, the Save after fill warning ([ITrak] SaveWarn, 2000 -> 1200 -> 800), incident fill (IncidentSettle, Specific wait), audit fill (tab, Area Audited, Requested By route, time parts), new-window polling 100 -> 30 ms.
- Not touched: Alert Grid clear (already pixel-watched), logins, start/end of shift, anything Jakob set himself (a number in settings.ini/team-settings.ini/Customize > Speed and timing is used as written at every level).
- Floors so Citrix keeps its moment: 150 ms before a paste, 120 ms before Enter in a list, 300 ms before Enter in Area Audited, 80 ms Pause.
- Activity line of every fill says the level, so Seconds each in Shift count can be compared per level.
- Expected on a 4-box daily log at Fast: about 2 to 2.5 s less overhead per log than v3.38.0 (6+ s of fixed waits down to under 4); at Fastest another second.

## Done in v3.38.0 (Nov 14, 2026): OVERHAUL BATCH 1 (Jakob: "just go ahead with option A once you're done with c"), built NOT run
Part A items 1-5 of docs/Watchlog - Overhaul plan.md:
- Shorthand for every code word on the pad: first word = code word (or an @alias), the words after fill the boxes in order (PadWords); every box filled = no form; a word that doesn't fit opens the form with what fitted. fill/open/auto/jack/bv/mfill/account/oc keep their own parsing. @alias list in templates.txt (starter: count=countstep, ct=counttables, cs=countslots, cp=countpull, cc=cards, med=medical).
- Soft count: "count" on the pad = the next step logged with no form (time now, step = next). NOT done: >> daily log fill for the four count code words (need Location | Topic | Reference from Jakob; templates.txt only, no version).
- Numpad: finder rows 1-9 numbered when the box is empty, Numpad 1-9 runs that row; [CallPad] NumpadEnterMakesLog=yes makes Numpad Enter on the pad = Ctrl+Enter (default no). Numpad digits on the pad itself stay digits on purpose (machine numbers).
- Seconds each: Shift count column avg / slowest per item ([ShiftTimes], numbers only); full-entry activity line says total and new-window wait.
- Save after fill: OFF by default, tray > iTrak > Save after fill (per PC) or team [ITrak] SaveAfterFill; tray > iTrak > Teach the Save button; 2 s "Saving..." with Esc; never when a box is left for Jakob (Reference on fill/jack/bv/mfill).
- Test on his bay: cards 205 / medical guest buffet / interior sup / count / ct 5.5 10 on the pad; Numpad 3 in the finder; Shift count's new column; then teach Save and switch Save after fill on for a few logs.

## Done in v3.37.1 (Nov 14, 2026): FOUNDATION CLEANUP, step 1 of the overhaul plan (Jakob picked "Foundation cleanup first"), built NOT run
Nothing he uses changes. From docs/Watchlog - Overhaul plan.md, Part B step 1 plus the settings half of step 3:
- Every site-type setting through CfgRead (own settings.ini > team-settings.ini > built in): Paths LaunchWork, Journal Save/KeepDays, Triggers Prefix, Layout SdsWatchSeconds/SdsSpot, StartOfShift SignIn, Look Dark, Forms QuickInsert, CallPad Autocorrect, Reminder Beep, TimeSaved SecondsPerClick, Clock Seconds/Date/Monitor/OffsetX/OffsetY, Taskbar PreviewClasses. [App1]-[App9] from the team file when the person has none. Personal-only on purpose: logins, [Templates] Shared, [Updates] Folder, [Hotkeys].
- Failed saves logged (TryIniWrite/TryAppend) instead of vanishing in a one-line try.
- Caps Lock check and preview poll timers run only while their switch is on.
- Dead code out: FindTemplates, AuditEndText, NoteOwnWrite (singular).
- Starter team-settings.ini (Set up a team folder) lists the new keys; settings.example.ini gets [Look] and the layer note; docs/Next Steps and Ideas.md marked historical.
- NOT in this version (next foundation steps, each its own version): #Include split (after this one is confirmed on his bay), giant-function breakup, window-relative iTrak spots (risky), docs split. .gitattributes left alone (the repo is CRLF on purpose for Windows).

## Done in v3.37.0 (Nov 12, 2026): TEAM READINESS STEP 1 (Jakob: "build it"), built NOT run
From docs/Team readiness audit.md, step 1 only (steps 2 and 3, bay sharing and the new-operator walk-through, are NOT built).
- Tray > Advanced > Team setup: green/amber/red list (team folder reachable, team templates, team-settings.ini, Alert Grid and iTrak spots here or shared for this scaling, saved passwords, scaling, version); Pick the team folder (offers one found in OneDrive; a new operator is offered it on first run); Set up a team folder (supervisor: copies templates.txt, a starter team-settings.ini and Watchlog.exe, replaces nothing).
- team-settings.ini beside the team templates.txt, three layers: own settings.ini > team > built in (CfgRead). Read: [Paths] Browser/FaceUrl/CitrixUrl/CitrixTab/LaunchWait, [StartOfShift] Run1-9/Window1-9 (own list first, else the team's), [EndOfShift] Close, [SDS] ResignMinutes, [Break] Minutes, [ITrak] and [AlertGrid] waits/formats, [Modules].
- Browser: [Paths] Browser= edge (default) or chrome; the start of shift page opener, the tab search, the app key G and the alert-copy check follow it.
- New operators: a brand new settings.ini has [User] NewOperator=yes. Extras start OFF (ModuleDefault): Caps Lock clears alerts, Numpad + call pad, autocorrect in every program, taskbar clock, hidden previews, windows put back after start of shift; the team's [Modules] line decides instead if present. A new operator's built-in end of shift list has no Spotify and uses the chosen browser. Nobody already using Watchlog changes (no NewOperator line = on, as before); the first-run settings.ini no longer writes the site defaults (web pages, start and end lists), so the team's apply.
- NOT done (later steps): sharing taught spots per bay; measuring daily log/audit/incident spots from inside the iTrak window; new-operator walk-through; per-PC version status for a supervisor; feature switches for ;audit, incidents and full-entry logs (they do nothing without taught spots).

## Done in v3.35.5 (Nov 8)
- Time saved counts the clicks and menu picks Watchlog does, apart from keystrokes, at 0.5 s a click (Jakob's pick; settings.ini [TimeSaved] SecondsPerClick=). Clicks column in Time saved and Shift count; dashboard and home show time saved with clicks. Old fake click keystrokes moved to Clicks.
- Retroactive (Jakob): once, earlier days get cautious click estimates from the per-item counts (Alert Grid clear 5, new log 1, app switch 1, full-entry log 3, incident 6, ;audit 0), and the old fake click keystrokes come off. Days before v3.16.0 stay 0.
- Drop-down picks stay counted as keystrokes (iTrak picks by typing + Enter), only the click into the box is a click.

## Done in v3.35.4 (Nov 8)
- Start with Windows: the "Do you want to run this file?" prompt at every sign-in came from Jakob's Startup shortcut opening a Watchlog.exe in OneDrive (he fixed it by hand Nov 8 and the prompt went away). Now the Startup shortcut always opens the installed copy (%LOCALAPPDATA%\Programs\Watchlog\Watchlog.exe) with /startup; Watchlog fixes a Watchlog.exe Startup shortcut pointing elsewhere each time it starts (logged).
- Watchlog removes the "downloaded from the internet" mark (Zone.Identifier) from its own exe at every start and after install, update and go back a version.
- tray > Advanced > Check start with Windows: where it runs from, where the shortcut points, OneDrive/network warning, one-click fix.
- At sign-in (/startup, or Windows up under 3 min) the daily backup and team-folder update check wait 30 s.
- Code signing not needed for this. Built, NOT run.

## Done in v3.35.3 (Nov 7)
- ;face (templates.txt, wording Nov 7, 2026): the daily log Reference is now the Alert # (it was always blank before; Jakob thought it had been taken out). With Add another, the last alert's # is used. Guess at what he wants in Reference: confirm with him.
- Jakob: start of shift (Ctrl+Alt+L) still opened SDS where the Alert Grid goes. Best guess at the cause: the layout is put back right after the sign-in is typed, but SDS swaps its login screen for the main screen afterwards and Java places that window itself. New SdsKeepInSpot(): for [Layout] SdsWatchSeconds (default 120; 60 after the hourly SDS sign-in) a 1 s timer puts SDS back in its spot when a new SDS window appears, its title changes, or it overlaps the Alert Grid's spot by over 25%. Spot = [Layout] SdsSpot=x,y,w,h or the saved layout's SDS (format=2). Alert Grid's spot = saved layout, else the live window. Small SDS windows only moved, not resized. If the saved layout has SDS on the Alert Grid, a one-time message asks to re-save. Built, NOT run (Wine test blocked this session).

## Done in v3.34.3 (Nov 3)
- Jakob: "everything works now" (;audit incl. Requested By), but the Requested By selection was unnecessarily slow. Route pause 1200 -> 500 ms, double-click wait 800 -> 200 ms. Built, NOT run.

## Done in v3.34.2 (Nov 3)
- Jakob's test: the Requested By route stopped on his name; the double-click (taught with Shift+F8) didn't select it. Double-click now waits for the list (AuditDoubleWait 800 ms), nudges the mouse, and clicks twice 120 ms apart; route pause 1200 ms. Built, NOT run.

## Done in v3.34.1 (Nov 3)
- Teaching v3.34.0, Jakob couldn't place "Audit Remarks" (the big box on the Detail tab) and was on the Audit tab. Since picking the employee leaves him on the Audit tab, the Detail tab is now the first taught spot and is clicked first. Teach again. Built, NOT run.

## Done in v3.34.0 (Nov 3)
- ;audit fills the iTrak Audit window: Console # (monitor), Area Audited (from Employee type, @areas list), Audit End (form's To), Audit Remarks, then the taught Requested By click route. Jakob opens the audit, picks the employee on the Audit tab (copies the #) and saves. Teach: tray > iTrak > Teach the audit spots.
- Built, NOT run. Plan and Jakob's answers:
  - Wants ;audit to fill the whole entry automatically.
  - Jakob (Nov 3): an audit is NOT a daily log; it is its own iTrak log type (own window). So it needs its own taught click spots, like incident reports (Ctrl+Alt+Shift+N), not a `>>` line.
  - Screenshot received (Nov 3): window "Audit - GA2026..." with tabs Detail / Audit / Savings and Losses / Media / Custom Forms / Audit Observations / Document Control. Detail tab: Audit #, Property (Belleville, greyed), Audit Start + Now, Audit End + Now (Duration shown), Area Audited (Add + drop-down, e.g. Slots), Review Method (Live), Section (Add + drop-down), Console #, Incident Number, Audit Remarks (big box), Status (Open), Requested By (button + name box), Select Second Auditor, buttons Best Practices / Print / Create Incident / Save / Edit / Close.
  - Jakob's rules: Console # = the monitor (the form's Location box, e.g. M6). Area Audited = the department. Requested By = himself, picked like Info From. He selects the employee on the Audit tab by hand first (that's how he copies the employee #), so ;audit's Employee # keeps coming from the clipboard. Audit Remarks = the ;audit wording.
  - Draft plan: teach spots once (like incident reports): Console #, Area Audited, Audit Remarks, Requested By (+ Audit Start/End Now if wanted). Area Audited picked from the Employee type (Dealer -> Tables, Slot Attendant/Technician -> Slots, Cage Cashier/Main Banker -> Cage, Security -> Security, F&B -> F&B, Count Team/Audit -> Audit, Operations -> OPS, EVS/Maintenance/Facilities -> Property): needs his OK.
  - Area Audited options (Jakob, Nov 3): ATM, Bar, Buffet, Cage, Count Room, First aid room, Food & Beverage, Gaming Floor, Guest Services, Housekeeping, I.T., Main Bank, Maintenance, NRT, Operations Management, Pit 1, Pit 2, Pit 3, Racebook, Security, Security Podium, Slot Section D, Windward, Slots. That is the full list.
  - Area Audited mapping CONFIRMED (Jakob, Nov 3): a pick list on the ;audit form, pre-picked from Employee type: Dealer / Pit Supervisor / Pit Manager -> Pit 2 (there is no Pit 1), Security -> Security, Ops Supervisor/Manager + General Manager -> Operations Management, Cage Cashier -> Cage (confirmed), Main Banker -> Main Bank, F&B -> Food & Beverage, Count Team -> Count Room, Slot Attendant/Technician -> Slots, EVS Attendant -> Housekeeping, Maintenance/Facilities -> Maintenance. Audit Supervisor/Auditor: no mapping needed (he never audits them).
  - Answers (Jakob, Nov 3): Area Audited picked from Employee type: yes. Audit Start is set to Now by iTrak when the audit opens; Watchlog sets Audit End = that start + 20 min (how to enter it in the date-time box still to check). Review Method: leave as is (Live by default; he changes it himself for a review). Requested By: he'll TEACH a click route to his own name (a taught sequence of clicks, no name saved by Watchlog).
  - Answers 2 (Jakob, Nov 3): the End time box can be typed into (Watchlog clicks the time part and types the form's To time = From + 20). Area is "Cage". Section always empty. Jakob opens the new audit himself; Save is left to the operator.
  - PLAN COMPLETE. Teach (tray > iTrak): Console #, Area Audited, Audit End time, Audit Remarks, then his Requested By route (any number of F8 clicks, Esc to finish). Run: ;audit form (Employee type, Employee # from clipboard, From/To, Monitor) + new Area pick list -> Enter fills the open Audit window. Waiting on "build it".
  - Earlier questions: Start/End times (click Now, or type the form's From/To?), Review Method always Live?, Section left empty?, Requested By: type his name (saved in settings.ini) or stop in the search for him?, does he open the new audit himself, Save left to him?, and the mapping above.

## Done in v3.33.2 (Nov 3)
- Autocorrect: shredit and shreddit become Shred-it (built-in list; added once to an existing autocorrect.txt).
- Break counter editable: tray > Change break time..., or Change... on the shift dashboard. Minutes used (45) or left (15 left); an open break keeps counting on.
- Built, NOT run.

## Done in v3.33.1 (Nov 3)
- Supervisor jackpots are always $10,000 or more, so a jack amount under 10,000 is read as thousands: 12 = $12,000, 12.5 = $12,500, 11421.11 stays, 12k still $12,000. Works in the ;jack form and in jack lines on the call pad (jack c2102 12.5 w3 cash, and c2102 12 win 3 with no code word). New money box option `under10k`, set on the ;jack Amount box in templates.txt (take it out to switch it off).
- Not changed: taskbar previews. Still the settings.ini suggestion (add Xaml_WindowedPopupClass to [Taskbar] PreviewClasses=, then test right-click menus and Start); not made a default because that class may also be used by other Windows 11 pop-ups.
- Built, NOT run.

## Done in v3.33.0 (Nov 1) - from Jakob's build checklist
- Incident reports on behalf of Security: Ctrl+Alt+Shift+N (no auto-start after ;refuse, Jakob's choice); incidents.txt (kept off GitHub) with Refusal - signs of intox (no patron count), General (brief = "Report opened on behalf of Security." only, Specific Interior/Exterior box), Trespass 24 hours (listed first = default), indefinite, violation ("given a reminder of their trespass status"). Category blank; Closing Remarks left for the supervisor; no-ID refusals get no incident. Teach: tray > iTrak > Teach the incident report spots (itrak.ini [Incident]).
- 13 code words fill the whole daily log with Jakob's Location/Topic/Reference (;player ;refuse ;evict ;face ;aml ;abandon ;found ;maint ;close ;selfex ;inventory ;badge ;medical). ;firm and ;audit left as they are. Soft count lines stay as they are (already one log, a time in front of each line).
- ;jack Paid box (all cash / by cheque); call pad jack line takes cash / cheque / chq; time paid 2130 already worked.
- Autocorrect in every program (yes, no programs skipped, per person not shared): hotstrings, typed with SendEvent, not in Watchlog's own windows; tray toggle (this PC).
- Skip forms that are already filled in: tray switch, settings.ini [Forms] QuickInsert (off by default).
- Taskbar previews: Jakob said still showing but he hadn't installed v3.32.0 yet; added a 150 ms check that hides TaskListThumbnailWnd too.
- Not doing: copy memory (Jakob: no); shared team autocorrect list (no, per person).
- Built, NOT run.

## Done in v3.32.0 (Nov 1)
- Taskbar clock (Jakob: main monitor, seconds and date): bottom-left of the taskbar, 24 h HH:mm:ss over "ddd MMM d", click-through, follows taskbar light/dark, re-asserts on top every tick, hides for full-screen windows; tray > Windows toggle (this PC, last used.ini [Clock] Show); settings.ini [Clock] Seconds/Date/Monitor/OffsetX/OffsetY. Windows clock can be hidden in Settings on newer Windows 11.
- Hide taskbar window previews: ExtendedUIHoverTime did nothing on his PC; Policies key locked by IT. Watchlog hides class TaskListThumbnailWnd on EVENT_OBJECT_SHOW (SetWinEventHook); other explorer pop-ups near the taskbar are logged once as "Taskbar pop-up seen: class ..."; settings.ini [Taskbar] PreviewClasses= adds more. Tray > Windows toggle (this PC, [Taskbar] HidePreviews).
- Ctrl+Alt+I also shows the window under the mouse and both classes.
- Built, NOT run.

## Done in v3.30.0 (Oct 31)
- Info From people search: code word lines end with `| from cage, security` (search text in order); after the daily log fills, Watchlog clicks the Info From button (v3.30.1; v3.30.0 wrongly taught the arrow), Personnel, types each into Look For + Enter, waits (3 min max) while Jakob picks and clicks Select/Cancel, then the next. Teach once: tray > iTrak > Teach Info From (itrak.ini [InfoFrom]). Set on ;fill ;mfill (cage, security), ;open ;auto (dealer), ;jack (OPS, slots, cage), ;bv (slots, security), ;account (marketing). Not done: department word in a shorthand line overriding the default; a hotkey to run a search on any open log.

## Done in v3.29.2 (Oct 31)
- ;cards logs the table's pit (%pit%, from @pit) instead of always Pit 2 (templates.txt, wording version Oct 31, 2026).
- templates.txt that loads empty or with fewer than half the templates of last time (10+) is replaced, in memory, by the newest backup that looks right; the team file falls back to its saved copy the same way. Counts kept in last used.ini [Templates] LastCount / TeamCount.

## Done in v3.29.1 (Oct 31)
- Code and docs review: LoadTemplates declares `global Entries`; an app key can no longer take Ctrl+Alt+D or F (or a letter moved to in Customize); README history tags fixed (past bumps had rewritten them), README section 19 Newer features, settings.ini reference completed; Overview, IT Summary and Summary describe the iTrak daily log filling, break tracker and backups. tools/bump-version.py and build/release.sh added.

## Done in v3.29.0 (Oct 31)
- Break time tracker: ;break (or the Break full-entry log) starts the count, Save & Close on that daily log ends it; minutes left on the home window, dashboard and tray icon; 60 min a shift ([Break] Minutes=), reset at Start of shift. No reminders (Jakob). Ctrl+Alt+Shift+E clicks End Time Now in the daily log in front.

## Done in v3.28.0 (Oct 30)
- Failure safeguards, second batch (items 6, 8, 9 of the plan, and 7 as backups): Ctrl+Alt+Shift+R repeats the last full-entry log; daily backups of templates, settings, autocorrect and taught clicks (14 kept) with tray Restore; tray Go back to the previous version (the newer one isn't offered again until allowed). Jakob tested all of it: works.
- NOT built from item 7: automatically falling back to the backup when templates.txt loads empty or much shorter than last time (Restore does it by hand).

## Done in v3.27.3 (Oct 30)
- Alert Grid step 5 (no more alerts) failed sometimes: the v3.27.0 front check gave up after 1 s while the box was closing. It now retries for 2 s and the no-more click waits at least 250 ms.

## Done in v3.27.2 (Oct 30)
- Fix: v3.27.0 and v3.27.1 wouldn't load ("This Func cannot be assigned a value: joined").

## Done in v3.27.1 (Oct 30)
- Fix: the hourly SDS sign-in stopped with "no saved login is locked to SDS". It now brings SDS back and retries, then falls back to the login whose Only in names SDS, and logs the logins' triggers and windows if it still can't.

## Done in v3.27.0 (Oct 30)
- Failure safeguards, first batch (items 1 to 5 and 10 of the plan below): passwords never typed into Notepad, mail, chat, Office, Watchlog's windows or the daily log when a login has no program set; refused logins show a message; form logs aren't pasted into the wrong window (they stay on the clipboard); Alert Grid stops if a pop-up takes the front; display scale warning at start-up; a form closed with Esc comes back for 10 minutes; plain error box.
- The rest of the plan was built in v3.28.0. The original plan, for reference:

#### Plan: failure safeguards (Oct 30, all built by v3.28.0)

From a read-through of Watchlog.ahk v3.23.0. Already safe today: login locked to a window is re-checked just before typing; full-entry logs (Ctrl+Alt+F) re-check iTrak is in front before every click; the call pad saves itself so a crash can't lose a call; a team templates file that won't load falls back to the last good copy; self-update tests the new file first and keeps the old one; OneDrive conflict copies of settings.ini show in the Security window; errors go in the activity log.

Ranked by how much harm the failure does. Speed cost is for a normal run where nothing goes wrong.

1. **Passwords only typed into a safe window.** Today: a login with no window lock types name, Tab, password, Enter into whatever is in front (only the finder and Settings are blocked). If the iTrak daily log, the call pad, Notepad, Teams or Outlook has the keyboard, the password lands there in plain text. Safeguard: refuse to type when the front window is one of those, say why, and offer once to lock that login to its program. Speed cost: none (one check).
2. **A form's log only pastes into the window you started in.** Today: after Enter on a form, Watchlog waits up to 2 seconds for that window to come back, then pastes anyway, even if it closed or a pop-up took the front. The log goes into the wrong window or nowhere. Safeguard: if it isn't back, don't paste; beep and show "The log is on the clipboard: click where it goes and press Ctrl+V". Speed cost: none.
3. **Alert Grid clearing stops if Alert Grid loses the front partway.** Today: it checks only at the start, so a pop-up arriving mid-run gets the right-click, menu and Submit clicks. Safeguard: check before each click and stop with a tip. Speed cost: under 1 ms per click, so a dozen alerts a second stays the same.
4. **Display scale changed since the clicks were taught.** Today: the scale is saved when iTrak spots are taught but never checked, so after a Windows scale change the clicks land in the wrong place without warning. Safeguard: compare at start-up (iTrak and Alert Grid) and warn once with how to fix it. Speed cost: none during the shift.
5. **Esc on a form doesn't throw away what you typed.** Today: Esc or the X closes the form and the boxes are gone. Safeguard: keep a cancelled form for 10 minutes (memory only, not on disk); reopening the same template fills the boxes back in with a note, Esc again clears them. Speed cost: none.
6. **Paste one of my last logs again.** Today: if a paste went missing you retype it, or dig in the shift journal. Safeguard: a pick list of this shift's last 5 logs (hotkey to choose), Enter pastes it again. Kept in memory only. Speed cost: none.
7. **templates.txt goes blank or half-synced.** Today: only the team file has a fallback; the local templates.txt does not, so a half-synced OneDrive copy loses templates silently. Safeguard: keep a last good copy on this PC; if templates.txt loads empty or with far fewer templates than last time, use the copy and warn. Speed cost: none (at load only).
8. **Settings get broken or overwritten.** Today: no backups of settings.ini, itrak.ini, alertgrid.ini or the window layout, and a OneDrive conflict copy is only mentioned in the Security window. Safeguard: one backup a day on this PC (keep 7), tray "Restore settings from a backup", and a tray message when a conflict copy appears. Speed cost: none.
9. **A bad update.** Today: the old version is kept but going back is by hand. Safeguard: tray "Go back to v(previous)" when a backup exists. Speed cost: none.
10. **An error mid-shift.** Today: AutoHotkey's raw error box with code appears and that action stops. Safeguard: a short plain message ("That didn't finish. Watchlog is still running.") with a Copy details button for reporting the line number. Speed cost: none.

Not proposed: an auto-restart helper if Watchlog closes (needs a second program or a scheduled task, more for IT to approve).

Questions for Jakob: which of these has actually happened to you? Anything else that has gone wrong on shift? Build all ten, or only some?


## Done in v3.26.3 (Oct 30)
- Fix: `mfill n3 190800 bvs` (and the old `n3 190800 bvs` with no code word, and `c2102 11421.11 win 3 cash` for a jackpot) pressed with Ctrl+Enter on the call pad now make the log directly instead of opening an empty form.

## Done in v3.26.2 (Oct 30)
- ;fill ;open ;auto ;jack ;bv ;mfill also fill the iTrak daily log (Location, Topic, Reference as Jakob gave them; Reference left empty for him on fill, jack, bv and mfill). Pit comes from the table (@pit list), Alpha/Bravo/Charlie Slots from the machine letter (@slots list), both editable in templates.txt: groundwork for more automation. Open: is D = Delta Slots? exact iTrak topic names; Auto-close Reference assumed NA.

## Done in v3.26.1 (Oct 30)
- Fix: Alert Grid clearing no longer skips the final clear-acknowledged click (step 5) after the acknowledged-alerts fallback of v3.24.1 (Jakob: it stopped finishing). v3.26.0 was never sent on its own; 3.26.1 includes its shorthand lines.

## Done in v3.26.0 (Oct 30)
- Shorthand lines on the call pad: first word a code word, then Ctrl+Enter makes the log with no form when the line is complete. `fill 205 5.5`, `open 201 202 203`, `201 auto`, `jack c2102 11421.11 w3 cash 2130`, `bv c2102 4471 full`, `account 123456`. Any other code word first opens its form with the pad filled in.
- ;account is now a daily-log fill: Guest Services | Account under review | M6 (417), "Account #XXXXXX reviewed, not banned player. Account cleared and Guest Services notified."
- Built from the plan "shorthand line to finished log" (kept below for reference). Not done: `;found` and `;aml` shorthand (Jakob said leave them). Still open: shorthand for more logs, optional short codes (f for fill) in Customize, typing a shorthand line outside the pad.

<details><summary>Original plan: shorthand line to finished log</summary>

#### Plan: shorthand line to finished log (Oct 30, built in v3.26.x for fill, open, auto, jack, bv, mfill, account)

**The idea.** You write one short line the way you jot it on paper, and Watchlog turns it into the finished log using the template you already have. No form when the line has everything; the form only opens when something is missing, with what it found already filled in.

**Where you type it.** On the call pad (Numpad +, as now). The first word is the code word of a template, with or without the `;`. Ctrl+Enter makes the log as it does today. Plain jottings with no code word in front keep working exactly as now (they still fill the next form).

**What happens.**
- Every box in that template has an answer from the line: the finished log goes straight into the window you were in (iTrak, Notepad...), counted in Time saved. No form.
- Something is missing: the usual form opens, found boxes say "(from your call pad)", the cursor sits in the first empty one.
- Boxes with a `blank=` that can stay empty (Note, Signs observed, Reason (only if up)...) do not count as missing.

**How the words are read** (order does not matter for most):
- Money: `5k`, `5000`, `5,000`, `$5000`, `11421.11` -> $5,000 / $11,421.11 (same as the pad does now).
- Table: any table in your tables list, any case; the number alone works when it is unique (`205` -> BJ205).
- Machine: a letter + 3 to 5 digits -> caps (`b1410` -> B1410); `n3` -> NRT3, `a1` -> ATM1.
- Pick lists: the first letters of a choice (`def` -> Defective, `exp` -> expired ID, `up`/`dn` -> Up/Down, `24`/`ind` -> 24 hour/indefinite).
- Numbers for # boxes (Alert #, Asset #, Player #, Window #) are taken in the order the template asks for them; `w3` or `win 3` always means the window.
- Anything left over goes into the one free-text box, if the template has one (Note, What the review showed...).
- Several items in a "several" or "Add another" template are all used (`open 201 202 203`, two fills in one line).

**Examples with today's templates** (made-up values):

| You type | You get |
|---|---|
| `fill 205 5k` | BJ205 $5,000 |
| `fill 205 5k 303 10k` | BJ205 $5,000 / BJ303 $10,000 (two lines, as Add another does) |
| `open 201 202 203` | UT201, FB202, UT203 Opened. (one line, as the several box does) |
| `cards ry301` | Card change on RY301. |
| `bv c2102 4471 full` | C2102 #4471 (Full) |
| `found b1410 45.20` | Operations Supervisor advised printing off abandoned credits in the amount of $45.20 from B1410. Funds taken to Security as found. |
| `aml 123 b1410` | AML Alert #123 populated at B1410 (time now). Review showed nothing suspicious. |
| `maint n2 n4` | NRT2 and NRT4 Maintenance. |
| `refuse 2 exp` | Security Officer refused entry to 2 patrons due to expired ID. |
| `jack c2102 11421.11 w3 2130` | the full jackpot sentence, time paid 21:30 (time format to confirm) |
| `player 123456 3 205 2k up 5k` | Player #123456 playing Spot 3, BJ205, In $2,000, Up $5,000. |
| `medical guest kitchen` | form opens (What the review showed / Outcome still needed), Who and Location already filled |

**Your own short codes (optional).** You can give any template a second, shorter code just for the pad, for example `f` for fill or `o` for open, in Customize. Safer than changing the real code words.

**Questions for Jakob before building:**
1. Five to ten real lines the way you jot them on the paper pad (fake numbers are fine), and what each should become.
2. How do you write times (2130, 9:30p, 930)? 24-hour in the log?
3. Should it also work outside the call pad, for example typing `;fill 205 5k` straight into iTrak and pressing a key? (Harder inside Citrix: see step 2.)

</details>

## Done in v3.25.1 (Oct 30)
- Fix: v3.25.0 failed to start with Missing quote on line 6258 (a space then ; inside a string is a comment in AutoHotkey). The new prefix text in Settings now escapes it.

## Done in v3.25.0 (Oct 30)
- New setting: the character(s) typed in front of code words, logins and the stamps (;t ;dd ;dt) instead of ; (Settings > General, or settings.ini [Triggers] Prefix=). 1 to 3 symbols. Per PC; templates files keep the ;. Saves and reloads.
- Not changed: the template editor still shows ; (it edits the files).

## Done in v3.24.1 (Oct 30)
- Alert Grid: when acknowledged alerts are in the list, the right-click menu won't open. Now, if the Acknowledge box doesn't show, Watchlog clicks the clear-acknowledged button first (and the no-more-alerts click), then clears the unacknowledged alerts as usual. Once per clear; costs nothing when there are no acknowledged alerts. Needs the clear button taught. Jakob to say what Alert Grid shows when the right-click is refused (a popup? its title).

## Done in v3.24.0 (Oct 30)
- Code words that fill the whole iTrak daily log: end a templates.txt line with ` >> Location | Topic | Reference` (add `| end` last to click End Time Now). Typing the code word (and answering its boxes) fills the open daily log, or opens a new one if none is open, from any window. Shift+Enter on the form, or Shift held when a no-box code word fires, pastes just the wording instead. First one: `;cards` (Card change) with GUESSED Location/Topic/Reference "Pit 2 | Card Change | NA": Jakob to correct.
- Still open: more code words to convert (Jakob to say which), and a Customize screen box for it.

## Done in v3.23.0 (Oct 30)
- Edge-only start of shift: Ctrl+Alt+L opens iTrak facial rec and the Citrix page in one Edge window (FaceUrl, CitrixUrl). Removed Ctrl+Tab tab hunting, keep-on-top guard, Chrome profile lookup, ChromeAccount and LaunchWork.bat use; Ctrl+Alt+G is Edge. Each bay re-saves the window layout once. Built without running AutoHotkey (Wine run blocked).
- Docs: all versions brought to 3.23.0 (Overview and IT Summary said 3.10.1), docx/pdf rebuilt, ChatGPT hand-off rebuilt.

## Done in v3.22.2 (Oct 30)
- Settings window: the tab area is taller (350 -> 400), so the "Beep when a log-in-again reminder pops up" tick on the Logins tab is no longer cut off by Save and Cancel (Jakob's screenshot, display scaling makes text taller than under Wine).

## Done in v3.22.1 (Oct 30)
- Jakob's first look at the dark theme: dark text on a dark background somewhere, so light is now the default (blue accent kept, teal gone) and dark is a switch: tray menu > Dark look, or Customize. Dark text on dark probably came from a colour I did not remap; if he turns dark on again and sees it, ask for a screenshot.

## Done in v3.22.0 (Oct 30)
- Dark look with a blue accent in every window (Jakob: "I like a dark colour scheme", blue or forest green, my pick: blue). Built as a WGui class that remaps the colours each window asks for; Customize > "Dark look" turns it off ([Look] Dark=no). Tabs show as a row of buttons.
- Home window: three panels at the top (logs, logins, typing saved this shift).
- Interior, Exterior and Parking Officer/Supervisor full-entry logs (six, in templates.txt, no End Time click).
- Docs brought up to v3.22.0: README, QUICK START, the plain Overview, the IT Summary and the one-page Summary (Word and PDF). The "(with screenshots)" overview was NOT redone (needs new screenshots).
- Not tested on a real Windows PC: only under Wine, which draws buttons and lists light. The dark buttons, list headers and scroll bars rely on Windows' own dark mode, so check them on the bay.

## Done in v3.21.0 (Oct 30)
- The Start full-entry log also clicks End Time's Now button (Jakob asked; goes out with this build).
- Customize Watchlog (tray menu and a Customize button on the home window): screens for the full-entry daily logs (add, edit, copy, delete, try), the shortcut keys (21 of them can be changed; pause, reload, app keys and form keys stay), the programs opened and closed at the start and end of shift, the shared lists (opens the template editor on that tab), the autocorrect words, and the speed and timing values; logins, reminders, Caps Lock, journal and updates open Settings on the right tab.
- The tray menu, home window and cheat sheet show the shortcut keys you picked.
- Saving from these screens applies right away, with no automatic restart (the hotkey screen restarts Watchlog).
- Not tested: pressing the shortcut keys (Wine can't fire hotkeys), so a changed key is checked only for being registered.

## Done in v3.20.3 (Oct 30)
- Start of shift full-entry log: "start" in the Ctrl+Alt+F list. Surveillance, Duty, NA, synopsis "Start of Shift Bay (bay) Operator". It always asks which bay (offering the last one) and keeps the answer for the shift; the End log and ;end then use it without asking. It leaves End Time alone (add `| end` to its line in templates.txt if you want the Now click too).

## Done in v3.20.2 (Oct 30)
- Confirmed on Jakob's PC: the End log fills in about 4 seconds, against about 15 s by hand (7 s was his best). Real timing for the manager pitch.
- End of shift full-entry log: type "end" in the Ctrl+Alt+F list: Surveillance, Duty, NA, synopsis "End of Shift Bay (your bay) Operator", then End Time's Now button is clicked. New fifth teach step (End Time's Now button): run Ctrl+Alt+Shift+F again.
- The bay entered at the start of shift is kept for the shift (14 hours): the ;end template and the End log no longer ask for it (new box option {Bay: saved}; asks as before if no bay was entered at the start).

## Done in v3.20.1 (Oct 30)
- Fix for the daily log teach step ("the click position wasn't in the iTrak window"): the daily log form is its own window titled "Daily Log Entry - N/A - \\Remote", so the field spots are now measured from that window, and the fill waits for the new form to open instead of a fixed pause.

## Done in v3.20.0 (Oct 30)
- Full-entry daily logs: Ctrl+Alt+F opens a pick list (type the first letters, Enter) of never-changing logs; Watchlog opens a new daily log in iTrak and fills Location, Topic, Reference and Synopsis with no questions. Break, Table Drop and Card Destruction are ready-made in templates.txt (lines `+Name = Location | Topic | Reference | Synopsis`). End Time and Save stay yours. Ctrl+Alt+Shift+F teaches the four field spots once per PC. Counted in Time saved and the journal ("Full log: Break"): 5 keystrokes per drop-down, full length of Reference and Synopsis plus 1 per click, 2 for the new-log click.
- SDS login reminder: no "log in again" reminder for a login typed into SDS while "Sign back into SDS by itself" is ticked (it was only skipped when the login was locked to SDS with Window=). Untick the box to get the reminder back.
- Home window: the whole Shift section is gone (shortcuts and the cheat sheet remain).
- Not tried on a real iTrak/Citrix: Wine test with a fake iTrak window passed (pick list, clicks, typing, paste, counts).
- Still open from this thread: more full-entry logs from Jakob (he is sending 3-5; 3 done), End Time Now click is NOT used, sharing the field spots with the team, other home window trimming.

## Shipped without a version (templates.txt only)
- Oct 30 (night): ;jack topic typed as Jackpot (the drop-down item is "Jackpot / Table Win" and needs spaces around the slash, so the short word is typed), ;bv topic Emergency Pull. The topic box is not case sensitive. Wording version Oct 30, 2026 (5).
- Oct 30 (later): the eight code words that match a full-entry log now fill the daily log too: ;start and ;end (click End Time Now), ;interior, ;exterior, ;parking (Officer/Supervisor pick box, same Location/Topic as the + lines), ;drop, ;man, ;destroy. Ctrl+Alt+F and the + lines are unchanged. Wording version Oct 30, 2026 (2). Not tested on a bay.
- Oct 30: `;break` code word fills a daily log (Surveillance | Duty | NA, synopsis Break), same as the Ctrl+Alt+F Break entry. Needs v3.24.0 or newer. Wording version Oct 30, 2026 (1). `;cards` confirmed working.
- Oct 29: ;open and ;auto got {repeat} (one table per line); replaced the same day by v3.19.3's one-line list.

## Done in v3.19.3 (Oct 29)
- Start of shift no longer puts SDS where Alert Grid goes. Both are the same Java program (javaw.exe) and the layout matched them by front-to-back order, so after the start of shift sign-in left SDS in front it took Alert Grid's spot. Save window layout now notes which one each Java window is (Alert Grid, SDS or other, from the start of its title; the title isn't saved) and Put windows back matches on that. A layout saved before v3.19.3 still works the old way and asks once to be saved again (Ctrl+Alt+Shift+S).
- Several tables on one line: ;open and ;auto take Add another (Ctrl+Enter) and paste "BJ205, BJ206 and RO204 Opened." New box option | several (README, template options). The table box starts empty; a table added twice is listed once.
- Tested under Wine with fake SDS and Alert Grid windows (the old matching swapped them, the new one doesn't) and the forms. The real Bally windows only on a bay.

## Done in v3.19.2 (Oct 29)
- Alert Grid teach has a new step 6 (the casino added a click that says there are no more alerts, last in the sequence, after the clear-acknowledged button). Hover over the box's button and press F8. Saved as NoMoreX/NoMoreY (+ NoMoreBox, the box's title, when it's a separate box; measured from that box) in alertgrid.ini and included in Share my setup with the team. Old teaches work and skip the click until re-taught. Waits up to 0.8 s for the box, so no extra delay when it isn't there. Built without running AutoHotkey (not run under Wine).

## Done in v3.19.1 (Oct 27)
- Copyright and licence (step 1 of making Watchlog proprietary): "Copyright (c) 2026 Jakob Blair Vanness. All rights reserved." and a short licence (permission only, no copying/sharing/changing/redistributing, provided as is). New About Watchlog window (tray menu and home window); the line also shows under the tutorial, in the version box, at the bottom of the cheat sheet and in Security and status; Copyright field in the exe's file properties; block at the top of README, QUICK START, templates.txt and Watchlog.ahk; LICENCE.txt in the zip, built into the exe and in Make a copy to share.
- Release zip has only Watchlog.exe and the text files. The script version is in "for IT (on request)" in the project files, for Jakob to send IT directly.
- Built with build/rebuild-resources.py (Python, swaps the resources in the v3.19.0 exe) because running AutoHotkey under Wine was blocked this time: not run or tested under Wine.

## Done in v3.19.0 (Oct 27)
- Ctrl+Alt+D opens a new daily log in iTrak (a taught mouse click, or two if it takes a button and a menu line), Ctrl+Alt+Shift+I teaches it. Measured from inside the iTrak window, follows the nearest edge on resize, refuses when the window is too small or off screen, can be shared through the team folder (tray > iTrak). Settings > Alert Grid tab, tray, home tile, Security status and cheat sheet updated. Wine-tested with a fake iTrak (10 cases); the teach step and the real Citrix click can only be tried on a bay.

## Done in v3.18.0 (Oct 26)
- Alert Grid clear works wherever Alert Grid is and whatever its size: spots measured from inside the window (old teach files change over by themselves), the clear-acknowledged button follows its nearest edge on resize, the teach asks which menu line "Acknowledge as received" is (also in Settings > Alert Grid) and the arrow keys pick it when the menu opens upward near the bottom of the screen or a menu click misses, and it refuses (clicks nothing) when Alert Grid is too small or off the screen. Tray > Alert Grid > Share my setup with the team puts the numbers in alertgrid.ini in the team folder (per screen scaling) for PCs that haven't been taught. Not done: UI Automation / Java Access Bridge, picture search. Wine-tested with a fake Alert Grid (11 cases pass); the real Java menu and arrow keys only on a bay.

## Done in v3.17.6 (Oct 26)
- Alert Grid clear, option A (Jakob): no Caps Lock wait, modifier wait only while Ctrl/Alt/Shift are really down (max 250 ms), Ctrl+A held ~20 ms, 5 colour reads instead of ~20, SelectWait default 120 (Ctrl+A re-pressed halfway), lone alert 40 ms.

## Done in v3.17.5 (Oct 26)
- Alert Grid clear faster again (Jakob: still slower than before): key-release wait capped at 250 ms in total, SelectWait default 200, lone alert 50 ms, 5 ms polling, no extra pause after the list turns blue.

## Done in v3.17.4 (Oct 26)
- Alert Grid clear made quicker for busy lists (about a dozen alerts a second): shorter Ctrl+A hold, 15 ms polling, about 20 colour reads instead of 100.

## Done in v3.17.3 (Oct 26)
- Alert Grid clear with a single alert: the row is already blue from the click, so a plain column under it now means only a 100 ms wait.

## Done in v3.17.2 (Oct 26)
- Alert Grid clear with a single alert was slow (waited 800 ms for a colour change that never comes): wait is now 300 ms.

## Done in v3.17.1 (Oct 26)
- Alert Grid clear (Ctrl+Alt+A, Caps Lock) no longer clears just the top alert half the time: waits for Ctrl/Alt/Shift/Caps Lock to be let go, holds Ctrl+A like a real keypress, watches the list turn selected (presses Ctrl+A again if it didn't), then right-clicks. Wine-tested only with a fake list that ignores the first Ctrl+A.

## Done in v3.17.0 (Oct 26)
- Edits in the shift journal count everywhere: each log carries a [k] tag with its exact keystrokes saved; removing, renaming or adding logs in Ctrl+Alt+J and pressing Save changes updates Shift count, this shift, Time saved and the dashboard. Old untagged logs use the type's average.

## Done in v3.16.0 (Oct 26)
- Shift dashboard (Ctrl+Alt+Shift+D, tray, buttons in Shift count / Time saved): This shift, Week and Month tabs, Copy summary, Save as a sheet (HTML in Shift Reports). Per-day log counts by type filed in time saved.ini [DayItems] (400 days). Numbers only. Wine-tested only; exe built.

## Done in v3.15.0 (Oct 26)
- Shift journal window (Ctrl+Alt+J) is editable, with Save changes / Undo edits, safe against logs arriving while it is open.
- Cheat sheet (Ctrl+Alt+H) redrawn in three coloured columns.
- Security and status redrawn: green/amber/red status lights and one tab per section.

## Done in v3.14.2 (Oct 26, verification run)
- Form autocorrect never ran before v3.14 (wrong control type check); fixed. Plurals for every fix. N/A expand only in Machine/NRT boxes, not Location. An old saved call no longer fills forms after a restart. The template editor keeps `tidy`. Copy boxes (Employee #, Employee type) no longer pick a number or job title out of the last log Watchlog pasted. settings.example.ini lists the Alert Grid, reminder beep, SDS sign-back-in and update folder settings.

## Done in v3.14.1 (Oct 26)
- Switching a fix off with # works while the pad is open.

## Done in v3.14.0 (Oct 26)
- From the first full test pass: ;mfill note tidy (bvs -> BVs), autocorrect in drop-down boxes and plurals (titos -> TITOs), N/A expand to NRT/ATM in machine boxes, ;firm default Operations Supervisor, unlocked logins in the cheat sheet, faster Ctrl+Alt+L, Quick Notes Notepad warning match fix.
- Still open: autocorrect everywhere (above), the Notepad-only key problems (C2, C3, C4, C6, G8: retest elsewhere), R11 retest, and the skipped tests (H5, H10, H11, I5, K4, P5, P12, P13, P14, Q15, R12, S5).

## Done in v3.13.1 (Oct 25)
- Time saved counts the keys typed on the call pad (the pad's own typing is the cost, the boxes it fills are not counted twice).

## Done in v3.13.0 (Oct 25)
- Make a log copies the call to the clipboard and hides the pad; the next log's form fills from the saved call; after that log is inserted the call moves to Earlier calls and the pad is empty.
- Machine fill shorthand: `n3 190800 bvs` -> NRT3 $190,800 (BVs), `a1 100000` -> ATM1 $100,000, `(BVs/Divert)`; several lines open ;mfill with every machine added automatically. New Note box on ;mfill (wording Oct 25, 2026 (3)).
- Jackpot shorthand: `c2102 11421.11 win 3 cash` fills machine, amount (cents kept) and window in ;jack.
- Alert Grid clear: waits [AlertGrid] SelectWait (default 200 ms) after Ctrl+A, for the Caps Lock clear that sometimes cleared only the top alert. Not confirmed fixed.

## Done in v3.12.1 (Oct 25)
- WAP and R4 taken out of the default autocorrect list.

## Done in v3.12.0 (Oct 25)
- Call pad: Numpad + (Ctrl+Alt+N backup) opens a jot pad, one hand, time stamped at the first key, Esc hides and keeps the text, Make a log (Ctrl+Enter) opens the finder and the forms fill machine, table, amount and alert # from the pad, Copy all, Paste into window, New call, Earlier calls this shift. Kept on this PC only, wiped at end of shift.
- Casino autocorrect in the pad and the form boxes, from the SOP glossary acronyms (list in autocorrect.txt via tray > Advanced > Edit the autocorrect list). Jakob OK'd MEAL RAM WAN and the rest. Ctrl+Z undoes a fix.

## Done in v3.11.0 (Oct 25)
- Shift count: exact per-item tally of one shift (templates by name, logins, stamps, Alert Grid clears, app switches) with keystrokes saved. Jakob said "build it".
- Wording review sheet: the four old refusal rows are now the one `;refuse` row, with all its choices spelled out.


## Done Oct 21 (no version change)

- Overview: the Ctrl+Alt+L line is back, now saying apps first, then websites, ending on the Citrix page (v3.4.0 order). Done in both overview versions; later overview edits go in the plain version first, then the illustrated one is rebuilt. Overview easier to follow, screenshots version, time saved section, SDS logout line and Ctrl+Alt+K are all done too. Both say v3.4.1 now.
- settings.example.ini: the example login was `;me`, which clashes with `;medical` (it would fire first and the template got skipped); now `;login`. LaunchWait example is 20, matching the "at least 20" note.
- README: `suffix=` added to the box options list.

## Built in v3.10.1 (Oct 25)

- SDS signs itself back in 62 minutes after an SDS login (Settings > Logins; [SDS] ResignMinutes=, 0 = off). Replaces the 55-minute pop-up for logins locked to SDS.

## Docs refreshed for v3.10.1 (Oct 25)

- Overview (plain and illustrated), IT Summary and Summary updated; no new screenshots. Test notes in docs/Test notes v3.10.md.

## Built in v3.10.0 (Oct 25)

- Watchlog home window: click the tray icon or Ctrl+Alt+M. Buttons with pictures in four groups (Logs, Shift, Logins, Set up), each showing its shortcut, and a status strip (up to date, templates, Alert Grid taught, this shift's time saved) with Caps Lock guard and pause ticks.
- Tray menu tidied: a picture beside each item; Alert Grid, Windows and Advanced sub-menus; AutoHotkey's own items gone (Pause and Reload under Advanced); Exit at the bottom.
- Settings in tabs (Logins, Templates, Start / end of shift, Alert Grid, Updates, General). New boxes and ticks for what used to be settings.ini only: sign in after start of shift, windows back after start, launch wait, LaunchWork.bat, Google account, what end of shift closes, Caps Lock clears alerts, wait between Alert Grid clicks, own update folder, Caps Lock guard.
- Template editor (Ctrl+Alt+E): change shortcut, name, section and wording; add, change and remove boxes with a form; live preview and problem check; New, Copy, Delete; Shared lists tab (@tables) with Rename; Save keeps a backup and bumps the wording version. Notepad editing is under tray > Advanced.

## templates.txt only, Oct 25 (no version change)

- New `;firm` (NRT firmware check): Department/Title, Location/NRT#, then a new line `DUB#` + number. Wording version Oct 25, 2026 (1). 35 templates.

## Built in v3.9.5 (Oct 25)

- Plain Caps Lock clears the Alert Grid alerts (guard on, Alert Grid open); CapsLockClears=no turns it off.

## Built in v3.9.4 (Oct 25)

- Login reminder beep is a Settings checkbox (default off).

## Built in v3.9.3 (Oct 25)

- The login reminder (SDS etc.) no longer beeps.

## Built in v3.9.2 (Oct 25)

- Alert Grid clear is faster and retries up to 3 times if a new alert drops the selection ([AlertGrid] Pause= is the wait between clicks, default 40 ms).

## Built in v3.9.1 (Oct 25)

- Alert Grid clears count 3 keystrokes each in Time saved (keystrokes only).

## Built in v3.9.0 (Oct 25)

- App keys for SDS and CMP offer to log you in after bringing the program forward (asks, Enter = yes, Esc or 6 s = no; uses the login locked to that program).
- Ctrl+Alt+L ends by offering to sign into the Bally programs it just opened (SignIn=no turns it off).
- Own update folder: tray > Choose my own update folder ([Updates] Folder=).


## Built in v3.8.5 (Oct 25)

- Alert Grid: 5th teach spot, the button that clears acknowledged alerts, clicked at the end of Ctrl+Alt+A.

## Built in v3.8.4 (Oct 24)

- Alert Grid teach has a 4th spot (the final OK button), clicked instead of pressing Enter.

## Built in v3.8.3 (Oct 24)

- Teach step reads F8 / Ctrl+Alt+Shift+A by polling the keys instead of hotkeys (F8 did nothing on his PC with Alert Grid in front).

## Built in v3.8.2 (Oct 24)

- Teach step: Esc no longer cancels (it was swallowed, and he uses it to close the menu); Ctrl+Alt+Esc cancels.

## Built in v3.8.1 (Oct 24)

- Teach step for the Alert Grid key also accepts Ctrl+Alt+Shift+A as the capture key (in case F8 needs Fn), and says so when it is cancelled or times out. Rolled in with the v3.8.0 items below.

## Built in v3.8.0 (Oct 24)

- Alert Grid clear-all: Ctrl+Alt+A from any window clears every alert (Ctrl+A, right-click, Acknowledge as received, Submit, OK) and puts you back. Ctrl+Alt+Shift+A teaches the three click spots once per PC (F8). Never types the password. Tested under Wine with a fake Alert Grid; real one and the teach step not tested.
- Pit 3 tables RY301 MP302 BJ303 BJ304 BJ305 RO306 added to @tables (wording version Oct 24, 2026 (1)).

## Built in v3.7.1 (Oct 24)

- Quick notes: Ctrl+Alt+O opens a Watchlog window that always reads Quick Notes.md fresh (Open in Notepad button inside), refreshes when a note is added, and moves notes saved on this PC while OneDrive was off into Quick Notes.md. Ctrl+Alt+Q warns if Quick Notes.md is open in Notepad (a stale tab saved over new notes). Tested under Wine; not tested with real Notepad.

## Built in v3.7.0 (Oct 24)

- Window layout moved in from Desk Helper (layout confirmed working on Jakob's PC): Ctrl+Alt+Shift+S saves, Ctrl+Alt+W puts back, also on the tray menu. Stored per PC in %LOCALAPPDATA%\Watchlog\layout.ini (numbers only). Ctrl+Alt+L puts the layout back by itself at the end (after the Citrix tab step, keeps the window you were in in front); `[Layout] AfterStart=no` turns that off. Minimised windows and Watchlog's own windows are left alone. W added to the taken app keys.
- Caps Lock guard moved in too, with no beep anywhere: Shift+Caps Lock turns it on, plain Caps Lock only turns it off (a short tooltip reminder when it's already off), red CAPS LOCK ON tag top right while on. Tray menu > Caps Lock guard (ticked) switches it on/off per PC (last used.ini [Caps]); default on. Not testable under Wine: the real CapsLock key hook; the state, tag and toggle were tested.
- Desk Helper is now retired (files kept in desk-helper/; don't run both, they use the same keys).
- Not tested: Ctrl+Alt+L auto-restore on a real start of shift, real CapsLock presses.

## Built in v3.6.0 (Oct 22)

- `;face` fills itself: remembers your last copy of the alert # (exactly 8 digits) and the match % (e.g. 65%) in memory only (Edge only, 2 minutes, cleared on insert), in either order. The alert # box warns if the copied number is the same as or lower than the last one logged (kept on this PC, number only).
- `;audit`: the Employee type opens on the job title found in the copied text, if any; the Employee # `clip` box now also works from a longer copy with exactly one 4-8 digit number in it.
- Pick-or-type lists complete as you type (d becomes Dealer, ca becomes Cage Cashier); on every such box in every template. Only when text is added, so Backspace never fights you; drop-down-only (`pick`) lists unchanged.
- New box options: `alertcopy`, `matchcopy`, `fromcopy`. Wording version Oct 22, 2026 (5).
- Not tested: real Edge copy events and the clipboard watcher on Windows (Wine only tested the logic).

## Built in v3.5.0 (Oct 22)

- Watchlog.exe: one file, no AutoHotkey needed. It installs itself (Start menu, Start with Windows, Settings > Apps, uninstall) and keeps settings in Documents\Watchlog. First run offers to copy settings from the script version.
- Guided tutorial on first run (tray > Tutorial any time): logins, a quick entry, a form, finding a code, handy keys. Nothing from it goes in the journal or time saved.
- Team-folder updates work with Watchlog.exe too (backup kept, restarts by itself).
- build/ has the two files that make the exe.

Ideas for later: visual template editor, Help/About window, code signing if IT asks, build the exe with a GitHub Action.

## Built in v3.4.3 (Oct 22)

- Login window lock takes several programs separated by `|`; checked again just before the password is typed (blocked tries go in the activity log).
- Settings > Add/Edit login has a Pick window button: click the program and its name is filled in. Browsers/Java programs also get the title (to be trimmed); Citrix gets `ahk_exe wfica32.exe`.
- Settings list and Security report say "(any program)" for logins with no lock.
- Jakob's own shortcuts: `;prd` = CMP, SDS, AlertGrid; `;jv` = facial rec iTrak, OLG RTMS; his third = daily log iTrak (Citrix) and Windows sign-in (the real lock screen can't be typed into).

## Built in v3.4.2 (Oct 21)

- `;audit` Location box has `caps`, so m3 gives M3.
- Start-of-shift Chrome code reads window titles through SafeTitle(), so a window closing mid-read can't show an error box. Ctrl+Alt+L header comment brought up to the v3.4.0 order.

## Built in v3.4.1 (Oct 21)

- New box option `suffix=` (added after what you type, only if something is typed).
- `;refuse` replaces `;noid`, `;insuf`, `;expired` and `;intox`: number of patrons (one to 5), reason list, and a Signs observed box that goes in brackets only when filled in. 33 templates.

## Built in v3.4.0 (Oct 21)

- Ctrl+Alt+L order (Jakob): SDS, AlertGrid and CMP open first and it waits for their windows (at least 20 s), then the websites, then the Citrix tab comes to the front last.

## Built in v3.3.1 to v3.3.3 (Oct 21)

- Citrix tab: searches every Chrome window, also matches apps.gcgaming.com (a tab still opening has that as its title), takes the focus back if another window grabs it, and writes "Citrix tab:" lines to the activity log.
- For 25 s after start of shift, if one of the apps it opened jumps in front, Chrome goes back on top (at most 6 times).

## Built in v3.3.0 (Oct 20)

- SDS logout shortcut (Jakob, Oct 20: yes; a sure way for everyone to log out properly): Ctrl+Alt+K (free key) runs the same LogOutSDS() as end of shift, leaves SDS open at its login screen, and says if it couldn't. Add K to the taken keys.
- Program updates from the team folder (from Jakob's Oct 20 question on whether everyone gets the current version through OneDrive). Today only the wording syncs; each person's Watchlog.ahk is their own copy and only shows "update needed". Proposal: whoever looks after the tool puts Watchlog.ahk (+ Watchlog.ico) next to the team templates.txt on SharePoint. When that copy's VERSION is newer, Watchlog asks "Update to vX now?", keeps a backup of the old file, copies the new one over itself and reloads. Only from that SharePoint folder (supervisor-edit only). Goes on the IT review list.
- Fewer OneDrive conflict copies: the "last used" box values (like the bay) are written to settings.ini, which OneDrive syncs, on every ;start/;end. Same person on two bays at once can make settings-PCNAME.ini conflict copies. Move LastUsed to %LOCALAPPDATA%\Watchlog so settings.ini only changes when settings are changed.
- Also: the README's Ctrl+Alt+L line still said it brings iTrak to the front (fixed).

## Built in v3.2.1 (Oct 18)

- Citrix paste lag (Jakob, Oct 18; happened before today's versions too): sometimes a form's paste doesn't show in iTrak, a manual Ctrl+V doesn't either, then both land later (two copies). Fix: when the target is Citrix (wfica32.exe), wait ~300 ms after putting the log on the clipboard before sending Ctrl+V, so Citrix can hand the new clipboard to the session first.
- Later the same night ;audit stopped pasting into iTrak at all, even by hand, while the log was on the clipboard and pasted fine elsewhere. Likely cause: Paste() read the old clipboard (ClipboardAll) and emptied it before setting the log. After copying an employee number in iTrak, that clipboard belongs to Citrix, so reading it makes Citrix fetch it back, which can leave Citrix's clipboard stuck. Fix: pasting into Citrix never saves or restores the old clipboard (the log stays on it), the clipboard is set in one step, and there's a 300 ms wait before Ctrl+V.

## Built in v3.2.0 (Oct 18)

- Time saved tracker (Jakob, Oct 18, his supervisor's idea: hard numbers after a few weeks of use). Every insert works out keystrokes saved = length of the finished entry minus what was actually typed (the code, the box contents, one Tab/Enter per box). Logins and ;t/;dd/;dt stamps count the same way. Converted to time at 40 words a minute (200 keystrokes a minute), the same rate as the overview. Totals kept per day in %LOCALAPPDATA%\Watchlog (numbers only, never log text or passwords). Shown in Ctrl+Alt+J (this shift) and a tray "Time saved" window (this shift, today, last 7 days, last 30 days, since first use) with a Copy report button. Opening/closing apps (Ctrl+Alt+L, end of shift) not counted, since there's nothing to measure. Blank boxes (placeholder left in) count as nothing saved.

## Built in v3.1.2 (Oct 18)

- End of shift (Ctrl+Alt+Shift+L) logs out of SDS before closing anything (Jakob: closing it logged in locks the user out). Clicks the lock button (4th of 5 on SDS's toolbar, next to the red X), answers Yes to "User ... will be logged out of SDS application", and checks the Welcome window is gone. If any step fails, it asks you to log out yourself and closes nothing until OK.

## Built in v3.1.1 (Oct 18)

- Ctrl+Alt+L (Jakob asked, Oct 18): stop trying to bring iTrak to the front (it never worked) and drop the fixed 5 s wait. It opens everything it does now, waits only until the Bally apps it started have their windows up (5 s at most), then switches to Chrome and steps through its tabs until the Citrix Receiver tab is showing (title contains "Citrix"). Keep the 1 s gap between the Bally apps; drop the pause after the last one. No Citrix tab found = leaves Chrome as it is.

## Built in v3.1.0 (Oct 18)

Optimization pass (Jakob: "build it", Oct 18). Same templates and wording; no behaviour changes beyond speed and looks.
- Faster window switching: SetWinDelay down from AHK's default 100 ms (it pauses on every switch to iTrak or a form). Turn off ListLines/KeyHistory to save a little CPU.
- Quicker form open and paste outside Citrix: trim the fixed waits. Citrix waits stay as they are so pastes aren't lost.
- Lighter forms: settings.ini "last used" values are read once per form instead of on each lookup, and the preview only redraws when the text actually changes.
- One look everywhere: Segoe UI in every window (forms are plain right now), even spacing, buttons lined up bottom-right, and a shaded preview box. The cheat sheet keeps a fixed-width font only where the shortcuts line up.
- Code tidy: merge repeated bits (the tooltip timers, the iTrak/Citrix focus-and-wait code) into shared helpers.

## Built in v3.0.2 (Oct 18)

- `;player` (Oct 18): Buy-in and Amount boxes read a number with a decimal point as thousands: 3.3 -> $3,300, 1.5 -> $1,500, 0.5 -> $500. Whole numbers stay as typed (500 -> $500). New `thousands` option on money boxes.
- `;player`: typing RN (refused name, not rated) in the Player # box gives "Player RN"; a number still gives "Player #12345". New `numberprefix=` and `upper` box options.

## Built in v3.0.1 (Oct 17)

- Login reminder: bottom-right corner instead of the middle, Esc closes it from any window (OK is the default button when it has focus).
- Live "How it will look" preview at the bottom of every form; with Add another, earlier entries show above.
- `;mfill` fills in 100,000 when an ATM is picked (new `if ATM=100000` option), still editable.
- Typing just a number in a list box picks the item ending in it (202 -> FB202, 206 -> BJ206).
- New `;open` Table opening: "FB202 Opened."
- New `;expired` Refused - expired ID: "Security Officer refused one patron entry due to expired ID."
- The OneDrive-not-running warning on load is gone. Instead, a `# Program version: 3.0.1` line in templates.txt says which version the team is on; an older PC gets a pop-up, "update needed" on the tray icon/menu, and OUT OF DATE in the version box and Security and status. The version box also shows a program check code (same code = same .ahk).
- Renamed to **Watchlog** with its own icon (Watchlog.ico: white log page with an eye on teal). Only the shown name changed: the file is still Log Templates.ahk, and saved passwords ("Log Templates: <user>"), %LOCALAPPDATA%\Log Templates and the registry key keep the old name so nothing is lost. New startup shortcuts are called Watchlog.lnk and use the icon; Make a copy to share includes the icon. (Updated Oct 18: Jakob asked for everything to be renamed.) The program file is now Watchlog.ahk; Log Templates.ahk is a small file that only starts Watchlog. On first run on each PC Watchlog closes the old Log Templates, moves %LOCALAPPDATA%\Log Templates to %LOCALAPPDATA%\Watchlog and HKCU\Software\Log Templates to Watchlog, and repoints the Startup shortcut. Saved passwords move to "Watchlog: <user>" the first time each is used. Overview and summary docs renamed (Watchlog - Overview / Summary, PDF and Word).

Done Oct 17 (templates.txt only, no version change): `;fill` takes several tables (Ctrl+Enter). New `;mfill` Machine fill (NRT1-4, ATM1-5 and amount, several per log).

Done Oct 16 (templates.txt only, no version change): `;evict` Reason list (showing signs of intoxication, being verbally abusive towards staff, being in violation of their trespass) and Length list (24 hour, indefinite). `;face` Result stays a plain box because Jakob says it's always Rejected.

## Still to check

Nothing. Jakob ran through the v3.0 features on his PC on Oct 16 (including Ctrl+Enter in `;bv`) and said the tests went well.

Added Oct 16 (templates.txt only): `;selfex` Self-exclusion and `;found` Abandoned credits - taken to Security.

## Not built (decided Oct 16)

- No-install HTML version for coworkers: Jakob chose to go for management/IT approval of the full tool instead.
- Compiled .exe: not built; AutoHotkey v2 gets installed (part of the IT review).

## Built in v3.0 (Oct 16): secure, trackable, easy to share

- Team templates: `[Templates] Shared=` path to the team's templates.txt on SharePoint (picked in Settings), with a last good copy on each PC, a wording version line and a check code. Changes reload every bay and are logged.
- my-templates.txt for each operator's own extras, marked (mine); they can't replace a team template. Ctrl+Alt+E opens it when a team file is set.
- First-run Welcome (Settings window) and tray > Settings: logins and passwords, team file, journal mode, how long journal files are kept (default 30 days), start with Windows. Change a login password moved here.
- Shift journal files older than the KeepDays setting are deleted automatically.
- Activity log on each PC, and tray > Security and status (live report with Copy report) and tray > Activity log.
- Tray > Make a copy to share, plus QUICK START.txt, a rewritten README and a generic settings.example.ini.
- Overview updated with a security section, then rewritten in a plainer first-person voice; one-page summary for the manager added.

## Built in v2.9 (Oct 16)

- Template finder: Ctrl+Alt+Space (or tray > Find a template) searches templates by name, trigger or any word in the wording, shows a preview and the trigger to type next time, and Enter inserts it.

## Built in v2.8.2 (Oct 16)

- Several machines in one `;bv` log: "Add another (Ctrl+Enter)" button, one machine per line, switched on by `{repeat}` in templates.txt.

## Built in v2.8.1 (Oct 16)

- Ctrl+Alt+J rewritten to find the journal by date and count more simply; it now says which case it hit when it can't show the summary.
- (templates.txt only, no version change) `;intox`: refused one patron entry due to showing signs of intox, with the signs observed in brackets.

## Built in v2.8 (Oct 15)

- Shift journal: every log saved with the time to Documents\Shift Journal, one file per shift. Ctrl+Alt+J shows counts with a Copy summary button. `[Journal] Save=full | counts | off`.

## Built in v2.7.2 (Oct 15)

- `caps` option: machine numbers come out in capitals (b1410 -> B1410) in `;jack`, `;bv`, `;aml`, `;countpull`, `;maint` and `;abandon` Found at / Patron found at.
- `;credits` renamed `;abandon`.
- Ctrl+Alt+L asks before opening the websites again when Chrome or Edge is already open (No is the default).
- One shared table list (`@tables` at the top of templates.txt) used by `;fill`, `;cards`, `;auto` and `;player`.
- `;medical`: "What the review showed" box instead of the placeholder wording.
- `;account`: Account # box (not from the clipboard); the # stays if it's left empty.
- `;insuf` now says "refused one patron entry due to insufficient ID".
- `;player`: $ in front of the buy-in.

## Built in v2.7.1 (Oct 15)

- `;audit` employee types: Jakob's full list of 27, Dealer first as the default. "sous chef and chef de partie" became two entries, and so did "General Maintenance and Facilities Manager" (Jakob gave the reading a thumbs-up).
- Form drop-downs show up to 12 rows at once.

## Built in v2.7 (Oct 15)

- Forms start on the first empty box or list (`;audit` starts on Employee type).
- Templates fire instantly; `;count` renamed `;countstep`; clashing triggers are refused with a message.
- App hotkeys: Ctrl+Alt+T Teams, U Outlook, Y Spotify, G Chrome.
- Ctrl+Alt+T find notes by tag removed.

## Queued (Jakob 2026-10-30, build only when he says "build it")
Six full-entry logs, none click End Time Now, Reference NA:
- +Interior Officer / +Interior Supervisor: Back of House - Non Sensitive | Call - Radio | NA | Security Officer (or Supervisor) performed interior door check
- +Exterior Officer / +Exterior Supervisor: Parking Lot | Call - Radio | NA | Security Officer (or Supervisor) performed exterior door check
- +Parking Officer / +Parking Supervisor: Parking Lot | Call - Radio | NA | Security Officer (or Supervisor) performed parking lot patrol
(templates.txt only, no version bump.)
