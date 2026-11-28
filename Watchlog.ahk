#Requires AutoHotkey v2.0
#SingleInstance Force
; Speed: AutoHotkey pauses 100 ms after every window switch by default,
; and keeps a running record of every line it runs. Neither is needed here.
SetWinDelay 10
SetControlDelay 0
ListLines False
KeyHistory 0

; =====================================================================
;  WATCHLOG   (version: see VERSION below; called Log Templates before v3.0.1)
;  Copyright (c) 2026 Jakob Blair Vanness. All rights reserved.
;  Used only with the copyright holder's permission. No copying,
;  sharing, changing or redistributing it, in whole or in part, without
;  written permission. Provided "as is", without warranty. The full
;  licence is in LICENCE.txt and in tray menu > About Watchlog.
;
;  This is the program. You shouldn't need to edit it.
;  The first time it runs on a PC that had Log Templates, it moves
;  everything over to the new name by itself (see MOVING FROM LOG
;  TEMPLATES below): saved passwords, the data folder, the Startup
;  shortcut. Nobody has to type their passwords again.
;    templates.txt     = wording of every template (or the team's shared
;                        copy on SharePoint, picked in tray > Settings)
;    my-templates.txt  = your own extra templates (optional)
;    settings.ini      = your personal settings (logins, apps). No
;                        passwords: those are in Windows Credential Manager.
;  They live in the same folder as this file.
;  After saving any of them, the script reloads by itself in a couple of
;  seconds (Ctrl+Alt+R still works too).
; =====================================================================

; The version shows on the tray icon (hover over it), at the top of the
; tray menu, in a note in the corner every time it loads, and on the cheat sheet.
VERSION := "3.40.4"
VERSION_DATE := "Nov 28, 2026"
; Colours of the dark look (see LOOK at the end of the file)
global LOOK_BG := "1B1F24", LOOK_FIELD := "2A3038", LOOK_FG := "E6EAEE", LOOK_MUTED := "9AA5B1", LOOK_ACCENT := "4C9AFF"
; Who owns Watchlog: shown in About Watchlog, the tutorial, the cheat sheet and Security and status
COPYRIGHT := "Copyright (c) 2026 Jakob Blair Vanness. All rights reserved."
; The exe installs itself here (no administrator rights needed)
CAPS_MENU := "Caps Lock guard (red tag, no accidental Caps Lock)"
CLOCK_MENU := "Clock at the bottom left of the taskbar"
PREVIEW_MENU := "Hide taskbar window previews"
HOME_MENU := "Watchlog home  (Ctrl+Alt+M)"
INSTALL_DIR := EnvGet("LOCALAPPDATA") "\Programs\Watchlog"
INSTALL_EXE := INSTALL_DIR "\Watchlog.exe"
UNINSTALL_KEY := "HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\Watchlog"
; Where settings.ini, templates.txt and my-templates.txt live. Run as a
; script it's the script's own folder, as always. The exe keeps them in
; Documents\Watchlog (which OneDrive syncs between bays), unless the exe
; sits next to a settings.ini (a portable copy).
HomeDir := A_ScriptDir
if A_IsCompiled && !FileExist(A_ScriptDir "\settings.ini")
    HomeDir := A_MyDocuments "\Watchlog"
TemplatesFile := HomeDir "\templates.txt"
IconFile := A_IsCompiled ? "" : A_ScriptDir "\Watchlog.ico"   ; the exe carries its own icon
MyTemplatesFile := HomeDir "\my-templates.txt"
AutoFile := HomeDir "\autocorrect.txt"
SettingsFile := HomeDir "\settings.ini"
NotesFile := A_MyDocuments "\Quick Notes.md"
; Kept on this PC only (not synced): the activity log and the last good
; copy of the team templates
DataDir := EnvGet("LOCALAPPDATA") "\Watchlog"
RegKey := "HKCU\Software\Watchlog"
ActivityFile := DataDir "\activity.log"
TeamCopyFile := DataDir "\team templates (last good copy).txt"
LastUsedFile := DataDir "\last used.ini"   ; boxes that remember (bay), this PC only
PickerFile := DataDir "\picker.ini"         ; the finder's recent list and how often (names only), this PC only
SavedFile := DataDir "\time saved.ini"      ; the time saved tracker (numbers only)
AlertFile := DataDir "\alertgrid.ini"      ; where the Alert Grid clicks go (numbers only), this PC only
ITrakFile := DataDir "\itrak.ini"           ; where the iTrak new-daily-log click goes (numbers only), this PC only
; the keys kept in alertgrid.ini (all numbers, plus Basis=client from v3.18.0)
ALERT_KEYS := ["RowX", "RowY", "MenuDX", "MenuDY", "SubmitX", "SubmitY", "OkX", "OkY"
    , "ClearX", "ClearY", "NoMoreX", "NoMoreY", "NoMoreBox", "GridW", "GridH", "MenuLine", "Basis"]
CallPadFile := DataDir "\call pad.txt"            ; the call pad text, this PC only, wiped at end of shift
CallHistFile := DataDir "\call pad history.txt"   ; earlier calls this shift, this PC only
LayoutFile := DataDir "\layout.ini"        ; where the windows were (numbers only), this PC only
SdsWatch := {until: 0, spot: "", placed: Map(), why: ""}   ; v3.35.3: SDS kept in its spot after Ctrl+Alt+L
CapsGuard := IniRead(LastUsedFile, "Caps", "Guard", "1") != "0"   ; Caps Lock guard on/off, this PC
CapsWasOn := false
ClockOn := IniRead(LastUsedFile, "Clock", "Show", ModuleDefault("Clock") ? "1" : "0") != "0"     ; taskbar clock on/off, this PC (v3.32.0)
ClockGui := "", ClockTime := "", ClockDate := "", ClockLast := "", ClockGeo := "", ClockDark := -1, ClockHidden := false
PreviewHideOn := IniRead(LastUsedFile, "Taskbar", "HidePreviews", ModuleDefault("Previews") ? "1" : "0") != "0"   ; hide taskbar previews, this PC (v3.32.0)
PreviewHook := 0, PreviewCB := 0, PreviewSeen := Map()
PinsFile := HomeDir "\picker pins.txt"     ; pinned templates in the finder (v3.36.0), beside templates.txt
IncidentFile := HomeDir "\incidents.txt"   ; incident reports (v3.33.0), kept beside templates.txt
EntryRefs := Map()       ; daily log window -> the Reference Watchlog typed in it (Custom 3 of an incident)
AutoEverywhereOn := IniRead(LastUsedFile, "Autocorrect", "Everywhere", ModuleDefault("AutoEverywhere") ? "1" : "0") != "0"   ; autocorrect in every program, this PC (v3.33.0)
AutoHot := Map(), AutoHotStamp := "-"
AutoHot.CaseSense := false   ; hotstrings fire whatever case you type, so the count looks words up the same way
AutoCountIH := "", AutoCountBuf := "", AutoCountWin := 0   ; autocorrect words counted in Time saved (v3.36.1)
CapsGui := ""
CopyMemory := Map()   ; facial rec copies, in memory only (see NoteCopy)
Cfg := Map()
TemplateList := []
Entries := []        ; full-entry daily logs: {name, loc, topic, ref, syn, end, src}
LogClock := ""       ; when the log being made was started (v3.38.0), for Shift count's seconds
; Shortcut keys that can be changed in Customize Watchlog > Shortcut keys
; (see RegisterHotkeys): id, standard key, what it does
HotkeyDefs := [{id: "find", key: "^!Space", label: "find a template", fn: (*) => ShowPicker()}
    , {id: "callpad", key: "^!n", label: "call pad  (also Numpad +)", fn: (*) => ShowCallPad()}
    , {id: "quicknote", key: "^!q", label: "add a quick note", fn: (*) => QuickNote()}
    , {id: "notes", key: "^!o", label: "open notes", fn: (*) => ShowNotes()}
    , {id: "journal", key: "^!j", label: "shift journal", fn: (*) => ShowJournal()}
    , {id: "start", key: "^!l", label: "start of shift", fn: (*) => StartOfShift()}
    , {id: "end", key: "$^!+l", label: "end of shift", fn: (*) => EndOfShift()}
    , {id: "home", key: "^!m", label: "Watchlog home", fn: (*) => ShowHome()}
    , {id: "editor", key: "$^!e", label: "template editor", fn: (*) => ShowEditor()}
    , {id: "wininfo", key: "^!i", label: "window info", fn: (*) => WindowInfo()}
    , {id: "savelayout", key: "^!+s", label: "save window layout", fn: (*) => SaveLayout()}
    , {id: "restorelayout", key: "^!w", label: "put windows back", fn: (*) => RestoreLayout()}
    , {id: "sdslogout", key: "^!k", label: "log out of SDS", fn: (*) => SDSLogout()}
    , {id: "alertclear", key: "^!a", label: "clear all Alert Grid alerts", fn: (*) => ClearAlerts()}
    , {id: "alertteach", key: "^!+a", label: "teach Alert Grid the clicks", fn: (*) => TeachAlerts()}
    , {id: "itraknew", key: "^!d", label: "new daily log in iTrak", fn: (*) => ITrakNewLog()}
    , {id: "itrakteach", key: "^!+i", label: "teach iTrak the click", fn: (*) => TeachITrak()}
    , {id: "entrypick", key: "^!f", label: "full-entry log (Break, Table Drop...)", fn: (*) => ShowEntryPick()}
    , {id: "entryteach", key: "^!+f", label: "teach the daily log fields", fn: (*) => TeachEntryFields()}
    , {id: "repeatlog", key: "$^!+r", label: "repeat the last full-entry log", fn: (*) => RepeatLastLog()}
    , {id: "incident", key: "^!+n", label: "incident report from the open daily log", fn: (*) => ShowIncidentPick()}
    , {id: "endnow", key: "^!+e", label: "End Time Now in the open daily log", fn: (*) => EntryEndNow()}
    , {id: "count", key: "^!t", label: "count sheet: stamp the next line", fn: (*) => ScKey()}
    , {id: "countsheet", key: "^!+t", label: "count sheet: show it", fn: (*) => ShowCountSheet()}
    , {id: "dashboard", key: "^!+d", label: "shift dashboard", fn: (*) => ShowDashboard()}
    , {id: "cheat", key: "^!h", label: "this sheet", fn: (*) => ShowCheatSheet()}]

Lists := Map()          ; @lists from templates.txt, e.g. @tables
Lists.CaseSense := false
AppList := []
LoginList := []
PickMode := false        ; true while Pick window waits for a click
PickHwnd := 0
TeachBusy := false       ; true while the Alert Grid teach step runs
NotesWin := ""           ; the quick notes window while it's open
PadShort := ""           ; a shorthand line being run from the call pad (v3.26.0)
LastRun := ""            ; the last full-entry log that was filled in: {e, syn} (v3.28.0)
Cancelled := ""          ; the last form closed with Esc: its title, boxes and time (v3.27.0)
InErr := false
LeftOnClip := ""         ; the last log Watchlog left on the clipboard (not your own copy)
CallPadWin := ""         ; the call pad window (hidden, not closed, when you press Esc)
CallPadTarget := 0       ; the window you were in when the pad opened
CallPadLoaded := false
PadText := ""            ; what is on the call pad now (this PC only)
PadStart := ""           ; HH:mm the current call began
PadStamp := 0            ; when the pad text last changed
DashWin := ""             ; the open Shift dashboard window
PadKeys := 0             ; keys typed on the pad for this call (for the time saved tally)
NewLogClicks := 1        ; clicks the last iTrak new daily log took (for the time saved tally, v3.35.5)
PadHistory := []         ; earlier calls this shift, newest first
AutoMap := Map()         ; casino autocorrect: what you type -> what it becomes
AutoMap.CaseSense := false
AutoStamp := "-"         ; modified time of autocorrect.txt when it was last read
CurForm := ""
JustFired := 0
ReminderGui := ""
SdsTries := 0
WatchTimes := Map()
JournalNotified := false
Picker := ""            ; the template finder (Ctrl+Alt+Space) while it's open
SettingsWin := ""       ; the Settings window while it's open
FirstRun := false       ; true when this PC had no settings.ini yet
ReloadAt := 0           ; when an automatic reload was asked for
UpdateOffered := ""     ; the update already offered this run (Later = don't ask again)
Tpl := {src: "", file: "", count: 0, version: "", code: "", note: "", mine: 0, program: ""}   ; where the templates came from

TutorialWin := ""       ; the tutorial window while it's open
HomeWin := ""           ; the home window while it's open
EditorWin := ""         ; the template editor while it's open
WinMenu := ""           ; the tray's Windows sub-menu (has the Caps Lock guard tick)
if A_IsCompiled {
    ; "Watchlog.exe /selftest" only proves the exe starts (used before an update is swapped in)
    if A_Args.Length && A_Args[1] = "/selftest"
        ExitApp 0
    try DirCreate DataDir
    if A_Args.Length && A_Args[1] = "/uninstall" {
        Uninstall()
        ExitApp
    }
    if CheckInstall()
        ExitApp
    ; only one Watchlog at a time, even if an older copy or the script runs from elsewhere
    CloseOtherCopies()
    InstallBuiltIns()
    ; v3.35.4: no "Do you want to run this file?" at the next sign-in
    StartupFixLog := []
    if ClearDownloadMark(A_ScriptFullPath)
        StartupFixLog.Push("Removed the downloaded-file mark from " A_ScriptFullPath)
    try FixStartupShortcut(true)
}

MoveFromOldName()
OnClipboardChange(NoteCopy)

; Signs this PC has run Watchlog before (used if settings.ini goes missing)
RanBefore := FileExist(ActivityFile) != ""
Loop Reg RegKey
    RanBefore := true

TrimActivity()
TrimDayItems()
BackfillClicks()
Activity("Started v" VERSION " on " A_ComputerName " (Windows user " A_UserName ") from " A_ScriptDir)
OnExit(LogExit)
OnError(LogError)
LoadSettings()
RefreshModuleSwitches()
LoadTemplates()
LoadApps()
RegisterHotkeys()
CheckScale()
; v3.35.4: right after sign-in OneDrive is still starting, so the backup and
; the team-folder update check wait 30 s (hotkeys work straight away)
if StartedAtSignIn()
    SetTimer DailyBackup, -30000
else
    DailyBackup()
RegisterStamps()
ResumeSdsResign()
BreakResume()
ClockStart()
PreviewStart()
AutoEverywhereSync()
SetTimer AutoEverywhereSync, 5000
StartWatching()
CleanJournal()
SetTimer CleanJournal, 6 * 3600000

; The Watchlog icon (Watchlog.ico next to this file; the green H without it)
if FileExist(IconFile)
    try TraySetIcon IconFile

; Click the tray icon for the home window, right-click it for the menu
; (see TRAY MENU below)
SetIconTip()
BuildTrayMenu()

; The red Caps Lock tag (see CAPS LOCK below)
BuildCapsTag()
if CapsGuard                      ; v3.37.1: the check only runs while the guard is on
    SetTimer CheckCaps, 150

; A newer Watchlog in the team folder: offer it before anything else
; (30 s after a sign-in, see DailyBackup above)
if StartedAtSignIn()
    SetTimer CheckForUpdate, -30000
else
    CheckForUpdate()
if IsSet(StartupFixLog)
    for m in StartupFixLog
        Activity(m)
AnnounceVersion()
; First time on this PC: the setup window (it's the Settings window)
if FirstRun {
    ShowTutorial(true)
    SetTimer(TeamFolderOffer, -4000)
}


; =====================================================================
;  VERSION
;  Each load shows "Watchlog v3.0.1 running" in the bottom-right
;  corner for a few seconds. The templates file can say which version
;  everyone should be on ("# Program version: 3.0.1"). If this PC is on
;  an older one, it says so when it loads, on the tray icon and in the
;  version box. The program check code tells two PCs apart exactly: the
;  same code means exactly the same Watchlog.ahk.
; =====================================================================
OneDriveMissing() {
    return InStr(HomeDir, "OneDrive") && !ProcessExist("OneDrive.exe")
}

; True when the templates file names a newer program version than this one
OutOfDate() {
    return Tpl.program != "" && VerCompare(VERSION, Tpl.program) < 0
}

; One line on whether this PC has the version the team is on
VersionStatus() {
    if Tpl.program = ""
        return "The templates file doesn't say which version the team is on (no `"# Program version:`" line)."
    if OutOfDate()
        return "OUT OF DATE: the team is on v" Tpl.program ". This PC needs the new Watchlog.ahk."
    return "Up to date: the team is on v" Tpl.program "."
}

ProgramCode() {
    static code := ""
    if code = ""
        try code := A_IsCompiled ? CheckCode(VERSION "|" FileGetSize(A_ScriptFullPath)) : CheckCode(FileRead(A_ScriptFullPath, "UTF-8"))
    return code
}

AnnounceVersion() {
    CoordMode "ToolTip", "Screen"
    ToolTip "Watchlog v" VERSION " running" (OutOfDate() ? "  (update needed)" : Tpl.program != "" ? "  (up to date)" : ""), A_ScreenWidth - 290, A_ScreenHeight - 90, 2
    SetTimer () => ToolTip(, , , 2), -4000
    ; (when the update is waiting in the team folder, it has just been offered)
    if OutOfDate() && !UpdateWaiting() {
        Activity("Out of date: running v" VERSION ", the templates say v" Tpl.program)
        MsgBox "This PC is running Watchlog v" VERSION ", but the team is on v" Tpl.program ".`n`n"
            . "Get the new " (A_IsCompiled ? "Watchlog.exe" : "Watchlog.ahk") " from whoever looks after the tool, put it in place of this one:`n" A_ScriptFullPath (A_IsCompiled ? "" : "`n`nthen press Ctrl+Alt+R."), "Watchlog - update needed", "Icon!"
    }
}

; Tray menu > the version line at the top
ShowVersion() {
    MsgBox "Watchlog v" VERSION "  (" VERSION_DATE ")`n" COPYRIGHT "`n`n" VersionStatus()
        . "`n`nProgram check code: " ProgramCode() "`n(The same code on two PCs means exactly the same program.)"
        . "`n`nRunning from:`n" A_ScriptFullPath
        . "`n`nTemplates: " TemplateSummary()
        . "`n`nTray menu > Security and status shows what's kept where.", "Watchlog version"
}


; =====================================================================
;  MOVING FROM LOG TEMPLATES
;  Watchlog was called Log Templates before v3.0.1. On a PC that ran the
;  old one, this moves things over the first time Watchlog starts:
;    - closes Log Templates if it's still running (both at once would
;      type every log twice)
;    - %LOCALAPPDATA%\Log Templates (activity log, team copy, backups)
;      becomes %LOCALAPPDATA%\Watchlog
;    - HKCU\Software\Log Templates (last login times) moves to Watchlog
;    - a Startup shortcut to Log Templates.ahk becomes one to Watchlog
;  Saved passwords move one by one the first time each is used (see
;  CredLoad), so they're never lost even if something here fails.
;  A small Log Templates.ahk is left in the folder that only starts
;  Watchlog, so an old shortcut on another bay still works.
; =====================================================================
MoveFromOldName() {
    oldData := EnvGet("LOCALAPPDATA") "\Log Templates"
    oldKey := "HKCU\Software\Log Templates"
    moved := []
    ; The old program, if it's still running on this PC
    prev := A_DetectHiddenWindows
    DetectHiddenWindows true
    for id in WinGetList("\Log Templates.ahk ahk_class AutoHotkey") {
        try {
            pid := WinGetPID(id)
            WinClose id
            if !ProcessWaitClose(pid, 5)
                ProcessClose pid
            moved.Push("closed the old Log Templates that was still running")
        }
    }
    DetectHiddenWindows prev
    if DirExist(oldData) && !DirExist(DataDir) {
        try {
            DirMove oldData, DataDir
            moved.Push("moved " oldData " to " DataDir)
        }
    }
    hadOldKey := false
    Loop Reg oldKey
        hadOldKey := true
    if hadOldKey {
        try {
            Loop Reg oldKey
                RegWrite RegRead(), A_LoopRegType, RegKey, A_LoopRegName
            RegDeleteKey oldKey
            moved.Push("moved " oldKey " to " RegKey)
        }
    }
    Loop Files A_Startup "\*.lnk" {
        try {
            FileGetShortcut A_LoopFileFullPath, &target
            if SubStr(target, -18) = "\Log Templates.ahk" {
                FileDelete A_LoopFileFullPath
                if !FileExist(A_Startup "\Watchlog.lnk")
                    FileCreateShortcut StartupTarget(), A_Startup "\Watchlog.lnk", A_ScriptDir, "/startup", "Watchlog", FileExist(IconFile) ? IconFile : ""
                moved.Push("Startup shortcut now starts Watchlog")
            }
        }
    }
    for m in moved
        Activity("Moving from Log Templates: " m)
}


; =====================================================================
;  ACTIVITY LOG  -  %LOCALAPPDATA%\Watchlog\activity.log
;  A plain record of what the tool did on this PC and when: starting,
;  where the templates came from, settings and passwords changed, and
;  each time it typed a login (the username and the program, never the
;  password). It never holds a password or the text of a log.
;  Tray menu > Activity log opens it. It trims itself past 200 KB.
; =====================================================================
Activity(what) {
    try {
        if !DirExist(DataDir)
            DirCreate DataDir
        FileAppend FormatTime(, "yyyy-MM-dd HH:mm:ss") "  " what "`n", ActivityFile, "UTF-8"
    }
}

TrimActivity() {
    try {
        if FileGetSize(ActivityFile) < 200000
            return
        text := FileRead(ActivityFile, "UTF-8")
        cut := InStr(text, "`n", , StrLen(text) // 2)
        f := FileOpen(ActivityFile, "w", "UTF-8")
        f.Write(SubStr(text, cut + 1))
        f.Close()
    }
}

OpenActivity() {
    if !FileExist(ActivityFile)
        Activity("Activity log opened")
    Run 'notepad.exe "' ActivityFile '"'
}

LogExit(reason, code) {
    if reason != "Reload"
        Activity("Closed (" reason ")")
}

; Errors still show their usual message; the log gets the line number and
; message only (never the values involved, which could be anything)
LogError(e, mode) {
    global InErr
    Activity("Error on line " e.Line ": " e.Message)
    if InErr
        return 0
    ; A short plain box instead of AutoHotkey's error window; Watchlog keeps
    ; running (v3.27.0). The line number is what to report.
    InErr := true
    try MsgBox("That didn't finish, but Watchlog is still running.`n`nIf it keeps happening, tell whoever looks after the tool:`nline " e.Line ": " e.Message, "Watchlog", "Icon! T20")
    InErr := false
    return 1
}

; v3.37.1: a save that fails used to vanish inside a one-line try. These
; write the same way and put one line in the activity log when they can't.
TryIniWrite(val, file, sec, key) {
    try {
        IniWrite val, file, sec, key
    } catch as e {
        Activity("Couldn't save " sec " " key " to " file ": " e.Message)
    }
}

TryAppend(text, file, enc := "UTF-8") {
    try {
        FileAppend text, file, enc
    } catch as e {
        Activity("Couldn't write to " file ": " e.Message)
    }
}


; =====================================================================
;  SETTINGS
; =====================================================================
; v3.37.1: every site-type setting below is read with CfgRead (own
; settings.ini > team-settings.ini > built in), so a supervisor can set it
; once for the team. Only the logins, the team folder pointer ([Templates]
; Shared), the update folder and the hotkeys stay personal-only.
LoadSettings() {
    if !FileExist(SettingsFile)
        FirstRunSetup()
    Cfg["LoginTrigger"] := Trim(IniRead(SettingsFile, "User", "LoginTrigger", ""))
    Cfg["LoginUser"] := Trim(IniRead(SettingsFile, "User", "LoginUser", ""))
    Cfg["LoginPassword"] := IniRead(SettingsFile, "User", "LoginPassword", "")
    Cfg["LaunchWork"] := Trim(CfgRead("Paths", "LaunchWork", A_MyDocuments "\LaunchWork.bat"))
    ; A LaunchWork.bat that came in the program folder (a shared copy) works too
    if !FileExist(Cfg["LaunchWork"]) && FileExist(HomeDir "\LaunchWork.bat")
        Cfg["LaunchWork"] := HomeDir "\LaunchWork.bat"
    Cfg["CitrixTab"] := Trim(CfgRead("Paths", "CitrixTab", "Citrix|apps.gcgaming.com"))
    ; which browser Ctrl+Alt+L opens and looks in (v3.37.0): edge (default) or chrome
    bro := StrLower(Trim(CfgRead("Paths", "Browser", "edge")))
    Cfg["BrowserExe"] := RegExMatch(bro, "^(chrome|google chrome)$") ? "chrome.exe" : "msedge.exe"
    Cfg["BrowserName"] := Cfg["BrowserExe"] = "chrome.exe" ? "Chrome" : "Edge"
    Cfg["LaunchWait"] := Trim(CfgRead("Paths", "LaunchWait", "20"))
    Cfg["FaceUrl"] := Trim(CfgRead("Paths", "FaceUrl", "https://itrakappprod.olgnetwork.ca/iTrak/login.aspx"))
    Cfg["CitrixUrl"] := Trim(CfgRead("Paths", "CitrixUrl", "https://apps.gcgaming.com/Citrix/GCGCWeb/"))
    ; The team's shared templates file (blank = templates.txt in this folder)
    Cfg["SharedTemplates"] := Trim(IniRead(SettingsFile, "Templates", "Shared", ""), " `t`"")
    ; Shift journal: full = time, name and text of every log; counts = time
    ; and name only; off = nothing saved. KeepDays: older shift files are
    ; deleted (0 = keep them all).
    Cfg["JournalSave"] := StrLower(Trim(CfgRead("Journal", "Save", "full")))
    if !RegExMatch(Cfg["JournalSave"], "^(full|counts|off)$")
        Cfg["JournalSave"] := "full"
    keep := Trim(CfgRead("Journal", "KeepDays", "30"))
    Cfg["KeepDays"] := IsInteger(keep) && keep >= 0 ? Integer(keep) : 30
    ; Ctrl+Alt+L puts the saved window layout back at the end (only if one was saved)
    ; the character(s) typed in front of code words instead of ; (v3.25.0):
    ; 1 to 3 symbols, no letters, digits, spaces or : or `
    pfx := Trim(CfgRead("Triggers", "Prefix", ";"))
    Cfg["Prefix"] := pfx != "" && StrLen(pfx) <= 3 && !RegExMatch(pfx, "[\s:a-zA-Z0-9]") && !InStr(pfx, "``") ? pfx : ";"
    Cfg["LayoutAfterStart"] := !RegExMatch(StrLower(Trim(CfgRead("Layout", "AfterStart", ModuleDefault("LayoutAfterStart") ? "yes" : "no"))), "^(no|off|0|false)$")
    ; v3.35.3: after Ctrl+Alt+L (and the hourly SDS sign-in), SDS is kept in
    ; its own spot for this many seconds, so it can't open over the Alert Grid
    ; (0 = off). SdsSpot = x,y,w,h to use instead of the saved layout's SDS spot.
    sw := Trim(CfgRead("Layout", "SdsWatchSeconds", "120"))
    Cfg["SdsWatchSecs"] := IsInteger(sw) && sw >= 0 ? Min(Integer(sw), 900) : 120
    Cfg["SdsSpot"] := Trim(CfgRead("Layout", "SdsSpot", ""))
    ; Ctrl+Alt+L signs into the Bally programs it just opened (after asking)
    Cfg["SignInAfterStart"] := !RegExMatch(StrLower(Trim(CfgRead("StartOfShift", "SignIn", "yes"))), "^(no|off|0|false)$")
    ; The plain Caps Lock key (which does nothing with the guard on) clears the Alert Grid alerts
    Cfg["CapsClearsAlerts"] := !RegExMatch(StrLower(Trim(CfgRead("AlertGrid", "CapsLockClears", ModuleDefault("CapsLockClears") ? "yes" : "no"))), "^(no|off|0|false)$")
    ; Dark look for every Watchlog window (off unless turned on in the tray menu or Customize)
    Cfg["Dark"] := !RegExMatch(StrLower(Trim(CfgRead("Look", "Dark", "no"))), "^(no|off|0|false)$")
    ; Minutes after an SDS login to sign back into SDS by itself (0 = off)
    sr := Trim(CfgRead("SDS", "ResignMinutes", "62"))
    Cfg["SdsResign"] := IsInteger(sr) && sr >= 0 && sr <= 600 ? Integer(sr) : 62
    ; Call pad: Numpad + opens it (Ctrl+Alt+N always does). Key=off frees the + key.
    Cfg["PadKey"] := !RegExMatch(StrLower(Trim(CfgRead("CallPad", "Key", ModuleDefault("NumpadCall") ? "NumpadAdd" : "off"))), "^(off|no|0|false|none)$")
    Cfg["PadNumpadEnter"] := RegExMatch(StrLower(Trim(CfgRead("CallPad", "NumpadEnterMakesLog", "no"))), "^(yes|on|1|true)$") > 0
    ; Casino autocorrect in the call pad and the log forms
    Cfg["QuickInsert"] := RegExMatch(StrLower(Trim(CfgRead("Forms", "QuickInsert", "no"))), "^(yes|on|1|true)$") > 0
    Cfg["Autocorrect"] := !RegExMatch(StrLower(Trim(CfgRead("CallPad", "Autocorrect", "yes"))), "^(no|off|0|false)$")
    ; Beep with the login reminder pop-up (off unless asked for in Settings)
    Cfg["ReminderBeep"] := RegExMatch(StrLower(Trim(CfgRead("Reminder", "Beep", "no"))), "^(yes|on|1|true)$") ? true : false
    ; A folder of your own to take updates from, instead of the team folder
    Cfg["UpdateFolder"] := Trim(IniRead(SettingsFile, "Updates", "Folder", ""), " `t`"")
    Cfg["CloseApps"] := Trim(CfgRead("EndOfShift", "Close", NewOperator()
        ? "outlook.exe, olk.exe, ms-teams.exe, Teams.exe, javaw.exe, CMPDesktop.exe, wfica32.exe, " Cfg["BrowserExe"] ", explorer.exe"
        : "outlook.exe, olk.exe, ms-teams.exe, Teams.exe, javaw.exe, CMPDesktop.exe, wfica32.exe, Spotify.exe, msedge.exe, explorer.exe"))

    ; Programs Ctrl+Alt+L opens before LaunchWork.bat: [StartOfShift] Run1 ... Run9
    ; A * in a path means "any version" (the newest one found is used).
    ; WindowN (optional) = how to spot it already open, so it isn't opened twice.
    Cfg["StartApps"] := []
    hasSection := false
    ; (a [StartOfShift] with only SignIn= in it, from Settings, still means the usual three)
    ; v3.37.0: your own list first, else the team's (team-settings.ini), else the usual three
    startFile := SettingsFile
    try hasSection := RegExMatch(IniRead(SettingsFile, "StartOfShift"), "im)^\s*Run\d\s*=") > 0
    if !hasSection && TeamSettingsFile() != "" && FileExist(TeamSettingsFile()) {
        try hasSection := RegExMatch(IniRead(TeamSettingsFile(), "StartOfShift"), "im)^\s*Run\d\s*=") > 0
        if hasSection
            startFile := TeamSettingsFile()
    }
    if hasSection {
        Loop 9 {
            p := Trim(IniRead(startFile, "StartOfShift", "Run" A_Index, ""))
            w := Trim(IniRead(startFile, "StartOfShift", "Window" A_Index, ""))
            if p != ""
                Cfg["StartApps"].Push({path: p, win: w != "" ? w : DefaultStartWindow(p)})
        }
    } else {
        for p in ["C:\BallyTechnologies\AlertGridUI*\AlertGridUI\AlertGridUI.bat"
                , "C:\BallyTechnologies\SDSUI*\SDSUI\SDSUI.bat"
                , "C:\BallyTechnologies\CMPDesktop*\CMPDesktop\CMPDesktop.exe"]
            Cfg["StartApps"].Push({path: p, win: DefaultStartWindow(p)})
    }

    ; Logins: [Login1] ... [Login9], plus the older single login under [User].
    ; Any password still in settings.ini gets moved into Windows Credential
    ; Manager on this PC, then removed from the file.
    moved := 0, warnings := "", failed := ""
    if Cfg["LoginUser"] != "" && Cfg["LoginTrigger"] != "" {
        pw := MovePassword("User", "LoginPassword", Cfg["LoginUser"], Cfg["LoginPassword"], &moved, &failed)
        warnings .= AddLogin(Cfg["LoginTrigger"], Cfg["LoginUser"], pw, "")
    }
    Loop 9 {
        sec := "Login" A_Index
        trig := Trim(IniRead(SettingsFile, sec, "Trigger", ""))
        user := Trim(IniRead(SettingsFile, sec, "User", ""))
        pw := IniRead(SettingsFile, sec, "Password", "")
        win := Trim(IniRead(SettingsFile, sec, "Window", ""))
        remind := Trim(IniRead(SettingsFile, sec, "Remind", ""))
        remind := IsInteger(remind) ? Integer(remind) : 0
        if trig != "" && user != "" {
            pw := MovePassword(sec, "Password", user, pw, &moved, &failed)
            warnings .= AddLogin(trig, user, pw, win, remind)
        }
    }
    if moved
        MsgBox moved " login password(s) were moved out of settings.ini and into Windows Credential Manager on this PC.`n`n"
            . "settings.ini no longer holds them. On your other bay PCs, each login asks for its password once the first time you use it.", "Watchlog"
    if failed != ""
        MsgBox "These passwords couldn't be moved out of settings.ini, so they're still in it (logins keep working):`n`n" failed
            . "`nTake a screenshot of this and send it to Claude.", "Watchlog", "Icon!"
    if warnings != ""
        MsgBox "Login warning:`n`n" warnings "`nAdd a `; in front of the trigger, or add a Window= line so it only works in one program.", "Watchlog", "Icon!"
}

; Saves a password from settings.ini into Credential Manager and deletes it
; from the file. Returns "" when it moved, or the password if it couldn't
; (and adds the reason to failed).
MovePassword(sec, key, user, pw, &moved, &failed) {
    if pw = "" || pw = "********"
        return ""
    if !CredSave(user, pw) {
        failed .= "   " user ":  Windows wouldn't save it (error " A_LastError ")`n"
        return pw
    }
    if CredLoad(user) !== pw {
        failed .= "   " user ":  saved, but reading it back didn't match (error " A_LastError ")`n"
        return pw
    }
    try {
        IniDelete SettingsFile, sec, key
    } catch as e {
        failed .= "   " user ":  saved in Credential Manager, but couldn't delete it from settings.ini (" e.Message ")`n"
        return ""
    }
    if IniRead(SettingsFile, sec, key, "") != "" {
        failed .= "   " user ":  saved in Credential Manager, but it's still in settings.ini after deleting`n"
        return ""
    }
    moved += 1
    Activity("Password for " user " moved out of settings.ini into Credential Manager")
    return ""
}

; win = optional window (e.g. iTrak) the login is limited to.
; remind = optional minutes after using it to pop up "time to log in again".
; Returns a warning if the trigger could fire while typing normally.
AddLogin(trig, user, fallbackPw, win, remind := 0) {
    rec := {trig: trig, user: user, win: win, remind: remind, pw: fallbackPw}
    rec.timer := ShowLoginReminder.Bind(rec)
    HotIf(win != "" ? MakeWindowCheck(win) : NotInSettings)
    Hotstring(":*C:" TrigKey(trig), (*) => DoLogin(trig, user, fallbackPw, rec))
    HotIf
    LoginList.Push(rec)
    if remind && !(Cfg["SdsResign"] && (InStr(win, "SDS") || IsSdsLogin(rec)))
        ResumeReminder(rec)
    if win = "" && SubStr(trig, 1, 1) != ";"
        return "   " trig " has no `; in front, so it can fire in a chat or email and send your password.`n"
    return ""
}

MakeWindowCheck(win) {
    return (*) => LoginWindowActive(win)
}

; win can name several windows, separated by | (the login works in any of them)
LoginWindowActive(win) {
    SetTitleMatchMode 2
    if SettingsActive()
        return false
    for part in StrSplit(win, "|") {
        part := Trim(part)
        if part != "" && WinActive(part)
            return true
    }
    return false
}

; ---- "Pick window": click a program and its name is filled in for you ----
#HotIf PickMode
LButton:: {
    global PickMode, PickHwnd
    MouseGetPos(, , &h)
    PickHwnd := h
    PickMode := false
}
Esc:: {
    global PickMode
    PickMode := false
}
#HotIf

; Waits for one click on any window (the click is swallowed, so it presses
; nothing there) and returns text for the Window box, or "" if cancelled.
PickWindow() {
    global PickMode, PickHwnd
    PickHwnd := 0
    PickMode := true
    ToolTip "Click the program this login should work in.`nEsc cancels.", , , 7
    stop := A_TickCount + 30000
    while PickMode && A_TickCount < stop
        Sleep 50
    PickMode := false
    ToolTip , , , 7
    hwnd := PickHwnd
    if !hwnd
        return ""
    try {
        pid := WinGetPID("ahk_id " hwnd)
        exe := WinGetProcessName("ahk_id " hwnd)
        title := WinGetTitle("ahk_id " hwnd)
    } catch {
        MsgBox "Couldn't read that window. Try again, or type it in.", "Watchlog", "Icon!"
        return ""
    }
    if pid = DllCall("GetCurrentProcessId") {
        MsgBox "That was Watchlog itself. Press Pick window again and click the other program.", "Watchlog"
        return ""
    }
    ; Browsers, Java programs and Citrix host many different things, so they
    ; get the title as well (Citrix sessions are all wfica32.exe)
    if RegExMatch(exe, "i)^(wfica32)\.exe$")
        guess := "ahk_exe " exe
    else if RegExMatch(exe, "i)^(chrome|msedge|firefox|javaw|java)\.exe$") && title != ""
        guess := title " ahk_exe " exe
    else
        guess := "ahk_exe " exe
    ib := InputBox("This is what I found:`n`n   Program: " exe "`n   Title: " title "`n`nThe login will only type in a window matching the text below. For a web page or Java program, cut the title down to the part that never changes (like iTrak).", "Watchlog - Pick window", "w480 h260", guess)
    return ib.Result = "OK" ? Trim(ib.Value) : ""
}

; Shortcuts don't fire in the Settings window or the template editor, so
; typing ;me into a Shortcut box doesn't type a password there
SettingsActive() => (IsObject(SettingsWin) || IsObject(EditorWin)) && WinActive("ahk_pid " DllCall("GetCurrentProcessId"))
NotInSettings(*) => !SettingsActive()

; What you type for a code word: the files keep the ; in front (so they work
; the same on every PC), and the PC's own prefix is typed instead (v3.25.0)
TrigKey(t) {
    pfx := Cfg.Has("Prefix") ? Cfg["Prefix"] : ";"
    return pfx != ";" && SubStr(t, 1, 1) = ";" ? pfx SubStr(t, 2) : t
}

; Types the username, Tab, the password, Enter.
; The password comes from Windows Credential Manager on this PC. If there
; isn't one saved yet, it asks once and saves it.
DoLogin(trig, user, fallbackPw, rec) {
    ; Never type a password into the template finder's search box or Settings
    if PickerActive() || SettingsActive()
        return
    pw := CredLoad(user)
    if pw = ""
        pw := fallbackPw
    if pw = "" {
        target := WinExist("A")
        ib := InputBox("There's no password saved on this PC for " user ".`n`nType it once. It's kept in Windows Credential Manager on this PC, not in settings.ini.", "Watchlog - " trig, "Password w400 h170")
        if ib.Result != "OK" || ib.Value = ""
            return
        pw := ib.Value
        if CredSave(user, pw)
            Activity("Password saved on this PC for " user " (asked at first use)")
        else
            MsgBox "Couldn't save the password in Credential Manager, so it will ask again next time.", "Watchlog", "Icon!"
        if target {
            try WinActivate "ahk_id " target
            WinWaitActive "ahk_id " target, , 1
        }
    }
    ; Last check before typing: the right window must still be in front
    if rec.win != "" && !LoginWindowActive(rec.win) {
        Activity("Login " trig " NOT typed: " "the window it is locked to wasn't in front")
        Tip("Login not typed: the program it's for isn't in front.", 3500, true)
        return
    }
    ; A login with no program set never goes into Notepad, mail, chat, Office,
    ; Watchlog's own windows or the daily log (v3.27.0)
    if rec.win = "" && (blocked := LoginBlockedWin()) != "" {
        Activity("Login " trig " NOT typed: " blocked " was in front")
        Tip("Login not typed: " blocked " is in front. Click the program it's for first.", 4000, true)
        return
    }
    SendInput "{Text}" user
    SendInput "{Tab}"
    SendInput "{Text}" pw
    SendInput "{Enter}"
    CountSaved("login", StrLen(user) + StrLen(pw) + 2 - StrLen(trig), "Login " trig)
    pw := ""
    ; Typed into SDS while "sign back into SDS by itself" is on: no
    ; "log in again" reminder for this login at all (v3.20.0). The login is
    ; remembered as an SDS one, so the reminder stays off after a reload and
    ; even if its Window= doesn't name SDS.
    isSds := RegExMatch(WinGetTitle("A"), "i)^SDS\b")
    if isSds && Cfg["SdsResign"] {
        try RegWrite 1, "REG_DWORD", RegKey, "SdsLogin " rec.user
        try RegDelete RegKey, "LastLogin " rec.user
        SetTimer rec.timer, 0
    } else
        StartReminder(rec)
    if isSds
        StartSdsResign()
    ; The activity log notes where a password was typed (never the password)
    exe := ""
    try exe := WinGetProcessName("A")
    Activity("Login typed: " trig " (" user ") into " (exe != "" ? exe : "an unknown window"))
}


; The window that must never get a typed password, or "" (v3.27.0)
LoginBlockedWin() {
    hwnd := WinExist("A")
    if !hwnd
        return ""
    exe := "", title := ""
    try exe := StrLower(WinGetProcessName("ahk_id " hwnd))
    try title := WinGetTitle("ahk_id " hwnd)
    if WinGetPID("ahk_id " hwnd) = ProcessExist()
        return "a Watchlog window"
    if RegExMatch(exe, "^(notepad|outlook|olk|ms-teams|teams|winword|excel|onenote|slack|whatsapp|discord)\.exe$")
        return exe
    if InStr(title, "Daily Log Entry")
        return "the daily log"
    return ""
}


; =====================================================================
;  SDS SIGNS BACK IN BY ITSELF  ([SDS] ResignMinutes=62, 0 = off)
;  SDS logs you out an hour after you sign in. Typing the SDS login starts
;  a countdown; when it runs out and SDS is back on its login screen, SDS
;  comes to the front, the saved login is typed, and the window you were in
;  is put back. If SDS still says Welcome it looks again every minute (up
;  to 6 times). The time is kept on this PC, so a reload doesn't reset it.
; =====================================================================
StartSdsResign() {
    global SdsTries
    SdsTries := 0
    if !Cfg["SdsResign"]
        return
    try RegWrite A_Now, "REG_SZ", RegKey, "LastSDSLogin"
    SetTimer SdsResignDue, -Cfg["SdsResign"] * 60000
}

ResumeSdsResign() {
    global SdsTries
    SdsTries := 0
    if !Cfg["SdsResign"]
        return
    try {
        last := RegRead(RegKey, "LastSDSLogin")
        secsLeft := Cfg["SdsResign"] * 60 - DateDiff(A_Now, last, "Seconds")
    } catch {
        return
    }
    if secsLeft > 0
        SetTimer SdsResignDue, -secsLeft * 1000
    else if secsLeft > -600
        SetTimer SdsResignDue, -1000
}

; The SDS window on its login screen (not "SDS | Welcome, ..."), or 0
SdsLoginScreen() {
    SetTitleMatchMode 2
    for id in WinGetList("SDS ahk_exe javaw.exe") {
        t := SafeTitle(id)
        if RegExMatch(t, "i)^SDS\b") && !InStr(t, "Welcome")
            return id
    }
    return 0
}

; The login for the SDS window (v3.27.1). Tries the usual match (a login locked to
; the program in front); if something else grabbed the keyboard in the meantime it
; brings SDS back and tries again, then falls back to the login whose Only in
; names SDS, or the one that was last typed into SDS.
SdsLoginRec(sds) {
    loop 2 {
        r := LoginForWindow()
        if r
            return r
        try WinActivate "ahk_id " sds
        WinWaitActive "ahk_id " sds, , 2
        Sleep 300
    }
    for rec in LoginList
        if rec.win != "" && InStr(rec.win, "SDS")
            return rec
    for rec in LoginList
        if IsSdsLogin(rec)
            return rec
    return ""
}

SdsResignDue() {
    global SdsTries
    if !Cfg["SdsResign"]
        return
    ; Not while you're in Settings or the editor, or in the middle of typing
    if SettingsActive() || PickerActive() {
        SetTimer SdsResignDue, -30000
        return
    }
    sds := SdsLoginScreen()
    if !sds {
        if SDSWindow() && ++SdsTries <= 6 {
            SetTimer SdsResignDue, -60000     ; still signed in; look again in a minute
            return
        }
        Activity("SDS sign-in: " (SDSWindow() ? "SDS still said Welcome after 6 looks" : "no SDS login screen found") ", nothing typed")
        return
    }
    waited := 0
    while A_TimeIdlePhysical < 1500 && waited < 15000 {
        Sleep 300
        waited += 300
    }
    prev := WinExist("A")
    Tip("Signing back into SDS...", 4000, true)
    WinActivate "ahk_id " sds
    if !WinWaitActive("ahk_id " sds, , 3) {
        Activity("SDS sign-in: couldn't bring SDS to the front")
        return
    }
    Sleep 1000
    rec := SdsLoginRec(sds)
    if !rec {
        why := ""
        for l in LoginList
            why .= " [" l.trig " -> " (l.win != "" ? l.win : "any program") "]"
        Activity("SDS sign-in: no saved login is locked to SDS; logins are:" why)
        return
    }
    ; DoLogin checks the window it is locked to is in front: make sure SDS is
    try WinActivate "ahk_id " sds
    WinWaitActive "ahk_id " sds, , 2
    Activity("SDS sign-in: signing back in by itself")
    DoLogin(rec.trig, rec.user, rec.pw, rec)
    Sleep 3000
    if prev && prev != sds && WinExist("ahk_id " prev)
        try WinActivate "ahk_id " prev
    SdsKeepInSpot(Min(Cfg["SdsWatchSecs"], 60), "hourly sign-in")
}


; =====================================================================
;  LOGIN REMINDER  (Remind=55 under a [LoginN] in settings.ini)
;  Using that login starts the countdown. When it runs out, a small
;  window pops up on top without taking over the keyboard. The time of
;  the last login is kept on this PC, so a reload doesn't reset it.
; =====================================================================
StartReminder(rec) {
    if !rec.remind
        return
    CloseReminder()
    try RegWrite A_Now, "REG_SZ", RegKey, "LastLogin " rec.user
    SetTimer rec.timer, -rec.remind * 60000
}

; After a reload, picks the countdown back up from the last login
ResumeReminder(rec) {
    try {
        last := RegRead(RegKey, "LastLogin " rec.user)
        secsLeft := rec.remind * 60 - DateDiff(A_Now, last, "Seconds")
    } catch {
        return
    }
    if secsLeft > 0
        SetTimer rec.timer, -secsLeft * 1000
    else if secsLeft > -600              ; only just ran out (e.g. during a reload)
        SetTimer rec.timer, -1000
}

; True when this login was last typed into SDS (see DoLogin)
IsSdsLogin(rec) {
    try return RegRead(RegKey, "SdsLogin " rec.user) = 1
    return false
}

ShowLoginReminder(rec) {
    global ReminderGui
    ; SDS signs itself back in, so its "log in again" warning isn't needed
    if Cfg["SdsResign"] && (InStr(rec.win, "SDS") || IsSdsLogin(rec))
        return
    CloseReminder()
    g := WGui("+AlwaysOnTop +ToolWindow", "Login reminder")
    g.SetFont("s11", "Segoe UI")
    g.MarginX := 16, g.MarginY := 12
    g.AddText(, "Time to log in again  (" rec.remind " minutes since the last one)`n`n      " TrigKey(rec.trig) "      " rec.user)
    g.AddButton("Default w100", "OK").OnEvent("Click", (*) => CloseReminder())
    g.SetFont("s9")
    g.AddText("x+12 yp+6", "(or press Esc)")
    g.OnEvent("Close", (*) => CloseReminder())
    g.OnEvent("Escape", (*) => CloseReminder())
    ReminderGui := g
    ; Bottom-right corner, above the taskbar, without taking the keyboard
    ; from the window you're typing in
    g.Show("NoActivate Hide")
    g.GetPos(, , &w, &h)
    MonitorGetWorkArea(MonitorGetPrimary(), , , &right, &bottom)
    g.Show("NoActivate x" (right - w - 12) " y" (bottom - h - 12))
    if Cfg["ReminderBeep"]
        SoundBeep 750, 250
}

CloseReminder() {
    global ReminderGui
    if IsObject(ReminderGui) {
        try ReminderGui.Destroy()
        ReminderGui := ""
    }
}

; =====================================================================
;  WINDOWS CREDENTIAL MANAGER
;  Passwords are saved as "Watchlog: username" (Control Panel >
;  Credential Manager > Windows Credentials shows them). They stay on
;  this PC and don't sync through OneDrive. One still saved under the old
;  name ("Log Templates: username") is moved to the new name the first
;  time it's used.
; =====================================================================
CredSave(user, pw, target := "") {
    if target = ""
        target := "Watchlog: " user
    cred := Buffer(24 + A_PtrSize * 7, 0)                       ; CREDENTIALW
    NumPut("UInt", 1, cred, 4)                                  ; Type = generic
    NumPut("Ptr", StrPtr(target), cred, 8)                      ; TargetName
    NumPut("UInt", StrLen(pw) * 2, cred, 16 + A_PtrSize * 2)    ; CredentialBlobSize
    NumPut("Ptr", StrPtr(pw), cred, 16 + A_PtrSize * 3)         ; CredentialBlob
    NumPut("UInt", 2, cred, 16 + A_PtrSize * 4)                 ; Persist = this PC
    NumPut("Ptr", StrPtr(user), cred, 24 + A_PtrSize * 6)       ; UserName
    return DllCall("Advapi32.dll\CredWriteW", "Ptr", cred, "UInt", 0, "Int")
}

CredLoad(user) {
    pw := CredReadTarget("Watchlog: " user)
    if pw != ""
        return pw
    ; Saved by Log Templates: move it to the new name (the old one is only
    ; deleted once the new one is saved)
    pw := CredReadTarget("Log Templates: " user)
    if pw != "" && CredSave(user, pw) {
        DllCall("Advapi32.dll\CredDeleteW", "Str", "Log Templates: " user, "UInt", 1, "UInt", 0, "Int")
        Activity("Password for " user " moved from the old Log Templates name to Watchlog")
    }
    return pw
}

CredReadTarget(target) {
    pCred := 0
    if !DllCall("Advapi32.dll\CredReadW", "Str", target, "UInt", 1, "UInt", 0, "Ptr*", &pCred, "Int") || !pCred
        return ""
    size := NumGet(pCred, 16 + A_PtrSize * 2, "UInt")
    blob := NumGet(pCred, 16 + A_PtrSize * 3, "Ptr")
    pw := (size && blob) ? StrGet(blob, size // 2, "UTF-16") : ""
    DllCall("Advapi32.dll\CredFree", "Ptr", pCred)
    return pw
}

; Whether this PC has a password saved for a username (without reading it),
; under the new name or the old one
CredExists(user) {
    for target in ["Watchlog: " user, "Log Templates: " user] {
        pCred := 0
        if DllCall("Advapi32.dll\CredReadW", "Str", target, "UInt", 1, "UInt", 0, "Ptr*", &pCred, "Int") && pCred {
            DllCall("Advapi32.dll\CredFree", "Ptr", pCred)
            return true
        }
    }
    return false
}

; Deletes a saved password from this PC (used when a login is removed),
; under both names
CredRemove(user) {
    a := DllCall("Advapi32.dll\CredDeleteW", "Str", "Watchlog: " user, "UInt", 1, "UInt", 0, "Int")
    b := DllCall("Advapi32.dll\CredDeleteW", "Str", "Log Templates: " user, "UInt", 1, "UInt", 0, "Int")
    return a || b
}

; True if settings.ini still has a password typed into it (it shouldn't:
; they're moved into Credential Manager the moment the script sees one)
PasswordInSettings() {
    try text := FileRead(SettingsFile)
    catch
        return false
    return RegExMatch(text, "im)^\s*(Login)?Password\s*=\s*(?!\*+\s*$)\S") > 0
}

; Runs when there is no settings.ini. OneDrive can briefly hide the file
; while it syncs, or rename it settings-PCNAME.ini when two PCs save it at
; once, so it checks for both before starting fresh (a fresh file would
; have no logins in it).
FirstRunSetup() {
    global FirstRun
    while !FileExist(SettingsFile) && (OneDriveMissing() || RanBefore) {
        if MsgBox("There's no settings.ini in this folder:`n" HomeDir "`n`n"
            . (RanBefore ? "Watchlog has run on this PC before, so OneDrive may still be bringing it back.`n`n" : "")
            . (OneDriveMissing() ? "OneDrive isn't running. Start it from the Start menu and let it sync.`n`n" : "")
            . "Yes = check again`nNo = set up new settings", "Watchlog v" VERSION, "YesNo Icon! Default1") != "Yes"
            break
        Sleep 2000
    }
    if FileExist(SettingsFile)
        return

    ; A copy OneDrive renamed, like settings-BAY2.ini
    copy := "", newest := ""
    Loop Files HomeDir "\settings-*.ini" {
        if StrCompare(A_LoopFileTimeModified, newest) > 0
            copy := A_LoopFileFullPath, newest := A_LoopFileTimeModified
    }
    if copy != "" {
        SplitPath copy, &cname
        if MsgBox("There's no settings.ini, but there is " cname " (saved " FormatTime(newest, "MMM d, yyyy HH:mm") ").`n`n"
            . "OneDrive renames settings.ini like this when two PCs save it at the same time, so it's probably yours.`n`n"
            . "Use it as your settings?", "Watchlog v" VERSION, "YesNo Icon? Default1") = "Yes" {
            try {
                FileMove copy, SettingsFile
                Activity("settings.ini was missing; used " cname " (an OneDrive copy) instead")
                return
            } catch as e {
                MsgBox "Couldn't rename it (" e.Message "), so new settings will be set up.", "Watchlog", "Icon!"
            }
        }
    }

    ; The exe on a PC that ran the script version: offer to bring its settings over
    oldDir := A_MyDocuments "\AutoHotkey"
    if A_IsCompiled && StrLower(oldDir) != StrLower(HomeDir) && FileExist(oldDir "\settings.ini") {
        if MsgBox("Found settings from the script version of Watchlog:`n" oldDir "`n`n"
            . "Copy your logins and your own templates over to this one? (Saved passwords stay safe in Windows.)", "Watchlog v" VERSION, "YesNo Icon? Default1") = "Yes" {
            try {
                FileCopy oldDir "\settings.ini", SettingsFile
                if FileExist(oldDir "\my-templates.txt") && !FileExist(MyTemplatesFile)
                    FileCopy oldDir "\my-templates.txt", MyTemplatesFile
                Activity("First run of the exe: settings copied from " oldDir)
                return
            } catch as e {
                MsgBox "Couldn't copy them (" e.Message "), so new settings will be set up.", "Watchlog", "Icon!"
            }
        }
    }

    text := "
    (
; =====================================================================
;  WATCHLOG - your personal settings
;  Most of this is set in tray menu > Settings, so you shouldn't need
;  to edit this file. If you do, save it and the script reloads.
;  No passwords are kept here: they're in Windows Credential Manager.
; =====================================================================

[User]
; yes = a new operator: the extras (Caps Lock clears alerts, Numpad + call pad,
; autocorrect in every program, taskbar clock and hidden previews, putting windows
; back after start of shift) start OFF. Switch each on in tray menu > Settings.
NewOperator=yes

[Templates]
; The team's shared templates file (in SharePoint, synced by OneDrive).
; Blank = templates.txt in this folder. Your own extra templates go in
; my-templates.txt in this folder.
Shared=

[Journal]
; Every log you insert is also saved in Documents\Shift Journal, one
; file per shift. Ctrl+Alt+J shows the shift summary.
; Save=full keeps the log text, Save=counts keeps only the time and
; template name, Save=off turns it off.
; KeepDays = days before old shift files are deleted (0 = keep them).
Save=full
KeepDays=30

[Paths]
; Site things (the two web pages Ctrl+Alt+L opens, the browser, wait times,
; the programs it opens first, the end of shift close list) come from the
; team's team-settings.ini when there is one, or are built in. Add your own
; line here only to change it just for you, for example:
;Browser=chrome
;FaceUrl=
;CitrixUrl=

; APP HOTKEYS - Ctrl+Alt + Key switches to the app, or opens it.
; Add more as [App3], [App4] ... up to [App9].
; Taken keys: Q O I H P X R L E J K W A M N
; Built in already: T Teams, U Outlook, Y Spotify, G Edge. To change one,
; add an [AppN] with the same Name and a new Key (Key=none turns it off).
[App1]
Name=SDS
Key=S
Path=C:\BallyTechnologies\SDSUI*\SDSUI\SDSUI.bat
Window=SDS ahk_exe javaw.exe

[App2]
Name=CMP
Key=C
Path=C:\BallyTechnologies\CMPDesktop*\CMPDesktop\CMPDesktop.exe
Window=ahk_exe CMPDesktop.exe

; LOGINS are added in tray menu > Settings. They're saved below as
; [Login1] ... [Login9]: Trigger, User, and optionally Window (only
; works in that program) and Remind (minutes until a log-in-again
; reminder).
    )"
    FileAppend text "`n", SettingsFile, "UTF-16"
    FirstRun := true
    Activity("First run on this PC: new settings.ini made in " HomeDir)
}


; =====================================================================
;  TEMPLATES
;  Read from the team's shared file when one is set in Settings (on
;  SharePoint, synced by OneDrive), otherwise templates.txt in this
;  folder. Then my-templates.txt, your own extras, on top. A trigger the
;  team file already uses is skipped in my-templates.txt, so the team
;  wording always wins.
;  If the shared file can't be opened (OneDrive not running, not synced
;  yet), the last good copy saved on this PC is used and it says so.
; =====================================================================
LoadTemplates() {
    global Entries
    problems := ""
    ; Every trigger fires the moment it's typed, so no trigger may be the start
    ; of another one (;count would fire before you finish typing ;counttables)
    trigs := Map()
    for l in LoginList
        trigs[l.trig] := "login"
    main := ReadTemplateSource()
    if main.note != ""
        problems .= main.note "`n`n"
    mine := ""
    if FileExist(MyTemplatesFile) {
        try mine := FileRead(MyTemplatesFile, "UTF-8")
        catch
            problems .= "Couldn't open my-templates.txt, so your own templates aren't loaded.`n`n"
    }
    ; Shared lists first (team ones, then your own), so any template can use them
    ReadLists(main.text, main.label, false, &problems)
    ReadLists(mine, "my-templates.txt", true, &problems)
    Tpl.count := AddTemplates(main.text, main.src = "local" ? "local" : "team", main.label, trigs, &problems)
    Tpl.mine := AddTemplates(mine, "mine", "my-templates.txt", trigs, &problems)
    Entries := []
    ReadEntries(main.text, main.label, &problems, "main")
    ReadEntries(mine, "my-templates.txt", &problems, "mine")
    Activity("Templates: " TemplateSummary())
    if main.text = "" && main.note = ""
        problems .= "Can't find templates.txt. It needs to be in the same folder as this script:`n" HomeDir "`n`n"
    if problems != "" {
        Activity("Template problems: " StrReplace(Trim(problems, "`n"), "`n", " / "))
        MsgBox "Some templates weren't loaded:`n`n" problems, "Watchlog", "Icon!"
    }
}

; Picks the file the templates come from and reads it.
; Returns {src, file, text, label, note}: src is "team", "team-copy" (the
; last good copy, because the shared file couldn't be read) or "local".
ReadTemplateSource() {
    shared := Cfg["SharedTemplates"]
    if shared = "" {
        Tpl.src := "local", Tpl.file := TemplatesFile
        text := ""
        try text := FileRead(TemplatesFile, "UTF-8")
        catch {
            if FileExist(TemplatesFile)
                return {src: "local", file: TemplatesFile, text: "", label: "templates.txt"
                    , note: "Couldn't open templates.txt. If OneDrive isn't running, start it and press Ctrl+Alt+R."}
        }
        ; empty, missing or cut short (half-synced): use the newest good backup
        ; until templates.txt is right again (v3.29.2)
        n := CountTemplates(text)
        if TemplatesLookCut(n, "LastCount") && IsObject(bk := NewestTemplatesBackup(n)) {
            text := bk.text
            TemplateInfo(text)
            Tpl.note := "templates.txt " (n ? "has only " n " templates (" TemplatesLastCount("LastCount") " last time)" : "is empty or missing") ", so the backup from " bk.when " is being used. It switches back by itself when templates.txt is right again; tray > Advanced > Restore from a backup puts the backup back for good."
            Activity("templates.txt looked cut short (" n " templates); using the backup from " bk.when)
            TrayTip Tpl.note, "Watchlog: templates", "Icon!"
            return {src: "local", file: TemplatesFile, text: text, label: "templates.txt (backup from " bk.when ")", note: ""}
        }
        if n
            TryIniWrite(n, LastUsedFile, "Templates", "LastCount")
        TemplateInfo(text)
        return {src: "local", file: TemplatesFile, text: text, label: "templates.txt", note: ""}
    }
    text := "", why := ""
    try {
        text := FileRead(shared, "UTF-8")
        tn := CountTemplates(text)
        if !tn
            why := "has no templates in it", text := ""
        else if TemplatesLookCut(tn, "TeamCount")
            why := "has only " tn " templates (" TemplatesLastCount("TeamCount") " last time; it may be half-synced)", text := ""
        else
            TryIniWrite(tn, LastUsedFile, "Templates", "TeamCount")
    } catch {
        why := FileExist(shared) ? "couldn't be opened (OneDrive may not be running)" : "isn't there (SharePoint may not have synced to this PC)"
    }
    if text != "" {
        Tpl.src := "team", Tpl.file := shared
        TemplateInfo(text)
        SaveTeamCopy(text)
        return {src: "team", file: shared, text: text, label: "Team templates", note: ""}
    }
    ; Couldn't read it: use the last good copy, and try again every minute
    SetTimer RetryTeamFile, 60000
    if FileExist(TeamCopyFile) {
        try {
            text := FileRead(TeamCopyFile, "UTF-8")
            Tpl.src := "team-copy", Tpl.file := TeamCopyFile
            TemplateInfo(text)
            when := FormatTime(FileGetTime(TeamCopyFile, "M"), "MMM d HH:mm")
            Tpl.note := "The team templates file " why ", so the copy saved on this PC on " when " is being used."
            Activity("Team templates file " why "; using the last good copy from " when)
            TrayTip Tpl.note "`nIt switches back by itself once the file can be read.", "Watchlog: team templates", "Icon!"
            return {src: "team-copy", file: TeamCopyFile, text: text, label: "Team templates (saved copy)", note: ""}
        }
    }
    ; No copy yet either: fall back to templates.txt in this folder
    Tpl.src := "local", Tpl.file := TemplatesFile
    try text := FileRead(TemplatesFile, "UTF-8")
    TemplateInfo(text)
    Tpl.note := "The team templates file " why ", and there's no saved copy on this PC yet, so templates.txt in this folder is being used. Its wording may be older."
    return {src: "local", file: TemplatesFile, text: text, label: "templates.txt"
        , note: Tpl.note "`n`n   " shared}
}

; How many templates the file had the last time it loaded properly ("" = not known)
TemplatesLastCount(key) {
    try return IniRead(LastUsedFile, "Templates", key, "")
    return ""
}

; True when a templates file with n templates looks empty or cut short:
; none at all, or fewer than half of last time (when that was 10 or more)
TemplatesLookCut(n, key) {
    lastN := TemplatesLastCount(key)
    return !n || (IsInteger(lastN) && lastN >= 10 && n < lastN // 2)
}

; The newest daily backup of templates.txt with more templates than n, as
; {text, when}, or "" when there isn't one (backups: see DailyBackup)
NewestTemplatesBackup(n) {
    if !DirExist(DataDir "\Backups")
        return ""
    names := []
    loop files DataDir "\Backups\*", "D"
        names.Push(A_LoopFileName)
    if !names.Length
        return ""
    names := SortNames(names)
    loop names.Length {
        folder := names[names.Length - A_Index + 1]
        f := DataDir "\Backups\" folder "\home - templates.txt"
        if !FileExist(f)
            continue
        try {
            t := FileRead(f, "UTF-8")
            c := CountTemplates(t)
            if c > n && !TemplatesLookCut(c, "LastCount")
                return {text: t, when: folder}
        }
    }
    return ""
}

; While the saved copy is in use: reload as soon as the shared file can be read
RetryTeamFile() {
    if IsObject(CurForm) || IsObject(SettingsWin) || IsObject(EditorWin)
        return
    try {
        if CountTemplates(FileRead(Cfg["SharedTemplates"], "UTF-8"))
            ReloadOnce()
    }
}

; The wording version (a "# Wording version: ..." line, if the file has one)
; and the check code: the same code on two PCs means exactly the same wording
TemplateInfo(text) {
    Tpl.version := RegExMatch(text, "im)^#\s*Wording version\s*:\s*(.*?)\s*$", &m) ? m[1] : ""
    Tpl.code := text != "" ? CheckCode(text) : ""
    ; "# Program version: 3.0.1" = the version everyone should be running
    Tpl.program := RegExMatch(text, "im)^#\s*Program version\s*:\s*v?(\d+(?:\.\d+)*)", &mp) ? mp[1] : ""
}

CheckCode(text) {
    text := StrReplace(text, "`r`n", "`n")
    n := StrPut(text, "UTF-8") - 1
    buf := Buffer(n + 1, 0)
    StrPut(text, buf, "UTF-8")
    crc := DllCall("ntdll\RtlComputeCrc32", "UInt", 0, "Ptr", buf, "UInt", n, "UInt")
    return Format("{:04X}-{:04X}", crc >> 16, crc & 0xFFFF)
}

; Keeps a copy of the team file on this PC, and notes when the wording changed
SaveTeamCopy(text) {
    old := ""
    try old := FileRead(TeamCopyFile, "UTF-8")
    if old == text
        return
    try {
        if !DirExist(DataDir)
            DirCreate DataDir
        f := FileOpen(TeamCopyFile, "w", "UTF-8")
        f.Write(text)
        f.Close()
    }
    if old = "" {
        Activity("Team templates first read on this PC: " Cfg["SharedTemplates"])
        return
    }
    Activity("Team templates changed: check code " CheckCode(old) " -> " Tpl.code (Tpl.version != "" ? ", wording version " Tpl.version : ""))
    TrayTip "The team's templates were updated" (Tpl.version != "" ? " (wording version " Tpl.version ")" : "") ".", "Watchlog", "Iconi"
}

; How many template lines a file has (for checking a file before using it)
CountTemplates(text) {
    n := 0
    Loop Parse text, "`n", "`r" {
        line := Trim(A_LoopField)
        if line != "" && !InStr("#@+", SubStr(line, 1, 1)) && InStr(line, "=")
            n += 1
    }
    return n
}

; One line about where the templates came from, for the status window,
; the version box and the activity log
TemplateSummary() {
    switch Tpl.src {
        case "team": s := "team file " Tpl.file
        case "team-copy": s := "the saved copy of the team file (the shared one couldn't be read)"
        default: s := "templates.txt in " HomeDir
    }
    s .= " (" Tpl.count " templates" (Tpl.version != "" ? ", wording version " Tpl.version : "") (Tpl.code != "" ? ", check code " Tpl.code : "") ")"
    if Tpl.mine
        s .= " + " Tpl.mine " of your own in my-templates.txt"
    return s
}

; Shared lists, written once and used by many blanks:
;   @tables = UT201 | FB202 | UT203     then  {Table: @tables}
ReadLists(content, label, personal, &problems) {
    Loop Parse content, "`n", "`r" {
        line := Trim(A_LoopField)
        if SubStr(line, 1, 1) != "@"
            continue
        eq := InStr(line, "=")
        lname := Trim(SubStr(line, 2, eq ? eq - 2 : StrLen(line)))
        if !eq || !RegExMatch(lname, "^[\w-]+$") {
            problems .= label " line " A_Index ": a list needs a one-word name and an = sign, like  @tables = UT201 | FB202`n"
            continue
        }
        if personal && Lists.Has(lname) {
            problems .= label " line " A_Index ": the team file already has a list called @" lname ", so the team one is used. Give yours another name.`n"
            continue
        }
        items := []
        for it in StrSplit(SubStr(line, eq + 1), "|")
            if Trim(it) != ""
                items.Push(Trim(it))
        Lists[lname] := items
    }
}

; Full-entry daily logs (v3.20.0): lines starting with +
;   +Break = Location | Topic | Reference | Synopsis [| end]
; Ctrl+Alt+F lists them; Enter on one opens a new daily log in iTrak and fills
; Location, Topic, Reference and the Synopsis, with no questions. The word
; end on the end clicks End Time's Now button too (not taught yet: ignored).
ReadEntries(content, label, &problems, src := "main") {
    Loop Parse content, "`n", "`r" {
        line := Trim(A_LoopField)
        if SubStr(line, 1, 1) != "+"
            continue
        eq := InStr(line, "=")
        name := Trim(SubStr(line, 2, eq ? eq - 2 : StrLen(line)))
        parts := eq ? StrSplit(SubStr(line, eq + 1), "|") : []
        if !eq || name = "" || parts.Length < 4 {
            problems .= label " line " A_Index ": a full-entry log looks like  +Break = Location | Topic | Reference | Synopsis`n"
            continue
        }
        dupe := false
        for e in Entries
            if StrLower(e.name) = StrLower(name)
                dupe := true
        if dupe {
            problems .= label " line " A_Index ": there are two full-entry logs called " name ", so this one was skipped.`n"
            continue
        }
        Entries.Push({name: name, loc: Trim(parts[1]), topic: Trim(parts[2]), ref: Trim(parts[3]), syn: Trim(parts[4])
            , end: parts.Length >= 5 && StrLower(Trim(parts[5])) = "end", src: src})
    }
}

; Turns each template line into a trigger. Returns how many were added.
AddTemplates(content, src, label, trigs, &problems) {
    added := 0
    Loop Parse content, "`n", "`r" {
        line := Trim(A_LoopField)
        if line = "" || SubStr(line, 1, 1) = "#" || SubStr(line, 1, 1) = "@" || SubStr(line, 1, 1) = "+"
            continue
        eq := InStr(line, "=")
        if !eq {
            problems .= label " line " A_Index ": missing the = sign`n"
            continue
        }
        left := Trim(SubStr(line, 1, eq - 1))
        text := Trim(SubStr(line, eq + 1))
        name := ""
        trig := left
        if RegExMatch(left, "^(\S+)\s*\((.*)\)$", &m) {
            trig := m[1]
            name := Trim(m[2])
        }
        if trig = "" || InStr(trig, " ") {
            problems .= label " line " A_Index ": the trigger can't have spaces in it`n"
            continue
        }
        if RegExMatch(trig, "i)^(;t|;dd|;dt)") {
            problems .= label " line " A_Index ": " trig " starts like a time/date stamp, so it would never fire`n"
            continue
        }
        clash := ""
        for other in trigs {
            if InStr(other, trig) = 1 || InStr(trig, other) = 1
                clash := other
        }
        if clash == trig {
            if trigs[clash] = "login"
                problems .= label " line " A_Index ": " trig " is also a login shortcut, so this template was skipped. Give it a different trigger.`n"
            else if src = "mine" && trigs[clash] != "mine"
                problems .= label " line " A_Index ": " trig " is already a team template, so yours was skipped. Give yours a different trigger.`n"
            else
                problems .= label " line " A_Index ": " trig " is in the file twice, so this line was skipped. Remove or rename one of them.`n"
            continue
        }
        if clash != "" {
            problems .= label " line " A_Index ": " trig " and " clash " start the same way, so the shorter one would fire before you finish typing the longer one. Rename one of them.`n"
            continue
        }
        trigs[trig] := src
        lineNo := A_Index, pos := 1
        while p := RegExMatch(text, "[:|]\s*@([\w-]+)\s*(?=[|}])", &m, pos) {
            if !Lists.Has(m[1])
                problems .= label " line " lineNo ": " trig " uses @" m[1] ", but there's no line starting with @" m[1] " =`n"
            pos := p + m.Len
        }
        text := StrReplace(text, "\n", "`n")
        ; {repeat} anywhere in a form: an "Add another" button, so several
        ; (machines, say) go into one log, one per line
        repeat := RegExMatch(text, "i)\{repeat\}") > 0
        text := RegExReplace(text, "i)\s*\{repeat\}")
        ; "wording >> Location | Topic | Reference": the code word fills a whole
        ; iTrak daily log (v3.24.0). The wording becomes the Synopsis.
        fill := InStr(text, " >> ") > 0
        if fill {
            tail := SplitTop(SubStr(text, InStr(text, " >> ", , -1) + 4))
            if tail.Length < 3 {
                problems .= label " line " lineNo ": " trig " has >> but needs three parts after it:  >> Location | Topic | Reference`n"
                fill := false
                text := SubStr(text, 1, InStr(text, " >> ", , -1) - 1)
            }
        }
        isForm := RegExMatch(text, "\{[^{}]+\}") > 0
        HotIf NotInSettings
        Hotstring(":*C:" TrigKey(trig), MakeTemplateHandler(text, name != "" ? name : trig, repeat, trig, fill))
        HotIf
        TemplateList.Push({trig: trig, name: name, text: text, form: isForm, repeat: repeat, fill: fill, src: src})
        added += 1
    }
    return added
}

MakeTemplateHandler(text, title, repeat := false, trig := "", fill := false) {
    return (*) => RunTemplate(text, title, repeat, trig, fill)
}

; Splits on | outside {boxes}
SplitTop(s) {
    parts := [], cur := "", depth := 0
    for ch in StrSplit(s) {
        if ch = "{"
            depth++
        else if ch = "}" && depth
            depth--
        if ch = "|" && !depth {
            parts.Push(cur), cur := ""
        } else
            cur .= ch
    }
    parts.Push(cur)
    return parts
}

; A finished "wording >> Location | Topic | Reference [| end]" (v3.24.0):
; fills an iTrak daily log, opening one if none is open. Returns false (so the
; wording is pasted where you are instead) when Shift is held.
TemplateFill(out, title) {
    if GetKeyState("Shift", "P")
        return false
    i := InStr(out, " >> ", , -1)
    if !i
        return false
    parts := StrSplit(SubStr(out, i + 4), "|")
    if parts.Length < 3
        return false
    ; several lines (Add another): each ends with its own  >> ..., the last one is used
    syn := Trim(RegExReplace(out, " >> [^\r\n]*", ""))
    ; ">> audit | Area | Console # | End time" fills the Audit window instead (v3.34.0)
    if StrLower(Trim(parts[1])) = "audit"
        return AuditFill(title, syn, Trim(parts[2]), Trim(parts[3]), parts.Length >= 4 ? Trim(parts[4]) : "", parts.Length >= 5 ? Trim(parts[5]) : "")
    ; after the three boxes: "end" (click End Time Now). A leftover "from ..." part
    ; (the Info From search, removed in v3.31.0) is ignored so old templates still work.
    ; "new" (v3.40.3): always open a new daily log, even when one is open
    isEnd := false, isNew := false
    loop parts.Length - 3 {
        extra := Trim(parts[A_Index + 3])
        if StrLower(extra) = "end"
            isEnd := true
        else if StrLower(extra) = "new"
            isNew := true
    }
    RunEntry({name: title, loc: FillDerive(Trim(parts[1]), syn), topic: FillDerive(Trim(parts[2]), syn)
        , ref: FillDerive(Trim(parts[3]), syn), syn: syn
        , end: isEnd, src: "code"}, !isNew)
    return true
}

; %pit% and %slots% in the Location, Topic or Reference of a code word (v3.26.2):
; %pit% = the pit of the first table in the log (UT201 -> 2), looked up in the
; list @pit = 2=Pit 2 | 3=Pit 3; %slots% = the slots area of the first machine
; (C2102 -> C), looked up in @slots = A=Alpha Slots | B=Bravo Slots ... Both lists
; live in templates.txt, so they can be changed or added to without the program.
FillDerive(s, syn) {
    if InStr(s, "%pit%") {
        v := ""
        if Lists.Has("tables") {
            for it in Lists["tables"] {
                if RegExMatch(syn, "i)(?<![A-Za-z0-9])" it "(?![A-Za-z0-9])") && RegExMatch(it, "\d", &d) {
                    v := ListMapGet("pit", d[0])
                    break
                }
            }
        }
        if v = ""
            Tip("Couldn't tell which pit: Location left empty.", 3000, true)
        s := StrReplace(s, "%pit%", v)
    }
    if InStr(s, "%slots%") {
        v := ""
        if RegExMatch(syn, "(?<![A-Za-z0-9])([A-Za-z])\d{3,5}(?!\d)", &m)
            v := ListMapGet("slots", m[1])
        if v = ""
            Tip("Couldn't tell which slots area: Location left empty.", 3000, true)
        s := StrReplace(s, "%slots%", v)
    }
    return s
}

; In a list like  @slots = A=Alpha Slots | B=Bravo Slots , the text after key=
ListMapGet(name, key) {
    if !Lists.Has(name)
        return ""
    for it in Lists[name] {
        p := InStr(it, "=")
        if p && StrUpper(Trim(SubStr(it, 1, p - 1))) = StrUpper(key)
            return Trim(SubStr(it, p + 1))
    }
    return ""
}

; Just the wording of a finished code word line (the part before >>), for pasting
FillWording(out) {
    ; Shift is still down: let go first, or the paste becomes Ctrl+Shift+V
    held := A_TickCount + 400
    while A_TickCount < held && GetKeyState("Shift", "P")
        Sleep 10
    return Trim(RegExReplace(out, " >> [^\r\n]*", ""))
}

; trig = the shortcut typed, for the time saved tracker
; Starts the clock for the log being made: code word, pad or picker to
; pasted (or filled in iTrak). Shift count shows the seconds each took.
LogClockStart() {
    global LogClock
    LogClock := {at: A_TickCount}
}

RunTemplate(text, title, repeat := false, trig := "", fill := false) {
    ; Swallow a Space or Enter typed out of habit right after the trigger
    global JustFired := A_TickCount
    LogClockStart()
    ; A trigger typed into the template finder: close it and run the
    ; template in the window you were typing in
    if PickerActive()
        ClosePicker(true)
    ; the finder's recent list (v3.36.0): the shortcut only
    if trig != ""
        for i, t in TemplateList
            if t.trig = trig {
                NotePick({kind: "t", i: i})
                break
            }
    fields := ParseFields(text)
    if fields.Length = 0 {
        out := FixArticles(text)
        if fill && TemplateFill(out, title)
            return
        if fill
            out := FillWording(out)
        Paste(out)
        saved := StrLen(out) - StrLen(trig)
        Journal(title, out, saved)
        CountSaved("log", saved, title)
        return
    }
    ; "saved" boxes with a value from this shift aren't asked (v3.20.2)
    fixed := Map(), shown := []
    for f in fields {
        if f.HasOwnProp("savedVal")
            fixed[f.key] := f.savedVal
        else
            shown.Push(f)
    }
    if !fixed.Count {
        FormPaste(title, fields, vals => FillTemplate(text, fields, vals), repeat, StrLen(trig), fill)
        return
    }
    merge(vals) {
        out := [], j := 0
        for f in fields
            out.Push(fixed.Has(f.key) ? fixed[f.key] : vals[++j])
        return out
    }
    if !shown.Length {
        out := FillTemplate(text, fields, merge([]))
        if fill && TemplateFill(out, title)
            return
        if fill
            out := FillWording(out)
        Paste(out)
        saved := StrLen(out) - StrLen(trig)
        Journal(title, out, saved)
        CountSaved("log", saved, title)
        return
    }
    FormPaste(title, shown, vals => FillTemplate(text, fields, merge(vals)), repeat, StrLen(trig), fill)
}

; ---- Facial rec copies (v3.6.0) ---------------------------------------
; The facial rec page won't copy the alert # and the match % together, so
; the last copy of each is kept in memory only (never written to disk,
; forgotten after 2 minutes or once used). Only an 8-digit number or a
; percentage is kept, and only when copied in Edge, so Citrix's clipboard
; is never touched.
NoteCopy(type) {
    global CopyMemory
    if type != 1 || !WinActive("ahk_exe " Cfg["BrowserExe"])
        return
    text := ""
    try text := Trim(A_Clipboard)
    if RegExMatch(text, "^\d{8}$")
        CopyMemory["alert"] := {text: text, at: A_TickCount}
    else if RegExMatch(text, "^\d{1,3}(\.\d+)?\s*%$")
        CopyMemory["match"] := {text: RegExReplace(text, "\s*%$"), at: A_TickCount}
}

RecentCopy(kind) {
    if CopyMemory.Has(kind) && A_TickCount - CopyMemory[kind].at < 120000
        return CopyMemory[kind].text
    return ""
}

ForgetCopy(kind) {
    if CopyMemory.Has(kind)
        CopyMemory.Delete(kind)
}

; A plain number (4 to 8 digits) from a copy. A longer copy, like a whole
; iTrak line, works if it has exactly one such number in it.
NumberFromCopy(text) {
    text := Trim(text)
    if RegExMatch(text, "^\d{4,8}$")
        return text
    if StrLen(text) > 500
        return ""
    pos := 1, found := ""
    while p := RegExMatch(text, "(?<!\d)\d{4,8}(?!\d)", &m, pos) {
        if found != ""
            return ""
        found := m[0], pos := p + m.Len
    }
    return found
}

; Which list item (a job title) appears in the copied text; the longest
; match wins ("Security Supervisor" over "Supervisor"). 0 = none.
TitleFromCopy(items, text) {
    if StrLen(text) > 2000
        return 0
    best := 0, bestLen := 0
    for i, it in items {
        if StrLen(it) > bestLen && RegExMatch(text, "i)(?<![\w])" RegExReplace(it, "[\\.*?+\[\](){}|^$]", "\$0") "(?![\w])") {
            best := i, bestLen := StrLen(it)
        }
    }
    return best
}

; Finds every {blank} in the text and turns it into a form box (once per name)
ParseFields(text) {
    fields := [], seen := Map()
    ; Last-used values for "last" and "next" boxes, read once for the whole
    ; form. They're kept on this PC (not in settings.ini, which OneDrive
    ; syncs); before v3.3 they were in settings.ini, so that's the fallback.
    last := Map()
    last.CaseSense := false
    if InStr(text, "last") || InStr(text, "next") || InStr(text, "alertcopy") || InStr(text, "saved") {
        section := ""
        try section := IniRead(LastUsedFile, "LastUsed")
        if section = ""
            try section := IniRead(SettingsFile, "LastUsed")
        for line in StrSplit(section, "`n", "`r") {
            if eq := InStr(line, "=")
                last[SubStr(line, 1, eq - 1)] := SubStr(line, eq + 1)
        }
    }
    pos := 1
    while p := RegExMatch(text, "\{([^{}]+)\}", &m, pos) {
        f := ParseField(m[1], last)
        if !seen.Has(f.key) {
            seen[f.key] := true
            fields.Push(f)
        }
        pos := p + m.Len
    }
    return fields
}

IsTimeStamp(v) => RegExMatch(v, "^\d{14}$")

ParseField(spec, last := Map()) {
    c := InStr(spec, ":")
    key := Trim(c ? SubStr(spec, 1, c - 1) : spec)
    f := {key: key, label: key, ph: "XX"}
    if !c
        return f
    items := [], pick := false, hint := ""
    for opt in StrSplit(SubStr(spec, c + 1), "|") {
        opt := Trim(opt)
        low := StrLower(opt)
        if opt = "" {
            continue
        } else if low = "now" {
            f.kind := "time", f.def := FormatTime(, "HH:mm"), f.ph := "XX:XX"
        } else if RegExMatch(low, "^now\s*\+\s*(\d+)$", &n) {
            f.kind := "time", f.def := FormatTime(DateAdd(A_Now, Integer(n[1]), "Minutes"), "HH:mm"), f.ph := "XX:XX"
        } else if low = "time" {
            f.kind := "time", f.ph := "XX:XX", hint := "  (e.g. 2130)"
        } else if low = "thousands" {
            ; with money: 3.3 means 3,300 (a decimal point = thousands)
            f.thousands := true, hint := "  (e.g. 3.3 = 3,300)"
        } else if low = "under10k" {
            ; with money (v3.33.1): an amount under 10,000 is in thousands,
            ; for supervisor jackpots (12 = 12,000, 12.5 = 12,500, 11421.11 stays)
            f.under10k := true, hint := "  (e.g. 12 = 12,000)"
        } else if low = "money" {
            f.kind := "money", f.ph := "XX,XXX", hint := "  (e.g. 10000)"
        } else if low = "percent" {
            f.kind := "percent", f.ph := "XX%", hint := "  (e.g. 67)"
        } else if low = "clip" {
            f.def := NumberFromCopy(CopiedText())
            hint := "  (copy it first to auto-fill)"
        } else if low = "alertcopy" {
            ; facial rec alert #: the 8-digit number copied in the last two
            ; minutes, and the last one logged on this PC (alerts count up)
            f.remember := true, f.alertCopy := true
            lastA := last.Has(key) ? last[key] : ""
            copied := RecentCopy("alert")
            if copied != "" {
                f.def := copied
                if lastA != "" && copied = lastA
                    hint := "  (SAME as the last one logged: " lastA ")", f.warn := true
                else if lastA != "" && copied < lastA
                    hint := "  (LOWER than the last one logged: " lastA ")", f.warn := true
                else
                    hint := "  (copied)"
            } else {
                hint := lastA != "" ? "  (last logged: " lastA "; copy the new one first)" : "  (copy it first to auto-fill)"
            }
        } else if low = "matchcopy" {
            ; facial rec match %: the percentage copied in the last two minutes
            f.kind := "percent", f.ph := "XX%", f.matchCopy := true
            copied := RecentCopy("match")
            f.def := copied
            hint := copied != "" ? "  (copied)" : "  (copy it first to auto-fill, e.g. 65)"
        } else if low = "fromcopy" {
            f.fromCopy := true

        } else if RegExMatch(opt, "i)^after\s+(.+?)(?:\s*\+\s*(\d+))?$", &am) {
            ; worked out, never asked (v3.40.1): the time in the box named after
            ; it plus some minutes. "after From" = From + [ITrak] AuditMinutes
            ; (20), "after From +15" = From + 15. Hidden on the form.
            f.kind := "time", f.ph := "XX:XX", f.after := Trim(am[1])
            f.afterMins := am[2] != "" ? Integer(am[2]) : AuditMinutes()
        } else if low = "auto" {
            f.autoGo := true            ; no form when every box is already filled (v3.40.4)
        } else if RegExMatch(opt, "i)^only\s+(.+?)\s*=\s*(.+)$", &om) {
            ; shown only while the box named starts with the text (v3.40.2):
            ; "only Reason=showing signs" or "only Down/Up=Up". Hidden = empty.
            f.onlyBox := Trim(om[1]), f.onlyVal := Trim(om[2])
        } else if RegExMatch(opt, "i)^recall\s+(.+)$", &rm) {
            ; remembers its answer for each value of the box named after it (v3.40.0)
            f.recall := Trim(rm[1]), hint := "  (remembered for each " Trim(rm[1]) ")"
        } else if low = "openfirst" || low = "closedfirst" {
            f.tableOrder := low         ; tables logged open this shift first, or last (v3.40.0)
        } else if low = "last" {
            f.remember := true
            f.def := last.Has(key) ? last[key] : ""
            ; the bay of this PC is known: not asked (v3.40.0)
            if key = "Bay" && PcBay() != ""
                f.def := PcBay(), f.savedVal := PcBay()
        } else if low = "saved" {
            ; like last, but when a value was entered in the last 14 hours
            ; (the bay at the start of shift) it is used without asking (v3.20.2)
            f.remember := true
            f.def := last.Has(key) ? last[key] : ""
            if f.def != "" && last.Has(key ".at") && IsTimeStamp(last[key ".at"]) && DateDiff(A_Now, last[key ".at"], "Hours") < 14
                f.savedVal := f.def
            if key = "Bay" && PcBay() != ""
                f.def := PcBay(), f.savedVal := PcBay()
        } else if low = "next" {
            f.remember := true, f.nextStep := true
        } else if low = "pick" {
            pick := true
        } else if low = "several" {
            f.several := true           ; Add another adds to this box, on the same line (v3.19.3)
        } else if low = "caps" {
            f.caps := true
        } else if low = "tidy" {
            f.tidy := true              ; bvs -> BVs, bvs divert -> BVs/Divert
        } else if low = "upper" {
            f.upper := true             ; all capitals: rn -> RN
        } else if SubStr(opt, 1, 1) = "@" && Lists.Has(SubStr(opt, 2)) {
            for it in Lists[SubStr(opt, 2)]
                items.Push(it)
        } else if RegExMatch(opt, "i)^if\s+(.+?)\s*=\s*(.*)$", &cm) {
            ; "if ATM=100000": fill this box with 100000 while another
            ; box in the form starts with ATM
            if !f.HasOwnProp("conds")
                f.conds := []
            f.conds.Push({when: cm[1], val: cm[2]})
        } else if SubStr(low, 1, 6) = "blank=" {
            f.ph := SubStr(opt, 7)
        } else if SubStr(low, 1, 7) = "prefix=" {
            f.prefix := SubStr(opt, 8)
        } else if SubStr(low, 1, 7) = "suffix=" {
            f.suffix := SubStr(opt, 8)       ; added after what you type, only if you type something
        } else if SubStr(low, 1, 13) = "numberprefix=" {
            ; added only in front of a number: 12345 -> #12345, RN stays RN
            f.numPrefix := SubStr(opt, 14)
        } else {
            items.Push(opt)
        }
    }
    ; openfirst / closedfirst (v3.40.0): the tables logged open this shift go
    ; first (or last). A "several" box that closes tables also gets one
    ; choice for all of them.
    if items.Length && f.HasOwnProp("tableOrder") {
        st := TablesState()
        if st.open.Length {
            known := [], others := []
            for it in items {
                if HasVal(st.open, it)
                    known.Push(it)
                else
                    others.Push(it)
            }
            items := []
            for it in (f.tableOrder = "openfirst" ? known : others)
                items.Push(it)
            for it in (f.tableOrder = "openfirst" ? others : known)
                items.Push(it)
            if f.tableOrder = "openfirst" && f.HasOwnProp("several") && known.Length > 1 {
                shownList := ""
                for it in known
                    shownList .= (shownList = "" ? "" : ", ") it
                f.allOpen := {text: "All open (" shownList ")", list: known}
                items.InsertAt(1, f.allOpen.text)
            }
        }
    }
    if items.Length {
        f.items := items
        if pick
            f.kind := "list"
        else
            hint := "  (pick or type)"
        ; "fromcopy": open the list on the job title found in what was copied
        if f.HasOwnProp("fromCopy") {
            at := TitleFromCopy(items, CopiedText())
            if at {
                f.choose := at
                hint := "  (from the copied text)"
            }
        }
        ; a list with "if" options starts empty, so the "if" can fill it (v3.34.0)
        if f.HasOwnProp("conds") && !f.HasOwnProp("choose")
            f.choose := 0
        ; "next" opens the list on the item after the one used last time
        if f.HasOwnProp("nextStep") {
            lastVal := last.Has(key) ? last[key] : ""
            f.choose := 1
            for i, it in items {
                if it = lastVal
                    f.choose := Mod(i, items.Length) + 1
            }
        }
    }
    f.label := key hint
    return f
}

FillTemplate(text, fields, vals) {
    byKey := Map()
    for i, f in fields
        byKey[f.key] := vals[i]
    ; [ ... ] groups (v3.35.1): a group whose boxes are all empty is left out
    ; ("[{Opened} Opened.][ {Closed} Closed.]" with only Closed filled in).
    ; The brackets themselves are never typed.
    pos := 1
    while p := RegExMatch(text, "\[([^\[\]]*)\]", &g, pos) {
        keep := false, q := 1
        while q := RegExMatch(g[1], "\{([^{}]+)\}", &fm, q) {
            c := InStr(fm[1], ":")
            k := Trim(c ? SubStr(fm[1], 1, c - 1) : fm[1])
            if byKey.Has(k) && byKey[k] != ""
                keep := true
            q += fm.Len
        }
        inner := keep ? g[1] : ""
        text := SubStr(text, 1, p - 1) . inner . SubStr(text, p + g.Len)
        pos := p + StrLen(inner)
    }
    out := "", pos := 1
    while p := RegExMatch(text, "\{([^{}]+)\}", &m, pos) {
        c := InStr(m[1], ":")
        key := Trim(c ? SubStr(m[1], 1, c - 1) : m[1])
        out .= SubStr(text, pos, p - pos)
        if byKey[key] = "" && SubStr(out, -1) = " "      ; empty box: don't leave a double space
            out := SubStr(out, 1, -1)
        out .= byKey[key]
        pos := p + m.Len
    }
    out .= SubStr(text, pos)
    return FixArticles(Trim(out, " "))
}

; ["BJ205", "BJ206", "RO204"] -> "BJ205, BJ206 and RO204"
JoinList(items) {
    out := ""
    for i, it in items
        out .= (i = 1 ? "" : i = items.Length ? " and " : ", ") it
    return out
}

; Empties a form box (a pick-only list ends with nothing picked)
ClearBox(c) {
    if c.Type = "DDL"
        c.Choose(0)
    else
        c.Text := ""
}

; "a/an employee" -> "an employee", "a/an guest" -> "a guest"
FixArticles(s) {
    pos := 1
    while p := RegExMatch(s, "a/an (\S)", &m, pos) {
        art := InStr("aeiouAEIOU", m[1]) ? "an" : "a"
        s := SubStr(s, 1, p - 1) . art . SubStr(s, p + 4)
        pos := p + StrLen(art)
    }
    return s
}


; =====================================================================
;  HELPERS
; =====================================================================

; A short note by the mouse (or mid-screen) that clears itself after ms.
; ms = 0 leaves it up until Tip("") clears it. A new note restarts the
; clock, so a quick second note isn't wiped early by the first one's timer.
Tip(msg, ms := 2000, center := false) {
    if msg = "" {
        ToolTip()
        return
    }
    if center {
        CoordMode "ToolTip", "Screen"
        ToolTip msg, A_ScreenWidth // 2 - StrLen(msg) * 3, A_ScreenHeight // 2
    } else {
        ToolTip msg
    }
    SetTimer ClearTip, ms ? -ms : 0
}
ClearTip() => ToolTip()

; Puts the keyboard back in the window you were typing in, with a short
; pause so a paste lands there (Citrix needs a moment longer)
ReturnTo(hwnd) {
    try WinActivate "ahk_id " hwnd
    ok := WinWaitActive("ahk_id " hwnd, , 2)
    if WinActive("ahk_exe wfica32.exe")
        SpeedWait(400, 150)         ; Citrix: scaled by tray > iTrak > Speed (v3.38.1)
    else
        Sleep 50
    return ok != 0
}

; The log couldn't be pasted (the window it was started in isn't in front):
; it stays on the clipboard instead of going into whatever has the keyboard
KeepOnClip(text) {
    global LeftOnClip
    A_Clipboard := StrReplace(StrReplace(text, "`r`n", "`n"), "`n", "`r`n")
    LeftOnClip := text
    SoundBeep 750, 120
    Tip("The window you were in isn't in front, so nothing was pasted.`nThe log is on the clipboard: click where it goes and press Ctrl+V.", 7000, true)
    Activity("Form log not pasted: the window it was started in wasn't in front (the log is on the clipboard)")
}

; What you copied, for the clip and fromcopy boxes. A log Watchlog itself
; left on the clipboard doesn't count: the next form would otherwise pick a
; number or a job title out of the last log (v3.14.2).
CopiedText() {
    text := ""
    try text := A_Clipboard
    if LeftOnClip != "" && Trim(StrReplace(text, "`r`n", "`n")) == Trim(StrReplace(LeftOnClip, "`r`n", "`n"))
        return ""
    return text
}

; Fast paste: backs up your clipboard, pastes the text, then restores it
; keep = true leaves the text on the clipboard afterwards (used by forms, so
; if the paste doesn't land you can still press Ctrl+V yourself).
Paste(text, keep := false) {
    global LeftOnClip
    ; Windows apps want a CR+LF pair for a new line - a bare LF gets ignored
    text := StrReplace(StrReplace(text, "`r`n", "`n"), "`n", "`r`n")
    ; Pasting into Citrix (iTrak): the log stays on the clipboard and the old
    ; clipboard isn't saved or put back. Reading a clipboard that came from
    ; iTrak (like a copied employee number) makes Citrix fetch it back from
    ; the session, and swapping it again right after a paste can leave
    ; Citrix's clipboard stuck, so nothing pastes into iTrak at all.
    citrix := WinActive("ahk_exe wfica32.exe")
    if citrix
        keep := true
    saved := keep ? "" : ClipboardAll()
    ; Set it in one go (no emptying first), so Citrix sees a single change
    A_Clipboard := text
    if keep
        LeftOnClip := text
    ; Citrix copies the clipboard across to the session on its own
    ; schedule: give it a moment before pasting
    if citrix
        SpeedWait(300, 150)         ; never under 150 ms, or the old clipboard could paste (v3.38.1)
    SendInput "^v"
    if keep
        return
    Sleep 150
    A_Clipboard := saved
}

; Fill-in form: shows boxes, then pastes the finished log where you were typing.
; Tab / Shift+Tab between boxes, Enter to insert, Esc to cancel.
; Any box left blank keeps its placeholder so you can fill it in later.
SetForm(v) {
    global CurForm := v
}

FormPaste(title, fields, build, repeat := false, trigLen := 0, fill := false) {
    global Cancelled
    target := WinExist("A")
    g := WGui("+AlwaysOnTop +ToolWindow", title)
    g.SetFont("s10", "Segoe UI")
    g.MarginX := 14, g.MarginY := 12
    ctrls := [], starts := [], labs := []
    for f in fields {
        ; a worked-out box ("after From", v3.40.1) is hidden, on top of the box
        ; before it, so it takes no room on the form
        if f.HasOwnProp("after") {
            hid := A_Index > 1 ? "xp yp wp hp Hidden" : "w420 Hidden"
            labs.Push(g.AddText(hid, f.label))
            c := g.AddEdit(hid " -TabStop", "")
            ctrls.Push(c)
            starts.Push({text: "", choose: 1})
            continue
        }
        labs.Push(g.AddText(A_Index > 1 ? "y+10 w420" : "w420", f.label))
        kind := f.HasOwnProp("kind") ? f.kind : ""
        n := f.HasOwnProp("choose") ? f.choose : 1
        ; Lists open showing up to 12 choices at once
        rows := f.HasOwnProp("items") ? " r" Min(f.items.Length, 12) : ""
        if kind = "list"
            c := g.AddDropDownList("w420" (n ? " Choose" n : "") rows, f.items)
        else if f.HasOwnProp("items")
            c := g.AddComboBox("w420" (n ? " Choose" n : "") rows, f.items)
        else
            c := g.AddEdit("w420", f.HasOwnProp("def") ? f.def : "")
        ctrls.Push(c)
        starts.Push({text: c.Text, choose: n})
    }
    ; "several" boxes (v3.19.3): Add another adds to this box's list on the
    ; same line ("BJ205, BJ206 and RO204 Opened.") instead of a new line.
    ; They start empty, so a box left empty at the end is skipped.
    multi := Map()
    for i, f in fields {
        if !f.HasOwnProp("several")
            continue
        multi[i] := []
        ClearBox(ctrls[i])
        starts[i].text := "", starts[i].choose := 0
    }
    if multi.Count
        repeat := true
    ; Boxes the call pad can fill (machine, table, amount, alert #)
    hints := PadHints()
    padUsed := 0, padRows := [], padMarks := Map()
    if hints.Count {
        res := PadFill(fields, ctrls, labs, hints, padMarks)
        padUsed := res.n, padRows := res.rows
    }
    generic := hints.Has("generic")
    if generic
        padUsed := Max(padUsed, 1)      ; the code word itself was typed on the pad (v3.38.0)
    ; the same form closed with Esc in the last 10 minutes: what was typed comes back (v3.27.0)
    restored := ""
    if !padUsed && IsObject(Cancelled) && Cancelled.title = title && A_TickCount - Cancelled.at < 600000 && Cancelled.vals.Length = ctrls.Length {
        restored := ""
        for i, c in ctrls {
            t := Cancelled.vals[i]
            if fields[i].HasOwnProp("items") && fields[i].HasOwnProp("kind") && fields[i].kind = "list" {
                for j, it in fields[i].items
                    if it = t
                        c.Choose(j)
            } else
                c.Text := t
            restored .= t Chr(1)
        }
        Cancelled := ""
        g.Title := title "  (what you typed before is back)"
    }
    LoadAutocorrect()
    for c in ctrls
        if c.Type = "Edit" || c.Type = "ComboBox"
            c.OnEvent("Change", AutoFixEdit)
    done := []          ; finished entries so far, when "Add another" is used
    typed := 0          ; keystrokes typed into the form, for the time saved tracker
    autoVals := Map()   ; boxes filled in by an "if" option, and with what
    recallVals := Map() ; boxes filled in from memory (recall), and with what (v3.40.0)
    tblState := ""      ; open and closed tables, when a box lists them (v3.40.0)
    for f in fields
        if f.HasOwnProp("tableOrder") && !IsObject(tblState)
            tblState := TablesState()
    ; How the log will come out, updated as you type
    g.SetFont("s9")
    g.AddText("y+14 c707070", "How it will look:")
    preview := g.AddEdit("w420 r5 ReadOnly -TabStop VScroll BackgroundF1F5F5")
    lastPreview := ""
    g.SetFont("s10")
    prevLen := Map()
    for i, c in ctrls {
        if fields[i].HasOwnProp("items") && !(fields[i].HasOwnProp("kind") && fields[i].kind = "list")
            c.OnEvent("Change", Complete.Bind(i))
        c.OnEvent("Change", Changed)
    }
    Changed()
    if fill
        g.AddText("xm y+8 w420 c666666", "Enter fills it in iTrak. Shift+Enter pastes just the wording here.")
    ; Buttons along the bottom-right; Insert is the one Enter presses
    if repeat
        g.AddButton("xm+132 y+12 w180", "Add another (Ctrl+Enter)").OnEvent("Click", AddAnother)
    else
        g.AddButton("xm+212 y+12 w100", "Cancel").OnEvent("Click", Cancel)
    g.AddButton("x+8 yp w100 Default", "Insert").OnEvent("Click", Submit)
    g.OnEvent("Escape", Cancel)
    g.OnEvent("Close", Cancel)
    SetForm({hwnd: g.Hwnd, ctrls: ctrls, submit: Submit, more: repeat ? AddAnother : ""})
    g.Show()
    WinActivate "ahk_id " g.Hwnd
    WinWaitActive "ahk_id " g.Hwnd, , 1
    ; Start on the first box you'd actually fill in: an empty one or a list
    ; to pick from (skips boxes already filled with a time or copied number)
    first := ctrls[1]
    for i, c in ctrls {
        if fields[i].HasOwnProp("after")
            continue
        if c.Text = "" || fields[i].HasOwnProp("items") {
            first := c
            break
        }
    }
    first.Focus()
    ; Several machine fills jotted on the pad: one set of boxes for each
    if padRows.Length {
        for i, row in padRows {
            PadSetRow(fields, ctrls, labs, row, padMarks)
            if i < padRows.Length
                AddAnother()
        }
        padUsed := padRows.Length
        Changed()
    }
    ; "open 202 closing 204" on the pad: both lists of the ;oc form (v3.35.1)
    if hints.Has("opened") {
        for i, list in multi {
            k := StrLower(fields[i].key)
            if k = "opened" || k = "closed" {
                for t in hints[k]
                    list.Push(t)
                padUsed += hints[k].Length
            }
        }
        Changed()
    }
    ; any code word first on the pad: the words after it fill the boxes in order (v3.38.0)
    if generic {
        res := PadWords(fields, ctrls, labs, hints["words"], padMarks)
        padUsed += res.n
        if res.complete
            hints["go"] := true, hints["expect"] := 0
        Changed()
    }
    ; a shorthand line that had everything: make the log without waiting for Enter (v3.26.0)
    if padUsed && hints.Has("go") && hints["go"] && (!hints.Has("expect") || padUsed >= hints["expect"])
        Submit()
    else if Cfg["QuickInsert"] && !repeat && QuickReady()
        Submit()        ; every box already filled in, nothing to pick (v3.33.0)
    else if AutoReady()
        Submit()        ; an "auto" form with every box filled: no input needed (v3.40.4)

    ; "auto" (v3.40.4, ;face): goes in by itself when every shown box has
    ; something, a list box has one choice or a picked one, and no copied
    ; alert # was flagged SAME or LOWER than the last one. Otherwise the
    ; form stays open as usual.
    AutoReady() {
        auI := 0
        for auJ, auF in fields
            if auF.HasOwnProp("autoGo")
                auI := auJ
        if !auI || restored != ""
            return false
        for auJ, auC in ctrls {
            if !OnlyOn(auJ) || fields[auJ].HasOwnProp("after")
                continue
            if Trim(auC.Text) = "" || fields[auJ].HasOwnProp("warn")
                return false
        }
        return true
    }

    QuickReady() {
        for i, c in ctrls {
            if !OnlyOn(i)
                continue        ; a hidden "only" box isn't needed (v3.40.2)
            if c.Text = ""
                return false
            if fields[i].HasOwnProp("items") && !(padMarks.Has(i) && padMarks[i])
                return false
        }
        return ctrls.Length > 0
    }

    Cancel(*) {
        global Cancelled
        ; kept for 10 minutes so reopening the same log puts it back; not when it
        ; is only what was put back last time (a second Esc clears it)
        if !Untouched() {
            vals := [], snapTxt := ""
            for c in ctrls {
                vals.Push(c.Text)
                snapTxt .= c.Text Chr(1)
            }
            if snapTxt != restored
                Cancelled := {title: title, vals: vals, at: A_TickCount}
        }
        SetForm("")
        g.Destroy()
    }

    Changed(*) {
        AfterFill()
        AutoFill()
        OnlyShow()
        RecallFill()
        TableNotes()
        ShowPreview()
    }

    ; "only" boxes (v3.40.2): shown while the other box starts with the text
    OnlyOn(onI) {
        onF := fields[onI]
        if !onF.HasOwnProp("onlyBox")
            return true
        for onJ, onG in fields
            if onJ != onI && onG.key = onF.onlyBox
                return InStr(Trim(ctrls[onJ].Text), onF.onlyVal) = 1
        return true
    }
    OnlyShow() {
        for onI, onF in fields {
            if !onF.HasOwnProp("onlyBox")
                continue
            onWant := OnlyOn(onI)
            if ctrls[onI].Visible != onWant
                ctrls[onI].Visible := labs[onI].Visible := onWant
        }
    }

    ; "after From" boxes (v3.40.1): the From time plus the minutes, worked
    ; out every time From changes, so a time that crosses midnight wraps
    ; (23:50 + 20 = 00:10). Empty while From isn't a time.
    ; (Own variable names on purpose: Collect uses i, f, c and v.)
    AfterFill() {
        for afI, afF in fields {
            if !afF.HasOwnProp("after")
                continue
            afWant := ""
            for afJ, afSrc in fields {
                if afJ != afI && afSrc.key = afF.after {
                    afWant := TimePlus(Trim(ctrls[afJ].Text), afF.afterMins)
                    break
                }
            }
            if ctrls[afI].Text != afWant
                ctrls[afI].Value := afWant
        }
    }

    ; Which box a recall box goes by (0 = none, or a "several" box)
    RecallPartner(rcOf) {
        loop fields.Length {
            if A_Index != rcOf && fields[A_Index].key = fields[rcOf].recall && !multi.Has(A_Index)
                return A_Index
        }
        return 0
    }

    ; recall boxes (v3.40.0): filled with what was typed last time for the
    ; table, machine or place in the other box, unless you typed your own.
    ; (Own variable names on purpose: Collect uses i, f, c and v.)
    RecallFill() {
        rcAny := false
        loop fields.Length {
            if fields[A_Index].HasOwnProp("recall")
                rcAny := true
        }
        if !rcAny
            return
        rcVals := Collect(false)
        loop fields.Length {
            rcI := A_Index
            if !fields[rcI].HasOwnProp("recall")
                continue
            rcJ := RecallPartner(rcI)
            if !rcJ
                continue
            rcBox := ctrls[rcI]
            rcHad := recallVals.Has(rcI) ? recallVals[rcI] : ""
            if rcBox.Text != "" && rcBox.Text != rcHad
                continue
            rcWant := Trim(ctrls[rcJ].Text) = "" ? "" : RecallGet(fields[rcI].key, rcVals[rcJ])
            if rcBox.Text != rcWant {
                if rcBox.Type = "Edit"
                    rcBox.Value := rcWant
                else
                    try rcBox.Text := rcWant
            }
            recallVals[rcI] := rcWant
        }
    }

    ; a table you logged closed this shift, picked in a fill or card change: a note, not a block
    TableNotes() {
        if !IsObject(tblState) || !tblState.closed.Count
            return
        tnVals := Collect(false)
        loop fields.Length {
            tnI := A_Index
            if !fields[tnI].HasOwnProp("tableOrder") || fields[tnI].tableOrder != "openfirst" || multi.Has(tnI) || padMarks.Has(tnI)
                continue
            tnWant := fields[tnI].label (tblState.closed.Has(tnVals[tnI]) ? "  (you logged " tnVals[tnI] " closed at " tblState.closed[tnVals[tnI]] ")" : "")
            if labs[tnI].Text != tnWant
                labs[tnI].Text := tnWant
        }
    }

    ; "if" options: fill a box when another box starts with the given text,
    ; unless you've typed something of your own in it
    AutoFill() {
        for i, f in fields {
            if !f.HasOwnProp("conds")
                continue
            want := ""
            for cond in f.conds {
                for j, c2 in ctrls {
                    if j != i && InStr(Trim(c2.Text), cond.when) = 1 {
                        want := cond.val
                        break
                    }
                }
                if want != ""
                    break
            }
            c := ctrls[i]
            had := autoVals.Has(i) ? autoVals[i] : ""
            if c.Text = "" || c.Text = had {
                if c.Text != want {
                    ; a list box takes the text, not .Value (v3.34.0)
                    if c.Type = "Edit"
                        c.Value := want
                    else if c.Type = "ComboBox"
                        c.Text := want
                    else if want = ""
                        c.Choose(0)
                    else
                        try c.Choose(want)
                }
                autoVals[i] := want
            }
        }
    }

    ; Pick-or-type lists: typing the start of an item fills in the rest
    ; (selected, so the next key replaces it and Backspace removes it).
    ; Only when text was added, so deleting never fights you.
    Complete(i, *) {
        c := ctrls[i]
        txt := c.Text
        was := prevLen.Has(i) ? prevLen[i] : 0
        prevLen[i] := StrLen(txt)
        if StrLen(txt) <= was || txt = ""
            return
        for it in fields[i].items {
            if StrLen(it) > StrLen(txt) && SubStr(it, 1, StrLen(txt)) = txt {
                prevLen[i] := StrLen(it)
                c.Text := it
                ; CB_SETEDITSEL: select the part that was filled in
                SendMessage(0x142, 0, StrLen(txt) | (StrLen(it) << 16), c.Hwnd)
                return
            }
        }
    }

    ShowPreview() {
        out := ""
        if multi.Count {
            out := build(Joined(Collect(false)))
        } else {
            for entry in done
                out .= entry "`r`n"
            out .= build(Collect(false))
        }
        out := StrReplace(StrReplace(out, "`r`n", "`n"), "`n", "`r`n")
        ; Only redraw when it changed (saves flicker while typing)
        if out != lastPreview
            preview.Value := lastPreview := out
    }

    ; The boxes as they'll go into the log (placeholders, time/money fixes, caps)
    ; save = false for the preview: nothing is remembered for next time
    Collect(save := true) {
        vals := []
        for i, c in ctrls {
            f := fields[i]
            kind := f.HasOwnProp("kind") ? f.kind : ""
            v := Trim(c.Text)
            if f.HasOwnProp("onlyBox") && !OnlyOn(i)
                v := ""         ; hidden "only" box: left out (v3.40.2)
            ; "All open (BJ205, RO204)" in a box that closes tables = all of them (v3.40.0)
            if f.HasOwnProp("allOpen") && v = f.allOpen.text
                v := JoinList(f.allOpen.list)
            ; Just a number typed in a list box: the list item ending in it
            ; (202 -> FB202 when FB202 is in the list)
            if RegExMatch(v, "^\d+$") && f.HasOwnProp("items") {
                hits := []
                for it in f.items
                    if RegExMatch(it, "^\D*" v "$")
                        hits.Push(it)
                if hits.Length = 1
                    v := hits[1]
            }
            if v = "" {
                v := f.ph
            } else {
                if kind = "time"
                    v := FixTime(v)
                else if kind = "money" {
                    if f.HasOwnProp("thousands") && RegExMatch(StrReplace(v, "$"), "^\d*\.\d+$")
                        v := Format("{:d}", Round(StrReplace(v, "$") * 1000))
                    if f.HasOwnProp("under10k")
                        v := Under10k(v)
                    v := FixMoney(v)
                }
                else if kind = "percent"
                    v := RTrim(v, "%") "%"
                ; caps: capitals in machine numbers (b1410 -> B1410). Only words
                ; with a digit in them change, so "nrt2 and nrt4" -> "NRT2 and NRT4"
                if f.HasOwnProp("caps") {
                    ; in a machine or NRT box, a lone n or a before a single
                    ; digit: n3 -> NRT3, a1 -> ATM1 (not in Location boxes)
                    if RegExMatch(f.key, "i)machine|nrt|atm") {
                        v := RegExReplace(v, "i)(?<![A-Za-z0-9])n(?=\d(?!\d))", "NRT")
                        v := RegExReplace(v, "i)(?<![A-Za-z0-9])a(?=\d(?!\d))", "ATM")
                    }
                    v := RegExReplace(v, "(\w*\d\w*)", "$U1")
                }
                if f.HasOwnProp("tidy")
                    v := PadNote(v)
                if f.HasOwnProp("prefix")
                    v := f.prefix v
                if f.HasOwnProp("suffix")
                    v := v f.suffix
                if f.HasOwnProp("upper")
                    v := StrUpper(v)
                if f.HasOwnProp("numPrefix") && RegExMatch(v, "^\d")
                    v := f.numPrefix v
            }
            if save && f.HasOwnProp("remember") && v != f.ph {
                try {
                    if !DirExist(DataDir)
                        DirCreate DataDir
                    IniWrite v, LastUsedFile, "LastUsed", f.key
                    IniWrite A_Now, LastUsedFile, "LastUsed", f.key ".at"
                }
                if f.key = "Bay"
                    SetPcBay(v)         ; this PC's bay, so it isn't asked again (v3.40.0)
            }
            if save && f.HasOwnProp("alertCopy")
                ForgetCopy("alert")
            if save && f.HasOwnProp("matchCopy")
                ForgetCopy("match")
            vals.Push(v)
        }
        ; recall boxes: what is in the box now is kept for that table / machine / place
        if save {
            loop fields.Length {
                rcI := A_Index
                if !fields[rcI].HasOwnProp("recall")
                    continue
                rcJ := RecallPartner(rcI)
                if rcJ && Trim(ctrls[rcI].Text) != "" && Trim(ctrls[rcJ].Text) != ""
                    RecallPut(fields[rcI].key, vals[rcJ], Trim(ctrls[rcI].Text))
            }
        }
        return vals
    }

    ; True when nothing was typed: every plain box is empty or as it started
    ; (lists don't count, since they always have something picked)
    Untouched() {
        for i, c in ctrls {
            if fields[i].HasOwnProp("items") || fields[i].HasOwnProp("after")
                continue
            if Trim(c.Text) != "" && c.Text != starts[i].text
                return false
        }
        return true
    }

    ; Roughly what was typed for this set of boxes: what's in each box you
    ; changed (a pick from a list counts as 1), plus a Tab or Enter per box
    TypedNow() {
        n := 0
        for i, c in ctrls {
            ; a box the call pad filled costs nothing here: its keys are counted from the pad
            if padMarks.Has(i) || fields[i].HasOwnProp("after")
                continue        ; nor a worked-out box: nothing is typed in it (v3.40.1)
            v := Trim(c.Text)
            n += 1
            ; a box left blank keeps its placeholder (XXXXX), which saves nothing
            if v = "" {
                n += StrLen(fields[i].ph)
                continue
            }
            if v = starts[i].text || (autoVals.Has(i) && v = autoVals[i]) || (recallVals.Has(i) && v = recallVals[i])
                continue
            n += fields[i].HasOwnProp("items") && HasVal(fields[i].items, v) ? 1 : StrLen(v)
        }
        return n
    }

    ; The "several" boxes as one list each: what was added so far plus
    ; what's in the box now ("BJ205, BJ206 and RO204")
    Joined(vals) {
        for i, list in multi {
            all := list.Clone()
            if Trim(ctrls[i].Text) != "" && !HasVal(all, vals[i])
                all.Push(vals[i])
            vals[i] := all.Length ? JoinList(all) : fields[i].ph
        }
        return vals
    }

    AddAnother(*) {
        if multi.Count {
            vals := Collect(false)
            most := 0, box := ""
            for i, list in multi {
                if box = ""
                    box := ctrls[i]
                v := Trim(ctrls[i].Text)
                if v != "" {
                    typed += StrLen(v) + 1
                    if !HasVal(list, vals[i])
                        list.Push(vals[i])
                    ClearBox(ctrls[i])
                }
                most := Max(most, list.Length)
            }
            Changed()
            if most
                g.Title := title "  (" most " added)"
            box.Focus()
            return
        }
        if Untouched() {
            first.Focus()
            return
        }
        RecallFill()
        typed += TypedNow()
        done.Push(build(Collect()))
        ; Clear the boxes for the next one
        for i, c in ctrls {
            if fields[i].HasOwnProp("items")
                c.Choose(starts[i].choose)
            else
                c.Value := starts[i].text
        }
        autoVals.Clear()
        recallVals.Clear()
        Changed()
        g.Title := title "  (" done.Length " added)"
        first.Focus()
    }

    Submit(*) {
        out := ""
        RecallFill()
        if multi.Count {
            ; "several" boxes: one log, the list on one line
            typed += TypedNow()
            out := build(Joined(Collect()))
        } else {
            ; With "Add another", a last set of boxes left empty is skipped
            if !(done.Length && Untouched()) {
                typed += TypedNow()
                done.Push(build(Collect()))
            }
            for entry in done
                out .= (A_Index > 1 ? "`n" : "") entry
        }
        SetForm("")
        g.Destroy()
        TablesNote(out)         ; tables this log opened or closed (v3.40.0)
        if fill {
            if TemplateFill(out, title)
                return
            out := FillWording(out)
        }
        ; what was typed on the call pad for this call, plus the + key and Ctrl+Enter
        if padUsed
            typed += PadKeys + 2
        saved := StrLen(out) - trigLen - typed
        CountSaved("log", saved, title)
        ; Give the window you were typing in a moment to take the keyboard
        ; back (Citrix needs longer) - otherwise the paste can get lost
        back := ReturnTo(target)
        if target && !back {
            KeepOnClip(out)
        } else
            Paste(out, true)
        Journal(title, out, saved)
        if padUsed
            CallPadUsed()
    }
}

; Moves to the next (dir = 1) or previous (dir = -1) box in the open form
FormMove(dir) {
    ctrls := CurForm.ctrls
    focused := ControlGetFocus("ahk_id " CurForm.hwnd)
    idx := 0
    for i, c in ctrls {
        if c.Hwnd = focused || DllCall("IsChild", "Ptr", c.Hwnd, "Ptr", focused)
            idx := i
    }
    idx += dir
    if idx < 1
        idx := ctrls.Length
    else if idx > ctrls.Length
        idx := 1
    ctrls[idx].Focus()
}

; Templates fire as soon as the trigger is typed. A Space or Enter pressed
; out of habit in the next half second is ignored, so it can't add a stray
; space or submit a form before you've filled it in.
#HotIf A_TickCount - JustFired < 500
Space:: return
Enter:: return
NumpadEnter:: return
#HotIf

; Esc closes the login reminder from any window while it's showing
#HotIf IsObject(ReminderGui)
Esc:: CloseReminder()
#HotIf

; Tab / Shift+Tab / Enter only do this while a form is the active window
#HotIf IsObject(CurForm) && WinActive("ahk_id " CurForm.hwnd)
Tab:: FormMove(1)
+Tab:: FormMove(-1)
Enter:: CurForm.submit()
NumpadEnter:: CurForm.submit()
+Enter:: CurForm.submit()
+NumpadEnter:: CurForm.submit()
^Enter:: FormMore()
^NumpadEnter:: FormMore()
#HotIf

; Ctrl+Enter in a form that has "Add another"
FormMore() {
    if IsObject(CurForm.more)
        CurForm.more()
}

; 2130 -> 21:30, 930 -> 09:30, 21:30 stays 21:30
FixTime(s) {
    s := Trim(s)
    if RegExMatch(s, "^\d{3,4}$") {
        if StrLen(s) = 3
            s := "0" s
        s := SubStr(s, 1, 2) ":" SubStr(s, 3)
    }
    return s
}

; A time plus some minutes, past midnight too (v3.40.1):
; TimePlus("2130", 20) = "21:50", TimePlus("23:50", 20) = "00:10".
; "" when the text isn't a time.
TimePlus(s, mins) {
    if !RegExMatch(FixTime(s), "^(\d{1,2}):(\d{2})$", &m) || m[1] > 23 || m[2] > 59
        return ""
    t := Mod(Mod(m[1] * 60 + m[2] + mins, 1440) + 1440, 1440)
    return Format("{:02}:{:02}", t // 60, Mod(t, 60))
}

; How long an audit lasts, in minutes (v3.40.1): settings.ini [ITrak]
; AuditMinutes= (20). Audit End is always this long after Audit Start.
AuditMinutes() {
    n := Trim(CfgRead("ITrak", "AuditMinutes", "20"))
    return RegExMatch(n, "^\d+$") && n > 0 ? Integer(n) : 20
}

; Supervisor jackpots are always 10,000 or more (v3.33.1): an amount
; under 10,000 is read as thousands. 12 -> 12000, 12.5 -> 12500,
; 11421.11 and 12k stay as they are. Anything that isn't a number stays.
Under10k(s) {
    t := StrReplace(StrReplace(Trim(s), "$"), ",")
    if !RegExMatch(t, "^\d*\.?\d+$")
        return s
    v := t + 0
    if v <= 0 || v >= 10000
        return s
    v *= 1000
    return Abs(v - Round(v)) < 0.005 ? String(Integer(Round(v))) : Format("{:.2f}", v)
}

; 10000 -> 10,000
FixMoney(s) {
    s := StrReplace(StrReplace(Trim(s), "$"), ",")
    if RegExMatch(s, "^\d+(\.\d+)?$") {
        parts := StrSplit(s, ".")
        s := RegExReplace(parts[1], "\G\d+?(?=(\d{3})+$)", "$0,")
            . (parts.Length > 1 ? "." parts[2] : "")
    }
    return s
}


; =====================================================================
;  AUTO-RELOAD  -  checks every 2 seconds whether templates.txt,
;  my-templates.txt, settings.ini or the team's shared file was saved,
;  and reloads if so (so a supervisor's change to the team file reaches
;  every PC as soon as OneDrive syncs it). Waits while a form or window
;  is open, and while settings.ini is missing (OneDrive can briefly
;  remove a file while it syncs - reloading then would start with no
;  settings). Any other file that goes missing is skipped until it's back.
; =====================================================================
StartWatching() {
    files := [TemplatesFile, MyTemplatesFile, SettingsFile]
    if Cfg["SharedTemplates"] != ""
        files.Push(Cfg["SharedTemplates"])
    if TeamProgramFile() != ""
        files.Push(TeamProgramFile())
    for f in files
        WatchTimes[f] := FileTimeOf(f)
    SetTimer CheckForEdits, 2000
}

FileTimeOf(f) {
    try return FileGetTime(f, "M")
    return ""
}

; Every watched file: Watchlog itself just wrote one (a Customize screen
; applied what it saved), so it notes the time instead of reloading over
; its own change (v3.21.0)
NoteOwnWrites() {
    for f in WatchTimes
        WatchTimes[f] := FileTimeOf(f)
}

CheckForEdits() {
    if IsObject(CurForm) || IsObject(SettingsWin) || IsObject(Picker) || IsObject(EditorWin)
        return
    ; settings.ini missing for a moment: wait for it to come back, since
    ; reloading without it would start over with no settings
    if !FileExist(SettingsFile)
        return
    for f, before in WatchTimes {
        now := FileTimeOf(f)
        ; Another file gone missing is probably mid-sync, so it's ignored -
        ; except my-templates.txt, which was deleted on purpose
        if now = "" && f != MyTemplatesFile
            continue
        if now != before {
            ReloadOnce()
            return
        }
    }
}

; Reloads once. If the new copy is slow to start, the 2-second check could
; ask again before it has closed this one, and two new copies then fight
; over it ("Could not close the previous instance").
ReloadOnce() {
    global ReloadAt
    if ReloadAt && A_TickCount - ReloadAt < 20000
        return
    ReloadAt := A_TickCount
    Reload
}


; =====================================================================
;  QUICK NOTES
;  Ctrl+Alt+Q = add a note
;  Ctrl+Alt+O = open all notes
; =====================================================================
; (set up by RegisterHotkeys, see HotkeyDefs)

QuickNote() {
    ib := InputBox("Type your note. Start with a tag like #todo, #incident or #idea:", "Quick Note", "w450 h120")
    if ib.Result != "OK" || Trim(ib.Value) = ""
        return
    note := Trim(ib.Value)
    if SaveNote(NotesFile, note) {
        Tip("Note saved", 1000)
        RefreshNotes()
        SetTitleMatchMode 2
        if WinExist("Quick Notes ahk_exe Notepad.exe")
            MsgBox "Quick Notes.md is open in Notepad. Your note IS saved, but that Notepad window still shows the old text.`n`nClose it and choose Don't save (saving it would write over your new note). Ctrl+Alt+O shows your notes without this problem.", "Quick Note", "Icon! 4096"
        return
    }
    ; Quick Notes.md is in OneDrive. If OneDrive isn't running, Windows can't
    ; open it, so the note goes in a file on this PC instead.
    backup := DataDir "\Quick Notes (this PC).md"
    if SaveNote(backup, note) {
        MsgBox "OneDrive isn't running, so Quick Notes.md couldn't be opened.`n`nYour note was saved on this PC instead:`n" backup, "Quick Note", "Icon!"
    } else {
        A_Clipboard := note
        MsgBox "Couldn't save the note anywhere, so it's on the clipboard. Paste it somewhere safe.", "Quick Note", "Icon!"
    }
}

; Adds a note under today's date. Returns false if the file can't be used.
SaveNote(file, note) {
    try {
        SplitPath file, , &dir
        if !DirExist(dir)
            DirCreate dir
        header := "## " FormatTime(, "yyyy-MM-dd (ddd)")
        existing := FileExist(file) ? FileRead(file) : ""
        entry := ""
        if !InStr(existing, header)
            entry .= (existing = "" ? "" : "`n") header "`n"
        entry .= "- " FormatTime(, "HH:mm") "  " note "`n"
        FileAppend entry, file, "UTF-8"
        return true
    }
    return false
}

; (set up by RegisterHotkeys, see HotkeyDefs)

; Ctrl+Alt+O: a window that reads the notes file fresh every time, so it
; can't show an old copy the way a Notepad tab left open does. Notes saved
; on this PC while OneDrive was off are moved into Quick Notes.md first.
ShowNotes() {
    global NotesWin
    MergeNotesBackup()
    if IsObject(NotesWin) {
        RefreshNotes()
        NotesWin.Show()
        return
    }
    g := WGui("+Resize", "Quick notes  -  v" VERSION)
    g.SetFont("s10", "Consolas")
    g.AddEdit("vText w560 r20 ReadOnly -WantReturn")
    g.SetFont("s10", "Segoe UI")
    g.AddButton("vNp w140 Default", "Open in Notepad").OnEvent("Click", OpenNp)
    g.AddButton("vCl x+4 w112", "Close").OnEvent("Click", CloseIt)
    g.OnEvent("Escape", CloseIt)
    g.OnEvent("Close", CloseIt)
    g.OnEvent("Size", (gui, mm, w, h) => mm = -1 ? 0 : (gui["Text"].Move(, , w - 20, h - 62), gui["Np"].Move(, h - 40), gui["Cl"].Move(, h - 40)))
    NotesWin := g
    RefreshNotes()
    g.Show()

    OpenNp(*) {
        CloseIt()
        Run 'notepad.exe "' NotesFile '"'
    }
    CloseIt(*) {
        global NotesWin
        NotesWin := ""
        g.Destroy()
    }
}

; Reloads the text in the notes window (if it's open) and shows the end
RefreshNotes() {
    if !IsObject(NotesWin)
        return
    text := ""
    try text := FileRead(NotesFile, "UTF-8")
    catch
        text := "(No notes yet. Ctrl+Alt+Q adds one.)"
    NotesWin["Text"].Value := StrReplace(StrReplace(text, "`r`n", "`n"), "`n", "`r`n")
    SendMessage 0x115, 7, 0, NotesWin["Text"].Hwnd   ; WM_VSCROLL, SB_BOTTOM
}

; Moves notes saved to the this-PC backup file into Quick Notes.md
MergeNotesBackup() {
    backup := DataDir "\Quick Notes (this PC).md"
    if !FileExist(backup)
        return
    try {
        text := FileRead(backup, "UTF-8")
        if Trim(text, " `r`n") != ""
            FileAppend "`n" Trim(text, "`r`n") "`n", NotesFile, "UTF-8"
        FileDelete backup
        Activity("Quick notes: moved the notes saved on this PC into Quick Notes.md")
    }
}


; =====================================================================
;  CALL PAD  (v3.12.0)
;  Numpad +  (or Ctrl+Alt+N) = a small pad to jot a phone call into, with
;  one hand. It opens with the cursor in the box and stamps the time of
;  your first key. Esc hides it (the text stays), Ctrl+Enter makes a log
;  from it: the log forms then open with the machine, table, amount and
;  alert # already filled in from what you jotted ("from your call pad").
;  Nothing is guessed: if you jotted two different machines, the box stays
;  empty. The text is kept on this PC only (never in settings.ini or the
;  shared folder) and is wiped by New call and at end of shift.
;  Casino autocorrect (autocorrect.txt) fixes slang and acronyms as you
;  type, in the pad and in the log form boxes. Ctrl+Z undoes a fix.
;  [CallPad] Key=off frees the + key; Autocorrect=no turns the fixes off.
; =====================================================================
#HotIf CallPadKeyOn()
NumpadAdd:: ShowCallPad()
#HotIf
; (set up by RegisterHotkeys, see HotkeyDefs)

#HotIf CallPadActive()
^Enter:: CallPadMakeLog()
^NumpadEnter:: CallPadMakeLog()
#HotIf
; Numpad Enter alone on the pad makes the log too, when settings.ini says
; [CallPad] NumpadEnterMakesLog=yes (off: it starts a new line, as Enter does)
#HotIf CallPadActive() && Cfg.Has("PadNumpadEnter") && Cfg["PadNumpadEnter"]
NumpadEnter:: CallPadMakeLog()
#HotIf

; The + key only opens the pad while you're in some other program, so it
; still types a + in Watchlog's own boxes. Shift+ or Ctrl+ with it types a +.
CallPadKeyOn() => Cfg.Has("PadKey") && Cfg["PadKey"] && !WinActive("ahk_pid " DllCall("GetCurrentProcessId"))
CallPadActive() => IsObject(CallPadWin) && WinActive("ahk_id " CallPadWin.Hwnd)

ShowCallPad() {
    global CallPadWin, CallPadTarget
    if !WinActive("ahk_pid " DllCall("GetCurrentProcessId"))
        CallPadTarget := WinExist("A")
    if IsObject(CallPadWin) {
        if WinActive("ahk_id " CallPadWin.Hwnd) {
            CallPadHide()
            return
        }
        LoadAutocorrect()
        CallPadWin.Show()
        WinActivate "ahk_id " CallPadWin.Hwnd
        CallPadWin["Pad"].Focus()
        return
    }
    LoadCallPad()
    LoadAutocorrect()
    g := WGui("+AlwaysOnTop +ToolWindow", "Call pad  -  v" VERSION)
    g.MarginX := 12, g.MarginY := 10
    g.SetFont("s10 c606060", "Segoe UI")
    g.AddText("vStamp w290", "")
    g.AddButton("vEarlier x+6 yp-5 w184", "Earlier calls this shift").OnEvent("Click", Earlier)
    g.SetFont("s12 c000000", "Segoe UI")
    ed := g.AddEdit("vPad xm w480 r10 Multi WantReturn", PadText)
    g.SetFont("s10", "Segoe UI")
    g.AddButton("vLog xm w150", "Make a log (Ctrl+Enter)").OnEvent("Click", (*) => CallPadMakeLog())
    g.AddButton("x+6 yp w80", "Copy all").OnEvent("Click", CopyAll)
    g.AddButton("x+6 yp w130", "Paste into window").OnEvent("Click", PasteInto)
    g.AddButton("x+6 yp w100", "New call").OnEvent("Click", NewCall)
    g.SetFont("s9 c707070")
    g.AddText("xm w480", "Esc hides the pad and keeps the text. The + key brings it back.")
    ed.OnEvent("Change", PadChanged)
    g.OnEvent("Escape", (*) => CallPadHide())
    g.OnEvent("Close", (*) => (CallPadHide(), true))
    CallPadWin := g
    ShowStamp()
    g.Show()
    WinActivate "ahk_id " g.Hwnd
    ed.Focus()
    ; cursor at the end of what is already there
    SendMessage 0xB1, StrLen(ed.Value), StrLen(ed.Value), ed.Hwnd

    PadChanged(*) {
        global PadText, PadStart, PadStamp, PadKeys
        AutoFixEdit(ed)
        PadKeys += Abs(StrLen(ed.Value) - StrLen(PadText))
        PadText := ed.Value
        PadStamp := A_TickCount
        if PadStart = "" && Trim(PadText) != ""
            PadStart := FormatTime(, "HH:mm")
        ShowStamp()
        SetTimer SaveCallPad, -700
    }
    ShowStamp() {
        g["Stamp"].Text := PadStart != "" ? "Call started " PadStart : "Type while you talk. The time is stamped at your first key."
    }
    CopyAll(*) {
        if Trim(PadText) = "" {
            Tip("Nothing on the pad yet")
            return
        }
        A_Clipboard := PadText
        Tip("Copied. Paste it with Ctrl+V.")
    }
    PasteInto(*) {
        if Trim(PadText) = ""
            return
        CallPadHide()
        Paste(PadText)
    }
    NewCall(*) {
        global PadText, PadStart, PadKeys
        PadPush()
        PadText := "", PadStart := "", PadKeys := 0
        ed.Value := ""
        ShowStamp()
        SaveCallPad()
        ed.Focus()
    }
    Earlier(*) {
        m := Menu()
        if !PadHistory.Length {
            m.Add("(no earlier calls this shift)", (*) => 0)
            m.Disable("1&")
        }
        for i, h in PadHistory {
            first := StrReplace(StrReplace(SubStr(Trim(h.text), 1, 40), "`r"), "`n", " ")
            m.Add(h.start "  " first, LoadOld.Bind(i))
        }
        m.Show()
    }
    LoadOld(i, *) {
        global PadText, PadStart, PadStamp, PadKeys
        h := PadHistory.RemoveAt(i)
        PadPush()
        PadText := h.text, PadStart := h.start, PadKeys := h.keys, PadStamp := A_TickCount
        ed.Value := PadText
        ShowStamp()
        SaveCallPad()
        ed.Focus()
    }
}

; Puts the current call on the list of earlier calls (if there is one)
PadPush() {
    global PadHistory
    if Trim(PadText) = ""
        return
    PadHistory.InsertAt(1, {start: PadStart != "" ? PadStart : "--:--", text: PadText, keys: PadKeys})
    while PadHistory.Length > 8
        PadHistory.Pop()
}

CallPadHide() {
    if !IsObject(CallPadWin)
        return
    CallPadWin.Hide()
    if CallPadTarget
        ReturnTo(CallPadTarget)
}

; Ctrl+Enter / "Make a log": the call goes on the clipboard and the pad hides.
; Then type any log trigger: its form reads the saved call and fills its
; boxes. When that log is inserted the call moves to Earlier calls and the
; next Numpad + gives a fresh pad.
CallPadMakeLog() {
    if Trim(PadText) = "" {
        Tip("Nothing on the pad yet")
        return
    }
    A_Clipboard := PadText
    if IsObject(CallPadWin)
        CallPadWin.Hide()
    if CallPadTarget
        ReturnTo(CallPadTarget)
    ; "count" alone on the pad stamps the next count sheet line (v3.39.0)
    if RegExMatch(Trim(PadText, " `t`r`n"), "i)^count$") {
        padTarget := CallPadTarget
        CallPadUsed()
        ScLoad()
        if ScLines.Length && ScNext()
            ScStamp(0, padTarget)
        else
            ShowCountSheet()
        return
    }
    ; a code word first on the pad (fill 205 5.5) runs that log now (v3.26.0)
    global PadShort
    sc := PadShortcut(PadText)
    if IsObject(sc) {
        for t in TemplateList
            if t.trig = sc.trig {
                PadShort := sc
                RunTemplate(t.text, t.name != "" ? t.name : t.trig, t.repeat, t.trig, t.fill)
                PadShort := ""
                return
            }
    }
    Tip("Call saved. Now type the trigger of the log (like `;jack) and it fills in the boxes.", 3500)
}

; A log that used the call has been inserted: the call goes to the earlier
; calls and the pad is empty for the next one
CallPadUsed() {
    global PadText, PadStart, PadKeys
    PadPush()
    PadText := "", PadStart := "", PadKeys := 0
    if IsObject(CallPadWin) {
        try CallPadWin["Pad"].Value := ""
        try CallPadWin["Stamp"].Text := "Type while you talk. The time is stamped at your first key."
    }
    SaveCallPad()
}

; The pad text is saved a moment after you stop typing, so a reload or a
; crash can't lose a call. Files are on this PC only.
SaveCallPad() {
    try {
        if !DirExist(DataDir)
            DirCreate DataDir
        if Trim(PadText) = "" {
            try FileDelete CallPadFile
        } else {
            f := FileOpen(CallPadFile, "w", "UTF-8")
            f.Write(PadStart "|" PadKeys "`n" PadText)
            f.Close()
        }
        if !PadHistory.Length {
            try FileDelete CallHistFile
        } else {
            out := ""
            for h in PadHistory
                out .= "@@@@ " h.start "|" h.keys "`n" StrReplace(h.text, "@@@@", "@@@") "`n"
            f := FileOpen(CallHistFile, "w", "UTF-8")
            f.Write(out)
            f.Close()
        }
    }
}

; Reads the saved pad once. Files older than 14 hours are from an earlier
; shift and are thrown away.
LoadCallPad() {
    global CallPadLoaded, PadText, PadStart, PadStamp, PadHistory, PadKeys
    if CallPadLoaded
        return
    CallPadLoaded := true
    for file in [CallPadFile, CallHistFile] {
        if FileExist(file) && DateDiff(A_Now, FileGetTime(file, "M"), "Hours") >= 14
            try FileDelete file
    }
    try {
        if FileExist(CallPadFile) {
            t := FileRead(CallPadFile, "UTF-8")
            nl := InStr(t, "`n")
            head := StrSplit(nl ? SubStr(t, 1, nl - 1) : "", "|")
            PadStart := head.Length ? head[1] : ""
            PadKeys := head.Length > 1 && IsInteger(head[2]) ? Integer(head[2]) : 0
            PadText := nl ? SubStr(t, nl + 1) : t
            ; keep the call's real age (forms only use a call jotted in the last 90 minutes)
            PadStamp := A_TickCount - DateDiff(A_Now, FileGetTime(CallPadFile, "M"), "Seconds") * 1000
        }
    }
    try {
        if FileExist(CallHistFile) {
            PadHistory := []
            for chunk in StrSplit(FileRead(CallHistFile, "UTF-8"), "@@@@ ") {
                if Trim(chunk) = ""
                    continue
                nl := InStr(chunk, "`n")
                head := StrSplit(SubStr(chunk, 1, nl - 1), "|")
                PadHistory.Push({start: head[1], keys: head.Length > 1 && IsInteger(head[2]) ? Integer(head[2]) : 0, text: RTrim(SubStr(chunk, nl + 1), "`r`n")})
            }
        }
    }
}

; End of shift: the pad and the earlier calls are wiped
CallPadEndShift() {
    global PadText, PadStart, PadHistory, PadKeys
    PadText := "", PadStart := "", PadHistory := [], PadKeys := 0
    try FileDelete CallPadFile
    try FileDelete CallHistFile
    if IsObject(CallPadWin) {
        try CallPadWin["Pad"].Value := ""
        try CallPadWin["Stamp"].Text := "Type while you talk. The time is stamped at your first key."
    }
}

; ---- Reading the pad for the log forms ------------------------------
; Looks for a machine (B1410, NRT2, ATM3), a table from the @tables list,
; a dollar amount ($4,000 or 4k) and an 8-digit alert #. A value is only
; used when the pad holds exactly one of that kind. Expires after 90
; minutes without typing on the pad.
PadHints() {
    if IsObject(PadShort) && IsObject(PadShort.hints)
        return PadShort.hints
    hints := Map()
    if Trim(PadText) = "" || A_TickCount - PadStamp > 5400000
        return hints
    text := PadText
    found := Map()
    pos := 1
    while p := RegExMatch(text, "i)(?<![A-Za-z0-9])((?:[A-Za-z]\d{3,5})|(?:NRT|ATM)\d)(?![A-Za-z0-9])", &m, pos) {
        found[StrUpper(m[1])] := true
        pos := p + m.Len
    }
    if found.Count = 1
        for k in found
            hints["machine"] := k
    found := Map()
    if Lists.Has("tables") {
        for it in Lists["tables"]
            if RegExMatch(text, "i)(?<![A-Za-z0-9])" it "(?![A-Za-z0-9])")
                found[it] := true
    }
    if found.Count = 1
        for k in found
            hints["table"] := k
    found := Map()
    pos := 1
    while p := RegExMatch(text, "(?<![\w.])\$\s?(\d[\d,]*(?:\.\d+)?)(k?)(?![\w])", &m, pos) {
        found[PadMoney(m[1], m[2])] := true
        pos := p + m.Len
    }
    pos := 1
    while p := RegExMatch(text, "i)(?<![\w.$,])(\d[\d,]*(?:\.\d+)?)\s?(k)(?![\w])", &m, pos) {
        found[PadMoney(m[1], m[2])] := true
        pos := p + m.Len
    }
    if found.Count = 1
        for k in found
            hints["money"] := k
    found := Map()
    pos := 1
    while p := RegExMatch(text, "(?<!\d)\d{8}(?!\d)", &m, pos) {
        found[m[0]] := true
        pos := p + m.Len
    }
    if found.Count = 1
        for k in found
            hints["alert"] := k
    shorthand := PadParse(text)
    if shorthand.fills.Length
        hints["fills"] := shorthand.fills
    if IsObject(shorthand.jack)
        hints["jack"] := shorthand.jack
    return hints
}

; Shorthand lines on the pad, one per line:
;   n3 190800 bvs         a machine fill: NRT3, 190,800, note (BVs)
;   a1 100000             ATM1, 100,000   (NRT1-4, ATM1-5)
;   c2102 11421.11 win 3 cash   a jackpot: machine, amount, window #
; Returns the fills (a list) and the jackpot (only when there is exactly one).
PadParse(text) {
    fills := [], jacks := []
    for line in StrSplit(text, "`n", "`r") {
        line := Trim(line)
        if line = ""
            continue
        if RegExMatch(line, "i)^(n|nrt|a|atm)\s*(\d)\s+\$?\d") {
            ; v3.38.2: several machines on one line (n1 100000 n2 50000 bvs a1 20000)
            ; are split up, so each machine is its own fill line in the log
            for part in PadSplitFills(line) {
                if !RegExMatch(part, "i)^(n|nrt|a|atm)\s*(\d)\s+\$?(\d[\d,]*(?:\.\d+)?)(k?)(?![\w.])\s*(.*)$", &m)
                    continue
                nrt := SubStr(StrLower(m[1]), 1, 1) = "n"
                if m[2] >= 1 && m[2] <= (nrt ? 4 : 5)
                    fills.Push({machine: (nrt ? "NRT" : "ATM") m[2], amount: PadMoney(m[3], m[4]), note: PadNote(m[5])})
            }
        } else if RegExMatch(line, "i)^([A-Za-z]\d{3,5})\s+\$?(\d[\d,]*(?:\.\d+)?)(k?)\s+w(?:in(?:dow)?)?\.?\s*#?(\d+)\b", &m) {
            jacks.Push({machine: StrUpper(m[1]), amount: Under10k(PadMoney(m[2], m[3])), window: m[4]})
        }
    }
    return {fills: fills, jack: jacks.Length = 1 ? jacks[1] : ""}
}

; A shorthand line on the pad that starts with a code word (v3.26.0):
;   fill 205 5.5          table fill (5.5 = $5,500; 5k = $5,000; 500 = $500)
;   open 201 202 203      tables opened      201 auto   tables auto-closed
;   jack c2102 11421.11 w3 cash [2130]      bv c2102 4471 full      account 123456
; Any other template's code word first (cards ry301) just opens that form
; with the pad filled in. Returns "" when the first line isn't one.
; hints.go = the line had everything, so the log is made without the form.
PadShortcut(text) {
    line := ""
    for l in StrSplit(text, "`n", "`r") {
        l := Trim(l)
        if l != "" {
            line := l
            break
        }
    }
    if line = ""
        return ""
    words := StrSplit(RegExReplace(line, "\s+", " "), " ")
    code := StrLower(words[1])
    rest := []
    known := Map("fill", 1, "open", 1, "auto", 1, "jack", 1, "bv", 1, "account", 1, "mfill", 1, "opening", 1)
    srcText := text
    ; v3.38.0: your own short names from the @alias list in templates.txt
    ; (@alias = cc=cards | med=medical): the alias stands for the code word
    alias := ListMapGet("alias", code)
    if alias != ""
        code := StrLower(LTrim(Trim(alias), ";"))
    if code = "opening"
        code := "open"
    if known.Has(code) {
        loop words.Length - 1
            rest.Push(words[A_Index + 1])
        if code = "mfill"
            srcText := RegExReplace(text, "i)^\s*\S+\s*", "")
    } else if words.Length > 1 && StrLower(words[words.Length]) = "auto" {
        code := "auto"
        loop words.Length - 1
            rest.Push(words[A_Index])
    } else if (sh := PadParse(text)).fills.Length {
        ; the older shorthand with no code word: n3 190800 bvs  = machine fill
        code := "mfill"
    } else if IsObject(sh.jack) {
        ; c2102 11421.11 win 3 cash  = jackpot
        code := "jack"
        for w in words
            rest.Push(w)
    } else {
        ; v3.38.0: any other code word first on the pad. The words after it fill
        ; that log's boxes in order (see PadWords); when every box is filled the
        ; log goes in with no form. No words = the form, filled from the pad as before.
        for t in TemplateList
            if t.trig = ";" code {
                if words.Length = 1
                    return {trig: t.trig, hints: ""}
                loop words.Length - 1
                    rest.Push(words[A_Index + 1])
                return {trig: t.trig, hints: Map("go", false, "words", rest, "generic", true)}
            }
        return ""
    }
    trig := ";" code
    hints := Map("go", false)
    if code = "fill" {
        rows := [], ok := rest.Length >= 2 && Mod(rest.Length, 2) = 0
        loop rest.Length // 2 {
            t := PadTable(rest[2 * A_Index - 1]), a := PadAmount(rest[2 * A_Index], true)
            if t = "" || a = ""
                ok := false
            else
                rows.Push({table: t, amount: a})
        }
        hints["rows"] := rows, hints["go"] := ok && rows.Length > 0
    } else if (code = "open" || code = "auto") && PadOpenClose(rest, code, &opened, &closed) {
        ; "open 202 closing 204": one log for both (v3.35.1, the ;oc form)
        trig := ";oc"
        hints["opened"] := opened, hints["closed"] := closed
        hints["go"] := true
    } else if code = "open" || code = "auto" {
        rows := [], ok := rest.Length > 0
        for w in rest {
            t := PadTable(w)
            if t = ""
                ok := false
            else
                rows.Push({table: t})
        }
        hints["rows"] := rows, hints["go"] := ok && rows.Length > 0
    } else if code = "jack" {
        machine := "", amount := "", window := "", time := "", paid := "", afterWin := false
        k := 1
        while k <= rest.Length {
            w := rest[k]
            if machine = "" && RegExMatch(w, "^[A-Za-z]\d{3,5}$") {
                machine := StrUpper(w)
            } else if window = "" && RegExMatch(w, "i)^w(?:in(?:dow)?)?\.?#?(\d*)$", &m) {
                if m[1] != ""
                    window := m[1]
                else if k < rest.Length && RegExMatch(rest[k + 1], "^#?(\d+)$", &m2)
                    window := m2[1], k += 1
                afterWin := true
            } else if afterWin && time = "" && RegExMatch(w, "^(\d{4}|\d{1,2}:\d\d)$") {
                time := w
            } else if paid = "" && RegExMatch(w, "i)^(cash|cheque|check|chq)$") {
                ; how it was paid (v3.33.0): cash = all cash, cheque/chq = by cheque
                paid := StrLower(w) = "cash" ? "all cash" : "by cheque"
            } else if amount = "" && RegExMatch(w, "^\$?[\d,]+(?:\.\d+)?k?$") {
                amount := Under10k(PadAmount(w))   ; 12 = 12,000 (v3.33.1)
            }
            k += 1
        }
        if machine != "" && amount != "" && window != "" {
            hints["jack"] := {machine: machine, amount: amount, window: window}
            hints["machine"] := machine
            if time != ""
                hints["time"] := time
            if paid != ""
                hints["paid"] := paid
            hints["expect"] := 3 + (time != "" ? 1 : 0) + (paid != "" ? 1 : 0)
            hints["go"] := true
        }
    } else if code = "bv" {
        machine := "", asset := "", reason := ""
        for w in rest {
            if machine = "" && RegExMatch(w, "^[A-Za-z]\d{3,5}$")
                machine := StrUpper(w)
            else if asset = "" && RegExMatch(w, "^\d{3,}$")
                asset := w
            else if reason = "" && RegExMatch(w, "i)^f")
                reason := "Full"
            else if reason = "" && RegExMatch(w, "i)^d")
                reason := "Defective"
        }
        if machine != ""
            hints["machine"] := machine
        if asset != ""
            hints["asset"] := asset
        if reason != ""
            hints["reason"] := reason
        hints["expect"] := 3
        hints["go"] := machine != "" && asset != "" && reason != ""
    } else if code = "mfill" {
        fills := PadParse(srcText).fills
        if fills.Length
            hints["fills"] := fills, hints["go"] := true
    } else if code = "account" {
        if rest.Length && RegExMatch(rest[1], "^\d{3,}$") {
            hints["account"] := rest[1]
            hints["expect"] := 1
            hints["go"] := true
        }
    }
    return {trig: trig, hints: hints}
}

; v3.38.2: one pad line holding several machine fills, cut into one piece
; per machine: "n1 100000 bvs, n2 50000 and a1 20000" -> "n1 100000 bvs",
; "n2 50000", "a1 20000". A new piece starts wherever a machine (n1-n4,
; nrt1, a1-a5, atm1) is followed by an amount. Commas, "and", "&", "+" and
; ";" between machines are dropped. One machine on the line = one piece.
PadSplitFills(line) {
    starts := [], pos := 1
    while p := RegExMatch(line, "i)(?<![\w/$.])(?:nrt|atm|n|a)\s*\d\s+\$?\d", &m, pos) {
        starts.Push(p)
        pos := p + m.Len
    }
    parts := []
    if !starts.Length || starts[1] != 1
        starts.InsertAt(1, 1)
    for i, st in starts {
        piece := i < starts.Length ? SubStr(line, st, starts[i + 1] - st) : SubStr(line, st)
        piece := RegExReplace(Trim(piece), "i)(?:\s*(?:,|;|&|\+|\band\b))+$", "")
        piece := Trim(piece, " `t,;")
        if piece != ""
            parts.Push(piece)
    }
    return parts
}

; "5.5" -> 5500, "5k" -> 5000, "11421.11" -> 11421.11. small = a plain number
; under 100 counts as thousands too (table fills: 5.5 is $5,500)
PadAmount(tok, small := false) {
    t := StrReplace(StrReplace(tok, "$"), ",")
    if !RegExMatch(t, "i)^(\d+(?:\.\d+)?)(k?)$", &m)
        return ""
    v := m[1] + 0
    if m[2] != "" || (small && v < 100)
        v *= 1000
    return v = Floor(v) ? String(Integer(v)) : Format("{:.2f}", v)
}

; "open 202 closing 204" / "open 202 204 auto" / "auto 204 open 202" (v3.35.1):
; rest = the words after the code word. Both kinds present -> the tables to
; open and to close, and true. Anything else (only one kind) -> false.
PadOpenClose(rest, code, &opened, &closed) {
    opened := [], closed := []
    cur := code = "auto" ? "closed" : "opened"
    sawOpen := cur = "opened", sawClose := cur = "closed"
    for w in rest {
        lw := StrLower(w)
        if RegExMatch(lw, "^(open|opening|opened)$") {
            cur := "opened", sawOpen := true
            continue
        }
        if RegExMatch(lw, "^(auto|close|closing|closed)$") {
            cur := "closed", sawClose := true
            continue
        }
        t := PadTable(w)
        if t = ""
            return false
        (cur = "opened" ? opened : closed).Push(t)
    }
    return sawOpen && sawClose && opened.Length > 0 && closed.Length > 0
}

; A table typed as 205, bj205 or BJ205 -> the table in the @tables list ("" if none or two match)
PadTable(tok) {
    if !Lists.Has("tables")
        return ""
    hit := ""
    for it in Lists["tables"] {
        if StrLower(it) = StrLower(tok)
            return it
        if RegExMatch(tok, "^\d+$") && RegExMatch(it, "^\D*" tok "$") {
            if hit != ""
                return ""
            hit := it
        }
    }
    return hit
}

; The words after an amount on a fill line, as the note in brackets
PadNote(words) {
    r := StrLower(Trim(RegExReplace(words, "[()]")))
    if r = ""
        return ""
    if InStr(r, "div") || r = "bvd"
        return "BVs/Divert"
    if r = "bv" || r = "bvs"
        return "BVs"
    return Trim(RegExReplace(words, "[()]"))
}

PadMoney(num, k) {
    v := StrReplace(num, ",") + 0
    if k != ""
        v *= 1000
    return v = Floor(v) ? String(Integer(v)) : Format("{:.2f}", v)
}

; Fills the form boxes the pad has an answer for and marks them. Returns
; how many boxes it filled, and for a machine fill form the rows to enter
; (FormPaste adds each one with "Add another").
PadFill(fields, ctrls, labs, hints, marks) {
    n := 0
    hasBuyIn := false, hasWindow := false
    for f in fields {
        if f.key = "Buy-in"
            hasBuyIn := true
        else if RegExMatch(StrLower(f.key), "^window")
            hasWindow := true
    }
    ; a machine fill form (;mfill): a Machine list holding the fill machines
    fills := hints.Has("fills") ? hints["fills"] : []
    if fills.Length {
        for f in fields
            if StrLower(f.key) = "machine" && f.HasOwnProp("items") && HasVal(f.items, fills[1].machine)
                return {n: 0, rows: fills}
    }
    ; a table fill / opening / auto-close from a shorthand line: one row per table
    rows := hints.Has("rows") ? hints["rows"] : []
    if rows.Length {
        for f in fields
            if RegExMatch(StrLower(f.key), "^table")
                return {n: 0, rows: rows}
    }
    jack := hints.Has("jack") && hasWindow ? hints["jack"] : ""
    for i, f in fields {
        kind := f.HasOwnProp("kind") ? f.kind : ""
        if f.HasOwnProp("after")
            continue        ; worked out from its own box (v3.40.1)
        if kind = "time" && hints.Has("time") {
            ctrls[i].Value := hints["time"]
            labs[i].Text := f.label "  (from your call pad)"
            marks[i] := true
            n += 1
            continue
        }
        if f.HasOwnProp("alertCopy") || f.HasOwnProp("matchCopy") || kind = "time"
            continue
        k := StrLower(f.key)
        val := ""
        if InStr(k, "machine")
            val := IsObject(jack) ? jack.machine : hints.Get("machine", "")
        else if RegExMatch(k, "^table")
            val := hints.Get("table", "")
        else if (k = "amount" && !hasBuyIn) || k = "tito value"
            val := IsObject(jack) ? jack.amount : hints.Get("money", "")
        else if RegExMatch(k, "^alert #")
            val := hints.Get("alert", "")
        else if RegExMatch(k, "^asset #")
            val := hints.Get("asset", "")
        else if k = "reason"
            val := hints.Get("reason", "")
        else if RegExMatch(k, "^account #")
            val := hints.Get("account", "")
        else if RegExMatch(k, "^window") && IsObject(jack)
            val := jack.window
        else if k = "paid"
            val := hints.Get("paid", "")
        if val = ""
            continue
        if PadPut(f, ctrls[i], val) {
            labs[i].Text := f.label "  (from your call pad)"
            marks[i] := true
            n += 1
        }
    }
    return {n: n, rows: []}
}

; v3.38.0: shorthand for EVERY code word. The words typed after the code
; word go into the form's boxes in order, skipping boxes that already have
; something (a time that is "now", a copied number, a box the pad filled):
;   cards 205              Table = BJ205 (a number picks the item ending in it)
;   medical guest buffet   Who = guest, Location = buffet
;   interior sup           Rank = Supervisor (the start of an item, or of a
;                          word in it, is enough; 2 = the second item)
;   ct 5.5 10              two money boxes (@alias = ct=counttables)
; The last plain box takes all the words that are left ("... main entrance").
; A word that doesn't fit a pick-only list or a money/time box stops the
; filling there, so the form opens with what fitted. complete = every box
; has something and no word was left over: the log goes in with no form.
PadWords(fields, ctrls, labs, words, marks) {
    n := 0, wi := 1, stopped := false
    ; which boxes can still take a word, and the last plain one among them
    lastPlain := 0
    for i, f in fields {
        if marks.Has(i) || PadSkipBox(f, ctrls[i])
            continue
        if !f.HasOwnProp("items") && !(f.HasOwnProp("kind") && f.kind != "")
            lastPlain := i
    }
    for i, f in fields {
        if wi > words.Length || stopped
            break
        if marks.Has(i) || PadSkipBox(f, ctrls[i])
            continue
        kind := f.HasOwnProp("kind") ? f.kind : ""
        w := words[wi]
        val := ""
        if f.HasOwnProp("items") {
            hit := PadMatchItem(f.items, w)
            if hit
                val := f.items[hit]
            else if kind = "list" {
                stopped := true          ; a pick-only list: nothing fits
                break
            } else
                val := w                 ; pick or type: typed as is
        } else if kind = "money" {
            val := PadAmount(w)
            if val = "" {
                stopped := true
                break
            }
        } else if kind = "time" {
            if !RegExMatch(w, "^(\d{3,4}|\d{1,2}:\d\d)$") {
                stopped := true
                break
            }
            val := w
        } else if kind = "percent" {
            if !RegExMatch(w, "^\d{1,3}(\.\d+)?%?$") {
                stopped := true
                break
            }
            val := RTrim(w, "%")
        } else if i = lastPlain {
            ; the last plain box takes everything that is left
            val := w
            while wi < words.Length
                val .= " " words[++wi]
        } else
            val := w
        if PadPut(f, ctrls[i], val) {
            labs[i].Text := f.label "  (from your call pad)"
            marks[i] := true
            n += 1
            wi += 1
        } else {
            stopped := true
            break
        }
    }
    leftover := wi <= words.Length
    complete := !leftover
    if complete {
        for i, f in fields {
            if marks.Has(i)
                continue
            if PadSkipBox(f, ctrls[i])
                continue        ; already has a value of its own (time now, next step, copied)
            complete := false   ; an empty box, or a list nobody picked from
            break
        }
    }
    return {n: n, complete: complete}
}

; A box that already has what it needs, so a shorthand word is not for it:
; a time that is "now", a copied alert # or match %, a "next"/"saved"/"last"
; box with a value, a list with one item or one found in the copied text.
PadSkipBox(f, c) {
    if f.HasOwnProp("onlyBox") && !c.Visible
        return true         ; hidden "only" box (v3.40.2)
    if f.HasOwnProp("after")
        return true         ; worked out from another box, never typed (v3.40.1)
    if f.HasOwnProp("recall")
        return true         ; filled from memory, or left for you: never a shorthand word (v3.40.0)
    kind := f.HasOwnProp("kind") ? f.kind : ""
    if f.HasOwnProp("items") {
        if f.items.Length = 1 || f.HasOwnProp("nextStep") || f.HasOwnProp("savedVal")
            return true
        if f.HasOwnProp("fromCopy") && f.HasOwnProp("choose") && f.choose
            return true
        return false
    }
    if kind = "time" && f.HasOwnProp("def") && f.def != ""
        return true
    ; a plain box that already has something (last, saved, clip, a copied
    ; alert # or match %): that value stands
    return Trim(c.Text) != ""
}

; Which list item a shorthand word means (0 = none): the whole item, the
; item ending in the digits typed (202 = FB202), the only item starting
; with it, the only item with a word starting with it, or its number in
; the list (2 = the second item).
PadMatchItem(items, w) {
    lw := StrLower(w)
    for j, it in items
        if StrLower(it) = lw
            return j
    if RegExMatch(w, "^\d+$") {
        hits := []
        for j, it in items
            if RegExMatch(it, "^\D*" w "$")
                hits.Push(j)
        if hits.Length = 1
            return hits[1]
    }
    hits := []
    for j, it in items
        if InStr(StrLower(it), lw) = 1
            hits.Push(j)
    if hits.Length = 1
        return hits[1]
    if hits.Length > 1
        return 0
    for j, it in items
        for part in StrSplit(it, " ")
            if part != "" && InStr(StrLower(part), lw) = 1 && !IndexOf(hits, j)
                hits.Push(j)
    if hits.Length = 1
        return hits[1]
    if !hits.Length && RegExMatch(w, "^\d+$") && Integer(w) >= 1 && Integer(w) <= items.Length
        return Integer(w)
    return 0
}

; Puts a value in one box. A list you must pick from only takes an item it has.
PadPut(f, c, val) {
    kind := f.HasOwnProp("kind") ? f.kind : ""
    if kind = "list" {
        hit := 0
        for j, it in f.items
            if StrLower(it) = StrLower(val)
                hit := j
        if !hit
            return false
        c.Choose(hit)
    } else if f.HasOwnProp("items") {
        c.Text := val
    } else {
        if Trim(c.Text) != ""
            return false
        c.Value := val
    }
    return true
}

; One shorthand fill row (machine, amount, note) into a machine fill form
PadSetRow(fields, ctrls, labs, row, marks) {
    for i, f in fields {
        k := StrLower(f.key)
        val := ""
        if k = "machine" && row.HasOwnProp("machine")
            val := row.machine
        else if RegExMatch(k, "^table") && row.HasOwnProp("table")
            val := row.table
        else if k = "amount" && row.HasOwnProp("amount")
            val := row.amount
        else if k = "note" && row.HasOwnProp("note")
            val := row.note
        if val = ""
            continue
        c := ctrls[i]
        if f.HasOwnProp("items") {
            if PadPut(f, c, val) {
                labs[i].Text := f.label "  (from your call pad)"
                marks[i] := true
            }
        } else {
            c.Value := val
            labs[i].Text := f.label "  (from your call pad)"
            marks[i] := true
        }
    }
}

; ---- Casino autocorrect ---------------------------------------------
; autocorrect.txt (in the Watchlog folder, made from the built-in list
; the first time you choose Advanced > Edit the autocorrect list). One
; fix per line:  what you type = what it becomes. Lines starting with # are
; notes. A fix happens when you finish a word with a space, Enter or
; punctuation, never in the middle of a word.
LoadAutocorrect() {
    global AutoMap, AutoStamp
    AutoAddNewWords()
    stamp := ""
    try stamp := FileGetTime(AutoFile, "M")
    if stamp = AutoStamp
        return
    AutoStamp := stamp
    AutoMap := Map()
    AutoMap.CaseSense := false
    if !Cfg["Autocorrect"]
        return
    text := AutoDefault()
    if stamp != ""
        try text := FileRead(AutoFile, "UTF-8")
    for line in StrSplit(text, "`n", "`r") {
        line := Trim(line)
        if line = "" || SubStr(line, 1, 1) = "#"
            continue
        eq := InStr(line, "=")
        if !eq
            continue
        wrong := Trim(SubStr(line, 1, eq - 1))
        right := Trim(SubStr(line, eq + 1))
        if wrong != "" && right != "" && !InStr(wrong, " ")
            AutoMap[wrong] := right
    }
}

; Call from an Edit's Change event: if the word just finished is in the
; list, swap it. Uses the Edit's own undo, so Ctrl+Z puts the old word back.
AutoFixEdit(ctrl, *) {
    static busy := false
    if busy
        return
    ; picks up a saved change to autocorrect.txt (checked at most once a second)
    static checked := 0
    if A_TickCount - checked > 1000 {
        checked := A_TickCount
        LoadAutocorrect()
    }
    if !AutoMap.Count
        return
    ; a combo box keeps its typing in a child Edit
    hw := ctrl.Hwnd
    if ctrl.Type = "ComboBox" {
        hw := DllCall("FindWindowEx", "Ptr", hw, "Ptr", 0, "Str", "Edit", "Ptr", 0, "Ptr")
        if !hw
            return
    }
    sel := Buffer(8, 0)
    SendMessage 0xB0, sel.Ptr, sel.Ptr + 4, hw        ; EM_GETSEL
    caret := NumGet(sel, 4, "UInt")
    if caret < 2
        return
    ; The Edit counts a line break as 2 characters (CR+LF); work on a copy
    ; with single-character breaks and convert the position
    text := StrReplace(ctrl.Text, "`r`n", "`n")
    pos := caret
    Loop 5 {
        part := SubStr(text, 1, pos)
        np := caret - (StrLen(part) - StrLen(StrReplace(part, "`n")))
        if np = pos
            break
        pos := np
    }
    ch := SubStr(text, pos, 1)
    if ch = "" || !InStr(" `t`n.,;:!?)", ch)
        return
    wordEnd := pos - 1
    if wordEnd < 1 || !RegExMatch(SubStr(text, 1, wordEnd), "([\p{L}\d'-]+)$", &m)
        return
    word := m[1]
    if AutoMap.Has(word) {
        rep := AutoMap[word]
    } else if RegExMatch(word, "i)^(.{2,})s$", &pl) && AutoMap.Has(pl[1]) {
        rep := AutoMap[pl[1]] "s"       ; titos -> TITOs, handpays -> hand pays
    } else
        return
    if rep == word
        return
    ; a capital at the start of the typed word carries over to a lower-case fix
    if RegExMatch(word, "^\p{Lu}") && RegExMatch(rep, "^\p{Ll}")
        rep := StrUpper(SubStr(rep, 1, 1)) SubStr(rep, 2)
    start := wordEnd - StrLen(word)
    before := SubStr(text, 1, start)
    start += StrLen(before) - StrLen(StrReplace(before, "`n"))
    busy := true
    try {
        SendMessage 0xB1, start, start + StrLen(word), hw             ; EM_SETSEL
        SendMessage 0xC2, 1, StrPtr(rep), hw                          ; EM_REPLACESEL (can undo)
        after := caret + StrLen(rep) - StrLen(word)
        SendMessage 0xB1, after, after, hw
    }
    busy := false
    ; Time saved (v3.36.1): only a word that expands counts, and only the
    ; letters it adds. The form and the call pad count the box as typed, so
    ; this is the part they leave out: nothing is counted twice.
    AutoCount(word, rep)
}

EditAutocorrect() {
    if !FileExist(AutoFile) {
        TryAppend(AutoDefault(), AutoFile)
    }
    EditFile(AutoFile)
}

; The built-in list: acronyms from the SOP glossary (fixed to capitals) and
; a few words that should be two words. Choosing Advanced > Edit the
; autocorrect list saves a copy to edit; that copy is then the whole list.
AutoDefault() {
    return "
(
# Watchlog casino autocorrect. One fix per line:  what you type = what it becomes
# A fix happens when you finish the word with a space, Enter or punctuation.
# Ctrl+Z puts the old word back. Put # in front of a line to switch it off.
# Save the file and it is used the next time you open the call pad or a form.

# Acronyms
abm = ABM
agco = AGCO
ajm = AJM
apc = APC
ccom = CCOM
cvt = CVT
cfe = CFE
cpu = CPU
xvu = XVU
ctr = CTR
eprom = EPROM
gms = GMS
gbhc = GBHC
ioc = IOC
olg = OLG
ptm = PTM
pmgr = PMGR
romsig = ROMSIG
tito = TITO
meal = MEAL
ram = RAM
wan = WAN
gm = GM

# Words that should be two words
handpay = hand pay
cashbox = cash box
softcount = soft count
mainbank = Main Bank
shortpay = short pay

# Names
shredit = Shred-it
shreddit = Shred-it
)"
}

; Words added to the built-in list after people already had their own
; autocorrect.txt are added to that file once per PC (v3.33.2). A word that
; is already in the file, even switched off with #, is left as it is.
AutoAddNewWords() {
    static done := false
    if done
        return
    done := true
    if !FileExist(AutoFile)
        return
    flag := ""
    try flag := IniRead(LastUsedFile, "Autocorrect", "NewWords", "")
    if flag = "shredit"
        return
    try text := FileRead(AutoFile, "UTF-8")
    catch
        return
    add := ""
    for w in ["shredit", "shreddit"]
        if !RegExMatch(text, "im)^[ \t]*#?[ \t]*" w "[ \t]*=")
            add .= w " = Shred-it`n"
    try {
        if add != "" {
            FileAppend (SubStr(text, -1) = "`n" ? "" : "`n") "`n# Added by Watchlog`n" add, AutoFile, "UTF-8"
            Activity("Autocorrect: added Shred-it to autocorrect.txt")
        }
        if !DirExist(DataDir)
            DirCreate DataDir
        IniWrite "shredit", LastUsedFile, "Autocorrect", "NewWords"
    }
}


; =====================================================================
;  SHIFT JOURNAL
;  Every log you insert is also saved, with the time, in
;  Documents\Shift Journal\<date the shift started>.txt
;  A shift ends with Ctrl+Alt+Shift+L, or after 6 hours with no logs.
;  Ctrl+Alt+J = this shift's summary (copy it into your End of Shift log)
;  [Journal] Save= in settings.ini: full, counts or off
;  [Journal] KeepDays= : shift files older than this are deleted
;  (default 30, 0 = keep them all). Tray > Settings sets both.
; =====================================================================
JournalDir() => A_MyDocuments "\Shift Journal"
JournalBackupDir() => DataDir "\Shift Journal (this PC)"

Journal(title, text, keys := "") {
    global JournalNotified
    mode := Cfg["JournalSave"]
    if mode = "off"
        return
    ; [k112] = the keystrokes this log saved, so deleting or renaming it in
    ; the journal window can take exactly that off the counts (v3.17.0)
    entry := FormatTime(, "HH:mm") "  " title (keys != "" ? "  [k" keys "]" : "") "`n"
    if mode != "counts" {
        body := StrReplace(StrReplace(Trim(text, " `r`n"), "`r`n", "`n"), "`n", "`n       ")
        entry .= "       " body "`n`n"
    }
    if JournalWrite(JournalDir(), entry)
        return
    ; The journal is in OneDrive. If OneDrive isn't running, it goes in a
    ; folder on this PC instead (and says so once).
    if JournalWrite(JournalBackupDir(), entry) && !JournalNotified {
        JournalNotified := true
        TrayTip "OneDrive isn't running, so the shift journal is being saved on this PC:`n" JournalBackupDir(), "Shift journal", "Iconi"
    }
}

; Adds an entry to this shift's file, starting a new shift if needed.
; Returns false if the folder can't be used.
JournalWrite(dir, entry) {
    if IsObject(TutorialWin)
        return
    try {
        if !DirExist(dir)
            DirCreate dir
        latest := JournalLatest(dir)
        file := latest.file
        if !latest.open {
            file := dir "\" FormatTime(, "yyyy-MM-dd") ".txt"
            entry := (FileExist(file) ? "`n" : "") "=== Shift started " FormatTime(, "ddd MMM d, yyyy  HH:mm")
                . "  (" A_ComputerName ") ===`n`n" entry
        }
        FileAppend entry, file, "UTF-8"
        return true
    }
    return false
}

; The latest journal file in a folder (today's, or from the last couple of
; days for a shift that started earlier), and whether its shift is still
; going: not ended with Ctrl+Alt+Shift+L, and a log in the last 6 hours
JournalLatest(dir) {
    file := ""
    Loop 3 {
        f := dir "\" FormatTime(DateAdd(A_Now, 1 - A_Index, "Days"), "yyyy-MM-dd") ".txt"
        if FileExist(f) {
            file := f
            break
        }
    }
    if file = ""
        return {file: "", open: false}
    open := DateDiff(A_Now, FileGetTime(file, "M"), "Hours") < 6
    if open {
        text := FileRead(file, "UTF-8")
        open := LastPos(text, "=== Shift started") > LastPos(text, "=== Shift ended")
    }
    return {file: file, open: open}
}

; The most recently used journal (OneDrive, or this PC's backup folder)
JournalFind() {
    best := {file: "", open: false, error: ""}, bestTime := 0
    for dir in [JournalDir(), JournalBackupDir()] {
        try {
            latest := JournalLatest(dir)
            if latest.file = ""
                continue
            t := FileGetTime(latest.file, "M")
            if t > bestTime {
                best := {file: latest.file, open: latest.open, error: ""}
                bestTime := t
            }
        } catch as err {
            if best.file = ""
                best.error := dir ":`n" err.Message
        }
    }
    return best
}

; Deletes shift files older than KeepDays. Only files named like
; 2026-10-16.txt in the two journal folders are ever touched, and never
; one from the last two days (a night shift's file is still in use).
CleanJournal() {
    days := Cfg["KeepDays"]
    if days <= 0
        return
    removed := 0
    for dir in [JournalDir(), JournalBackupDir()] {
        Loop Files dir "\*.txt" {
            if !RegExMatch(A_LoopFileName, "^(\d{4})-(\d\d)-(\d\d)\.txt$", &d)
                continue
            try {
                if DateDiff(A_Now, d[1] d[2] d[3], "Days") > Max(days, 2) {
                    FileDelete A_LoopFileFullPath
                    removed += 1
                }
            }
        }
    }
    if removed
        Activity("Shift journal: deleted " removed " shift file(s) older than " days " days")
}

; How many shift files there are and the oldest one's date, for the status window
JournalFiles() {
    n := 0, oldest := ""
    for dir in [JournalDir(), JournalBackupDir()] {
        Loop Files dir "\*.txt" {
            if !RegExMatch(A_LoopFileName, "^\d{4}-\d\d-\d\d(?=\.txt$)", &d)
                continue
            n += 1
            if oldest = "" || StrCompare(d[0], oldest) < 0
                oldest := d[0]
        }
    }
    return {count: n, oldest: oldest}
}

; Called by end of shift: the next log starts a new shift
JournalEnd() {
    TryIniWrite(1, SavedFile, "Shift", "Ended")
    CallPadEndShift()
    latest := JournalFind()
    if latest.open
        TryAppend("=== Shift ended " FormatTime(, "HH:mm") " ===`n`n", latest.file)
}

; Where the last copy of needle starts in text (0 if it isn't there)
LastPos(text, needle) {
    pos := 0, p := 0
    while p := InStr(text, needle, , p + 1)
        pos := p
    return pos
}

; Counts the logs in the last shift of a journal file
JournalStats(file, text := "") {
    if text = ""
        text := FileRead(file, "UTF-8")
    p := LastPos(text, "=== Shift started")
    if p > 0
        text := SubStr(text, p)
    st := {started: "", ended: "", first: "", last: "", total: 0, list: "", summary: ""}
    if RegExMatch(text, "=== Shift started (.+?)  \(", &m)
        st.started := m[1]
    if RegExMatch(text, "=== Shift ended (\d\d:\d\d)", &m)
        st.ended := m[1]
    names := [], counts := Map()
    Loop Parse text, "`n", "`r" {
        ; a log's first line: the time at the very start, two spaces, its name
        if !RegExMatch(A_LoopField, "^(\d\d:\d\d) +(\S.*)$", &e)
            continue
        name := Trim(RegExReplace(Trim(e[2]), "\s*\[k-?\d+\]$"))
        if !counts.Has(name) {
            counts[name] := 0
            names.Push(name)
        }
        counts[name] += 1
        st.total += 1
        if st.first = ""
            st.first := e[1]
        st.last := e[1]
    }
    ; most-used first (the list is short, so pick the biggest each time)
    parts := ""
    while names.Length {
        top := 1
        for i, nm in names {
            if counts[nm] > counts[names[top]]
                top := i
        }
        nm := names.RemoveAt(top)
        n := counts[nm]
        st.list .= Format("{:4}", n) "  " nm "`r`n"
        parts .= (parts = "" ? "" : ", ") n " " nm
    }
    st.summary := "Shift summary (" st.first " - " (st.ended != "" ? st.ended : st.last) "): " st.total " logs. " parts "."
    return st
}

; (set up by RegisterHotkeys, see HotkeyDefs)

ShowJournal() {
    if Cfg["JournalSave"] = "off" {
        MsgBox "The shift journal is turned off. Tray menu > Settings turns it back on.", "Shift journal"
        return
    }
    latest := JournalFind()
    if latest.file = "" {
        if latest.error != ""
            MsgBox "Couldn't open the shift journal folder.`n`n" latest.error
                . "`n`nTake a screenshot of this and send it to Claude.", "Shift journal", "Icon!"
        else {
            seen := ""
            Loop Files JournalDir() "\*.*"
                seen .= (A_Index <= 5 ? "   " A_LoopFileName "`n" : "")
            MsgBox "No logs saved yet.`n`nEvery log you insert is saved in:`n" JournalDir()
                . (seen != "" ? "`n`nFiles in that folder:`n" seen "`nIf a log is in there, take a screenshot of this and send it to Claude." : ""), "Shift journal"
        }
        return
    }
    try st := JournalStats(latest.file)
    catch as err {
        MsgBox "Couldn't read the shift journal:`n" latest.file "`n`n" err.Message
            . "`n`nTake a screenshot of this and send it to Claude.", "Shift journal", "Icon!"
        return
    }
    if !st.total {
        MsgBox "This shift's journal has no log lines in it yet:`n" latest.file
            . "`n`nEach log starts with a line like  22:15  Audit  and Ctrl+Alt+J counts those."
            . " If the file was open in Notepad while logs came in, saving Notepad can write over them.", "Shift journal", "Icon!"
        return
    }
    file := latest.file
    raw := FileRead(file, "UTF-8")
    sp := LastPos(raw, "=== Shift started")
    shiftText := sp > 0 ? SubStr(raw, sp) : raw      ; this shift's part of the file, as saved
    dirty := false
    sv := SavedShift()
    summary := ""
    g := WGui("+AlwaysOnTop", "Shift journal  -  v" VERSION)
    g.BackColor := "F4F7F7"
    g.MarginX := 16, g.MarginY := 12
    g.SetFont("s15 bold c0F766E", "Segoe UI")
    g.AddText("w640", "Shift journal")
    g.SetFont("s10 norm c1F2933", "Segoe UI")
    headT := g.AddText("w640 y+2", "")
    g.SetFont("s9 bold c0F766E")
    g.AddText("w640 y+10", "WHAT YOU LOGGED")
    g.SetFont("s10 norm c1F2933", "Consolas")
    counts := g.AddEdit("w640 r5 ReadOnly -WantReturn -TabStop VScroll BackgroundWhite")
    g.SetFont("s9 bold c0F766E", "Segoe UI")
    g.AddText("w640 y+10", "EVERY LOG THIS SHIFT   (edit anything, then Save changes: removed logs come off the counts. [k12] = keystrokes that log saved, leave it on its line)")
    g.SetFont("s10 norm c1F2933", "Consolas")
    ed := g.AddEdit("w640 r16 Multi WantReturn VScroll BackgroundWhite")
    g.SetFont("s10 norm c1F2933", "Segoe UI")
    saveB := g.AddButton("xm y+12 w120 Default Disabled", "Save changes")
    revB := g.AddButton("x+6 w100 Disabled", "Undo edits")
    g.AddButton("x+6 w112", "Copy summary").OnEvent("Click", CopySummary)
    g.AddButton("x+6 w112", "Copy shift text").OnEvent("Click", CopyText)
    g.AddButton("x+6 w110", "Time saved").OnEvent("Click", (*) => (CloseIt(), ShowTimeSaved()))
    g.AddButton("x+6 w80", "Close").OnEvent("Click", (*) => CloseIt())
    saveB.OnEvent("Click", Save)
    revB.OnEvent("Click", Undo)
    ed.OnEvent("Change", (*) => MarkDirty(true))
    g.OnEvent("Escape", (*) => CloseIt())
    g.OnEvent("Close", (*) => CloseIt())
    Fill()
    g.Show()
    ; cursor at the end (newest logs), nothing selected so a stray key can't replace everything
    ed.Focus()
    n := StrLen(ed.Value)
    SendMessage 0xB1, n, n, ed.Hwnd
    SendMessage 0xB7, 0, 0, ed.Hwnd

    ; Fills the window from the saved shift text
    Fill() {
        sv := SavedShift()
        st := JournalStats(file)
        h := "Shift started " st.started "`n" st.total " logs, " st.first " to " st.last
            . (st.ended != "" ? "   (ended " st.ended ")" : latest.open ? "   (still going)" : "")
        if sv.keys > 0 || sv.clicks > 0
            h .= "`nTime saved this shift: " SavedTime(sv.keys, sv.clicks) " (" Commas(sv.keys) " keystrokes, " Commas(sv.clicks) " clicks)"
        headT.Text := h
        counts.Value := st.list
        ed.Value := StrReplace(shiftText, "`n", "`r`n")
        summary := st.summary
        MarkDirty(false)
    }
    MarkDirty(on) {
        dirty := on
        saveB.Enabled := on
        revB.Enabled := on
    }
    Undo(*) {
        ed.Value := StrReplace(shiftText, "`n", "`r`n")
        MarkDirty(false)
    }
    CopySummary(*) {
        if dirty
            summary := JournalSummaryOf(StrReplace(ed.Value, "`r`n", "`n"))
        A_Clipboard := summary
        Tip("Summary copied. Paste it with Ctrl+V.")
    }
    CopyText(*) {
        A_Clipboard := ed.Value
        Tip("Shift text copied.")
    }
    ; Writes the edited text back. A log that came in while this window was
    ; open is kept (it is added after your text); if the file changed in any
    ; other way nothing is written.
    Save(*) {
        edited := StrReplace(ed.Value, "`r`n", "`n")
        try {
            cur := FileRead(file, "UTF-8")
            cp := LastPos(cur, "=== Shift started")
            curPrefix := cp > 0 ? SubStr(cur, 1, cp - 1) : ""
            curShift := cp > 0 ? SubStr(cur, cp) : cur
            tail := ""
            if curShift == shiftText {
            } else if SubStr(curShift, 1, StrLen(shiftText)) == shiftText {
                tail := SubStr(curShift, StrLen(shiftText) + 1)
            } else {
                MsgBox "The journal file changed while this window was open (OneDrive or another program wrote to it), so your edits were not saved.`n`nUse Copy shift text to keep what you typed, close this window and open the journal again.", "Shift journal", "Icon!"
                return
            }
            if edited != "" && SubStr(edited, -1) != "`n"
                edited .= "`n"
            f := FileOpen(file, "w", "UTF-8")
            f.Write(curPrefix edited tail)
            f.Close()
            took := JournalApplyEdit(shiftText, edited, RegExMatch(file, "(\d{4}-\d\d-\d\d)\.txt$", &fd) ? fd[1] : FormatTime(, "yyyy-MM-dd"))
            shiftText := edited tail
        } catch as err {
            MsgBox "Couldn't save the journal:`n" file "`n`n" err.Message, "Shift journal", "Icon!"
            return
        }
        Activity("Shift journal edited and saved" (took.removed || took.added ? " (" took.removed " logs taken off the counts, " took.added " put on)" : ""))
        Fill()
        Tip("Journal saved" (took.removed || took.added ? ": " took.removed " taken off, " took.added " added to the counts" : ""))
    }
    CloseIt() {
        if dirty {
            r := MsgBox("Save your edits to the shift journal first?", "Shift journal", "YesNoCancel Icon?")
            if r = "Cancel"
                return
            if r = "Yes" {
                Save()
                if dirty
                    return
            }
        }
        g.Destroy()
    }
}

; The logs in some journal text: [{head, name, keys, tagged}] in order
JournalLogs(text) {
    logs := []
    p := LastPos(text, "=== Shift started")
    if p > 0
        text := SubStr(text, p)
    Loop Parse text, "`n", "`r" {
        if !RegExMatch(A_LoopField, "^(\d\d:\d\d) +(\S.*)$", &e)
            continue
        name := Trim(e[2]), keys := 0, tagged := false
        if RegExMatch(name, "\s*\[k(-?\d+)\]$", &k) {
            keys := Integer(k[1]), tagged := true
            name := Trim(SubStr(name, 1, k.Pos - 1))
        }
        logs.Push({head: A_LoopField, name: name, keys: keys, tagged: tagged})
    }
    return logs
}

; Logs in `a` that have no match left in `b` (matched by their whole first line)
LogsMissingFrom(a, b) {
    left := Map()
    for l in b
        left[l.head] := (left.Has(l.head) ? left[l.head] : 0) + 1
    miss := []
    for l in a {
        if left.Has(l.head) && left[l.head] > 0
            left[l.head] -= 1
        else
            miss.Push(l)
    }
    return miss
}

; What a log saved: its [k] tag, or (an older journal) the average for its type
LogKeys(l, day) {
    if l.tagged
        return l.keys
    it := ItemRow(IniRead(SavedFile, "DayItems", day "|" l.name, ""))
    if it.n < 1
        it := ItemRow(IniRead(SavedFile, "ShiftItems", l.name, ""))
    return it.n > 0 ? Round(it.keys / it.n) : 0
}

; What a log type clicked for you, on average (journal lines don't keep clicks)
LogClicks(name, day) {
    name := Trim(StrReplace(StrReplace(StrReplace(name, "=", "-"), "`n", " "), "`r"))
    it := ItemRow(IniRead(SavedFile, "DayItems", day "|" name, ""))
    if it.n < 1
        it := ItemRow(IniRead(SavedFile, "ShiftItems", name, ""))
    return it.n > 0 ? Round(it.clicks / it.n) : 0
}

; The edit made in the journal window goes through to every count: Shift count,
; this shift, Time saved (day, week, month, since the start) and the dashboard.
; A log taken out comes off with its own keystrokes; one added by hand goes on
; with whatever its [k] tag says (none = 0). Returns {removed, added}.
JournalApplyEdit(oldText, newText, day) {
    oldL := JournalLogs(oldText), newL := JournalLogs(newText)
    gone := LogsMissingFrom(oldL, newL), came := LogsMissingFrom(newL, oldL)
    for l in gone
        AdjustCount(l.name, -1, -LogKeys(l, day), day, -LogClicks(l.name, day))
    for l in came
        AdjustCount(l.name, 1, l.tagged ? l.keys : 0, day)
    return {removed: gone.Length, added: came.Length}
}

; Adds dn logs and dkeys keystrokes (either can be negative, never below 0)
; to the item in every tally
AdjustCount(name, dn, dkeys, day, dclicks := 0) {
    name := Trim(StrReplace(StrReplace(StrReplace(name, "=", "-"), "`n", " "), "`r"))
    try {
        inShift := CountBump("ShiftItems", name, dn, dkeys, dclicks)
        CountBump("DayItems", day "|" name, dn, dkeys, dclicks)
        d := SavedRow(IniRead(SavedFile, "Days", day, ""))
        d.log := Max(0, d.log + dn), d.keys := Max(0, d.keys + dkeys), d.clicks := Max(0, d.clicks + dclicks)
        IniWrite RowStr(d), SavedFile, "Days", day
        ; this shift's totals only when this shift's item tally had the log
        ; (or, for an added log, while the shift is still going)
        if dn < 0 ? inShift : !IniRead(SavedFile, "Shift", "Ended", 0) {
            sh := SavedRow(IniRead(SavedFile, "Shift", "Counts", ""))
            sh.log := Max(0, sh.log + dn), sh.keys := Max(0, sh.keys + dkeys), sh.clicks := Max(0, sh.clicks + dclicks)
            IniWrite RowStr(sh), SavedFile, "Shift", "Counts"
        }
    }
}

; One "times,keystrokes,clicks" line: add dn / dkeys / dclicks (clamped at 0,
; deleted at 0 times). Returns whether the line had anything in it before.
CountBump(section, key, dn, dkeys, dclicks := 0) {
    it := ItemRow(IniRead(SavedFile, section, key, ""))
    n := Max(0, it.n + dn), k := Max(0, it.keys + dkeys), c := Max(0, it.clicks + dclicks)
    if n = 0 {
        try IniDelete SavedFile, section, key
    } else {
        IniWrite n "," k "," c, SavedFile, section, key
    }
    return it.n > 0
}

; The summary line for some journal text (Copy summary, for edited text)
JournalSummaryOf(text) => JournalStats("", text).summary


; =====================================================================
;  ALERT GRID - clear all   Ctrl+Alt+A
;  Does what you do by hand: Ctrl+A on the alert list, right-click,
;  "Acknowledge as received", Submit, OK. Works from any window: it brings
;  Alert Grid to the front, then puts you back where you were. It never
;  types a password (the Acknowledge box already has your login filled in).
;  It clears EVERYTHING in the list, so look at the list first.
;  Ctrl+Alt+Shift+A teaches it where to click, once per PC: you clear
;  alerts by hand and press F8 over five spots. Only numbers are kept
;  (%LOCALAPPDATA%\Watchlog\alertgrid.ini), positions inside each window.
;  v3.18.0: Alert Grid can be anywhere and any size. Spots in Alert Grid
;  are measured from the inside of the window (not its frame), the
;  clear-acknowledged button follows the edge it was nearest when the
;  window is resized, the menu line can be picked with the arrow keys
;  when the menu opens upward near the bottom of the screen, and one PC's
;  teach can be shared through the team folder (alertgrid.ini beside the
;  team templates file, one section per screen scaling) for PCs that
;  haven't been taught. A PC's own teach always wins.
; =====================================================================
; (set up by RegisterHotkeys, see HotkeyDefs)
; (set up by RegisterHotkeys, see HotkeyDefs)

AlertGridWin() {
    SetTitleMatchMode "RegEx"
    return WinExist("^Alert Grid \( ahk_exe javaw.exe")
}

; alertgrid.ini in the team folder (beside the team templates file), or ""
AlertTeamFile() {
    if Cfg["SharedTemplates"] = ""
        return ""
    SplitPath Cfg["SharedTemplates"], , &dir
    return dir = "" ? "" : dir "\alertgrid.ini"
}

; The team file's section for this PC's screen scaling (96 = 100%)
AlertTeamSection() => "Clicks-" A_ScreenDPI

; Where the taught clicks come from: "here" (this PC's own teach), "team"
; (the team copy for this screen scaling) or "" (not taught)
AlertTaught() {
    global AlertFile
    if FileExist(AlertFile) && IniRead(AlertFile, "Clicks", "RowX", "") != ""
        return "here"
    f := AlertTeamFile()
    try {
        if f != "" && FileExist(f) && IniRead(f, AlertTeamSection(), "RowX", "") != ""
            return "team"
    }
    return ""
}

; The taught clicks as a Map, or "" when there are none. An alertgrid.ini
; taught before v3.18.0 measured the Alert Grid spots from the window's
; outer corner: with Alert Grid open (grid) it's turned into
; inside-the-window numbers once and saved back. Until then (Alert Grid
; minimised) the old numbers are used the old way.
AlertLoad(grid := 0) {
    global AlertFile, ALERT_KEYS
    src := AlertTaught()
    if src = ""
        return ""
    f := src = "here" ? AlertFile : AlertTeamFile()
    sec := src = "here" ? "Clicks" : AlertTeamSection()
    c := Map("Src", src)
    try {
        for k in ALERT_KEYS
            c[k] := Trim(IniRead(f, sec, k, ""))
    } catch
        return ""
    ; the menu line set on this PC (Settings) wins over the team copy's
    if src = "team" && FileExist(AlertFile) {
        own := Trim(IniRead(AlertFile, "Clicks", "MenuLine", ""))
        if own != ""
            c["MenuLine"] := own
    }
    for k in ["RowX", "RowY", "MenuDX", "MenuDY", "SubmitX", "SubmitY"]
        if !IsInteger(c[k])
            return ""
    if c["Basis"] != "client" && src = "here" && grid && WinGetMinMax("ahk_id " grid) != -1 {
        WinGetPos &wx, &wy, , , "ahk_id " grid
        WinGetClientPos &cx, &cy, &cw, &ch, "ahk_id " grid
        ox := cx - wx, oy := cy - wy
        c["RowX"] := Integer(c["RowX"]) - ox, c["RowY"] := Integer(c["RowY"]) - oy
        if IsInteger(c["ClearX"]) && IsInteger(c["ClearY"])
            c["ClearX"] := Integer(c["ClearX"]) - ox, c["ClearY"] := Integer(c["ClearY"]) - oy
        c["GridW"] := cw, c["GridH"] := ch, c["Basis"] := "client"
        try {
            for k in ["RowX", "RowY", "ClearX", "ClearY", "GridW", "GridH", "Basis"]
                if c[k] != ""
                    IniWrite c[k], AlertFile, "Clicks", k
            Activity("Alert Grid: taught clicks changed to inside-the-window numbers (v3.18.0)")
        }
    }
    return c
}

; Where a taught Alert Grid spot (keys kx, ky) is on the screen now, in &x
; and &y. With inside-the-window numbers, a spot taught in the right half
; of Alert Grid keeps its distance from the right edge when the window is
; resized, and one in the bottom half from the bottom edge. topLeft keeps
; it measured from the top-left corner whatever (the alert rows: wider
; columns can leave blank space on the right that isn't a row).
; False when the spot falls outside the window as it is now.
AlertSpot(c, grid, kx, ky, topLeft, &x, &y) {
    tx := Integer(c[kx]), ty := Integer(c[ky])
    if c["Basis"] != "client" {
        WinGetPos &wx, &wy, &ww, &wh, "ahk_id " grid
        x := wx + tx, y := wy + ty
        return tx >= 0 && ty >= 0 && tx < ww && ty < wh
    }
    WinGetClientPos &cx, &cy, &cw, &ch, "ahk_id " grid
    w0 := IsInteger(c["GridW"]) ? Integer(c["GridW"]) : cw
    h0 := IsInteger(c["GridH"]) ? Integer(c["GridH"]) : ch
    if !topLeft && tx > w0 // 2
        tx := cw - (w0 - tx)
    if !topLeft && ty > h0 // 2
        ty := ch - (h0 - ty)
    x := cx + tx, y := cy + ty
    return tx >= 0 && ty >= 0 && tx < cw && ty < ch
}

; True when (x, y) is on one of the screens
AlertOnScreen(x, y) {
    loop MonitorGetCount() {
        MonitorGet A_Index, &l, &t, &r, &b
        if x >= l && x < r && y >= t && y < b
            return true
    }
    return false
}

; True when a right-click at (x, y) is likely to open its menu upward:
; Java does that when the menu doesn't fit between the spot and the bottom
; of the screen (above the taskbar). dy is how far down the taught menu
; line was; the 60 px is room for the lines below it.
AlertMenuFlips(x, y, dy) {
    loop MonitorGetCount() {
        MonitorGetWorkArea A_Index, &l, &t, &r, &b
        if x >= l && x < r && y >= t && y < b
            return y + dy + 60 > b
    }
    return false
}

; Picks line n of the open right-click menu with the arrow keys (the first
; Down lands on the top line), then Enter
AlertMenuKeys(n) {
    loop n {
        SendEvent "{Down}"
        Sleep 25
    }
    SendEvent "{Enter}"
}

; The menu line of "Acknowledge as received" set on this PC ("" = not set)
AlertMenuLine() {
    global AlertFile
    return FileExist(AlertFile) ? Trim(IniRead(AlertFile, "Clicks", "MenuLine", "")) : ""
}

; Waits for F8 or Ctrl+Alt+Shift+A (true), or Ctrl+Alt+Esc / 3 minutes (false).
; It reads the keys itself instead of using hotkeys, so it works whatever
; window is in front (a hotkey can't see keys typed into some Java windows).
TeachWait(msg) {
    Tip(msg, 0, true)
    KeyWait "F8"
    KeyWait "a"
    stop := A_TickCount + 180000
    ok := false, gaveUp := false
    while A_TickCount < stop {
        if GetKeyState("F8", "P")
            || (GetKeyState("a", "P") && GetKeyState("Ctrl", "P") && GetKeyState("Alt", "P") && GetKeyState("Shift", "P")) {
            ok := true
            break
        }
        if GetKeyState("Esc", "P") && GetKeyState("Ctrl", "P") && GetKeyState("Alt", "P") {
            gaveUp := true
            break
        }
        Sleep 30
    }
    Tip("")
    KeyWait "F8", "T2"
    KeyWait "a", "T2"
    if !ok {
        Tip(gaveUp ? "Teaching cancelled. Nothing saved." : "Teaching timed out. Nothing saved.", 3000, true)
        Activity("Teach: " (gaveUp ? "cancelled" : "timed out"))
    } else
        Activity("Teach: captured a spot")
    return ok
}

TeachAlerts() {
    global TeachBusy
    if TeachBusy
        return
    TeachBusy := true
    try TeachRun()
    catch as err
        MsgBox "Teach Alert Grid stopped: " err.Message, "Teach Alert Grid", "Icon!"
    TeachBusy := false
}

TeachRun() {
    global AlertFile
    if !AlertGridWin() {
        MsgBox "Open Alert Grid first, with at least one alert in the list.", "Teach Alert Grid", "Icon!"
        return
    }
    if MsgBox("This takes about a minute and you do it once on each PC (or once for the whole team, if you share it afterwards).`n`nYou will clear the alerts by hand, and at six points hover the mouse over the right spot and press F8, or Ctrl+Alt+Shift+A if F8 needs the Fn key (Ctrl+Alt+Esc cancels).`n`nAlert Grid needs at least one alert in the list. Start?", "Teach Alert Grid", "YesNo Icon?") != "Yes"
        return
    CoordMode "Mouse", "Screen"
    SetTitleMatchMode "RegEx"
    if !TeachWait("1 of 6`nHover over the TOP alert row in Alert Grid and press F8 (or Ctrl+Alt+Shift+A)   (Ctrl+Alt+Esc cancels)")
        return
    MouseGetPos &sx, &sy, &hwnd
    grid := AlertGridWin()
    if !grid {
        MsgBox "Alert Grid isn't open any more. Nothing saved.", "Teach Alert Grid", "Icon!"
        return
    }
    ; inside the window, so the frame (maximised or not) doesn't matter (v3.18.0)
    WinGetClientPos &gx, &gy, &gw, &gh, "ahk_id " grid
    rowx := sx - gx, rowy := sy - gy
    if !TeachWait("2 of 6`nNow press Ctrl+A, right-click the row, hover over 'Acknowledge as received' and press F8 (or Ctrl+Alt+Shift+A)   (do NOT click it yet)")
        return
    MouseGetPos &mx, &my
    dx := mx - sx, dy := my - sy
    if !TeachWait("3 of 6`nClick 'Acknowledge as received'. When the Acknowledge box shows, hover over Submit and press F8 (or Ctrl+Alt+Shift+A)   (do NOT click it yet)")
        return
    MouseGetPos &bx, &by
    dlg := WinExist("^Acknowledge$ ahk_exe javaw.exe")
    if !dlg {
        MsgBox "The Acknowledge box wasn't open. Nothing saved. Try again.", "Teach Alert Grid", "Icon!"
        return
    }
    WinGetPos &ax, &ay, , , "ahk_id " dlg
    try {
        IniWrite rowx, AlertFile, "Clicks", "RowX"
        IniWrite rowy, AlertFile, "Clicks", "RowY"
        IniWrite dx, AlertFile, "Clicks", "MenuDX"
        IniWrite dy, AlertFile, "Clicks", "MenuDY"
        IniWrite bx - ax, AlertFile, "Clicks", "SubmitX"
        IniWrite by - ay, AlertFile, "Clicks", "SubmitY"
        IniWrite gw, AlertFile, "Clicks", "GridW"
        IniWrite gh, AlertFile, "Clicks", "GridH"
        IniWrite "client", AlertFile, "Clicks", "Basis"
        IniWrite A_ScreenDPI, AlertFile, "Clicks", "DPI"
        ; an older teach's OK and clear button spots don't belong with these
        for k in ["OkX", "OkY", "ClearX", "ClearY", "NoMoreX", "NoMoreY", "NoMoreBox"]
            try IniDelete AlertFile, "Clicks", k
    } catch {
        MsgBox "Couldn't save the clicks to " AlertFile, "Teach Alert Grid", "Icon!"
        return
    }
    Activity("Alert Grid: clicks taught (row " rowx "," rowy "  menu " dx "," dy "  submit " bx - ax "," by - ay "  window " gw "x" gh ")")
    if !TeachWait("4 of 6`nNow click Submit. When the 'Acknowledgement Successful' box shows, hover over its OK button and press F8 (or Ctrl+Alt+Shift+A)   (do NOT click it yet)")
        return
    MouseGetPos &kx, &ky
    ok := WinExist("^Alert Grid$ ahk_exe javaw.exe")
    if !ok {
        MsgBox "The 'Acknowledgement Successful' box wasn't open. The first three clicks are saved, and Enter will be used for OK.`n`nClick OK now.", "Teach Alert Grid", "Icon!"
        return
    }
    WinGetPos &ox, &oy, , , "ahk_id " ok
    try {
        IniWrite kx - ox, AlertFile, "Clicks", "OkX"
        IniWrite ky - oy, AlertFile, "Clicks", "OkY"
    }
    Activity("Alert Grid: OK button taught (" kx - ox "," ky - oy ")")
    if !TeachWait("5 of 6`nClick OK. Then hover over the little button that clears the acknowledged alerts and press F8 (or Ctrl+Alt+Shift+A)   (do NOT click it yet)")
        return
    MouseGetPos &cx, &cy
    grid := AlertGridWin()
    if !grid {
        MsgBox "Alert Grid isn't open any more. The first four clicks are saved.", "Teach Alert Grid", "Icon!"
        return
    }
    WinGetClientPos &gx, &gy, &gw, &gh, "ahk_id " grid
    try {
        IniWrite cx - gx, AlertFile, "Clicks", "ClearX"
        IniWrite cy - gy, AlertFile, "Clicks", "ClearY"
        IniWrite gw, AlertFile, "Clicks", "GridW"
        IniWrite gh, AlertFile, "Clicks", "GridH"
    }
    Activity("Alert Grid: clear-acknowledged button taught (" cx - gx "," cy - gy ")")
    ; step 6 (v3.19.2): the box that says there are no more alerts
    if !TeachWait("6 of 6`nNow click that button. When the box about there being no more alerts shows, hover over its button and press F8 (or Ctrl+Alt+Shift+A)   (do NOT click it yet; Ctrl+Alt+Esc skips this step)")
        return AlertTeachDone()
    MouseGetPos &nx, &ny, &nwin
    nt := nwin ? WinGetTitle("ahk_id " nwin) : ""
    try {
        if SubStr(nt, 1, 12) = "Alert Grid (" {
            ; the button is inside Alert Grid itself
            grid := AlertGridWin()
            WinGetClientPos &gx, &gy, &gw, &gh, "ahk_id " grid
            IniWrite nx - gx, AlertFile, "Clicks", "NoMoreX"
            IniWrite ny - gy, AlertFile, "Clicks", "NoMoreY"
            try IniDelete AlertFile, "Clicks", "NoMoreBox"
            Activity("Alert Grid: no-more-alerts button taught inside the window (" nx - gx "," ny - gy ")")
        } else if nt != "" {
            WinGetPos &wx, &wy, , , "ahk_id " nwin
            IniWrite nx - wx, AlertFile, "Clicks", "NoMoreX"
            IniWrite ny - wy, AlertFile, "Clicks", "NoMoreY"
            IniWrite nt, AlertFile, "Clicks", "NoMoreBox"
            Activity("Alert Grid: no-more-alerts box taught (" nt ", button " nx - wx "," ny - wy ")")
        } else
            MsgBox "That box wasn't open. This step isn't saved.", "Teach Alert Grid", "Icon!"
    }
    AlertTeachDone()
}

AlertTeachDone() {
    MsgBox "Saved. Now click that button yourself to finish.", "Teach Alert Grid"
    AskMenuLine()
    MsgBox "All done. From now on Ctrl+Alt+A does all of it, wherever Alert Grid is and whatever its size.`n`nSo teammates' PCs don't have to be taught: tray > Alert Grid > Share my setup with the team.", "Teach Alert Grid"
}

; The last teach question: which line of the right-click menu
; "Acknowledge as received" is (used with the arrow keys when the menu
; opens upward). Blank = not used.
AskMenuLine() {
    global AlertFile
    r := InputBox("Last question. In Alert Grid's right-click menu, which line is 'Acknowledge as received'? Count from the top (1 = the top line).`n`nIt's used with the arrow keys when Alert Grid is near the bottom of the screen and the menu opens upward. Leave it blank if you're not sure.", "Teach Alert Grid", "w440 h210", AlertMenuLine())
    if r.Result != "OK"
        return
    n := Trim(r.Value)
    if n = "" {
        try IniDelete AlertFile, "Clicks", "MenuLine"
        return
    }
    if !IsInteger(n) || n < 1 || n > 20 {
        MsgBox "That isn't a line number, so the arrow keys won't be used. You can type it later in Settings > Alert Grid.", "Teach Alert Grid", "Icon!"
        return
    }
    TryIniWrite(Integer(n), AlertFile, "Clicks", "MenuLine")
    Activity("Alert Grid: menu line set to " Integer(n))
}

; Puts this PC's taught clicks in alertgrid.ini in the team folder, under
; this PC's screen scaling, so PCs that haven't been taught use them.
; Numbers only. A PC's own teach always wins over the team copy.
ShareAlertSetup() {
    global AlertFile, ALERT_KEYS
    f := AlertTeamFile()
    if f = "" {
        MsgBox "There's no team folder set up (the team templates file in Settings), so there's nowhere to share it.", "Share Alert Grid setup", "Icon!"
        return
    }
    if AlertTaught() != "here" {
        MsgBox "Alert Grid isn't taught on this PC, so there's nothing of this PC's to share. Teach it first (Ctrl+Alt+Shift+A).", "Share Alert Grid setup", "Icon!"
        return
    }
    c := AlertLoad(AlertGridWin())
    if !c || c["Basis"] != "client" {
        MsgBox "Open Alert Grid first (not minimised): this PC's numbers were taught by an older version and it needs the window once to update them. Then try again.", "Share Alert Grid setup", "Icon!"
        return
    }
    sec := AlertTeamSection()
    scale := Round(A_ScreenDPI / 96 * 100)
    if MsgBox("Share this PC's Alert Grid clicks with the team?`n`nThey go in " f " for screens at " scale "% scaling. PCs that haven't been taught use them; a PC that has been taught keeps its own.`n`nOnly click positions are saved (numbers): no names, logins or passwords.", "Share Alert Grid setup", "YesNo Icon?") != "Yes"
        return
    try {
        for k in ALERT_KEYS {
            if c[k] != ""
                IniWrite c[k], f, sec, k
            else
                try IniDelete f, sec, k
        }
    } catch as e {
        MsgBox "Couldn't write to the team folder:`n" e.Message "`n`nIf OneDrive is syncing, try again in a moment.", "Share Alert Grid setup", "Icon!"
        return
    }
    Activity("Alert Grid: shared this PC's clicks with the team (" scale "% scaling)")
    MsgBox "Shared. PCs that haven't been taught now clear alerts with these clicks (once OneDrive has synced the team folder).`n`nA PC with different screen scaling still needs its own teach, and can share it the same way.", "Share Alert Grid setup"
}

ClearAlerts() {
    global AlertFile
    if AlertTaught() = "" {
        MsgBox "Alert Grid clicks haven't been taught on this PC yet (and the team folder has none for this screen).`n`nPress Ctrl+Alt+Shift+A once and follow the steps.", "Clear alerts", "Icon!"
        return
    }
    grid := AlertGridWin()
    if !grid {
        Tip("Alert Grid isn't open.", 2000, true)
        return
    }
    c := AlertLoad(grid)
    if !c {
        MsgBox "The taught Alert Grid clicks can't be read. Teach them again (Ctrl+Alt+Shift+A).", "Clear alerts", "Icon!"
        return
    }
    dx := Integer(c["MenuDX"]), dy := Integer(c["MenuDY"])
    subx := Integer(c["SubmitX"]), suby := Integer(c["SubmitY"])
    okx := c["OkX"], oky := c["OkY"]
    line := IsInteger(c["MenuLine"]) && c["MenuLine"] > 0 ? Integer(c["MenuLine"]) : 0
    ; wait for Ctrl/Alt/Shift/Caps Lock to come up first: while they're held,
    ; Alert Grid can see Ctrl+Alt+A (or nothing) instead of Ctrl+A (v3.17.1)
    ; (all together, at most 250 ms in all, so a held key can't slow it down)
    ; (Caps Lock isn't waited for: it can't turn Ctrl+A into something else)
    held := A_TickCount + 250
    while A_TickCount < held && (GetKeyState("Ctrl", "P") || GetKeyState("Alt", "P") || GetKeyState("Shift", "P"))
        Sleep 5
    prev := WinExist("A")
    CoordMode "Mouse", "Screen"
    CoordMode "Pixel", "Screen"
    MouseGetPos &ox, &oy
    wasMin := WinGetMinMax("ahk_id " grid) = -1
    if wasMin
        WinRestore "ahk_id " grid
    WinActivate "ahk_id " grid
    if !WinWaitActive("ahk_id " grid, , 2) {
        Tip("Couldn't bring Alert Grid to the front.", 2500, true)
        return
    }
    if wasMin && c["Basis"] != "client"
        c := AlertLoad(grid)    ; it was minimised: now old numbers can be changed over
    ; where the top alert row is now, wherever Alert Grid is and whatever its size
    if !AlertSpot(c, grid, "RowX", "RowY", true, &px, &py) {
        Tip("Alert Grid is too small for the taught spot. Make it bigger, or teach the clicks again.", 3500, true)
        Activity("Alert Grid: not cleared (window smaller than the taught row spot)")
        AlertBack(prev, grid)
        return
    }
    if !AlertOnScreen(px, py) {
        Tip("Alert Grid's alert list is off the screen. Drag Alert Grid back onto the screen.", 3500, true)
        Activity("Alert Grid: not cleared (alert list off the screen)")
        AlertBack(prev, grid)
        return
    }
    WinGetClientPos , &cy0, , &ch0, "ahk_id " grid
    bottom := cy0 + ch0
    ; near the bottom of the screen Java opens the menu upward, so the taught
    ; menu spot would miss: use the arrow keys there (when the line is known)
    useKeys := line && AlertMenuFlips(px, py, dy)
    keysUsed := false
    ackedFirst := false
    done := false
    checked := false
    ; A new alert arriving while this runs re-draws the list and drops the
    ; selection, so everything here is fast, and if the Acknowledge box or
    ; the "Successful" box doesn't turn up it starts again (up to 3 tries).
    ; [AlertGrid] Pause= in settings.ini is the wait between clicks in ms
    ; (default 40; raise it if a click lands before the menu is up).
    gap := Integer(CfgRead("AlertGrid", "Pause", "40"))
    ; [AlertGrid] SelectWait= (ms) is the most it waits for Ctrl+A to show
    ; before the right-click (v3.17.1: it now watches the list turn blue
    ; instead of just waiting, and presses Ctrl+A again if it didn't take.
    ; One alert never changes colour, so 300 ms is all that case costs: v3.17.2)
    selWait := Integer(CfgRead("AlertGrid", "SelectWait", "120"))
    SetMouseDelay 0
    SetKeyDelay 0
    attempts := 0
    lostFront := false
    while !done && attempts < 3 {
        attempts += 1
        try {
            ; a pop-up that took the front: stop before clicking anything (v3.27.0)
            if !GridFront(grid) {
                lostFront := true
                break
            }
            Click px, py
            Sleep gap
            ; the rows under the clicked one, before and after Ctrl+A: when
            ; there's more than one alert they turn blue, so a change means
            ; the whole list is selected. No change = one alert, or Ctrl+A
            ; was missed, so it presses Ctrl+A again halfway through the wait.
            before := AlertColumn(px, py, bottom)
            AlertSelectAll()
            ; a lone alert is already blue from the click, so nothing can change:
            ; when the column under the row is one plain colour, wait only a moment (v3.17.3)
            lone := AlertIsPlain(before)
            stop := A_TickCount + (lone ? Min(selWait, 40) : selWait), again := lone ? 0 : A_TickCount + selWait // 2
            checked := false
            while A_TickCount < stop {
                Sleep 3
                if AlertColumn(px, py, bottom) != before {
                    checked := true
                    break
                }
                if again && A_TickCount >= again {
                    AlertSelectAll()
                    again := 0
                }
            }
            if !GridFront(grid) {
                lostFront := true
                break
            }
            Click px, py, "Right"
            Sleep gap * 2
            if useKeys {
                AlertMenuKeys(line)
                keysUsed := true
            } else
                Click px + dx, py + dy
            dlg := WinWait("^Acknowledge$ ahk_exe javaw.exe", , 1.5)
            if !dlg {
                Send "{Escape}"
                ; Alert Grid only lets you right-click unacknowledged alerts: with
                ; acknowledged ones in the selection the menu doesn't open. Clear
                ; the acknowledged ones first (once), then go again (v3.24.1)
                if !ackedFirst && IsInteger(c["ClearX"]) && IsInteger(c["ClearY"]) {
                    ackedFirst := true
                    if WinExist("ahk_id " grid) {
                        WinActivate "ahk_id " grid
                        WinWaitActive "ahk_id " grid, , 2
                    }
                    cleared := AlertClearAcked(c, grid, gap, false)
                    Activity("Alert Grid: the right-click menu didn't open, so the acknowledged alerts were cleared first" (cleared ? "" : " (the clear button spot was outside the window)"))
                    if cleared {
                        attempts -= 1       ; this try doesn't count against the three
                        continue
                    }
                }
                ; the menu spot missed (menu somewhere else): try the arrow keys next time
                if line && !useKeys
                    useKeys := true
                if attempts = 3
                    Tip("Nothing to clear (or the menu didn't open).", 2500, true)
                continue
            }
            WinGetPos &ax, &ay, , , "ahk_id " dlg
            Click ax + subx, ay + suby
            ok := WinWait("^Alert Grid$ ahk_exe javaw.exe", , 3)
            if !ok {
                ; the box is still open (Submit didn't take): close it and go again
                if WinExist("ahk_id " dlg) {
                    WinActivate "ahk_id " dlg
                    Send "{Escape}"
                    WinWaitClose "ahk_id " dlg, , 1
                }
                if attempts = 3
                    Tip("The 'Acknowledgement Successful' box didn't show. Check Alert Grid.", 3500, true)
                continue
            }
            WinActivate "ahk_id " ok
            if IsInteger(okx) && IsInteger(oky) {
                WinGetPos &kx, &ky, , , "ahk_id " ok
                Click kx + Integer(okx), ky + Integer(oky)
            } else
                Send "{Enter}"
            WinWaitClose "ahk_id " ok, , 2
            done := true
            ; the little button that clears the acknowledged alerts (the ones just
            ; acknowledged), then the "no more alerts" step. Always: also after the
            ; acknowledged ones were cleared first, below (v3.26.1)
            AlertClearAcked(c, grid, gap)
        }
    }
    if lostFront {
        Tip("Alert Grid lost the front, so the clear was stopped. Press it again.", 3500, true)
        Activity("Alert Grid: stopped, a window took the front before a click")
    }
    ; only acknowledged alerts were there: they were cleared first, so finish with
    ; the "no more alerts" step
    if !done && ackedFirst {
        AlertClearAcked(c, grid, gap)
        done := true
    }
    if done {
        Tip("Alerts cleared", 1000)
        Activity("Alert Grid: cleared all alerts" (keysUsed ? " (picked the menu line with the arrow keys)" : "")
            . (c["Src"] = "team" ? " (team setup)" : "")
            . (checked ? "" : " (list didn't change colour after Ctrl+A: only one alert, or Ctrl+A missed)"))
        ; a clear isn't a log, a login or a stamp. By hand it's Ctrl+A (2 keys)
        ; and these clicks: the row, right-click, the menu line, Submit, OK, and
        ; the clear-acknowledged button and "no more alerts" box when taught (v3.35.5)
        ac := 5 + (IsInteger(c["ClearX"]) && IsInteger(c["ClearY"]) ? 1 : 0) + (IsInteger(c["NoMoreX"]) && IsInteger(c["NoMoreY"]) ? 1 : 0)
        CountSaved("", 2, "Alert Grid clear", ac)
    } else {
        Activity("Alert Grid: clear all didn't finish" (line ? "" : " (no menu line set for the arrow keys: Settings > Alert Grid)"))
    }
    MouseMove ox, oy, 0
    AlertBack(prev, grid)
}

; Clears the acknowledged alerts: the little button (it follows the edge it was
; nearest when Alert Grid has been resized), then the "no more alerts" box or
; button. Returns true when the clear button was clicked.
AlertClearAcked(c, grid, gap, noMore := true) {
    clicked := false
    ; the little button that clears the acknowledged alerts (it follows
    ; the edge it was nearest when Alert Grid has been resized)
    if IsInteger(c["ClearX"]) && IsInteger(c["ClearY"]) && WinExist("ahk_id " grid) {
        WinActivate "ahk_id " grid
        WinWaitActive "ahk_id " grid, , 2
        if AlertSpot(c, grid, "ClearX", "ClearY", false, &bx, &by) {
            Click bx, by
            clicked := true
            Sleep gap
        } else
            Activity("Alert Grid: the clear-acknowledged button spot is outside the window now (skipped it)")
    }
    ; the box (or button) that says there are no more alerts (v3.19.2).
    ; Only if it was taught; an older teach skips it.
    if noMore && IsInteger(c["NoMoreX"]) && IsInteger(c["NoMoreY"]) {
        if c["NoMoreBox"] != "" {
            SetTitleMatchMode 3
            nb := WinWait(c["NoMoreBox"] " ahk_exe javaw.exe", , 2)
            SetTitleMatchMode "RegEx"
            if nb {
                WinActivate "ahk_id " nb
                WinGetPos &nbx, &nby, , , "ahk_id " nb
                Click nbx + Integer(c["NoMoreX"]), nby + Integer(c["NoMoreY"])
                WinWaitClose "ahk_id " nb, , 1
            }
        } else if WinExist("ahk_id " grid) && AlertSpot(c, grid, "NoMoreX", "NoMoreY", false, &nmx, &nmy) {
            ; the box needs a moment to come up after the clear button (v3.27.3)
            Sleep Max(gap * 4, 250)
            Click nmx, nmy
            Sleep gap
        }
    }

    return clicked
}

; The Windows display scale is different from when the iTrak or Alert Grid
; clicks were taught: they would land in the wrong place (v3.27.0)
CheckScale() {
    msgs := ""
    for pair in [[ITrakFile, "iTrak"], [AlertFile, "Alert Grid"]] {
        d := ""
        try d := IniRead(pair[1], "Clicks", "DPI", "")
        if IsInteger(d) && d != A_ScreenDPI
            msgs .= pair[2] " was taught at " Round(d / 96 * 100) "% scaling, the screen is at " Round(A_ScreenDPI / 96 * 100) "% now.`n"
    }
    if msgs = ""
        return
    Activity("Display scale changed since the clicks were taught: " StrReplace(RTrim(msgs, "`n"), "`n", " "))
    TrayTip msgs "Teach them again if a click lands in the wrong place.", "Watchlog: display scale", "Icon!"
}

; Alert Grid in front (it gets one second to come back)
GridFront(grid) {
    if WinActive("ahk_id " grid)
        return true
    ; the "no more alerts" box closing right after the last click can hold the
    ; front for a moment: try again for up to 2 seconds before giving up (v3.27.3)
    loop 4 {
        try WinActivate "ahk_id " grid
        if WinWaitActive("ahk_id " grid, , 0.5)
            return true
    }
    return false
}

; Puts back the window that was in front before a clear
AlertBack(prev, grid) {
    if prev && prev != grid && WinExist("ahk_id " prev)
        try WinActivate "ahk_id " prev
}

; Ctrl+A held down long enough for Java to see it (a fast SendInput burst
; can slip past Alert Grid)
AlertSelectAll() {
    SendEvent "{Ctrl down}"
    Sleep 5
    SendEvent "{a down}"
    Sleep 10
    SendEvent "{a up}"
    Sleep 5
    SendEvent "{Ctrl up}"
}

; True when every sampled colour in AlertColumn's string is the same
AlertIsPlain(col) {
    first := ""
    loop parse col, "," {
        if A_LoopField = ""
            continue
        if first = ""
            first := A_LoopField
        else if A_LoopField != first
            return false
    }
    return true
}

; The screen colours down a line from just under the clicked row to the
; bottom of the window (5 points down the list, so 5 reads: it has
; to stay quick when alerts arrive many a second), as one string
AlertColumn(x, y, bottom) {
    s := ""
    for off in [12, 24, 40, 80, 140] {
        if y + off < bottom - 8
            try s .= PixelGetColor(x, y + off) ","
    }
    return s
}

; =====================================================================
;  ITRAK - new daily log   Ctrl+Alt+D
;  iTrak has no keyboard shortcut for it, so Watchlog does the mouse
;  click(s) for you: it brings iTrak (the Citrix window) to the front,
;  moves to the spot you taught and clicks. Ctrl+Alt+Shift+I teaches it
;  the spot once per PC: you hover over the "new daily log" button and
;  press F8 (and over the menu line after it, if it takes two clicks).
;  Only numbers are kept (%LOCALAPPDATA%\Watchlog\itrak.ini), measured
;  from the inside of the iTrak window, so the window can be anywhere. A
;  spot taught near the right or bottom edge follows that edge if the
;  window is resized. Tray > iTrak > Share my setup with the team puts the
;  numbers in itrak.ini in the team folder (per screen scaling) for PCs
;  that haven't been taught. A PC's own teach always wins.
; =====================================================================
; (set up by RegisterHotkeys, see HotkeyDefs)
; (set up by RegisterHotkeys, see HotkeyDefs)

; iTrak is a Citrix window (wfica32.exe) titled like
; "iTrak - [Daily Log] - \\Remote". [ITrak] Window= in settings.ini changes
; what it looks for (part of the title, then "ahk_exe ...")
ITrakWin() {
    SetTitleMatchMode 2
    spec := Trim(CfgRead("ITrak", "Window", "iTrak ahk_exe wfica32.exe"))
    return WinExist(spec)
}

; itrak.ini in the team folder (beside the team templates file), or ""
ITrakTeamFile() {
    if Cfg["SharedTemplates"] = ""
        return ""
    SplitPath Cfg["SharedTemplates"], , &dir
    return dir = "" ? "" : dir "\itrak.ini"
}

ITrakTeamSection() => "Clicks-" A_ScreenDPI

; "here" (this PC's own teach), "team" (the team copy for this screen
; scaling) or "" (not taught)
ITrakTaught() {
    global ITrakFile
    try {
        if FileExist(ITrakFile) && IniRead(ITrakFile, "Clicks", "X1", "") != ""
            return "here"
        f := ITrakTeamFile()
        if f != "" && FileExist(f) && IniRead(f, ITrakTeamSection(), "X1", "") != ""
            return "team"
    }
    return ""
}

; The taught spots as a Map (X1 Y1 X2 Y2 W H Clicks), or "" when none
ITrakLoad() {
    global ITrakFile
    src := ITrakTaught()
    if src = ""
        return ""
    f := src = "here" ? ITrakFile : ITrakTeamFile()
    sec := src = "here" ? "Clicks" : ITrakTeamSection()
    c := Map("Src", src)
    try {
        for k in ["X1", "Y1", "X2", "Y2", "W", "H", "Clicks"]
            c[k] := Trim(IniRead(f, sec, k, ""))
    } catch
        return ""
    for k in ["X1", "Y1", "W", "H"]
        if !IsInteger(c[k])
            return ""
    c["Clicks"] := c["Clicks"] = "2" && IsInteger(c["X2"]) && IsInteger(c["Y2"]) ? 2 : 1
    return c
}

; Where a spot taught inside the iTrak window (tx, ty, window w0 x h0 then)
; is on the screen now. A spot in the right half keeps its distance from the
; right edge when the window is resized, one in the bottom half from the
; bottom edge. False when it falls outside the window as it is now.
ITrakSpot(hwnd, tx, ty, w0, h0, &x, &y) {
    WinGetClientPos &cx, &cy, &cw, &ch, "ahk_id " hwnd
    if tx > w0 // 2
        tx := cw - (w0 - tx)
    if ty > h0 // 2
        ty := ch - (h0 - ty)
    x := cx + tx, y := cy + ty
    return tx >= 0 && ty >= 0 && tx < cw && ty < ch
}

ITrakNewLog(count := true) {
    global NewLogClicks
    c := ITrakLoad()
    if !c {
        MsgBox "iTrak's new daily log click hasn't been taught on this PC yet (and the team folder has none for this screen).`n`nPress Ctrl+Alt+Shift+I once and follow the steps.", "New iTrak daily log", "Icon!"
        return false
    }
    win := ITrakWin()
    if !win {
        Tip("iTrak isn't open.", 2000, true)
        return false
    }
    ; let go of Ctrl/Alt first so the click isn't a Ctrl+Alt+click (at most 250 ms)
    held := A_TickCount + 250
    while A_TickCount < held && (GetKeyState("Ctrl", "P") || GetKeyState("Alt", "P") || GetKeyState("Shift", "P"))
        Sleep 10
    CoordMode "Mouse", "Screen"
    MouseGetPos &ox, &oy
    wasActive := WinActive("ahk_id " win)
    if WinGetMinMax("ahk_id " win) = -1
        WinRestore "ahk_id " win
    WinActivate "ahk_id " win
    if !WinWaitActive("ahk_id " win, , 2) || !WinActive("ahk_id " win) {
        Tip("Couldn't bring iTrak to the front.", 2500, true)
        return false
    }
    if !wasActive
        SpeedWait(300, 100)    ; Citrix needs a moment to take the keyboard and mouse
    pause := SpeedMs("ITrak", "Pause", 300, 80)
    w0 := Integer(c["W"]), h0 := Integer(c["H"])
    WinGetClientPos , , &cw, &ch, "ahk_id " win
    if StrLower(Trim(CfgRead("ITrak", "RefuseIfResized", "no"))) ~= "^(yes|on|1|true)$" && (Abs(cw - w0) > 2 || Abs(ch - h0) > 2) {
        Tip("The iTrak window isn't the size it was when taught (" cw "x" ch " now, " w0 "x" h0 " then). Put it back, or teach again.", 4000, true)
        Activity("iTrak new daily log: not clicked (window " cw "x" ch ", taught at " w0 "x" h0 ")")
        return false
    }
    n := c["Clicks"]
    loop n {
        k := A_Index
        if !ITrakSpot(win, Integer(c["X" k]), Integer(c["Y" k]), w0, h0, &x, &y) || !AlertOnScreen(x, y) {
            Tip("The iTrak window is too small for the taught spot (or off the screen). Make it bigger, or teach again.", 4000, true)
            Activity("iTrak new daily log: not clicked (spot " k " outside the window)")
            MouseMove ox, oy, 0
            return false
        }
        if !WinActive("ahk_id " win) {
            Tip("iTrak lost the front. Nothing more was clicked.", 3000, true)
            Activity("iTrak new daily log: stopped before click " k " (iTrak lost the front)")
            return false
        }
        if k > 1
            Sleep pause
        MouseMove x, y, 0
        SpeedWait(60, 20)
        Click
    }
    SpeedWait(60, 20)
    MouseMove ox, oy, 0
    if count
        Tip("New daily log", 1000)
    Activity("iTrak: new daily log clicked (" n " click" (n = 1 ? "" : "s") ", window " cw "x" ch ")" (c["Src"] = "team" ? " (team setup)" : ""))
    NewLogClicks := n       ; for the full-entry log's clicks saved (v3.35.5)
    if count
        CountSaved("", 0, "iTrak new daily log", n)
    return true
}

; =====================================================================
;  FULL-ENTRY DAILY LOGS  -  Ctrl+Alt+F picks one, Ctrl+Alt+Shift+F teaches  (v3.20.0)
;  For logs that never change (Break, Table Drop, Card Destruction...):
;  +Break = Surveillance | Duty | NA | Break    in templates.txt
;  Ctrl+Alt+F shows the list; type the first letters, Enter. Watchlog
;  clicks New daily log (taught with Ctrl+Alt+Shift+I), waits for the new
;  "Daily Log Entry" window to open, then clicks each
;  field it was taught (Ctrl+Alt+Shift+F: open a daily log, hover over
;  Location, Topic, Reference and Synopsis, F8 on each) and types the
;  wording: the drop-downs are typed in full and accepted with Enter, the
;  Reference is typed, the Synopsis is pasted. End Time is left alone and
;  nothing is saved: you click Now and Save yourself. Spots are numbers
;  measured from inside that Daily Log Entry window, so it can open anywhere.
; =====================================================================
; (set up by RegisterHotkeys, see HotkeyDefs)
; (set up by RegisterHotkeys, see HotkeyDefs)

EntryFields := ["Location", "Topic", "Reference", "Synopsis"]

; The daily log form opens as its OWN Citrix window, titled like
; "Daily Log Entry - N/A - \\Remote" (not "iTrak"), so the field spots are
; measured from it and not from the main iTrak window (v3.20.1).
; [ITrak] EntryWindow= changes what it looks for.
EntryWin() {
    SetTitleMatchMode 2
    spec := Trim(CfgRead("ITrak", "EntryWindow", "Daily Log Entry ahk_exe wfica32.exe"))
    return WinExist(spec)
}

; Every open daily log form's window id, as a Map
EntryWins() {
    SetTitleMatchMode 2
    m := Map()
    spec := Trim(CfgRead("ITrak", "EntryWindow", "Daily Log Entry ahk_exe wfica32.exe"))
    for h in WinGetList(spec)
        m[h] := true
    return m
}

; The taught field spots as a Map (LocX LocY ... W H), or "" when none
EntryLoad() {
    global ITrakFile, EntryFields
    c := Map()
    try {
        for k in EntryFields
            for ax in ["X", "Y"]
                c[k ax] := Trim(IniRead(ITrakFile, "Fields", k ax, ""))
        c["W"] := Trim(IniRead(ITrakFile, "Fields", "W", ""))
        c["H"] := Trim(IniRead(ITrakFile, "Fields", "H", ""))
    } catch
        return ""
    for k, v in c
        if !IsInteger(v)
            return ""
    ; End Time's Now button (v3.20.2): optional, only for logs that end with | end
    try {
        ex := Trim(IniRead(ITrakFile, "Fields", "EndNowX", "")), ey := Trim(IniRead(ITrakFile, "Fields", "EndNowY", ""))
        if IsInteger(ex) && IsInteger(ey)
            c["EndNowX"] := ex, c["EndNowY"] := ey
    }
    ; the Save button (v3.38.0): optional, only for Save after fill
    try {
        sx := Trim(IniRead(ITrakFile, "Fields", "SaveX", "")), sy := Trim(IniRead(ITrakFile, "Fields", "SaveY", ""))
        if IsInteger(sx) && IsInteger(sy)
            c["SaveX"] := sx, c["SaveY"] := sy
    }
    return c
}

; ---- Save after fill (v3.38.0) ----------------------------------------
; OFF unless switched on (tray > iTrak > Save after fill, kept on this PC;
; team-settings.ini [ITrak] SaveAfterFill=yes is the default for a PC that
; hasn't chosen). After a daily log is filled in completely (Location,
; Topic, Reference and Synopsis all have text), Watchlog waits 2 seconds
; showing "Saving..." (Esc stops it) and clicks iTrak's Save button, which
; is taught with tray > iTrak > Teach the Save button. A log the template
; leaves a box empty in (fill, jack, bv: Reference is yours) is never saved.
SaveAfterFillOn() {
    v := ""
    try v := Trim(IniRead(LastUsedFile, "ITrak", "SaveAfterFill", ""))
    if v = ""
        v := CfgRead("ITrak", "SaveAfterFill", "no")
    return RegExMatch(StrLower(Trim(v)), "^(yes|on|1|true)$") > 0
}

ToggleSaveAfterFill(*) {
    on := !SaveAfterFillOn()
    try DirCreate DataDir
    TryIniWrite(on ? "1" : "0", LastUsedFile, "ITrak", "SaveAfterFill")
    BuildTrayMenu()
    f := EntryLoad()
    Activity("Save after fill " (on ? "on" : "off"))
    if on && !(f && f.Has("SaveX"))
        MsgBox "Save after fill is on, but the Save button isn't taught on this PC yet.`n`nOpen a daily log in iTrak, then tray > iTrak > Teach the Save button. Until then nothing is saved for you.", "Save after fill", "Icon!"
    else
        Tip("Save after fill: " (on ? "ON (Esc during Saving... stops it)" : "OFF"), 2500, true)
}

; Clicks Save in the daily log window, after a 2 s warning that Esc cancels.
; True when it clicked.
EntrySaveClick(win, f, name) {
    w0 := Integer(f["W"]), h0 := Integer(f["H"])
    warn := SpeedMs("ITrak", "SaveWarn", 2000, 800)      ; v3.38.1: 1.2 s at Fast, 0.8 s at Fastest
    Tip("Saving the log in " Round(warn / 1000, 1) " s...  Esc stops it", warn, true)
    deadline := A_TickCount + warn
    while A_TickCount < deadline {
        if GetKeyState("Esc", "P") {
            Tip("Not saved (Esc)", 1500, true)
            Activity("Full-entry log " name ": Save stopped with Esc")
            return false
        }
        Sleep 50
    }
    if !WinActive("ahk_id " win) {
        Activity("Full-entry log " name ": not saved (iTrak lost the front)")
        return false
    }
    if !ITrakSpot(win, Integer(f["SaveX"]), Integer(f["SaveY"]), w0, h0, &x, &y) || !AlertOnScreen(x, y) {
        Activity("Full-entry log " name ": not saved (Save spot outside the window)")
        return false
    }
    MouseMove x, y, 0
    SpeedWait(60, 20)
    Click
    SpeedWait(120, 40)
    Activity("Full-entry log " name ": Save clicked")
    return true
}

; Teaches where iTrak's Save button is on the Daily Log Entry form (one spot)
TeachSaveSpot() {
    global TeachBusy, ITrakFile
    if TeachBusy
        return
    if !EntryLoad() {
        MsgBox "Teach the daily log fields first (" HK("entryteach") "), then this.", "Teach the Save button", "Icon!"
        return
    }
    win := EntryWin()
    if !win {
        MsgBox "Open a daily log in iTrak first, so the Daily Log Entry form is showing, then run this again.", "Teach the Save button", "Icon!"
        return
    }
    TeachBusy := true
    try {
        if TeachWait("Hover over the daily log's  Save  button and press F8 (or Ctrl+Alt+Shift+A)   (do NOT click it)   (Ctrl+Alt+Esc cancels)") {
            win := EntryWin()
            if !win || !ITrakPoint(win, &x, &y)
                MsgBox "That spot isn't inside the Daily Log Entry window. Nothing saved. Try again.", "Teach the Save button", "Icon!"
            else {
                TryIniWrite(x, ITrakFile, "Fields", "SaveX")
                TryIniWrite(y, ITrakFile, "Fields", "SaveY")
                Activity("iTrak: Save button taught (" x "," y ")")
                MsgBox "Saved. With tray > iTrak > Save after fill switched on, a completely filled daily log is saved for you (2 seconds' warning, Esc stops it).", "Teach the Save button"
            }
        }
    } catch as err
        MsgBox "Teach the Save button stopped: " err.Message, "Teach the Save button", "Icon!"
    TeachBusy := false
}

EntryPickWin := ""

#HotIf IsObject(EntryPickWin) && WinActive("ahk_id " EntryPickWin.gui.Hwnd)
Down:: EntryPickMove(1)
Up:: EntryPickMove(-1)
#HotIf

ShowEntryPick() {
    global EntryPickWin
    if IsObject(EntryPickWin) {
        try WinActivate "ahk_id " EntryPickWin.gui.Hwnd
        return
    }
    if !Entries.Length {
        MsgBox "There are no full-entry logs yet.`n`nAdd lines to templates.txt like:`n+Break = Surveillance | Duty | NA | Break`n(Location | Topic | Reference | Synopsis), then press Ctrl+Alt+R.", "Full-entry logs", "Icon!"
        return
    }
    target := WinExist("A")
    g := WGui("+AlwaysOnTop +ToolWindow", "Full-entry daily log")
    g.SetFont("s10", "Segoe UI")
    g.MarginX := 14, g.MarginY := 12
    g.AddText(, "Type the first letters, then Enter. It opens a new daily log in iTrak and fills it in.")
    ed := g.AddEdit("w380")
    lb := g.AddListBox("w380 r" Min(Max(Entries.Length, 3), 10))
    g.AddButton("Default w100", "Run").OnEvent("Click", Run)
    g.AddButton("x+8 yp w100", "Cancel").OnEvent("Click", Cancel)
    shown := []
    EntryPickWin := {gui: g, lb: lb}
    ed.OnEvent("Change", Refill)
    g.OnEvent("Escape", Cancel)
    g.OnEvent("Close", Cancel)
    Refill()
    g.Show()

    Refill(*) {
        typed := StrLower(Trim(ed.Text))
        shown := []
        for e in Entries
            if typed = "" || InStr(StrLower(e.name), typed) = 1
                shown.Push(e)
        for e in Entries
            if typed != "" && InStr(StrLower(e.name), typed) > 1
                shown.Push(e)
        lb.Delete()
        names := []
        for e in shown
            names.Push(e.name)
        if names.Length {
            lb.Add(names)
            lb.Choose(1)
        }
    }
    Cancel(*) {
        global EntryPickWin
        EntryPickWin := ""
        g.Destroy()
    }
    Run(*) {
        global EntryPickWin
        i := lb.Value
        if !i || i > shown.Length
            return
        e := shown[i]
        EntryPickWin := ""
        g.Destroy()
        try WinActivate "ahk_id " target
        RunEntry(e)
    }
}

EntryPickMove(d) {
    lb := EntryPickWin.lb
    n := SendMessage(0x18B, 0, 0, lb.Hwnd)      ; LB_GETCOUNT
    if n < 1
        return
    i := lb.Value + d
    lb.Choose(Max(1, Min(n, i)))
}

; The bay entered at the start of this shift (last 14 hours), or "" when none
SavedBay() {
    if PcBay() != ""
        return PcBay()      ; the bay of this PC (v3.40.0)
    try {
        v := Trim(IniRead(LastUsedFile, "LastUsed", "Bay", ""))
        at := IniRead(LastUsedFile, "LastUsed", "Bay.at", "")
        if v != "" && IsTimeStamp(at) && DateDiff(A_Now, at, "Hours") < 14
            return v
    }
    return ""
}

; Fills a new daily log. Keys counted as saved: 5 for each drop-down (a
; few letters, Enter, the click), the full length of the Reference and
; the Synopsis plus a click each, and the 2 for the new-log click.
RunEntry(e, useOpen := false) {
    global EntryFields, LastRun, NewLogClicks
    clicks := 0         ; clicks saved (v3.35.5): new log, each box, End Time Now
    t0 := A_TickCount, tWin := 0    ; how long it took (v3.38.0): see Shift count
    if !e.HasOwnProp("src") || e.src != "code"
        LogClockStart()
    f := EntryLoad()
    if !f {
        MsgBox "The daily log fields haven't been taught on this PC yet.`n`nOpen a new daily log in iTrak, then press Ctrl+Alt+Shift+F and follow the steps.", "Full-entry daily log", "Icon!"
        return
    }
    ; the finder's recent list (v3.36.0): a full-entry log by name (not a code word's own log)
    if !e.HasOwnProp("src") || e.src != "code"
        NotePick({kind: "e", e: e})
    syn := e.syn
    ; {Bay?}: always asks which bay (start of shift), offering the last one,
    ; and keeps the answer for the rest of the shift (v3.20.3)
    if InStr(syn, "{Bay?}") {
        last := ""
        try last := Trim(IniRead(LastUsedFile, "LastUsed", "Bay", ""))
        bay := PcBay()      ; the bay of this PC: not asked (v3.40.0)
        if bay = "" {
            ib := InputBox("Which bay is this PC?`n`nKept for this PC, so it is only asked once.", "Watchlog - " e.name, "w320 h160", last)
            if ib.Result != "OK" || Trim(ib.Value) = ""
                return
            bay := Trim(ib.Value)
            SetPcBay(bay)
        }
        try {
            if !DirExist(DataDir)
                DirCreate DataDir
            IniWrite bay, LastUsedFile, "LastUsed", "Bay"
            IniWrite A_Now, LastUsedFile, "LastUsed", "Bay.at"
        }
        syn := StrReplace(syn, "{Bay?}", bay)
    }
    if InStr(syn, "{Bay}") {
        bay := SavedBay()
        if bay = "" {
            ib := InputBox("Which bay are you on? (Start of shift keeps it for the rest of the shift.)", "Watchlog - " e.name, "w320 h140")
            if ib.Result != "OK" || Trim(ib.Value) = ""
                return
            bay := Trim(ib.Value)
            SetPcBay(bay)
            try {
                if !DirExist(DataDir)
                    DirCreate DataDir
                IniWrite bay, LastUsedFile, "LastUsed", "Bay"
                IniWrite A_Now, LastUsedFile, "LastUsed", "Bay.at"
            }
        }
        syn := StrReplace(syn, "{Bay}", bay)
    }
    ; a code word (useOpen) fills the daily log that is already open (the one in
    ; front if there are several), and opens a new one only when none is (v3.24.0)
    win := 0
    if useOpen {
        ents := EntryWins()
        act := WinExist("A")
        if ents.Has(act)
            win := act
        else
            for h in ents {
                win := h
                break
            }
    }
    if !win {
        before := EntryWins()
        if !ITrakNewLog(false)
            return
        clicks += NewLogClicks
        ; wait (at most EntryWait ms) for the NEW Daily Log Entry window
        wait := Integer(CfgRead("ITrak", "EntryWait", "8000"))
        deadline := A_TickCount + wait
        while !win && A_TickCount < deadline {
            for h in EntryWins()
                if !before.Has(h)
                    win := h
            if !win
                Sleep 30                ; (was 100: looks sooner, v3.38.1)
        }
        if !win {
            Tip("The new daily log window didn't open. Nothing was filled in.", 4000, true)
            Activity("Full-entry log " e.name ": no new Daily Log Entry window appeared within " wait " ms")
            return
        }
        Sleep SpeedMs("ITrak", "EntrySettle", 600, 150)      ; let it finish drawing
    }
    tWin := A_TickCount - t0
    try WinActivate "ahk_id " win
    if !WinWaitActive("ahk_id " win, , 3) {
        Tip("Couldn't bring the daily log to the front. Nothing was filled in.", 4000, true)
        Activity("Full-entry log " e.name ": couldn't activate the Daily Log Entry window")
        return
    }
    w0 := Integer(f["W"]), h0 := Integer(f["H"])
    CoordMode "Mouse", "Screen"
    MouseGetPos &ox, &oy
    vals := Map("Location", e.loc, "Topic", e.topic, "Reference", e.ref, "Synopsis", syn)
    LastRun := {e: e, syn: syn}
    EntryRefs[win] := e.ref        ; Custom 3 of an incident made from this log (v3.33.0)
    pause := SpeedMs("ITrak", "Pause", 300, 80)
    keys := 0       ; (was 2 for the new log click: clicks are counted apart from v3.35.5)
    for k in EntryFields {
        if vals[k] = ""
            continue
        if !ITrakSpot(win, Integer(f[k "X"]), Integer(f[k "Y"]), w0, h0, &x, &y) || !AlertOnScreen(x, y) {
            Tip("The iTrak window is too small for the " k " spot (or off the screen). Stopped.", 4000, true)
            Activity("Full-entry log " e.name ": stopped before " k " (spot outside the window)")
            return
        }
        if !WinActive("ahk_id " win) {
            Tip("iTrak lost the front. Stopped before " k ".", 3000, true)
            Activity("Full-entry log " e.name ": stopped before " k " (iTrak lost the front)")
            return
        }
        MouseMove x, y, 0
        SpeedWait(60, 20)
        Click
        clicks += 1
        Sleep pause
        if k = "Synopsis" {
            Paste(vals[k], true)
            keys += StrLen(vals[k]) + 1
        } else if k = "Reference" {
            ; v3.35.0: clear the box first. Redoing a log in the same open form
            ; left the old Reference (NA) in the box and the new NA was typed after it.
            SendInput "^a"
            Sleep 60
            EntryType vals[k]
            keys += StrLen(vals[k]) + 1
        } else {
            EntryType vals[k]
            SpeedWait(250, 120)     ; let the list narrow down to the one option
            SendInput "{Enter}"
            keys += 5
        }
        SpeedWait(120, 40)
    }
    ; End Time's Now button, for logs that end with | end (the log is complete)
    if e.end {
        if !f.Has("EndNowX") {
            Tip("End Time's Now button isn't taught yet: press Ctrl+Alt+Shift+F to teach it.", 5000, true)
            Activity("Full-entry log " e.name ": End Time Now not clicked (not taught; run Ctrl+Alt+Shift+F again)")
        } else if ITrakSpot(win, Integer(f["EndNowX"]), Integer(f["EndNowY"]), w0, h0, &x, &y) && AlertOnScreen(x, y) && WinActive("ahk_id " win) {
            SpeedWait(300, 100)
            MouseMove x, y, 0
            SpeedWait(60, 20)
            Click
            clicks += 1
            SpeedWait(120, 40)
        } else
            Activity("Full-entry log " e.name ": End Time Now not clicked (spot outside the window or window lost the front)")
    }
    ; Save after fill (v3.38.0): only a complete log, only when switched on
    saved := false
    if SaveAfterFillOn() {
        if !f.Has("SaveX")
            Tip("Save after fill is on, but the Save button isn't taught: tray > iTrak > Teach the Save button.", 4000, true)
        else if e.loc = "" || e.topic = "" || e.ref = "" || syn = ""
            Activity("Full-entry log " e.name ": not saved (a box is left for you to fill in)")
        else if EntrySaveClick(win, f, e.name)
            clicks += 1, saved := true
    }
    MouseMove ox, oy, 0
    if IsBreakLog(e)
        BreakBegin(win)
    Tip(saved ? "Filled in and saved: " e.name : "Filled in: " e.name, 1500)
    Activity("Full-entry log " e.name ": filled in (" keys " keystrokes and " clicks " clicks counted as saved; "
        . Round((A_TickCount - t0) / 1000, 1) " s, of which " Round(tWin / 1000, 1) " s for the new log window; speed " SpeedLevel() ")")
    CountSaved("log", keys, "Full log: " e.name, clicks)
    Journal("Full log: " e.name, "Location: " e.loc "`n" "Topic: " e.topic "`n" "Reference: " e.ref "`n" "Synopsis: " syn, keys)
}

; Types text key by key (what Citrix handles best), a little slower than normal
EntryType(text) {
    TypeDelays(&d, &p)      ; 20/10 at Normal, 12/6 at Fast, 8/4 at Fastest (v3.38.1)
    SetKeyDelay d, p
    SendEvent "{Text}" text
}

TeachEntryFields() {
    global TeachBusy
    if TeachBusy
        return
    TeachBusy := true
    try TeachEntryFieldsRun()
    catch as err
        MsgBox "Teach daily log fields stopped: " err.Message, "Teach daily log fields", "Icon!"
    TeachBusy := false
}

TeachEntryFieldsRun() {
    global ITrakFile, EntryFields
    win := EntryWin()
    if !win {
        MsgBox "Open a new daily log in iTrak first, so the empty Daily Log Entry form is showing (its window title starts with Daily Log Entry), then run this again.", "Teach daily log fields", "Icon!"
        return
    }
    if MsgBox("Leave the empty Daily Log Entry form showing.`n`nFor each of Location, Topic, Reference and Synopsis, hover the mouse over that box and press F8, or Ctrl+Alt+Shift+A if F8 needs the Fn key (Ctrl+Alt+Esc cancels). Nothing is clicked for you while teaching. The fifth spot is End Time's Now button.`n`nStart?", "Teach daily log fields", "YesNo Icon?") != "Yes"
        return
    SetTitleMatchMode 2
    pts := Map()
    for i, k in EntryFields {
        if !TeachWait(i " of 5`nHover over the " k " box on the daily log and press F8 (or Ctrl+Alt+Shift+A)   (do NOT click it)   (Ctrl+Alt+Esc cancels)")
            return
        win := EntryWin()
        if !win || !ITrakPoint(win, &x, &y) {
            MsgBox "That spot isn't inside the Daily Log Entry window. Nothing saved. Try again.", "Teach daily log fields", "Icon!"
            return
        }
        pts[k] := [x, y]
    }
    if !TeachWait("5 of 5`nHover over End Time's  Now  button and press F8 (or Ctrl+Alt+Shift+A)   (do NOT click it)   (Ctrl+Alt+Esc cancels)")
        return
    win := EntryWin()
    if !win || !ITrakPoint(win, &x, &y) {
        MsgBox "That spot isn't inside the Daily Log Entry window. Nothing saved. Try again.", "Teach daily log fields", "Icon!"
        return
    }
    pts["EndNow"] := [x, y]
    WinGetClientPos , , &cw, &ch, "ahk_id " win
    try {
        for k in EntryFields {
            IniWrite pts[k][1], ITrakFile, "Fields", k "X"
            IniWrite pts[k][2], ITrakFile, "Fields", k "Y"
        }
        IniWrite pts["EndNow"][1], ITrakFile, "Fields", "EndNowX"
        IniWrite pts["EndNow"][2], ITrakFile, "Fields", "EndNowY"
        IniWrite cw, ITrakFile, "Fields", "W"
        IniWrite ch, ITrakFile, "Fields", "H"
    } catch {
        MsgBox "Couldn't save the spots to " ITrakFile, "Teach daily log fields", "Icon!"
        return
    }
    Activity("iTrak: daily log fields taught (window " cw "x" ch ")")
    MsgBox "Saved. Ctrl+Alt+F now fills in a full-entry log (add them to templates.txt as lines like  +Break = Surveillance | Duty | NA | Break ).`n`nThe form can open anywhere, but keep it the same size.", "Teach daily log fields"
}

TeachITrak() {
    global TeachBusy
    if TeachBusy
        return
    TeachBusy := true
    try TeachITrakRun()
    catch as err
        MsgBox "Teach iTrak stopped: " err.Message, "Teach iTrak", "Icon!"
    TeachBusy := false
}

; Where the mouse is now, inside the iTrak window: sets &x &y, false when
; it isn't over that window
ITrakPoint(win, &x, &y) {
    CoordMode "Mouse", "Screen"
    MouseGetPos &mx, &my
    WinGetClientPos &cx, &cy, &cw, &ch, "ahk_id " win
    x := mx - cx, y := my - cy
    return x >= 0 && y >= 0 && x < cw && y < ch
}

TeachITrakRun() {
    global ITrakFile
    win := ITrakWin()
    if !win {
        MsgBox "Open iTrak first (the Daily Log window).", "Teach iTrak", "Icon!"
        return
    }
    two := MsgBox("Does opening a new daily log in iTrak take TWO clicks (a button, then a line in a menu that opens)?`n`nYes = two clicks`nNo = one click", "Teach iTrak", "YesNo Icon?") = "Yes"
    if MsgBox("This takes about a minute and you do it once on each PC (or once for the whole team, if you share it afterwards).`n`nAt " (two ? "two points" : "one point") " you hover the mouse over the right spot in iTrak and press F8, or Ctrl+Alt+Shift+A if F8 needs the Fn key (Ctrl+Alt+Esc cancels). Nothing is clicked for you while teaching.`n`nStart?", "Teach iTrak", "YesNo Icon?") != "Yes"
        return
    SetTitleMatchMode 2
    if !TeachWait("1 of " (two ? 2 : 1) "`nHover over the button that opens a new daily log in iTrak and press F8 (or Ctrl+Alt+Shift+A)   (do NOT click it yet)   (Ctrl+Alt+Esc cancels)")
        return
    win := ITrakWin()
    if !win || !ITrakPoint(win, &x1, &y1) {
        MsgBox "That spot isn't inside the iTrak window. Nothing saved. Try again.", "Teach iTrak", "Icon!"
        return
    }
    x2 := "", y2 := ""
    if two {
        if !TeachWait("2 of 2`nNow click that button, and when the menu is open hover over the line that starts the new daily log and press F8 (or Ctrl+Alt+Shift+A)   (do NOT click it yet)")
            return
        win := ITrakWin()
        if !win || !ITrakPoint(win, &x2, &y2) {
            MsgBox "That spot isn't inside the iTrak window. Nothing saved. Try again.", "Teach iTrak", "Icon!"
            return
        }
    }
    WinGetClientPos , , &cw, &ch, "ahk_id " win
    try {
        try FileDelete ITrakFile
        IniWrite x1, ITrakFile, "Clicks", "X1"
        IniWrite y1, ITrakFile, "Clicks", "Y1"
        if two {
            IniWrite x2, ITrakFile, "Clicks", "X2"
            IniWrite y2, ITrakFile, "Clicks", "Y2"
        }
        IniWrite two ? 2 : 1, ITrakFile, "Clicks", "Clicks"
        IniWrite cw, ITrakFile, "Clicks", "W"
        IniWrite ch, ITrakFile, "Clicks", "H"
        IniWrite A_ScreenDPI, ITrakFile, "Clicks", "DPI"
    } catch {
        MsgBox "Couldn't save the click to " ITrakFile, "Teach iTrak", "Icon!"
        return
    }
    Activity("iTrak: new daily log taught (" x1 "," y1 (two ? "  then " x2 "," y2 : "") "  window " cw "x" ch ")")
    MsgBox "Saved. Now click " (two ? "that line" : "the button") " yourself to finish.`n`nFrom now on Ctrl+Alt+D opens a new daily log, wherever iTrak is. To share it with the team's other PCs: tray > iTrak > Share my setup with the team.", "Teach iTrak"
}

; Puts this PC's taught iTrak click in itrak.ini in the team folder, under
; this PC's screen scaling, so PCs that haven't been taught use it.
; Numbers only. A PC's own teach always wins over the team copy.
ShareITrakSetup() {
    global ITrakFile
    f := ITrakTeamFile()
    if f = "" {
        MsgBox "There's no team folder set up (the team templates file in Settings), so there's nowhere to share it.", "Share iTrak setup", "Icon!"
        return
    }
    if ITrakTaught() != "here" {
        MsgBox "iTrak isn't taught on this PC, so there's nothing of this PC's to share. Teach it first (Ctrl+Alt+Shift+I).", "Share iTrak setup", "Icon!"
        return
    }
    c := ITrakLoad()
    if !c
        return
    scale := Round(A_ScreenDPI / 96 * 100)
    if MsgBox("Share this PC's iTrak click with the team?`n`nIt goes in " f " for screens at " scale "% scaling. PCs that haven't been taught use it; a PC that has been taught keeps its own.`n`nOnly click positions are saved (numbers).", "Share iTrak setup", "YesNo Icon?") != "Yes"
        return
    sec := ITrakTeamSection()
    try {
        for k in ["X1", "Y1", "X2", "Y2", "W", "H", "Clicks"] {
            if c[k] != ""
                IniWrite c[k], f, sec, k
            else
                try IniDelete f, sec, k
        }
    } catch as e {
        MsgBox "Couldn't write to the team folder:`n" e.Message "`n`nIf OneDrive is syncing, try again in a moment.", "Share iTrak setup", "Icon!"
        return
    }
    Activity("iTrak: shared this PC's click with the team (" scale "% scaling)")
    MsgBox "Shared. PCs that haven't been taught now use this click (once OneDrive has synced the team folder).`n`nThe iTrak window should be about the same size on those PCs (maximised is best).", "Share iTrak setup"
}

; =====================================================================
;  BREAK TIME TRACKER (v3.29.0)
;  The ;break daily log (any full-entry log named Break) starts the clock;
;  the break ends when that Daily Log Entry window closes (Save & Close).
;  The minutes add up for the shift against [Break] Minutes= in
;  settings.ini (default 60). Kept in last used.ini [Break] so a reload
;  doesn't lose it; cleared by Start of shift or after 14 hours.
; =====================================================================
IsBreakLog(e) => RegExMatch(e.name, "i)^break\b")

BreakAllowed() {
    m := CfgRead("Break", "Minutes", "60")
    return IsNumber(m) && m > 0 ? m * 60 : 3600
}

; Seconds of break used this shift (the open one counted up to now)
BreakUsedSecs() {
    BreakCheckStale()
    used := 0, openAt := ""
    try used := Integer(IniRead(LastUsedFile, "Break", "Used", "0"))
    try openAt := IniRead(LastUsedFile, "Break", "OpenSince", "")
    if openAt != ""
        used += DateDiff(A_Now, openAt, "Seconds")
    return used
}

BreakLeftSecs() => BreakAllowed() - BreakUsedSecs()

; Seconds as minutes and seconds: 725 -> "12 m 05 s" (v3.38.3)
BreakFmt(secs) {
    secs := Max(Integer(secs), 0)
    return (secs // 60) " m " Format("{:02}", Mod(secs, 60)) " s"
}

; "Break: 41 m 05 s left (18 m 55 s of 60 m used)" or "On break 12 m 05 s, 30 m 00 s left"
BreakText() {
    left := BreakLeftSecs()
    openAt := ""
    try openAt := IniRead(LastUsedFile, "Break", "OpenSince", "")
    tail := left >= 0 ? BreakFmt(left) " left" : "over by " BreakFmt(-left)
    if openAt != ""
        return "On break " BreakFmt(DateDiff(A_Now, openAt, "Seconds")) ", " tail
    return "Break: " tail " (" BreakFmt(BreakUsedSecs()) " of " BreakAllowed() // 60 " m used)"
}

; Clears a tally from an earlier shift (14 hours after the first break)
BreakCheckStale() {
    since := ""
    try since := IniRead(LastUsedFile, "Break", "Since", "")
    if since != "" && DateDiff(A_Now, since, "Hours") >= 14
        BreakReset()
}

BreakReset() {
    try IniDelete LastUsedFile, "Break"
    SetTimer BreakWatch, 0
    SetIconTip()
}

BreakBegin(win) {
    BreakCheckStale()
    try {
        if !DirExist(DataDir)
            DirCreate DataDir
        if IniRead(LastUsedFile, "Break", "Since", "") = ""
            IniWrite A_Now, LastUsedFile, "Break", "Since"
        ; a break log already open is ended first (it can't be counted twice)
        if IniRead(LastUsedFile, "Break", "OpenSince", "") != ""
            BreakEnd()
        IniWrite A_Now, LastUsedFile, "Break", "OpenSince"
        IniWrite win, LastUsedFile, "Break", "Win"
    }
    Activity("Break started (" BreakText() ")")
    SetTimer BreakWatch, 2000
    SetIconTip()
}

; Change the break time used this shift by hand (v3.33.2): tray menu >
; Change break time, or the Change button on the shift dashboard. Type the
; minutes used (45) or the minutes left (15 left). If a break log is open
; now, it keeps counting on from the new number.
BreakEdit(*) {
    allowed := BreakAllowed() // 60
    before := BreakUsedSecs()
    openAt := ""
    try openAt := IniRead(LastUsedFile, "Break", "OpenSince", "")
    ib := InputBox("Break time used so far this shift (you get " allowed " minutes)."
        . "`nType minutes, like  45  or minutes and seconds, like  45:30"
        . "`nOr type the time left, like  15 left  or  14:55 left"
        . (openAt != "" ? "`n`nYou're on break now: it keeps counting on from this number." : "")
        . "`n`n0 starts the shift's break time fresh.", "Watchlog - Break time", "w400 h" (openAt != "" ? 230 : 200), before // 60 ":" Format("{:02}", Mod(before, 60)))
    if ib.Result != "OK"
        return false
    v := StrLower(Trim(ib.Value))
    if !RegExMatch(v, "^(\d{1,3})(?:\s*:\s*(\d{1,2}))?\s*(min|mins|minutes)?\s*(left)?$", &m) {
        MsgBox "Type minutes, like  45  (used), minutes and seconds, like  45:30  or  15 left.", "Watchlog - Break time", "Icon!"
        return false
    }
    newSecs := Integer(m[1]) * 60 + (m[2] != "" ? Min(Integer(m[2]), 59) : 0)
    if m[4] != ""
        newSecs := Max(allowed * 60 - newSecs, 0)
    try {
        if !DirExist(DataDir)
            DirCreate DataDir
        if IniRead(LastUsedFile, "Break", "Since", "") = ""
            IniWrite A_Now, LastUsedFile, "Break", "Since"
        IniWrite newSecs, LastUsedFile, "Break", "Used"
        if openAt != ""
            IniWrite A_Now, LastUsedFile, "Break", "OpenSince"
    } catch as e {
        MsgBox "Couldn't save the break time:`n" e.Message, "Watchlog - Break time", "Icon!"
        return false
    }
    Activity("Break time changed by hand: " BreakFmt(before) " -> " BreakFmt(newSecs) " used (" BreakText() ")")
    SetIconTip()
    Tip(BreakText(), 3000)
    return true
}

; After a reload: keep watching a break log that is still open
BreakResume() {
    openAt := ""
    try openAt := IniRead(LastUsedFile, "Break", "OpenSince", "")
    if openAt != ""
        SetTimer BreakWatch, 2000
    SetIconTip()
}

BreakWatch() {
    win := 0, openAt := ""
    try win := Integer(IniRead(LastUsedFile, "Break", "Win", "0"))
    try openAt := IniRead(LastUsedFile, "Break", "OpenSince", "")
    if openAt = "" {
        SetTimer BreakWatch, 0
        return
    }
    if !win || !WinExist("ahk_id " win)
        BreakEnd()
    else
        SetIconTip()
}

BreakEnd() {
    openAt := "", used := 0
    try openAt := IniRead(LastUsedFile, "Break", "OpenSince", "")
    if openAt = ""
        return
    secs := DateDiff(A_Now, openAt, "Seconds")
    try used := Integer(IniRead(LastUsedFile, "Break", "Used", "0"))
    try {
        IniWrite used + secs, LastUsedFile, "Break", "Used"
        IniDelete LastUsedFile, "Break", "OpenSince"
        IniDelete LastUsedFile, "Break", "Win"
    }
    SetTimer BreakWatch, 0
    Activity("Break ended after " BreakFmt(secs) " (" BreakText() ")")
    Tip("Break " BreakFmt(secs) ". " BreakText(), 4000)
    SetIconTip()
}

; =====================================================================
;  COUNT SHEET (v3.39.0)
;  The soft count as one checklist instead of four code words. A new
;  count asks two things (tables today? which pod first?) and builds the
;  day's lines. Ctrl+Alt+T stamps the next line with the time now and
;  types it where the cursor is (the reopened count log's Synopsis);
;  lines with a total ask for the amount only. Ctrl+Alt+Shift+T shows the
;  sheet: skip, undo, edit, Tables Buy, emergency pull, note, copy all.
;  Wording: @count-tables / @count-slots / @count-tablesbuy lists in
;  templates.txt ([first] [second] [date], $___ = amount), else built in.
;  Kept in count sheet.ini on this PC so a reload doesn't lose it;
;  cleared by New count, after 14 hours, or by Start of shift 8 hours on.
; =====================================================================
ScFile := DataDir "\count sheet.ini"
ScLines := []           ; {state: p pending | d done | s skipped, time: "10:03", text}
ScStarted := ""
ScLoaded := false
ScWin := ""
ScSetupWin := ""

ScWording(kind) {
    if Lists.Has("count-" kind) && Lists["count-" kind].Length
        return Lists["count-" kind]
    if kind = "tables"
        return ["Count Team entered Count Room for Soft Count start."
            , "Tables Soft Count started."
            , "[date]; $___. Starting Pod [first] Soft Count."
            , "Pod [first] Total; $___. Calling Main Banker for Partial Buy."
            , "Main Banker entered for Partial Buy."
            , "Partial complete, totals confirmed. Count Team on break."
            , "Count Team back from break. Pod [second] Soft Count started."
            , "Pod [second] Total; $___. Calling Main Banker for Buy."
            , "Main Banker entered for Buy."
            , "Buy complete, totals confirmed. Calling Security for Sweep."
            , "Security Officer entered Count Room for Sweep."
            , "Sweep complete."]
    if kind = "slots"
        return ["Count Team entered Count Room for Soft Count start. Pod [first] Soft Count started."
            , "Pod [first] complete. Count Team on break."
            , "Count Team back from break. Pod [second] Soft Count started."
            , "Pod 1 and 2 Total; $___. Calling Main Banker for Buy."
            , "Main Banker entered for Buy."
            , "Buy complete, totals confirmed. Calling Security for Sweep."
            , "Security Officer entered Count Room for Sweep."
            , "Sweep complete."]
    return ["Calling Main Banker for Tables Buy."
        , "Main Banker entered for Tables Buy."
        , "Tables Buy complete, totals confirmed."]
}

; 13 -> 13th
ScOrdinal(num) {
    if Mod(num, 100) >= 11 && Mod(num, 100) <= 13
        return num "th"
    last := Mod(num, 10)
    return num (last = 1 ? "st" : last = 2 ? "nd" : last = 3 ? "rd" : "th")
}

ScFillIn(text, firstPod) {
    text := StrReplace(text, "[first]", firstPod)
    text := StrReplace(text, "[second]", firstPod = 1 ? 2 : 1)
    text := StrReplace(text, "[date]", FormatTime(, "MMM") ", " ScOrdinal(Integer(FormatTime(, "d"))))
    return StrReplace(text, "|", "/")
}

ScFirstPod() {
    pod := "2"
    try pod := IniRead(ScFile, "Sheet", "First", "2")
    return pod = "1" ? 1 : 2
}

ScLoad() {
    global ScLines, ScStarted, ScLoaded
    if !ScLoaded {
        ScLoaded := true
        ScLines := [], ScStarted := ""
        try ScStarted := IniRead(ScFile, "Sheet", "Started", "")
        total := 0
        try total := Integer(IniRead(ScFile, "Sheet", "N", "0"))
        loop total {
            row := ""
            try row := IniRead(ScFile, "Lines", String(A_Index), "")
            parts := StrSplit(row, "|", , 3)
            if parts.Length = 3 && parts[3] != ""
                ScLines.Push({state: parts[1], time: parts[2], text: parts[3]})
        }
    }
    old := 0
    if ScStarted != ""
        try old := DateDiff(A_Now, ScStarted, "Hours")
    if old >= 14
        ScReset()
}

ScSave() {
    try {
        if !DirExist(DataDir)
            DirCreate DataDir
        try IniDelete ScFile, "Lines"
        IniWrite ScStarted, ScFile, "Sheet", "Started"
        IniWrite ScLines.Length, ScFile, "Sheet", "N"
        for ln in ScLines
            IniWrite ln.state "|" ln.time "|" ln.text, ScFile, "Lines", String(A_Index)
    } catch as e {
        Activity("Count sheet couldn't be saved: " e.Message)
    }
}

ScReset() {
    global ScLines, ScStarted, ScWin
    ScLines := [], ScStarted := ""
    try FileDelete ScFile
    if IsObject(ScWin) {
        try ScWin.gui.Destroy()
        ScWin := ""
    }
}

; Start of shift clears a sheet left from an earlier shift (8 hours or more)
ScShiftReset() {
    ScLoad()
    old := 0
    if ScStarted != ""
        try old := DateDiff(A_Now, ScStarted, "Hours")
    if old >= 8
        ScReset()
}

ScBegin(tables, firstPod) {
    global ScLines, ScStarted
    ScLines := []
    for text in ScWording(tables ? "tables" : "slots")
        ScLines.Push({state: "p", time: "", text: ScFillIn(text, firstPod)})
    ScStarted := A_Now
    ScSave()
    try {
        IniWrite firstPod, ScFile, "Sheet", "First"
        IniWrite tables ? 1 : 0, LastUsedFile, "Count", "Tables"
        IniWrite firstPod, LastUsedFile, "Count", "First"
    }
    Activity("Count sheet started (" (tables ? "tables and slots" : "slots only") ", Pod " firstPod " first, " ScLines.Length " lines)")
}

; The first line still to do, 0 when the sheet is finished
ScNext() {
    for ln in ScLines
        if ln.state = "p"
            return A_Index
    return 0
}

ScLastDone() {
    pos := 0
    for ln in ScLines
        if ln.state = "d"
            pos := A_Index
    return pos
}

; 70385 -> 70,385   1144.005k -> 1,144,005   1.2m -> 1,200,000
ScMoney(typed) {
    clean := StrLower(StrReplace(StrReplace(StrReplace(Trim(typed), "$"), ","), " "))
    if !RegExMatch(clean, "^(\d+(?:\.\d+)?|\.\d+)(k|m)?$", &mt)
        return Trim(typed)
    amt := Float(mt[1])
    if mt[2] = "k"
        amt *= 1000
    else if mt[2] = "m"
        amt *= 1000000
    return FixMoney(Abs(amt - Round(amt)) < 0.005 ? String(Integer(Round(amt))) : Format("{:.2f}", amt))
}

; A line with $___ asks for the amount. False = cancelled.
ScAskAmount(text, &filled) {
    filled := text
    if !InStr(text, "$___")
        return true
    if IsObject(ScWin)
        try ScWin.gui.Opt("+OwnDialogs")
    ib := InputBox(text "`n`nType the amount, like  70385  or  1144.005k`nLeave it empty to fill it in later.", "Watchlog - Count sheet", "w460 h190")
    if ib.Result != "OK"
        return false
    amt := ScMoney(ib.Value)
    filled := StrReplace(text, "$___", "$" (amt != "" ? amt : "XXX,XXX"), , , 1)
    return true
}

; True when the window belongs to Watchlog itself (never paste there)
ScOwnWindow(hwnd) {
    if !hwnd
        return true
    own := true
    try own := WinGetPID("ahk_id " hwnd) = DllCall("GetCurrentProcessId", "UInt")
    return own
}

; Stamps a line with the time now. which = 0 means the next one. With a
; target window the line is typed there (on a new line after the first);
; without one it goes on the clipboard.
ScStamp(which := 0, target := 0) {
    global LeftOnClip
    ScLoad()
    if !which
        which := ScNext()
    if !which || which > ScLines.Length
        return false
    ln := ScLines[which]
    filled := ""
    if !ScAskAmount(ln.text, &filled)
        return false
    ln.text := filled, ln.time := FormatTime(, "HH:mm"), ln.state := "d"
    ; a line done early moves up behind the last done one, so the log reads in time order
    ScLines.RemoveAt(which)
    ScLines.InsertAt(ScLastDone() + 1, ln)
    ScSave()
    full := ln.time " - " ln.text
    saved := Max(StrLen(full) - 3, 0)
    Journal("Soft count step", full, saved)
    CountSaved("log", saved, "Soft count step")
    Activity("Count sheet: line " ScLastDone() " of " ScLines.Length " stamped")
    ScRefresh()
    nx := ScNext()
    after := nx ? "Next: " ScLines[nx].text : "That was the last line."
    if target && !ScOwnWindow(target) {
        if !WinActive("ahk_id " target) && !ScReturn(target) {
            KeepOnClip(full)
            return true
        }
        first := ScLastDone() = 1
        Paste((first || CfgRead("Count", "NewLine", "before") = "none" ? "" : "`n") full, true)
        Tip(full "`n" after, 4000)
    } else {
        A_Clipboard := full
        LeftOnClip := full
        Tip(full "`nCopied: click at the end of the log and press Ctrl+V.`n" after, 5000)
    }
    return true
}

ScReturn(target) {
    if !WinExist("ahk_id " target)
        return false
    return ReturnTo(target)
}

; Ctrl+Alt+T: stamp the next line where the cursor is (a new count asks first)
ScKey(*) {
    ScLoad()
    target := WinExist("A")
    if !ScLines.Length {
        ScSetup()
        return
    }
    if !ScNext() {
        ShowCountSheet()
        Tip("The count sheet is finished. New count starts the next one.", 3500)
        return
    }
    ScStamp(0, target)
}

; New count: the two questions
ScSetup() {
    global ScSetupWin
    if IsObject(ScSetupWin) {
        try WinActivate "ahk_id " ScSetupWin.Hwnd
        return
    }
    target := WinExist("A")
    lastT := "1", lastF := "2"
    try lastT := IniRead(LastUsedFile, "Count", "Tables", "1")
    try lastF := IniRead(LastUsedFile, "Count", "First", "2")
    g := WGui("+AlwaysOnTop +ToolWindow", "Count sheet - new count")
    g.SetFont("s10", "Segoe UI")
    g.MarginX := 14, g.MarginY := 12
    g.AddText(, "What are they counting today?")
    rTables := g.AddRadio("Group" (lastT = "0" ? "" : " Checked"), "&Tables and slots")
    g.AddRadio(lastT = "0" ? "Checked" : "", "&Slots only")
    g.AddText("y+14", "Which pod do they start with?")
    rPod1 := g.AddRadio("Group" (lastF = "1" ? " Checked" : ""), "Pod &1 first")
    g.AddRadio(lastF = "1" ? "" : "Checked", "Pod &2 first")
    g.AddButton("Default w120 y+16", "Start").OnEvent("Click", Go)
    g.AddButton("x+8 yp w100", "Cancel").OnEvent("Click", Cancel)
    g.OnEvent("Escape", Cancel)
    g.OnEvent("Close", Cancel)
    ScSetupWin := g
    g.Show()

    Cancel(*) {
        global ScSetupWin
        ScSetupWin := ""
        g.Destroy()
    }
    Go(*) {
        global ScSetupWin
        tables := rTables.Value, firstPod := rPod1.Value ? 1 : 2
        ScSetupWin := ""
        g.Destroy()
        ScBegin(tables, firstPod)
        ShowCountSheet()
        Tip("Count sheet ready. In the count log, click at the end and press " HK("count") " for each line.", 5000)
    }
}

ScLogText() {
    out := ""
    for ln in ScLines
        if ln.state = "d"
            out .= (out = "" ? "" : "`r`n") ln.time " - " ln.text
    return out
}

ScRefresh() {
    if !IsObject(ScWin)
        return
    lv := ScWin.lv
    nx := ScNext()
    try {
        lv.Opt("-Redraw")
        lv.Delete()
        for ln in ScLines
            lv.Add(, ln.state = "d" ? "done" : ln.state = "s" ? "skipped" : A_Index = nx ? "NEXT" : "", ln.time, ln.text)
        if nx
            lv.Modify(nx, "Select Focus Vis")
        lv.Opt("+Redraw")
    }
}

; Ctrl+Alt+Shift+T: the sheet itself
ShowCountSheet(*) {
    global ScWin
    ScLoad()
    if !ScLines.Length {
        ScSetup()
        return
    }
    if IsObject(ScWin) {
        ScRefresh()
        try ScWin.gui.Show()
        return
    }
    g := WGui("+ToolWindow", "Count sheet")
    g.SetFont("s10", "Segoe UI")
    g.MarginX := 14, g.MarginY := 12
    g.AddText("w600", "In iTrak: reopen the count log, click at the end of the Synopsis and press " HK("count") ". The next line is typed there with the time now. Here, Enter stamps the picked line and copies it.")
    lv := g.AddListView("w600 r15 -Multi NoSortHdr", ["", "Time", "Line"])
    lv.ModifyCol(1, 65), lv.ModifyCol(2, 55), lv.ModifyCol(3, 455)
    g.AddButton("xm y+10 w110 Default", "Stamp").OnEvent("Click", StampIt)
    g.AddButton("x+6 yp w110", "Skip / unskip").OnEvent("Click", SkipIt)
    g.AddButton("x+6 yp w100", "Undo last").OnEvent("Click", UndoIt)
    g.AddButton("x+6 yp w80", "Edit...").OnEvent("Click", EditIt)
    g.AddButton("x+6 yp w120", "Copy whole log").OnEvent("Click", CopyAll)
    g.AddText("xm y+14", "Add:")
    g.AddButton("x+8 yp-4 w100", "Tables Buy").OnEvent("Click", AddBuy)
    g.AddButton("x+6 yp w120", "Emergency pull").OnEvent("Click", AddPull)
    g.AddButton("x+6 yp w80", "Note...").OnEvent("Click", AddNote)
    g.AddButton("x+60 yp w100", "New count").OnEvent("Click", NewOne)
    g.AddButton("x+6 yp w70", "Close").OnEvent("Click", HideIt)
    g.OnEvent("Escape", HideIt)
    g.OnEvent("Close", HideIt)
    ScWin := {gui: g, lv: lv}
    ScRefresh()
    g.Show()

    HideIt(*) {
        g.Hide()
    }
    Picked() {
        row := lv.GetNext()
        return row && row <= ScLines.Length ? row : 0
    }
    StampIt(*) {
        row := Picked()
        if row && ScLines[row].state != "p"
            row := 0
        if !row && !ScNext() {
            Tip("Every line is done. Copy whole log, or New count.", 3000)
            return
        }
        ScStamp(row, 0)
    }
    SkipIt(*) {
        row := Picked()
        if !row || ScLines[row].state = "d"
            row := ScNext()
        if !row
            return
        ScLines[row].state := ScLines[row].state = "s" ? "p" : "s"
        ScSave()
        ScRefresh()
    }
    UndoIt(*) {
        row := ScLastDone()
        if !row
            return
        was := ScLines[row].time " - " ScLines[row].text
        ScLines[row].state := "p", ScLines[row].time := ""
        ScSave()
        ScRefresh()
        Activity("Count sheet: last stamp undone")
        Tip("Undone here: " was "`nIf it's already in the log, take it out there too.", 5000)
    }
    EditIt(*) {
        row := Picked()
        if !row
            return
        ln := ScLines[row]
        g.Opt("+OwnDialogs")
        ib := InputBox(ln.state = "d" ? "Change the time or the wording of this line:" : "Change the wording of this line ($___ asks for the amount):", "Watchlog - Count sheet", "w560 h140", ln.state = "d" ? ln.time " - " ln.text : ln.text)
        if ib.Result != "OK" || Trim(ib.Value) = ""
            return
        val := StrReplace(Trim(ib.Value), "|", "/")
        if ln.state = "d" && RegExMatch(val, "^(\d{1,2}:\d{2})\s*-\s*(.+)$", &mt)
            ln.time := mt[1], ln.text := mt[2]
        else
            ln.text := val
        ScSave()
        ScRefresh()
        try lv.Modify(row, "Select Focus Vis")
    }
    CopyAll(*) {
        global LeftOnClip
        all := ScLogText()
        if all = "" {
            Tip("Nothing is stamped yet.")
            return
        }
        A_Clipboard := all
        LeftOnClip := all
        Tip("The whole count log is copied. Paste it with Ctrl+V.", 3000)
    }
    AddAt(texts) {
        pos := ScNext()
        if !pos
            pos := ScLines.Length + 1
        for text in texts
            ScLines.InsertAt(pos + A_Index - 1, {state: "p", time: "", text: StrReplace(text, "|", "/")})
        ScSave()
        ScRefresh()
        return pos
    }
    AddBuy(*) {
        texts := []
        for text in ScWording("tablesbuy")
            texts.Push(ScFillIn(text, ScFirstPod()))
        AddAt(texts)
        Tip("Tables Buy lines added as the next ones.", 3000)
    }
    AddPull(*) {
        g.Opt("+OwnDialogs")
        ib := InputBox("Machine of the emergency pull:", "Watchlog - Count sheet", "w360 h120")
        if ib.Result != "OK" || Trim(ib.Value) = ""
            return
        ScStamp(AddAt(["Completed emergency pull for " StrUpper(Trim(ib.Value)) "."]), 0)
    }
    AddNote(*) {
        g.Opt("+OwnDialogs")
        ib := InputBox("A line of your own, stamped with the time now:", "Watchlog - Count sheet", "w560 h120")
        if ib.Result != "OK" || Trim(ib.Value) = ""
            return
        ScStamp(AddAt([Trim(ib.Value)]), 0)
    }
    NewOne(*) {
        g.Opt("+OwnDialogs")
        if MsgBox("Clear this count sheet and start a new count?", "Watchlog - Count sheet", "YesNo Icon? Default2") != "Yes"
            return
        ScReset()
        ScSetup()
    }
}

; =====================================================================
;  CONTEXT: boxes filled from what Watchlog already knows (v3.40.0)
;  1. recall: a box that remembers its answer for each value of another
;     box. {Reference: recall Table} keeps one Reference per table,
;     {Asset #: recall Machine} one asset # per machine. Kept in
;     remembered.ini beside templates.txt (OneDrive takes it to every
;     bay); a remembered.ini in the team folder is read when yours has
;     nothing for it. Tables, machines and cameras only: no people.
;  2. The bay of this PC: settings.ini (or team-settings.ini) [Bays]
;     PCNAME=2. Start and End of shift use it without asking.
;  3. Open tables: every log that says a table Opened or Closed updates
;     the list for the shift (last used.ini [Tables]). Boxes marked
;     openfirst / closedfirst list them in that order.
; =====================================================================
RecallFile := HomeDir "\remembered.ini"

RecallKey(partner) {
    k := Trim(RegExReplace(partner, "[=\r\n\[\]]", " "))
    return StrLen(k) > 60 || SubStr(k, 1, 1) = ";" ? "" : k
}

; What was last typed in the box called box when the other box held partner
RecallGet(box, partner) {
    k := RecallKey(partner)
    if k = ""
        return ""
    v := ""
    try v := IniRead(RecallFile, box, k, "")
    if v = "" {
        d := TeamDir()
        if d != "" && FileExist(d "\remembered.ini")
            try v := IniRead(d "\remembered.ini", box, k, "")
    }
    return v
}

RecallPut(box, partner, val) {
    k := RecallKey(partner)
    if k = "" || val = "" || StrLen(val) > 200
        return
    old := ""
    try old := IniRead(RecallFile, box, k, "")
    if old == val
        return
    TryIniWrite(val, RecallFile, box, k)
    Activity("Remembered " box " for " k)
}

; tray > Advanced > Remembered boxes: the file itself, to fix or remove a line
RecallEdit(*) {
    if !FileExist(RecallFile)
        TryAppend("; Watchlog: what the recall boxes remember (v3.40.0).`r`n; [Box name] then one line for each table, machine or place:  BJ205=M3 (355)`r`n; Change or delete a line here; Watchlog reads it fresh every time.`r`n", RecallFile)
    EditFile(RecallFile)
}

; ---- The bay of this PC ------------------------------------------------
PcBay() => Trim(CfgRead("Bays", A_ComputerName, ""))

SetPcBay(bay) {
    bay := Trim(bay)
    if bay = "" || bay = PcBay()
        return
    TryIniWrite(bay, SettingsFile, "Bays", A_ComputerName)
    NoteOwnWrites()
    Activity("This PC (" A_ComputerName ") is Bay " bay)
    Tip("This PC is now Bay " bay ": Start and End of shift won't ask again.`nChange it: tray > Advanced > This PC's bay.", 6000)
}

PcBayEdit(*) {
    ib := InputBox("Which bay is this PC (" A_ComputerName ")?`n`nStart and End of shift use it without asking.`nLeave it empty to be asked each shift again.", "Watchlog - This PC's bay", "w380 h190", PcBay())
    if ib.Result != "OK"
        return
    bay := Trim(ib.Value)
    if bay = "" {
        TryIniWrite("", SettingsFile, "Bays", A_ComputerName)
        NoteOwnWrites()
        Tip("This PC has no bay now: Start of shift asks again.", 3500)
    } else
        SetPcBay(bay)
}

; ---- Open tables --------------------------------------------------------
; {open: [tables], closed: Map(table -> time it was logged closed)}
TablesState() {
    st := {open: [], closed: Map()}
    st.closed.CaseSense := false
    since := "", openList := "", closedList := ""
    try since := IniRead(LastUsedFile, "Tables", "Since", "")
    if since = ""
        return st
    old := 0
    try old := DateDiff(A_Now, since, "Hours")
    if old >= 14 {
        try IniDelete LastUsedFile, "Tables"
        return st
    }
    try openList := IniRead(LastUsedFile, "Tables", "Open", "")
    try closedList := IniRead(LastUsedFile, "Tables", "Closed", "")
    for t in StrSplit(openList, "|")
        if Trim(t) != ""
            st.open.Push(Trim(t))
    for t in StrSplit(closedList, "|") {
        p := InStr(t, "@")
        if p > 1
            st.closed[SubStr(t, 1, p - 1)] := SubStr(t, p + 1)
    }
    return st
}

TablesSave(st) {
    openList := "", closedList := ""
    if Lists.Has("tables")
        for it in Lists["tables"]
            if HasVal(st.open, it)
                openList .= (openList = "" ? "" : "|") it
    for t, at in st.closed
        closedList .= (closedList = "" ? "" : "|") t "@" at
    try {
        if !DirExist(DataDir)
            DirCreate DataDir
        if IniRead(LastUsedFile, "Tables", "Since", "") = ""
            IniWrite A_Now, LastUsedFile, "Tables", "Since"
        IniWrite openList, LastUsedFile, "Tables", "Open"
        IniWrite closedList, LastUsedFile, "Tables", "Closed"
    }
    SetIconTip()
}

; A finished log: a sentence with "Opened" opens the tables named in it, one
; with "Closed" closes them ([Tables] OpenWord / CloseWord in settings.ini)
TablesNote(out) {
    if !Lists.Has("tables")
        return
    openWord := Trim(CfgRead("Tables", "OpenWord", "Opened")), closeWord := Trim(CfgRead("Tables", "CloseWord", "Closed"))
    st := "", names := ""
    for line in StrSplit(out, "`n", "`r") {
        p := InStr(line, " >> ")
        if p
            line := SubStr(line, 1, p - 1)
        for sentence in StrSplit(line, ".") {
            isOpen := openWord != "" && RegExMatch(sentence, "\b\Q" openWord "\E\b") > 0
            isClose := closeWord != "" && RegExMatch(sentence, "\b\Q" closeWord "\E\b") > 0
            if isOpen = isClose
                continue
            for it in Lists["tables"] {
                if !RegExMatch(sentence, "i)(?<![A-Za-z0-9])\Q" it "\E(?![A-Za-z0-9])")
                    continue
                if !IsObject(st)
                    st := TablesState()
                at := 0
                for j, name in st.open
                    if name = it
                        at := j
                if isOpen {
                    if !at
                        st.open.Push(it)
                    if st.closed.Has(it)
                        st.closed.Delete(it)
                } else {
                    if at
                        st.open.RemoveAt(at)
                    st.closed[it] := FormatTime(, "HH:mm")
                }
                names .= (names = "" ? "" : ", ") it (isOpen ? " open" : " closed")
            }
        }
    }
    if IsObject(st) {
        TablesSave(st)
        Activity("Open tables: " names)
    }
}

; "Open tables: BJ205, RO204" ("" when none are known)
TablesText() {
    st := TablesState()
    if !st.open.Length
        return ""
    txt := ""
    for it in st.open
        txt .= (txt = "" ? "" : ", ") it
    return "Open tables: " txt
}

; Start of shift clears a list left from an earlier shift (8 hours or more)
TablesShiftReset() {
    since := ""
    try since := IniRead(LastUsedFile, "Tables", "Since", "")
    old := 0
    if since != ""
        try old := DateDiff(A_Now, since, "Hours")
    if old >= 8
        try IniDelete LastUsedFile, "Tables"
    SetIconTip()
}

; The tray icon's hover text: version, break time once a break was taken, open tables
SetIconTip() {
    iconTxt := "Watchlog v" VERSION "  (" VERSION_DATE ")" (OutOfDate() ? "  - UPDATE NEEDED" : "")
    since := ""
    try since := IniRead(LastUsedFile, "Break", "Since", "")
    if since != ""
        iconTxt .= "`n" BreakText()
    tbl := TablesText()
    if tbl != ""
        iconTxt .= "`n" tbl
    A_IconTip := SubStr(iconTxt, 1, 127)
}

; Clicks End Time's Now button in the Daily Log Entry in front (or the
; break log, or the only one open)
EntryEndNow() {
    f := EntryLoad()
    if !f || !f.Has("EndNowX") {
        Tip("End Time's Now button isn't taught yet: press " HK("entryteach") " to teach it.", 4000, true)
        return
    }
    ents := EntryWins()
    win := 0
    if ents.Has(WinExist("A"))
        win := WinExist("A")
    else {
        bw := 0
        try bw := Integer(IniRead(LastUsedFile, "Break", "Win", "0"))
        if bw && ents.Has(bw)
            win := bw
        else if ents.Count = 1
            for h in ents
                win := h
    }
    if !win {
        Tip("Click the daily log first, then press " HK("endnow") " again.", 3000, true)
        return
    }
    WinActivate "ahk_id " win
    if !WinWaitActive("ahk_id " win, , 2)
        return
    CoordMode "Mouse", "Screen"
    MouseGetPos &ox, &oy
    if ITrakSpot(win, Integer(f["EndNowX"]), Integer(f["EndNowY"]), Integer(f["W"]), Integer(f["H"]), &x, &y) && AlertOnScreen(x, y) {
        MouseMove x, y, 0
        Sleep 60
        Click
        MouseMove ox, oy, 0
        Activity("End Time Now clicked by " HK("endnow"))
    } else
        Tip("The End Time Now spot is outside the daily log window.", 3000, true)
}

; =====================================================================
;  SAFEGUARDS: repeat the last log, backups, going back (v3.28.0)
; =====================================================================
; Does the last full-entry log again (a new daily log with the same boxes)
RepeatLastLog() {
    if !IsObject(LastRun) {
        Tip("No log to repeat yet: make one with a code word, the call pad or " HK("entrypick") " first.", 3500, true)
        return
    }
    ne := {}
    for k, v in LastRun.e.OwnProps()
        ne.%k% := v
    ne.syn := LastRun.syn
    Activity("Repeat last log: " ne.name)
    RunEntry(ne)
}

; The files a backup holds: the ones in the Watchlog folder and the numbers
; taught on this PC (no passwords: those live in Windows' Credential Manager)
BackupSources() {
    list := []
    for n in ["templates.txt", "my-templates.txt", "settings.ini", "autocorrect.txt", "picker pins.txt", "remembered.ini"]
        if FileExist(HomeDir "\" n)
            list.Push([HomeDir "\" n, "home - " n])
    if DirExist(DataDir)
        loop files DataDir "\*.ini"
            list.Push([A_LoopFileFullPath, "data - " A_LoopFileName])
    return list
}

; Copies them into DataDir\Backups\<folder>. Returns the number copied.
BackupInto(folder) {
    n := 0
    try {
        DirCreate DataDir "\Backups\" folder
        for it in BackupSources() {
            try {
                FileCopy it[1], DataDir "\Backups\" folder "\" it[2], true
                n += 1
            }
        }
    }
    return n
}

; Once a day (the first start of the day): keeps the last 14 backup folders
DailyBackup() {
    today := FormatTime(, "yyyy-MM-dd")
    if DirExist(DataDir "\Backups\" today)
        return
    n := BackupInto(today)
    Activity("Backup of " n " settings and template files made (" today ")")
    names := []
    loop files DataDir "\Backups\*", "D"
        names.Push(A_LoopFileName)
    if names.Length > 14 {
        names := SortNames(names)
        loop names.Length - 14
            try DirDelete DataDir "\Backups\" names[A_Index], true
    }
}

; Names in order, oldest first (the folder names start with the date)
SortNames(names) {
    txt := ""
    for nm in names
        txt .= nm "`n"
    return StrSplit(Sort(RTrim(txt, "`n")), "`n")
}

BackupNow() {
    n := BackupInto(FormatTime(, "yyyy-MM-dd HHmmss") " (made by hand)")
    Activity("Backup made by hand: " n " files")
    MsgBox "Backed up " n " files (your templates, settings, autocorrect list and the taught clicks).`n`nPasswords are not in it: Windows keeps those.", "Watchlog backup", "Iconi"
}

ShowRestore() {
    names := []
    if DirExist(DataDir "\Backups")
        loop files DataDir "\Backups\*", "D"
            names.Push(A_LoopFileName)
    if !names.Length {
        MsgBox "There are no backups yet. One is made the first time Watchlog starts each day.", "Watchlog restore", "Iconi"
        return
    }
    names := SortNames(names)
    g := Gui("+AlwaysOnTop", "Restore from a backup")
    g.SetFont("s10")
    g.AddText("w420", "Pick a backup. Your templates, settings, autocorrect list and taught clicks go back to how they were then. What you have now is backed up first, so this can be undone.")
    lb := g.AddListBox("w420 r10")
    shown := []
    loop names.Length {
        nm := names[names.Length - A_Index + 1]
        shown.Push(nm)
        lb.Add([nm])
    }
    lb.Choose(1)
    g.AddButton("w120 Default", "Restore").OnEvent("Click", Go)
    g.AddButton("x+10 w120", "Cancel").OnEvent("Click", (*) => g.Destroy())
    g.OnEvent("Escape", (*) => g.Destroy())
    g.Show()
    Go(*) {
        if !lb.Value
            return
        pick := shown[lb.Value]
        g.Destroy()
        if MsgBox("Restore the backup " pick "?`n`nWatchlog reloads afterwards.", "Watchlog restore", "YesNo Icon? Default2") != "Yes"
            return
        BackupInto(FormatTime(, "yyyy-MM-dd HHmmss") " (before restore)")
        n := 0
        loop files DataDir "\Backups\" pick "\*" {
            if SubStr(A_LoopFileName, 1, 7) = "home - "
                dest := HomeDir "\" SubStr(A_LoopFileName, 8)
            else if SubStr(A_LoopFileName, 1, 7) = "data - "
                dest := DataDir "\" SubStr(A_LoopFileName, 8)
            else
                continue
            try {
                FileCopy A_LoopFileFullPath, dest, true
                n += 1
            }
        }
        Activity("Restored " n " files from the backup " pick)
        MsgBox "Restored " n " files. Watchlog reloads now.", "Watchlog restore", "Iconi T4"
        Reload
    }
}

; The newer version that was skipped when going back (not offered again)
SkippedVersion() {
    try return IniRead(LastUsedFile, "Updates", "Skip", "")
    return ""
}

ClearSkippedVersion() {
    try IniDelete LastUsedFile, "Updates", "Skip"
    BuildTrayMenu()
    Tip("The newer version will be offered again.", 2500, true)
}

; Puts back the copy Watchlog kept when it last updated
GoBackVersion() {
    ext := A_IsCompiled ? "exe" : "ahk"
    best := "", bestV := ""
    loop files DataDir "\Watchlog v* (backup)." ext {
        if RegExMatch(A_LoopFileName, "^Watchlog v([\d.]+) \(backup\)", &m) && VerCompare(m[1], VERSION) < 0
            && (bestV = "" || VerCompare(m[1], bestV) > 0)
            best := A_LoopFileFullPath, bestV := m[1]
    }
    if best = "" {
        MsgBox "There is no earlier version kept on this PC. Watchlog keeps the old one each time it updates.", "Watchlog", "Iconi"
        return
    }
    if MsgBox("Go back from v" VERSION " to v" bestV "?`n`nWatchlog restarts on the older version, and v" VERSION " won't be offered again until you choose 'Offer the skipped update again' (tray > Advanced).", "Watchlog", "YesNo Icon? Default2") != "Yes"
        return
    keep := DataDir "\Watchlog v" VERSION " (backup)." ext
    try {
        TryIniWrite(VERSION, LastUsedFile, "Updates", "Skip")
        if A_IsCompiled {
            try FileDelete keep
            FileMove A_ScriptFullPath, keep, 1
            try FileCopy best, A_ScriptFullPath, 1
            catch as err {
                try FileMove keep, A_ScriptFullPath, 1
                throw err
            }
            ClearDownloadMark(A_ScriptFullPath)
        } else {
            FileCopy A_ScriptFullPath, keep, true
            FileCopy best, A_ScriptFullPath, true
        }
    } catch as err {
        try IniDelete LastUsedFile, "Updates", "Skip"
        Activity("Going back to v" bestV " failed: " err.Message)
        MsgBox "Couldn't go back: " err.Message, "Watchlog", "Icon!"
        return
    }
    Activity("Went back from v" VERSION " to v" bestV)
    if A_IsCompiled {
        Run '"' A_ScriptFullPath '"'
        ExitApp
    }
    Reload
}

; =====================================================================
;  UPDATES FROM THE TEAM FOLDER
;  Whoever looks after the tool puts the new Watchlog.ahk (and
;  Watchlog.ico) in the same SharePoint folder as the team templates.
;  When that copy is a newer version, each PC asks to update: it checks
;  the new file loads, keeps the old one as a backup in
;  %LOCALAPPDATA%\Watchlog, copies the new one over this one and reloads.
;  It only ever updates from that one folder.
; =====================================================================
; Watchlog.ahk next to the team templates file, or "" when there's no team
; file (or this copy is the one in the team folder)
TeamProgramFile() {
    dir := Cfg["UpdateFolder"]
    if dir = "" {
        if Cfg["SharedTemplates"] = ""
            return ""
        SplitPath Cfg["SharedTemplates"], , &dir
    }
    f := dir (A_IsCompiled ? "\Watchlog.exe" : "\Watchlog.ahk")
    return StrLower(f) = StrLower(A_ScriptFullPath) ? "" : f
}

; The version of the team folder's Watchlog.ahk, or "" if there isn't one
TeamProgramVersion() => ProgramVersionOf(TeamProgramFile())

; The version of a Watchlog.exe or Watchlog.ahk ("" if there isn't one)
ProgramVersionOf(f) {
    if f = "" || !FileExist(f)
        return ""
    if A_IsCompiled {
        try return RegExMatch(FileGetVersion(f), "^\d+\.\d+\.\d+", &v) ? v[0] : ""
        return ""
    }
    try text := FileRead(f, "UTF-8")
    catch
        return ""
    return RegExMatch(text, 'm)^VERSION := "([\d.]+)"', &m) ? m[1] : ""
}

; True when the team folder has a newer Watchlog than this one
UpdateWaiting() {
    v := TeamProgramVersion()
    return v != "" && v != SkippedVersion() && VerCompare(v, VERSION) > 0
}

CheckForUpdate() {
    global UpdateOffered
    if !UpdateWaiting()
        return false
    v := TeamProgramVersion()
    if UpdateOffered = v
        return false
    UpdateOffered := v
    if MsgBox("Watchlog v" v " is in the team folder. This PC has v" VERSION ".`n`n"
        . "Update now? It takes a few seconds. The old version is kept as a backup.", "Watchlog update", "YesNo Iconi Default1") != "Yes" {
        Activity("Update to v" v " offered, Later chosen")
        return true
    }
    UpdateFrom(TeamProgramFile(), v)
    return true
}

UpdateFrom(f, v) {
    if A_IsCompiled {
        UpdateExeFrom(f, v)
        return
    }
    ; Make sure the new file loads before swapping it in
    tmp := A_Temp "\Watchlog update check.ahk"
    ok := false
    try {
        FileCopy f, tmp, true
        ok := RunWait('"' A_AhkPath '" /Validate /ErrorStdOut "' tmp '"', , "Hide") = 0
    }
    try FileDelete tmp
    if !ok {
        Activity("Update to v" v " stopped: the team folder's Watchlog.ahk didn't load")
        MsgBox "The new Watchlog.ahk in the team folder didn't load, so this PC stays on v" VERSION ".`n`nTell whoever looks after the tool.", "Watchlog update", "Icon!"
        return
    }
    backup := DataDir "\Watchlog v" VERSION " (backup).ahk"
    try {
        if !DirExist(DataDir)
            DirCreate DataDir
        FileCopy A_ScriptFullPath, backup, true
        FileCopy f, A_ScriptFullPath, true
    } catch as err {
        try FileCopy backup, A_ScriptFullPath, true
        Activity("Update to v" v " failed: " err.Message)
        MsgBox "Couldn't update: " err.Message "`n`nThis PC stays on v" VERSION ".", "Watchlog update", "Icon!"
        return
    }
    SplitPath f, , &dir
    if FileExist(dir "\Watchlog.ico")
        try FileCopy dir "\Watchlog.ico", IconFile, true
    Activity("Updated from v" VERSION " to v" v " from " f " (old copy kept: " backup ")")
    Reload
}


; =====================================================================
;  TIME SAVED  (tray > Time saved, or the button in Ctrl+Alt+J)
;  Every log, login and stamp adds the keystrokes it saved: the length
;  of what went in minus what you typed (the shortcut, what you put in
;  the boxes, one Tab or Enter per box). Time is worked out at 40 words
;  a minute (200 keystrokes). From v3.35.5 the clicks and menu picks
;  Watchlog does for you are counted too, apart from keystrokes (Alert
;  Grid clears, iTrak new log, the daily log / incident / audit boxes,
;  Requested By route, app switches), at [TimeSaved] SecondsPerClick=
;  (default 0.5) each. Only the clicks you'd make by hand: not retries,
;  not waiting for windows, not the mouse going back. From v3.36.1 the
;  autocorrect words that expand count too (only the letters they add; see
;  AutoCount). Kept per day in time saved.ini in
;  %LOCALAPPDATA%\Watchlog: numbers only, never log text or passwords.
;  A shift starts with the first count after End of shift or after 6
;  hours with nothing counted.
; =====================================================================
CountSaved(kind, keys, name := "", clicks := 0) {
    global LogClock
    if IsObject(TutorialWin)
        return
    try {
        day := FormatTime(, "yyyy-MM-dd")
        d := SavedRow(IniRead(SavedFile, "Days", day, ""))
        if kind != ""
            d.%kind% += 1
        d.keys += keys, d.clicks += clicks
        IniWrite RowStr(d), SavedFile, "Days", day
        if IniRead(SavedFile, "Info", "First", "") = ""
            IniWrite day, SavedFile, "Info", "First"
        ; this shift
        last := IniRead(SavedFile, "Shift", "Last", "")
        sh := SavedRow(IniRead(SavedFile, "Shift", "Counts", ""))
        if last = "" || IniRead(SavedFile, "Shift", "Ended", 0) || DateDiff(A_Now, last, "Hours") >= 6 {
            sh := SavedRow("")
            IniWrite A_Now, SavedFile, "Shift", "Start"
            IniWrite 0, SavedFile, "Shift", "Ended"
            try IniDelete SavedFile, "ShiftItems"
            try IniDelete SavedFile, "ShiftTimes"
        }
        ; how long this log took, from the code word to pasted (v3.38.0):
        ; times, total ms, slowest ms per item. Numbers only.
        if kind = "log" && name != "" && IsObject(LogClock) {
            ms := A_TickCount - LogClock.at
            if ms > 0 && ms < 900000 {
                tn := Trim(StrReplace(StrReplace(StrReplace(name, "=", "-"), "`n", " "), "`r"))
                tr := ItemRow(IniRead(SavedFile, "ShiftTimes", tn, ""))
                IniWrite (tr.n + 1) "," (tr.keys + ms) "," Max(tr.clicks, ms), SavedFile, "ShiftTimes", tn
            }
            LogClock := ""
        }
        if name != "" {
            ; the shift count: how many times, and keystrokes saved, per item
            name := Trim(StrReplace(StrReplace(StrReplace(name, "=", "-"), "`n", " "), "`r"))
            it := ItemRow(IniRead(SavedFile, "ShiftItems", name, ""))
            IniWrite (it.n + 1) "," (it.keys + keys) "," (it.clicks + clicks), SavedFile, "ShiftItems", name
            di := ItemRow(IniRead(SavedFile, "DayItems", day "|" name, ""))
            IniWrite (di.n + 1) "," (di.keys + keys) "," (di.clicks + clicks), SavedFile, "DayItems", day "|" name
        }
        if kind != ""
            sh.%kind% += 1
        sh.keys += keys, sh.clicks += clicks
        IniWrite RowStr(sh), SavedFile, "Shift", "Counts"
        IniWrite A_Now, SavedFile, "Shift", "Last"
    }
}

; "times,keystrokes,clicks" -> an object (older lines have no clicks: 0)
ItemRow(str) {
    p := StrSplit(str, ",")
    num(i) => p.Length >= i && IsInteger(p[i]) ? Integer(p[i]) : 0
    return {n: num(1), keys: num(2), clicks: num(3)}
}

; "logs,logins,stamps,keystrokes,clicks,autocorrect words" -> an object
; (older lines have no clicks or words: 0. Clicks are counted from v3.35.5
; on, autocorrect words from v3.36.1 on; neither is guessed for before.
; The words' keystrokes are already inside keystrokes)
SavedRow(str) {
    p := StrSplit(str, ",")
    num(i) => p.Length >= i && IsInteger(p[i]) ? Integer(p[i]) : 0
    return {log: num(1), login: num(2), stamp: num(3), keys: num(4), clicks: num(5), auto: num(6)}
}

; an object -> "logs,logins,stamps,keystrokes,clicks,autocorrect words"
RowStr(d) => d.log "," d.login "," d.stamp "," d.keys "," d.clicks "," d.auto

; This shift's counts (all zero when the last shift has ended)
SavedShift() {
    try {
        last := IniRead(SavedFile, "Shift", "Last", "")
        if last != "" && !IniRead(SavedFile, "Shift", "Ended", 0) && DateDiff(A_Now, last, "Hours") < 6
            return SavedRow(IniRead(SavedFile, "Shift", "Counts", ""))
    }
    return SavedRow("")
}

; Adds up the days from `from` (yyyy-MM-dd, "" = since the start) to today
SavedSince(from) {
    t := SavedRow(""), t.days := 0
    try section := IniRead(SavedFile, "Days")
    catch
        return t
    for line in StrSplit(section, "`n", "`r") {
        if !(eq := InStr(line, "="))
            continue
        if from != "" && StrCompare(SubStr(line, 1, eq - 1), from) < 0
            continue
        d := SavedRow(SubStr(line, eq + 1))
        t.log += d.log, t.login += d.login, t.stamp += d.stamp, t.keys += d.keys, t.clicks += d.clicks, t.auto += d.auto, t.days += 1
    }
    return t
}

; Seconds one click or menu pick that Watchlog does for you counts as in
; Time saved (v3.35.5). settings.ini [TimeSaved] SecondsPerClick= (default
; 0.5, Jakob's pick: about half the usual research figure of about 1.2 s to
; point and click with the mouse, on purpose, so the number stays cautious)
ClickSecs() {
    v := Trim(CfgRead("TimeSaved", "SecondsPerClick", "0.5"))
    return IsNumber(v) && v >= 0 && v <= 10 ? v + 0 : 0.5
}

; "half a second" / "1 second" / "1.5 seconds", for the Time saved windows
ClickSecsText() {
    v := ClickSecs()
    if v = 0.5
        return "half a second"
    t := RegExReplace(RegExReplace(Format("{:.2f}", v), "0+$"), "\.$")
    return t " second" (v = 1 ? "" : "s")
}

; Keystrokes (and clicks) -> "about 12 minutes" / "about 3.5 hours":
; keystrokes at 200 a minute (40 words a minute), clicks at ClickSecs() each
SavedTime(keys, clicks := 0) {
    mins := keys / 200 + clicks * ClickSecs() / 60
    if mins < 1
        return "under a minute"
    if mins < 60
        return "about " Round(mins) " minute" (Round(mins) = 1 ? "" : "s")
    return "about " Round(mins / 60, 1) " hours"
}

Commas(n) => RegExReplace(Format("{:d}", n), "\G\d+?(?=(\d{3})+$)", "$0,")

HasVal(arr, v) {
    for it in arr
        if it = v
            return true
    return false
}

; =====================================================================
;  SHIFT COUNT  (tray > Shift count, or the button in Time saved)
;  Counts exactly what got done this shift, item by item: each template
;  by name, each login, each time stamp, each Alert Grid clear, each
;  app switch. Numbers only (never the log text), kept in time saved.ini.
;  It starts by itself with the first thing you do and starts again after
;  End of shift (or 6 hours of nothing); "Start a new count" restarts it.
; =====================================================================
ShowShiftCount() {
    items := []
    try section := IniRead(SavedFile, "ShiftItems")
    catch
        section := ""
    for line in StrSplit(section, "`n", "`r") {
        if !(eq := InStr(line, "="))
            continue
        it := ItemRow(SubStr(line, eq + 1))
        it.name := SubStr(line, 1, eq - 1)
        items.Push(it)
    }
    ; seconds each took (v3.38.0): "times,total ms,slowest ms" per item
    times := Map()
    try {
        for line in StrSplit(IniRead(SavedFile, "ShiftTimes"), "`n", "`r")
            if eq := InStr(line, "=")
                times[SubStr(line, 1, eq - 1)] := ItemRow(SubStr(line, eq + 1))
    }
    secs(it) {
        if !times.Has(it.name) || !times[it.name].n
            return ""
        t := times[it.name]
        return Round(t.keys / t.n / 1000, 1) " / " Round(t.clicks / 1000, 1)
    }
    ; most used first (simple insertion sort, the list is short)
    Loop items.Length - 1 {
        i := A_Index + 1
        cur := items[i], j := i - 1
        while j >= 1 && items[j].n < cur.n {
            items[j + 1] := items[j]
            j -= 1
        }
        items[j + 1] := cur
    }
    live := items.Length > 0
    sh := SavedShift()
    start := last := ""
    try start := IniRead(SavedFile, "Shift", "Start", "")
    try last := IniRead(SavedFile, "Shift", "Last", "")
    total := 0, keysTotal := 0, clicksTotal := 0
    for it in items
        total += it.n, keysTotal += it.keys, clicksTotal += it.clicks
    span := live && start != "" && last != "" ? "from " FormatTime(start, "HH:mm") " to " FormatTime(last, "HH:mm") : "nothing counted yet"
    g := WGui("+AlwaysOnTop", "Shift count  -  v" VERSION)
    g.SetFont("s10", "Segoe UI")
    g.MarginX := 14, g.MarginY := 12
    g.AddText("w640", "Everything Watchlog did this shift, counted exactly (" span "). Numbers only: no log text. Seconds = from the code word to pasted (average / slowest).")
    lv := g.AddListView("w640 r14 -Multi NoSortHdr", ["What", "Times", "Keystrokes saved", "Clicks saved", "Seconds each"])
    report := "Watchlog shift count on " A_ComputerName " (" span ")`r`n"
    for it in items {
        lv.Add(, it.name, it.n, Commas(it.keys), Commas(it.clicks), secs(it))
        report .= it.name ": " it.n " (" Commas(it.keys) " keystrokes, " Commas(it.clicks) " clicks saved" (secs(it) != "" ? ", " secs(it) " s avg / slowest" : "") ")`r`n"
    }
    lv.ModifyCol(1, 220), lv.ModifyCol(2, 55), lv.ModifyCol(3, 120), lv.ModifyCol(4, 100), lv.ModifyCol(5, 120)
    sum := total " things done, " Commas(keysTotal) " keystrokes and " Commas(clicksTotal) " clicks saved, " SavedTime(keysTotal, clicksTotal)
        . " (typing at 40 words a minute, " ClickSecsText() " a click)"
    report .= "TOTAL: " sum "`r`n"
    g.AddText("xm w640", "Total: " sum)
    g.AddButton("xm y+12 w120", "Start a new count").OnEvent("Click", NewCount)
    g.AddButton("x+8 yp w100", "Copy report").OnEvent("Click", CopyIt)
    g.AddButton("x+8 yp w100", "Dashboard").OnEvent("Click", (*) => (g.Destroy(), ShowDashboard()))
    g.AddButton("x+8 yp w80 Default", "Close").OnEvent("Click", (*) => g.Destroy())
    g.OnEvent("Escape", (*) => g.Destroy())
    g.Show()

    CopyIt(*) {
        A_Clipboard := report
        g.Destroy()
        Tip("Report copied. Paste it with Ctrl+V.")
    }
    NewCount(*) {
        if MsgBox("Throw away this count and start again from zero?`n`n(The Time saved totals are not touched.)", "Shift count", "YesNo Icon? Default2") != "Yes"
            return
        try IniDelete SavedFile, "ShiftItems"
        try IniDelete SavedFile, "ShiftTimes"
        TryIniWrite(1, SavedFile, "Shift", "Ended")
        Activity("Shift count restarted by hand")
        g.Destroy()
        Tip("Shift count started again from zero")
    }
}

ShowTimeSaved() {
    first := ""
    try first := IniRead(SavedFile, "Info", "First", "")
    rows := [["This shift", SavedShift()]
        , ["Today", SavedSince(FormatTime(, "yyyy-MM-dd"))]
        , ["Last 7 days", SavedSince(FormatTime(DateAdd(A_Now, -6, "Days"), "yyyy-MM-dd"))]
        , ["Last 30 days", SavedSince(FormatTime(DateAdd(A_Now, -29, "Days"), "yyyy-MM-dd"))]
        , ["Since " (first != "" ? FormatTime(StrReplace(first, "-") "000000", "MMM d, yyyy") : "the start"), SavedSince("")]]
    g := WGui("+AlwaysOnTop", "Time saved  -  v" VERSION)
    g.SetFont("s10", "Segoe UI")
    g.MarginX := 14, g.MarginY := 12
    cs := ClickSecsText()
    g.AddText("w640", "Keystrokes Watchlog saved you (what went in, minus what you typed) and the clicks and menu picks it did for you. "
        . "Time is keystrokes at 40 words a minute, plus " cs " for each click. Waiting for windows isn't counted. "
        . "Clicks are counted from v3.35.5 on. Autocorrect = words that expand (from v3.36.1 on); only the letters they add are in Keystrokes.")
    lv := g.AddListView("w720 r5 -Multi NoSortHdr", ["", "Logs", "Logins", "Stamps", "Autocorrect", "Keystrokes", "Clicks", "Time saved"])
    report := "Watchlog time saved on " A_ComputerName " (keystrokes at 40 words a minute, plus " cs " a click; clicks counted from v3.35.5 on, autocorrect words from v3.36.1 on)`r`n"
    for r in rows {
        t := r[2]
        lv.Add(, r[1], t.log, t.login, t.stamp, t.auto, Commas(t.keys), Commas(t.clicks), SavedTime(t.keys, t.clicks))
        report .= r[1] ": " t.log " logs, " t.login " logins, " t.auto " autocorrect words, " Commas(t.keys) " keystrokes (" SavedTime(t.keys) "), "
            . Commas(t.clicks) " clicks (" SavedTime(0, t.clicks) "), " SavedTime(t.keys, t.clicks) " in all"
            . (A_Index = rows.Length ? " (" t.days " days used)" : "") "`r`n"
    }
    lv.ModifyCol(1, 130), lv.ModifyCol(2, 50), lv.ModifyCol(3, 55), lv.ModifyCol(4, 60), lv.ModifyCol(5, 80), lv.ModifyCol(6, 90), lv.ModifyCol(7, 70), lv.ModifyCol(8, 120)
    g.AddButton("xm+184 y+12 w130", "Autocorrect words").OnEvent("Click", (*) => (g.Destroy(), ShowAutoSaved()))
    g.AddButton("x+8 yp w110", "Shift count").OnEvent("Click", (*) => (g.Destroy(), ShowShiftCount()))
    g.AddButton("x+8 yp w110", "Dashboard").OnEvent("Click", (*) => (g.Destroy(), ShowDashboard()))
    g.AddButton("x+8 yp w100", "Copy report").OnEvent("Click", CopyIt)
    g.AddButton("x+8 yp w100 Default", "Close").OnEvent("Click", (*) => g.Destroy())
    g.OnEvent("Escape", (*) => g.Destroy())
    g.Show()

    CopyIt(*) {
        A_Clipboard := report
        g.Destroy()
        Tip("Report copied. Paste it with Ctrl+V.")
    }
}


; Which autocorrect words pay off (v3.36.1): each word you typed that
; expanded, how many times and the keystrokes it saved, for the last 30
; days and since v3.36.1. From the per-day counts in time saved.ini.
ShowAutoSaved() {
    from30 := FormatTime(DateAdd(A_Now, -29, "Days"), "yyyy-MM-dd")
    words := Map()
    try {
        section := IniRead(SavedFile, "DayItems")
        for line in StrSplit(section, "`n", "`r") {
            bar := InStr(line, "|"), eq := InStr(line, "=")
            if !bar || !eq || bar > eq
                continue
            name := SubStr(line, bar + 1, eq - bar - 1)
            if SubStr(name, 1, 13) != "Autocorrect: "
                continue
            w := SubStr(name, 14), it := ItemRow(SubStr(line, eq + 1))
            if !words.Has(w)
                words[w] := {name: w, n: 0, keys: 0, n30: 0, keys30: 0}
            a := words[w]
            a.n += it.n, a.keys += it.keys
            if StrCompare(SubStr(line, 1, bar - 1), from30) >= 0
                a.n30 += it.n, a.keys30 += it.keys
        }
    }
    list := []
    for w, a in words
        list.Push(a)
    ; most keystrokes saved first
    Loop list.Length - 1 {
        i := A_Index + 1
        cur := list[i], j := i - 1
        while j >= 1 && list[j].keys < cur.keys {
            list[j + 1] := list[j]
            j -= 1
        }
        list[j + 1] := cur
    }
    g := WGui("+AlwaysOnTop", "Autocorrect words  -  v" VERSION)
    g.SetFont("s10", "Segoe UI")
    g.MarginX := 14, g.MarginY := 12
    g.AddText("w560", "Your autocorrect words that expand, and what they saved. Only the letters a word adds count "
        . "(shrd = Shred-it saves 4). Plain spelling fixes aren't counted. Counted from v3.36.1 on, in every program, the call pad and the forms.")
    lv := g.AddListView("w560 r12 -Multi NoSortHdr", ["Word you type", "Last 30 days", "Keystrokes", "All", "Keystrokes", "Time saved (all)"])
    report := "Watchlog autocorrect words on " A_ComputerName " (words that expand; keystrokes at 40 words a minute)`r`n"
    total := 0, keys := 0
    for a in list {
        lv.Add(, a.name, a.n30, Commas(a.keys30), a.n, Commas(a.keys), SavedTime(a.keys))
        report .= a.name ": " a.n " times, " Commas(a.keys) " keystrokes (" SavedTime(a.keys) "); last 30 days " a.n30 " times`r`n"
        total += a.n, keys += a.keys
    }
    if !list.Length
        lv.Add(, "(nothing counted yet)")
    lv.ModifyCol(1, 130), lv.ModifyCol(2, 85), lv.ModifyCol(3, 80), lv.ModifyCol(4, 55), lv.ModifyCol(5, 80), lv.ModifyCol(6, 110)
    sum := total " words, " Commas(keys) " keystrokes, " SavedTime(keys)
    report .= "TOTAL: " sum "`r`n"
    g.AddText("xm w560", "Total: " sum)
    g.AddButton("xm+142 y+12 w120", "Edit the words").OnEvent("Click", (*) => (g.Destroy(), ShowAutoEditor()))
    g.AddButton("x+8 yp w100", "Copy report").OnEvent("Click", CopyIt)
    g.AddButton("x+8 yp w90", "Time saved").OnEvent("Click", (*) => (g.Destroy(), ShowTimeSaved()))
    g.AddButton("x+8 yp w80 Default", "Close").OnEvent("Click", (*) => g.Destroy())
    g.OnEvent("Escape", (*) => g.Destroy())
    g.Show()

    CopyIt(*) {
        A_Clipboard := report
        g.Destroy()
        Tip("Report copied. Paste it with Ctrl+V.")
    }
}


; =====================================================================
;  SHIFT DASHBOARD  (tray > Shift dashboard, Ctrl+Alt+Shift+D, or the
;  button in Shift count / Time saved)
;  Three tabs: this shift (tiles + logs by type), the last 7 days and the
;  last 30 days. This shift can be copied as text or saved as a one-page
;  sheet in Shift Reports (next to settings.ini) to print or hand over.
;  Numbers only: log type names and counts, never log text, employee
;  numbers, patron names, machine or alert numbers. Kept on this PC in
;  time saved.ini ([DayItems], one line per day and log type; 400 days).
;  "Alert clears" counts each Clear all (Ctrl+Alt+A / Caps Lock), not
;  each alert.
; =====================================================================
; (set up by RegisterHotkeys, see HotkeyDefs)

; log / alert / other (logins, stamps and app switches aren't logs)
ItemKind(name) {
    if name = "Alert Grid clear"
        return "alert"
    if RegExMatch(name, "^(Login |Stamp |Switch to |iTrak new |Autocorrect: )")
        return "other"
    return "log"
}

; Once, the first time v3.35.5 or later starts: gives the days already
; counted their clicks, the best it can (Jakob, Nov 8: "make this retroactive
; the best you can"). Only the per-item lines ([DayItems] from v3.16.0 on,
; and this shift's [ShiftItems]) say what was done, so days before v3.16.0
; stay at 0 clicks. Cautious numbers per time, the low end of what each one
; clicks now: Alert Grid clear 5, iTrak new daily log 1, app switch 1,
; full-entry log 3, incident 6. ;audit and anything else get 0 (the log name
; doesn't say whether it was filled in by clicks or pasted).
; The clicks that used to be counted as made-up keystrokes come off the
; keystrokes at the same time, so nothing is counted twice: Alert Grid clear
; 1, new daily log 2, full-entry log 2, incident 2 (never below 0).
; Lines that already have clicks (3 numbers) are left alone.
BackfillClicks() {
    try {
        if IniRead(SavedFile, "Info", "ClicksBackfilled", "") != ""
            return
    } catch
        return
    est(name) {
        if name = "Alert Grid clear"
            return [5, 1]
        if name = "iTrak new daily log"
            return [1, 2]
        if SubStr(name, 1, 10) = "Switch to "
            return [1, 0]
        if SubStr(name, 1, 10) = "Full log: "
            return [3, 2]
        if SubStr(name, 1, 10) = "Incident: "
            return [6, 2]
        return [0, 0]
    }
    days := Map(), totalClicks := 0
    try {
        section := IniRead(SavedFile, "DayItems")
        for line in StrSplit(section, "`n", "`r") {
            bar := InStr(line, "|"), eq := InStr(line, "=")
            if !bar || !eq || bar > eq
                continue
            val := SubStr(line, eq + 1)
            if StrSplit(val, ",").Length >= 3
                continue
            day := SubStr(line, 1, bar - 1), name := SubStr(line, bar + 1, eq - bar - 1)
            it := ItemRow(val), e := est(name)
            c := it.n * e[1], k := Max(0, it.keys - it.n * e[2])
            IniWrite it.n "," k "," c, SavedFile, "DayItems", day "|" name
            if !days.Has(day)
                days[day] := {clicks: 0, keysOff: 0}
            days[day].clicks += c, days[day].keysOff += it.keys - k
            totalClicks += c
        }
    }
    for day, a in days {
        try {
            d := SavedRow(IniRead(SavedFile, "Days", day, ""))
            d.clicks += a.clicks, d.keys := Max(0, d.keys - a.keysOff)
            IniWrite RowStr(d), SavedFile, "Days", day
        }
    }
    ; this shift (if one is going): its own item lines
    try {
        sc := 0, so := 0
        section := IniRead(SavedFile, "ShiftItems")
        for line in StrSplit(section, "`n", "`r") {
            if !(eq := InStr(line, "="))
                continue
            val := SubStr(line, eq + 1), name := SubStr(line, 1, eq - 1)
            if StrSplit(val, ",").Length >= 3
                continue
            it := ItemRow(val), e := est(name)
            c := it.n * e[1], k := Max(0, it.keys - it.n * e[2])
            IniWrite it.n "," k "," c, SavedFile, "ShiftItems", name
            sc += c, so += it.keys - k
        }
        if sc || so {
            sh := SavedRow(IniRead(SavedFile, "Shift", "Counts", ""))
            sh.clicks += sc, sh.keys := Max(0, sh.keys - so)
            IniWrite RowStr(sh), SavedFile, "Shift", "Counts"
        }
    }
    TryIniWrite(FormatTime(, "yyyy-MM-dd"), SavedFile, "Info", "ClicksBackfilled")
    if totalClicks
        Activity("Time saved: gave " days.Count " earlier day(s) " Commas(totalClicks) " estimated clicks (cautious, from the per-item counts), and took the old made-up click keystrokes off")
}

; Drops [DayItems] lines older than 400 days (once, when Watchlog starts)
TrimDayItems() {
    try {
        section := IniRead(SavedFile, "DayItems")
        cutoff := FormatTime(DateAdd(A_Now, -400, "Days"), "yyyy-MM-dd")
        for line in StrSplit(section, "`n", "`r") {
            bar := InStr(line, "|"), eq := InStr(line, "=")
            if bar && eq && bar < eq && StrCompare(SubStr(line, 1, bar - 1), cutoff) < 0
                IniDelete SavedFile, "DayItems", SubStr(line, 1, eq - 1)
        }
    }
}

; This shift's items, most used first: [{name, n, keys}]
ShiftItemList() {
    items := []
    try section := IniRead(SavedFile, "ShiftItems")
    catch
        return items
    for line in StrSplit(section, "`n", "`r") {
        if !(eq := InStr(line, "="))
            continue
        it := ItemRow(SubStr(line, eq + 1))
        it.name := SubStr(line, 1, eq - 1)
        items.Push(it)
    }
    return SortByCount(items)
}

; Biggest .n first (insertion sort, the lists are short)
SortByCount(items) {
    Loop items.Length - 1 {
        i := A_Index + 1
        cur := items[i], j := i - 1
        while j >= 1 && items[j].n < cur.n {
            items[j + 1] := items[j]
            j -= 1
        }
        items[j + 1] := cur
    }
    return items
}

; Logs and alert clears from [DayItems] for days from..to (yyyy-MM-dd):
; {logs, alerts, days: Map(day -> {logs, alerts}), types: sorted [{name, n}]}
DashRange(from, to) {
    r := {logs: 0, alerts: 0, days: Map(), types: []}
    try section := IniRead(SavedFile, "DayItems")
    catch
        return r
    tally := Map()
    for line in StrSplit(section, "`n", "`r") {
        bar := InStr(line, "|"), eq := InStr(line, "=")
        if !bar || !eq || bar > eq
            continue
        day := SubStr(line, 1, bar - 1)
        if StrCompare(day, from) < 0 || StrCompare(day, to) > 0
            continue
        name := SubStr(line, bar + 1, eq - bar - 1)
        kind := ItemKind(name)
        if kind = "other"
            continue
        n := ItemRow(SubStr(line, eq + 1)).n
        if !r.days.Has(day)
            r.days[day] := {logs: 0, alerts: 0}
        if kind = "alert" {
            r.days[day].alerts += n, r.alerts += n
        } else {
            r.days[day].logs += n, r.logs += n
            tally[name] := (tally.Has(name) ? tally[name] : 0) + n
        }
    }
    for name, n in tally
        r.types.Push({name: name, n: n})
    SortByCount(r.types)
    return r
}

; Rows for the last `count` days, newest first: [{day, label, logs, alerts, keys, clicks}]
DashDays(count) {
    rng := DashRange(FormatTime(DateAdd(A_Now, -(count - 1), "Days"), "yyyy-MM-dd"), FormatTime(, "yyyy-MM-dd"))
    rows := []
    Loop count {
        t := DateAdd(A_Now, -(A_Index - 1), "Days")
        day := FormatTime(t, "yyyy-MM-dd")
        d := SavedRow(IniRead(SavedFile, "Days", day, ""))
        al := rng.days.Has(day) ? rng.days[day].alerts : 0
        rows.Push({day: day, label: FormatTime(t, "ddd MMM d"), logs: d.log, alerts: al, keys: d.keys, clicks: d.clicks})
    }
    return {rows: rows, range: rng}
}

Bar(n, top, width := 22) => top > 0 && n > 0 ? RegExReplace(Format("{:" Max(1, Ceil(n / top * width)) "}", ""), " ", "█") : ""

HtmlSafe(s) => StrReplace(StrReplace(StrReplace(s, "&", "&amp;"), "<", "&lt;"), ">", "&gt;")

; What the This shift tab shows: {logs, alerts, keys, span, items(log types)}
ShiftFacts() {
    f := {logs: 0, alerts: 0, keys: 0, clicks: 0, span: "nothing counted yet", types: []}
    sh := SavedShift()
    f.logs := sh.log, f.keys := sh.keys, f.clicks := sh.clicks
    start := last := ""
    try start := IniRead(SavedFile, "Shift", "Start", "")
    try last := IniRead(SavedFile, "Shift", "Last", "")
    for it in ShiftItemList() {
        kind := ItemKind(it.name)
        if kind = "alert"
            f.alerts += it.n
        else if kind = "log"
            f.types.Push(it)
    }
    if start != "" && last != "" && (f.logs || f.alerts || f.keys) {
        mins := DateDiff(last, start, "Minutes")
        f.span := FormatTime(start, "HH:mm") " to " FormatTime(last, "HH:mm") " (" Format("{}h {:02}m", mins // 60, Mod(mins, 60)) ")"
    }
    return f
}

DashSummaryText(f, withTime) {
    s := "Shift summary, " A_ComputerName ", " FormatTime(, "yyyy-MM-dd") " (" f.span ")`r`n"
    s .= f.logs " logs, " f.alerts " Alert Grid clears" (withTime ? ", " SavedTime(f.keys, f.clicks) " saved (typing and clicks)" : "") "`r`n"
    for it in f.types
        s .= "  " Format("{:4}", it.n) "  " it.name "`r`n"
    return s
}

DashSheetHtml(f, withTime) {
    top := f.types.Length ? f.types[1].n : 0
    h := "<!doctype html><html><head><meta charset='utf-8'><title>Shift summary " FormatTime(, "yyyy-MM-dd") "</title><style>"
        . "body{font-family:Segoe UI,Arial,sans-serif;margin:32px;color:#222;max-width:720px}"
        . "h1{color:#0E746E;margin:0 0 4px}.sub{color:#666;margin-bottom:20px}"
        . ".tiles{display:flex;gap:14px;margin-bottom:22px}.tile{flex:1;border:1px solid #cfd8d7;border-radius:8px;padding:12px;text-align:center}"
        . ".tile b{display:block;font-size:28px;color:#0E746E}.tile span{color:#666;font-size:13px}"
        . "table{border-collapse:collapse;width:100%}td{padding:5px 8px;border-bottom:1px solid #e3e8e8}"
        . ".n{width:50px;text-align:right}.bar{background:#0E746E;height:12px;border-radius:3px}"
        . "</style></head><body><h1>Shift summary</h1><div class='sub'>" HtmlSafe(A_ComputerName) " &middot; "
        . FormatTime(, "dddd, MMMM d, yyyy") " &middot; " HtmlSafe(f.span) "</div><div class='tiles'>"
        . "<div class='tile'><b>" f.logs "</b><span>logs</span></div>"
        . "<div class='tile'><b>" f.alerts "</b><span>Alert Grid clears</span></div>"
    if withTime
        h .= "<div class='tile'><b>" StrReplace(StrReplace(SavedTime(f.keys, f.clicks), "about ", ""), "under a minute", "&lt;1 min") "</b><span>time saved (typing and clicks)</span></div>"
    h .= "</div><table>"
    for it in f.types
        h .= "<tr><td>" HtmlSafe(it.name) "</td><td class='n'>" it.n "</td><td style='width:45%'><div class='bar' style='width:" Round(it.n / top * 100) "%'></div></td></tr>"
    return h "</table></body></html>"
}

ShowDashboard(tab := 1) {
    global DashWin
    if IsObject(DashWin)
        try DashWin.Destroy()
    f := ShiftFacts()
    wk := DashDays(7), mo := DashDays(30)
    prevRng := DashRange(FormatTime(DateAdd(A_Now, -59, "Days"), "yyyy-MM-dd"), FormatTime(DateAdd(A_Now, -30, "Days"), "yyyy-MM-dd"))
    g := DashWin := WGui("+AlwaysOnTop", "Shift dashboard  -  v" VERSION)
    g.SetFont("s10", "Segoe UI")
    g.MarginX := 14, g.MarginY := 12
    tb := g.AddTab3("w600 h430", ["This shift", "Week", "Month"])

    tb.UseTab(1)
    y := Tiles(g, [[f.logs, "logs"], [f.alerts, "alert clears"], [StrReplace(SavedTime(f.keys, f.clicks), "about ", ""), "time saved"], [f.span = "nothing counted yet" ? "-" : RegExReplace(f.span, ".* \((.*)\)$", "$1"), "shift length"]])
    g.AddText("xm+12 y" y " w470 BackgroundTrans", BreakText())
    g.AddButton("xm+490 y" (y - 4) " w90 h26", "Change...").OnEvent("Click", (*) => (g.Opt("+OwnDialogs"), BreakEdit() && ShowDashboard()))
    y += 24
    tblLine := TablesText()     ; open tables this shift (v3.40.0)
    if tblLine != "" {
        g.AddText("xm+12 y" y " w560 BackgroundTrans", tblLine)
        y += 22
    }
    g.AddText("xm+12 y" y " w560 BackgroundTrans", "Logs by type (" f.span ")")
    lv := g.AddListView("xm+12 y+6 w570 r" (tblLine != "" ? 10 : 11) " -Multi NoSortHdr", ["Log type", "Times", ""])
    top := f.types.Length ? f.types[1].n : 0
    for it in f.types
        lv.Add(, it.name, it.n, Bar(it.n, top))
    lv.ModifyCol(1, 250), lv.ModifyCol(2, 55), lv.ModifyCol(3, 240)

    for pair in [[2, wk, 7, "Last 7 days"], [3, mo, 30, "Last 30 days"]] {
        tb.UseTab(pair[1])
        d := pair[2]
        logs := alerts := keys := clicks := used := best := 0
        bestDay := ""
        for r in d.rows {
            logs += r.logs, alerts += r.alerts, keys += r.keys, clicks += r.clicks
            if r.logs || r.alerts
                used += 1
            if r.logs > best
                best := r.logs, bestDay := r.label
        }
        avg := used ? Round(logs / used) : 0
        y := Tiles(g, [[logs, "logs"], [alerts, "alert clears"], [SavedTime(keys, clicks) = "under a minute" ? "<1 min" : StrReplace(SavedTime(keys, clicks), "about ", ""), "time saved"], [used ? avg : "-", "logs per day worked"]])
        if pair[1] = 3 {
            prevLogs := 0
            for day, v in prevRng.days
                prevLogs += v.logs
            note := "Busiest day: " (bestDay != "" ? bestDay " (" best " logs)" : "none yet")
            note .= prevRng.logs || prevLogs ? "     Previous 30 days: " prevLogs " logs (counted by log type)" : ""
            g.AddText("xm+12 y" y " w570 BackgroundTrans", note)
        }
        dl := g.AddListView("xm+12 " (pair[1] = 3 ? "y+6" : "y" y) " w570 r" (pair[1] = 2 ? 7 : 6) " -Multi NoSortHdr", ["Day", "Logs", "Alert clears", "Time saved", ""])
        mx := 0
        for r in d.rows
            mx := Max(mx, r.logs)
        for r in d.rows
            dl.Add(, r.label, r.logs, r.alerts, r.keys || r.clicks ? SavedTime(r.keys, r.clicks) : "", Bar(r.logs, mx, 16))
        dl.ModifyCol(1, 110), dl.ModifyCol(2, 55), dl.ModifyCol(3, 90), dl.ModifyCol(4, 110), dl.ModifyCol(5, 170)
        tl := g.AddListView("xm+12 y+8 w570 r" (pair[1] = 2 ? 5 : 4) " -Multi NoSortHdr", ["Top log types (" pair[4] ")", "Times"])
        for it in d.range.types {
            if A_Index > 20
                break
            tl.Add(, it.name, it.n)
        }
        tl.ModifyCol(1, 400), tl.ModifyCol(2, 70)
    }
    tb.UseTab()
    tb.Value := tab
    timeCB := g.AddCheckbox("xm Checked", "Include time saved in the copy and the sheet")
    g.AddButton("xm y+8 w130", "Copy summary").OnEvent("Click", CopyIt)
    g.AddButton("x+8 yp w130", "Save as a sheet").OnEvent("Click", SaveIt)
    g.AddButton("x+8 yp w120", "Shift count").OnEvent("Click", (*) => (g.Destroy(), ShowShiftCount()))
    g.AddButton("x+8 yp w100 Default", "Close").OnEvent("Click", (*) => g.Destroy())
    g.OnEvent("Escape", (*) => g.Destroy())
    g.Show()

    CopyIt(*) {
        A_Clipboard := DashSummaryText(f, timeCB.Value)
        Tip("Shift summary copied. Paste it with Ctrl+V.")
    }
    SaveIt(*) {
        dir := HomeDir "\Shift Reports"
        file := dir "\Shift summary " FormatTime(, "yyyy-MM-dd HHmm") ".html"
        try {
            DirCreate dir
            FileAppend DashSheetHtml(f, timeCB.Value), file, "UTF-8"
        } catch as e {
            MsgBox "Couldn't save the sheet.`n`n" e.Message, "Shift dashboard", "Icon!"
            return
        }
        Activity("Shift dashboard: sheet saved")
        Run file
    }
}

; A row of big numbers with a small label under each
Tiles(g, tiles) {
    ctrls := []
    for i, t in tiles {
        g.SetFont("s20 bold c0E746E", "Segoe UI")
        c := g.AddText(i = 1 ? "xm+12 y+14 w135 Center BackgroundTrans" : "x+4 yp w135 Center BackgroundTrans", t[1])
        ctrls.Push(c)
    }
    for i, t in tiles {
        ctrls[i].GetPos(&x, &y, &w, &h)
        g.SetFont("s9 norm c606060", "Segoe UI")
        g.AddText("x" x " y" y + h " w135 Center BackgroundTrans", t[2])
        bottom := y + h + 22
    }
    g.SetFont("s10 norm c000000", "Segoe UI")
    return bottom
}


; =====================================================================
;  TIME & DATE STAMPS
;  ;t  = @21:42      ;dd = 2026-10-13      ;dt = 2026-10-13 @21:42
;  (not in the template finder's search box, so ;t can be searched for,
;  and not in Settings)
; =====================================================================
StampsOK(*) => !PickerActive() && !SettingsActive()

; Registered here (not as fixed hotstrings) so the prefix can be changed
RegisterStamps() {
    HotIf StampsOK
    Hotstring(":*:" TrigKey(";t"), StampTime)
    Hotstring(":*:" TrigKey(";dd"), StampDate)
    Hotstring(":*:" TrigKey(";dt"), StampDateTime)
    ; ;count opens the count sheet (v3.39.0), unless an older templates.txt
    ; still has code words that start with it (;countstep ...)
    clash := false
    for t in TemplateList
        if InStr(StrLower(t.trig), ";count") = 1
            clash := true
    if !clash
        Hotstring(":*:" TrigKey(";count"), (*) => ShowCountSheet())
    HotIf
}

StampTime(*) {
    SendInput "{Text}@" FormatTime(, "HH:mm")
    CountSaved("stamp", 6 - 2, "Stamp `;t")
}

StampDate(*) {
    SendInput "{Text}" FormatTime(, "yyyy-MM-dd")
    CountSaved("stamp", 10 - 3, "Stamp `;dd")
}

StampDateTime(*) {
    SendInput "{Text}" FormatTime(, "yyyy-MM-dd") " @" FormatTime(, "HH:mm")
    CountSaved("stamp", 17 - 3, "Stamp `;dt")
}


; =====================================================================
;  APP SWITCHING  (apps are set up in settings.ini)
;  Ctrl+Alt+I = show the current window's title and program name
; =====================================================================
LoadApps() {
    ; letters Watchlog's own Ctrl+Alt keys use (Pause, Exit, Reload, and the
    ; shortcut keys as set in Customize), so an app can't take one (v3.29.1)
    taken := "PXR"
    for d in HotkeyDefs
        if RegExMatch(HotkeyNorm(HotkeyKey(d.id)), "^\^!([a-z])$", &km)
            taken .= StrUpper(km[1])
    ; v3.37.1: no [AppN] of your own = the team's list in team-settings.ini
    ; (the Bally paths are the same for every bay)
    appFile := SettingsFile, own := false
    Loop 9
        if Trim(IniRead(SettingsFile, "App" A_Index, "Name", "")) != ""
            own := true
    tf := TeamSettingsFile()
    if !own && tf != "" && FileExist(tf)
        appFile := tf
    problems := "", named := ""
    Loop 9 {
        sec := "App" A_Index
        name := Trim(IniRead(appFile, sec, "Name", ""))
        if name = ""
            continue
        named .= "|" name "|"
        key := Trim(IniRead(appFile, sec, "Key", ""))
        path := Trim(IniRead(appFile, sec, "Path", ""))
        win := Trim(IniRead(appFile, sec, "Window", ""))
        if key = "" || key = "none"          ; Key=none turns an app off
            continue
        if StrLen(key) != 1 || InStr(taken, key) {
            problems .= name ": Key must be one letter that isn't taken (" key ")`n"
            continue
        }
        Hotkey "^!" StrLower(key), MakeSwitchHandler(name, win, path)
        AppList.Push({name: name, key: StrUpper(key)})
        taken .= key
    }

    ; Built-in app hotkeys. An [AppN] section with the same Name replaces
    ; one (to change its letter), or turns it off with Key=none.
    for a in [{name: "Teams",   key: "T", win: "ahk_exe ms-teams.exe", path: "msteams:"}
            , {name: "Outlook", key: "U", win: "ahk_exe olk.exe",      path: "shell:AppsFolder\Microsoft.OutlookForWindows_8wekyb3d8bbwe!Microsoft.OutlookforWindows"}
            , {name: "Spotify", key: "Y", win: "ahk_exe Spotify.exe",  path: "spotify:"}
            , {name: Cfg["BrowserName"], key: "G", win: "ahk_exe " Cfg["BrowserExe"], path: Cfg["BrowserExe"]}] {
        if InStr(named, "|" a.name "|") || InStr(taken, a.key)
            continue
        Hotkey "^!" StrLower(a.key), MakeSwitchHandler(a.name, a.win, a.path)
        AppList.Push({name: a.name, key: a.key})
        taken .= a.key
    }

    if problems != ""
        MsgBox "Some apps in " (appFile = SettingsFile ? "settings.ini" : "team-settings.ini") " were skipped:`n`n" problems, "Watchlog", "Icon!"
}

IsBallyPath(path) => InStr(path, "SDSUI") || InStr(path, "CMPDesktop") || InStr(path, "AlertGridUI")

; The saved login that belongs to the program in front: one locked to
; its window (Window= in settings.ini, e.g. ;prd for SDS, CMP, Alert Grid)
LoginForWindow() {
    for rec in LoginList
        if rec.win != "" && SubStr(rec.trig, 1, 1) = ";" && LoginWindowActive(rec.win)
            return rec
    return ""
}

; After a Bally program comes to the front: asks, and types its login on a yes.
; Closes itself after 6 seconds (counts as no).
OfferLogin(name) {
    rec := LoginForWindow()
    if !rec
        return
    r := MsgBox("Log in to " name " as " rec.user "?`n`nEnter = yes, Esc = no. Only say yes on the login screen.", "Watchlog", "YesNo Icon? T6")
    if r = "Yes"
        DoLogin(rec.trig, rec.user, rec.pw, rec)
}

MakeSwitchHandler(name, win, path) {
    return (*) => SwitchTo(name, win, path)
}

; Switches to the app, minimizes it if it's already in front, or opens it
SwitchTo(name, match, runTarget := "") {
    SetTitleMatchMode 2
    CountSaved("", 0, "Switch to " name, 1)        ; one taskbar click saved (v3.35.5)
    if match != "" && WinExist(match) {
        if WinActive(match)
            WinMinimize
        else {
            WinActivate
            if IsBallyPath(runTarget) && WinWaitActive(match, , 2)
                OfferLogin(name)
        }
        return
    }
    if runTarget = ""
        return
    ; Links like msteams: or shell:AppsFolder\... open apps from the Microsoft
    ; Store (Teams, new Outlook). They aren't files, so there's nothing to check.
    if RegExMatch(runTarget, "i)^[a-z][a-z0-9+.-]+:(?!\\)") {
        try Run runTarget
        catch
            MsgBox "Couldn't open " name " with:`n" runTarget "`n`nCheck its Path in settings.ini", "Watchlog", "Icon!"
        return
    }
    path := ResolvePath(runTarget)
    if InStr(runTarget, "\") && (path = "" || !FileExist(path)) {
        MsgBox name " wasn't found here:`n" runTarget "`n`nCheck its Path in settings.ini", "Watchlog", "Icon!"
        return
    }
    SplitPath path, , &dir
    Run path, dir
    ; A Bally program just opened: once its window is up, offer to log in
    if IsBallyPath(runTarget) {
        w := match != "" ? match : DefaultStartWindow(path)
        if w != "" && WinWait(w, , 30) {
            Sleep 2000
            WinActivate "ahk_id " WinExist(w)
            if WinWaitActive(w, , 3)
                OfferLogin(name)
        }
    }
}

; The window each Bally app shows, so Ctrl+Alt+L can skip it if it's already open
DefaultStartWindow(path) {
    if InStr(path, "AlertGridUI")
        return "Alert Grid ahk_exe javaw.exe"
    if InStr(path, "SDSUI")
        return "SDS ahk_exe javaw.exe"
    if InStr(path, "CMPDesktop")
        return "ahk_exe CMPDesktop.exe"
    return ""
}

; Turns a path with * in it into a real one, picking the newest version:
; C:\BallyTechnologies\CMPDesktop*\CMPDesktop\CMPDesktop.exe
;   -> C:\BallyTechnologies\CMPDesktop15_14_2\CMPDesktop\CMPDesktop.exe
; Returns "" if nothing matches. Paths without * come back unchanged.
ResolvePath(path) {
    if !RegExMatch(path, "[*?]")
        return path
    parts := StrSplit(path, "\")
    return ResolveParts(parts[1], parts, 2)
}

ResolveParts(base, parts, i) {
    if i > parts.Length
        return FileExist(base) ? base : ""
    part := parts[i]
    if !RegExMatch(part, "[*?]")
        return ResolveParts(base "\" part, parts, i + 1)
    found := []
    Loop Files base "\" part, (i = parts.Length ? "FD" : "D")
        found.Push(A_LoopFileName)
    ; newest version first (15_14_2 is newer than 15_9)
    if found.Length > 1 {
        Loop found.Length - 1 {
            Loop found.Length - A_Index {
                j := A_Index
                if VerCompare(VersionOf(found[j]), VersionOf(found[j + 1])) < 0 {
                    tmp := found[j], found[j] := found[j + 1], found[j + 1] := tmp
                }
            }
        }
    }
    for name in found {
        r := ResolveParts(base "\" name, parts, i + 1)
        if r != ""
            return r
    }
    return ""
}

; "CMPDesktop15_14_2" -> "15.14.2"
VersionOf(name) {
    v := "", pos := 1
    while pos := RegExMatch(name, "\d+", &m, pos) {
        v .= (v = "" ? "" : ".") m[0]
        pos += m.Len
    }
    return v = "" ? "0" : v
}

; (set up by RegisterHotkeys, see HotkeyDefs)
WindowInfo() {
    title := WinGetTitle("A")
    exe := WinGetProcessName("A")
    ; and the window under the mouse, with its class (v3.32.0), for pop-ups
    ; that never come to the front (taskbar previews, menus)
    under := ""
    try {
        CoordMode "Mouse", "Screen"
        MouseGetPos , , &h
        if h
            under := "Under the mouse: " WinGetTitle("ahk_id " h) "  |  Program: " WinGetProcessName("ahk_id " h) "  |  Class: " WinGetClass("ahk_id " h)
    }
    text := "Title: " title "  |  Program: " exe "  |  Class: " WinGetClass("A") (under != "" ? "`n" under : "")
    A_Clipboard := text
    Tip(StrReplace(text, "  |  ", "`n") "`n(Copied to clipboard)", 6000)
}


; True if Edge has a window open
; (it can run in the background with no window, which doesn't count)
BrowserOpen() {
    for id in WinGetList("ahk_class Chrome_WidgetWin_1 ahk_exe " Cfg["BrowserExe"])
        if SafeTitle(id) != ""
            return true
    return false
}

; =====================================================================
;  START OF SHIFT  -  Ctrl+Alt+L
;  Opens the programs in [StartOfShift] (any version) first, waits for
;  their windows, then opens the Citrix Receiver page in Edge (the only web
;  page it opens, so there is no tab to hunt for).
;  If Edge is already open, it asks before opening the page again.
; =====================================================================
; (set up by RegisterHotkeys, see HotkeyDefs)

StartOfShift() {
    BreakReset()
    ScShiftReset()
    TablesShiftReset()
    sites := true
    if BrowserOpen()
        sites := MsgBox("Edge is already open, so the Citrix page is probably open too.`n`n"
            . "Open it again?", "Start of shift", "YesNo Icon? Default2") = "Yes"
    CoordMode "ToolTip", "Screen"
    began := A_TickCount
    secs := IsNumber(Cfg["LaunchWait"]) ? Max(Cfg["LaunchWait"], 20) : 20   ; the apps get at least 20 s
    Tip("Opening work apps...", 0, true)
    missing := ""

    SetTitleMatchMode 2
    started := []       ; how to spot each app it opened
    startedApps := []   ; the same apps, with their paths
    for app in Cfg["StartApps"] {
        target := app.path
        if app.win != "" && WinExist(app.win)    ; already open - don't open a second one
            continue
        p := ResolvePath(target)
        if InStr(target, "\") && (p = "" || !FileExist(p)) {
            missing .= "   " target "`n"
            continue
        }
        SplitPath p, , &dir
        ; a one-second gap between apps so the Java apps don't choke
        if started.Length
            Sleep 500
        try Run p, dir
        catch {
            missing .= "   " target "`n"
            continue
        }
        started.Push(app.win)
        startedApps.Push(app)
    }

    ; Wait until the apps it opened have their windows up, so they don't
    ; pop up over Edge afterwards. LaunchWait = the most it waits (seconds
    ; from pressing Ctrl+Alt+L); anything slower than that is left to finish.
    deadline := began + secs * 1000
    for w in started {
        if w = ""
            continue
        while !WinExist(w) && A_TickCount < deadline
            Sleep 200
    }
    Sleep 800           ; let the apps finish drawing
    if Cfg["SignInAfterStart"]
        SignInStarted(startedApps)
    Tip("Opening Citrix page...", 0, true)
    ; The Citrix page opens last, so it is the thing left on screen
    if sites {
        if Cfg["CitrixUrl"] = ""
            missing .= "   CitrixUrl in settings.ini is empty`n"
        else {
            ; one command, facial rec first and Citrix last, so Edge ends on the Citrix tab
            try Run Cfg["BrowserExe"] ' ' (Cfg["FaceUrl"] != "" ? '"' Cfg["FaceUrl"] '" ' : "") '"' Cfg["CitrixUrl"] '"'
            catch
                missing .= "   " Cfg["BrowserName"] " (" Cfg["BrowserExe"] ")`n"
        }
    }

    Tip("")
    if sites
        EdgeToFront(true)
    if Cfg["LayoutAfterStart"] {
        RestoreLayout(true)
        SdsKeepInSpot(Cfg["SdsWatchSecs"], "start of shift")
    }
    if sites
        EdgeToFront(false)
    if missing != ""
        MsgBox "These weren't found, so they didn't open:`n`n" missing "`nCheck [StartOfShift] in settings.ini", "Watchlog", "Icon!"
}


; Start of shift: the Bally programs this run just opened are on their
; login screens, so (after one question) each is brought to the front and
; its saved login is typed. Programs that were already open are left alone.
SignInStarted(apps) {
    list := [], names := ""
    for app in apps {
        w := app.win != "" ? app.win : DefaultStartWindow(app.path)
        if w = "" || !IsBallyPath(app.path)
            continue
        n := InStr(app.path, "SDSUI") ? "SDS" : InStr(app.path, "CMPDesktop") ? "CMP" : "Alert Grid"
        list.Push({win: w, name: n})
        names .= (names != "" ? ", " : "") n
    }
    if !list.Length
        return
    Tip("")
    if MsgBox("Sign in to " names " now with your saved logins?`n`nEach program comes to the front and its login is typed.", "Start of shift", "YesNo Icon? T20") != "Yes" {
        Activity("Start of shift: sign-in skipped")
        return
    }
    SetTitleMatchMode 2
    for item in list {
        if !WinWait(item.win, , 10) {
            Activity("Start of shift sign-in: " item.name " window not found")
            continue
        }
        WinActivate "ahk_id " WinExist(item.win)
        if !WinWaitActive(item.win, , 3) {
            Activity("Start of shift sign-in: couldn't bring " item.name " to the front")
            continue
        }
        Sleep 1500
        rec := LoginForWindow()
        if !rec {
            Activity("Start of shift sign-in: no saved login is locked to " item.name)
            continue
        }
        DoLogin(rec.trig, rec.user, rec.pw, rec)
        Sleep 3000
    }
}

; =====================================================================
;  TEAM SETTINGS AND TEAM SETUP  (v3.37.0)
;  Three layers, each only filling in what the one above leaves blank:
;    1. you     settings.ini (your own OneDrive, goes with you to any bay)
;    2. team    team-settings.ini, beside the shared templates.txt
;    3. built in, the way Watchlog always worked
;  Spots taught on a bay (Alert Grid, iTrak) stay per PC, as before.
;  Tray > Advanced > Team setup shows what this PC has and what's missing.
; =====================================================================
TeamDir() {
    sh := ""
    try sh := Trim(IniRead(SettingsFile, "Templates", "Shared", ""), " `t`"")
    if sh = ""
        return ""
    SplitPath sh, , &dir
    return dir
}

TeamSettingsFile() {
    d := TeamDir()
    return d = "" ? "" : d "\team-settings.ini"
}

; A setting: your own settings.ini first (even if you left it blank on purpose),
; then the team's team-settings.ini, then def (what is built into Watchlog)
CfgRead(sec, key, def) {
    none := Chr(1)
    v := none
    try v := IniRead(SettingsFile, sec, key, none)
    if v != none
        return v
    f := TeamSettingsFile()
    if f != "" && FileExist(f) {
        try v := IniRead(f, sec, key, none)
        if v != none
            return v
    }
    return def
}

; ---- Speed (v3.38.1) ----------------------------------------------------
; One knob for the waits on the per-log path (new daily log, the fields,
; the paste into Citrix, incident and audit fills): tray > iTrak > Speed.
;   normal  = every wait as it was in v3.38.0
;   fast    = the built-in waits at 60%, typing a third quicker (the default)
;   fastest = the built-in waits at 40%, typing twice as quick
; Each wait has a floor it never goes under, so Citrix still gets the moment
; it needs for the clipboard and for a list to narrow down. A number you set
; yourself in settings.ini (or the team file) is used exactly as written at
; every level, so Customize > Speed and timing still wins. The Alert Grid
; clear isn't touched: it already watches the list instead of waiting.
SpeedLevel() {
    v := StrLower(Trim(CfgRead("Speed", "Level", "fast")))
    return (v = "normal" || v = "fast" || v = "fastest") ? v : "fast"
}

SpeedFactor() {
    lv := SpeedLevel()
    return lv = "normal" ? 1.0 : lv = "fastest" ? 0.4 : 0.6
}

; Sleeps a built-in wait scaled by the speed level, never under floor ms
SpeedWait(ms, floor := 10) {
    Sleep Max(floor, Round(ms * SpeedFactor()))
}

; A wait that has a settings key: your own number is used as it is; the
; built-in default is scaled by the speed level (never under floor ms)
SpeedMs(sec, key, def, floor := 10) {
    v := Trim(CfgRead(sec, key, ""))
    if IsInteger(v) && v >= 0
        return Integer(v)
    return Max(floor, Round(def * SpeedFactor()))
}

; Key delays for EntryType (typing into iTrak over Citrix, key by key).
; [Speed] TypeDelay= and TypePress= (ms) override the level.
TypeDelays(&delay, &press) {
    lv := SpeedLevel()
    delay := lv = "normal" ? 20 : lv = "fastest" ? 8 : 12
    press := lv = "normal" ? 10 : lv = "fastest" ? 4 : 6
    d := Trim(CfgRead("Speed", "TypeDelay", "")), p := Trim(CfgRead("Speed", "TypePress", ""))
    if IsInteger(d) && d >= 0
        delay := Integer(d)
    if IsInteger(p) && p >= 0
        press := Integer(p)
}

SetSpeedLevel(lv) {
    TryIniWrite(lv, SettingsFile, "Speed", "Level")
    NoteOwnWrites()
    Activity("Speed set to " lv)
    Tip("Speed: " lv (lv = "normal" ? " (the v3.38.0 waits)" : lv = "fast" ? " (waits at 60%)" : " (waits at 40%)"), 2500, true)
}

; True for someone whose settings.ini Watchlog made on this run or earlier
; with [User] NewOperator=yes. People who were already using Watchlog before
; v3.37.0 have no such line, so nothing changes for them.
NewOperator() {
    if !FileExist(SettingsFile)
        return true
    v := ""
    try v := IniRead(SettingsFile, "User", "NewOperator", "")
    return RegExMatch(StrLower(Trim(v)), "^(yes|1|true|on)$") > 0
}

; Is an extra on when the person has not chosen yet? The team's [Modules]
; line wins, otherwise on for people already using Watchlog and off for a
; new operator. name: Clock, Previews, AutoEverywhere, CapsLockClears,
; NumpadCall, LayoutAfterStart
ModuleDefault(name) {
    f := TeamSettingsFile()
    if f != "" && FileExist(f) {
        t := ""
        try t := StrLower(Trim(IniRead(f, "Modules", name, "")))
        if t != ""
            return !RegExMatch(t, "^(no|off|0|false)$")
    }
    return !NewOperator()
}

; The three switches read when the script starts are read again once the
; settings are loaded (the first run makes settings.ini after they were read)
RefreshModuleSwitches() {
    global ClockOn, PreviewHideOn, AutoEverywhereOn
    ClockOn := IniRead(LastUsedFile, "Clock", "Show", ModuleDefault("Clock") ? "1" : "0") != "0"
    PreviewHideOn := IniRead(LastUsedFile, "Taskbar", "HidePreviews", ModuleDefault("Previews") ? "1" : "0") != "0"
    AutoEverywhereOn := IniRead(LastUsedFile, "Autocorrect", "Everywhere", ModuleDefault("AutoEverywhere") ? "1" : "0") != "0"
}

; Folders in OneDrive (up to 2 levels down) that look like the team's Watchlog
; folder: a templates.txt next to team-settings.ini, Watchlog.exe or Watchlog.ahk,
; or in a folder with Watchlog in its name. Never your own Watchlog folder.
TeamFolderCandidates() {
    found := []
    seen := Map()
    own := StrLower(RTrim(HomeDir, "\"))
    for v in ["OneDriveCommercial", "OneDrive", "OneDriveConsumer"] {
        root := RTrim(EnvGet(v), "\")
        if root = "" || !DirExist(root) || seen.Has(StrLower(root))
            continue
        seen[StrLower(root)] := true
        TeamScan(root, 0, found, own)
    }
    return found
}

TeamScan(dir, depth, found, own) {
    if found.Length >= 5
        return
    d := RTrim(dir, "\")
    if StrLower(d) != own && FileExist(d "\templates.txt")
        && (FileExist(d "\team-settings.ini") || FileExist(d "\Watchlog.exe") || FileExist(d "\Watchlog.ahk") || InStr(d, "Watchlog"))
        found.Push(d)
    if depth >= 2
        return
    Loop Files d "\*", "D" {
        if SubStr(A_LoopFileName, 1, 1) = "."
            continue
        TeamScan(A_LoopFileFullPath, depth + 1, found, own)
    }
}

TeamHasSection(file, sec) {
    if file = "" || !FileExist(file)
        return false
    try return Trim(IniRead(file, sec)) != ""
    return false
}

; What this PC has from the team: [[level, text]], level ok, warn or bad
TeamChecks() {
    c := []
    sh := Cfg["SharedTemplates"]
    dir := TeamDir()
    if sh = "" {
        c.Push(["warn", "No team folder picked yet. This PC uses its own templates.txt and its own settings. Press Pick the team folder."])
    } else {
        c.Push(DirExist(dir) ? ["ok", "Team folder reachable: " dir]
            : ["bad", "Can't reach the team folder: " dir "  (is OneDrive running, and has the folder synced to this PC?)"])
        c.Push(FileExist(sh) ? ["ok", "Team templates.txt found."]
            : ["bad", "templates.txt isn't in the team folder."])
        tf := TeamSettingsFile()
        c.Push(FileExist(tf) ? ["ok", "team-settings.ini found: the supervisor's defaults are in use."]
            : ["warn", "No team-settings.ini yet, so the defaults built into Watchlog are used. A supervisor can make one with Set up a team folder."])
    }
    scale := Round(A_ScreenDPI / 96 * 100)
    ownA := FileExist(AlertFile) ? "taught on this PC" : ""
    shrA := TeamHasSection(AlertTeamFile(), AlertTeamSection()) ? "shared for " scale "% scaling" : ""
    c.Push(ownA != "" || shrA != "" ? ["ok", "Alert Grid clear: " (ownA != "" ? ownA : shrA) "."]
        : ["warn", "Alert Grid clear isn't taught on this PC yet (tray > Alert Grid > Teach). Skip it if you don't use it."])
    ownI := FileExist(ITrakFile) ? "taught on this PC" : ""
    shrI := TeamHasSection(ITrakTeamFile(), ITrakTeamSection()) ? "shared for " scale "% scaling" : ""
    c.Push(ownI != "" || shrI != "" ? ["ok", "iTrak new daily log button: " (ownI != "" ? ownI : shrI) "."]
        : ["warn", "iTrak spots aren't taught on this PC yet (tray > iTrak). Only needed for the full-entry logs, code words that fill the daily log, `;audit and incident reports."])
    missing := 0
    for l in LoginList
        if CredLoad(l.user) = ""
            missing += 1
    if LoginList.Length = 0
        c.Push(["warn", "No logins set up (tray > Settings). Passwords are saved on this PC only, so each bay asks once."])
    else
        c.Push(missing ? ["warn", missing " of your " LoginList.Length " logins have no saved password on this PC yet. Each asks once, the first time you use it."]
            : ["ok", "All " LoginList.Length " logins have a saved password on this PC."])
    c.Push(["ok", "Screen scaling on this PC: " scale "%. Spots shared through the team folder only work on screens with the same scaling."])
    c.Push([InStr(VersionStatus(), "OUT OF DATE") ? "bad" : "ok", "Version v" VERSION ". " VersionStatus()])
    return c
}

ShowTeamSetup() {
    checks := TeamChecks()
    teal := "0F766E", ink := "1F2933", muted := "6B7280"
    good := "15803D", warn := "B45309", bad := "B91C1C"
    g := WGui("+AlwaysOnTop", "Team setup  -  v" VERSION)
    g.BackColor := "F4F7F7"
    g.MarginX := 18, g.MarginY := 14
    g.SetFont("s18 bold c" teal, "Segoe UI")
    g.AddText("w760", "Team setup")
    g.SetFont("s10 norm c" muted, "Segoe UI")
    g.AddText("w760 y+0", "Points this PC at the team's shared folder: the wording, the team's defaults and the shared update. Your own settings always win over the team's.")
    for ch in checks {
        g.SetFont("s12 bold c" (ch[1] = "ok" ? good : ch[1] = "warn" ? warn : bad), "Segoe UI")
        g.AddText("x18 y+8 w22", Chr(0x25CF))
        g.SetFont("s10 norm c" ink, "Segoe UI")
        g.AddText("x42 yp+2 w736", ch[2])
    }
    g.SetFont("s10 norm c" ink, "Segoe UI")
    g.AddButton("x18 y+18 w190 Default", "Pick the team folder...").OnEvent("Click", (*) => (g.Destroy(), PickTeamFolder()))
    g.AddButton("x+6 w190", "Set up a team folder...").OnEvent("Click", (*) => (g.Destroy(), SetUpTeamFolder()))
    g.AddButton("x+6 w150", "Check again").OnEvent("Click", (*) => (g.Destroy(), ShowTeamSetup()))
    g.AddButton("x+6 w150", "Close").OnEvent("Click", (*) => g.Destroy())
    g.OnEvent("Escape", (*) => g.Destroy())
    g.Show()
}

; Pick the team's folder (offers one it finds in OneDrive first)
PickTeamFolder() {
    dir := ""
    cands := TeamFolderCandidates()
    if cands.Length && MsgBox("Found a Watchlog team folder in your OneDrive:`n`n" cands[1] "`n`nUse it?", "Team setup", "YesNo Icon?") = "Yes"
        dir := cands[1]
    if dir = "" {
        dir := DirSelect("*" (TeamDir() != "" ? TeamDir() : A_MyDocuments), 3, "Pick the team's shared Watchlog folder (the one with templates.txt in it)")
        if dir = ""
            return
    }
    UseTeamFolder(RTrim(dir, "\"))
}

; Sets this PC to read the team folder (settings.ini [Templates] Shared=), then reloads
UseTeamFolder(dir) {
    if StrLower(dir) = StrLower(RTrim(HomeDir, "\")) {
        MsgBox "That is your own Watchlog folder. Pick the shared team folder instead.", "Team setup", "Icon!"
        return false
    }
    if !FileExist(dir "\templates.txt") {
        MsgBox "There's no templates.txt in:`n" dir "`n`nPick the folder the team shares. A supervisor starting a new team folder can use Set up a team folder first.", "Team setup", "Icon!"
        return false
    }
    IniWrite dir "\templates.txt", SettingsFile, "Templates", "Shared"
    Activity("Team folder set to " dir)
    MsgBox "Done. This PC now uses the team's folder:`n`n" dir "`n`nWatchlog reloads now.", "Team setup"
    Reload
}

; Supervisor: puts the team's starting files in an empty (or existing) folder:
; templates.txt (the wording this PC uses now), a team-settings.ini to fill in,
; and Watchlog.exe so operators can update from it. Nothing is overwritten.
SetUpTeamFolder() {
    dir := DirSelect("*" A_MyDocuments, 3, "Pick the folder the team will share (a SharePoint folder added to OneDrive, for example)")
    if dir = ""
        return
    dir := RTrim(dir, "\")
    if StrLower(dir) = StrLower(RTrim(HomeDir, "\")) {
        MsgBox "That is your own Watchlog folder. Pick a different folder to share.", "Team setup", "Icon!"
        return
    }
    if MsgBox("Put the team's starting files in:`n`n" dir "`n`ntemplates.txt (the wording you use now), team-settings.ini (to fill in) and Watchlog.exe. Files already there are not replaced.`n`nYour own settings, logins and passwords are not copied.", "Team setup", "YesNo Icon?") != "Yes"
        return
    made := "", kept := ""
    tplFrom := Tpl.src != "local" && FileExist(Tpl.file) ? Tpl.file : TemplatesFile
    for f in [[tplFrom, "templates.txt"], [A_IsCompiled ? A_ScriptFullPath : "", "Watchlog.exe"]] {
        if f[1] = "" || !FileExist(f[1])
            continue
        if FileExist(dir "\" f[2]) {
            kept .= "   " f[2] "`n"
            continue
        }
        try {
            FileCopy f[1], dir "\" f[2]
            made .= "   " f[2] "`n"
        } catch as e {
            MsgBox "Couldn't copy " f[2] ":`n" e.Message, "Team setup", "Icon!"
            return
        }
    }
    if FileExist(dir "\team-settings.ini") {
        kept .= "   team-settings.ini`n"
    } else {
        try {
            FileAppend TeamSettingsStarter() "`n", dir "\team-settings.ini", "UTF-16"
            made .= "   team-settings.ini`n"
        } catch as e {
            MsgBox "Couldn't write team-settings.ini:`n" e.Message, "Team setup", "Icon!"
            return
        }
    }
    Activity("Team folder set up in " dir)
    msg := "Done in:`n" dir "`n`n" (made != "" ? "Added:`n" made "`n" : "") (kept != "" ? "Already there, left alone:`n" kept "`n" : "")
        . "Open team-settings.ini there to set the team's defaults.`n`nUse this folder on this PC now?"
    if MsgBox(msg, "Team setup", "YesNo Iconi") = "Yes"
        UseTeamFolder(dir)
}

TeamSettingsStarter() {
    return "
    (
; =====================================================================
;  WATCHLOG - team settings
;  Set once by the supervisor, shared by every operator through this folder.
;  A line in someone's own settings.ini beats this file, and anything left
;  out uses the value built into Watchlog. Take the leading ; off a line to
;  switch it on. Watchlog reads this file every time it starts.
; =====================================================================

[Paths]
; The browser Ctrl+Alt+L opens and looks in: edge or chrome
;Browser=edge
; The pages Ctrl+Alt+L opens (FaceUrl blank = not opened)
;FaceUrl=https://itrakappprod.olgnetwork.ca/iTrak/login.aspx
;CitrixUrl=https://apps.gcgaming.com/Citrix/GCGCWeb/
;CitrixTab=Citrix|apps.gcgaming.com
;LaunchWait=20

[StartOfShift]
; The programs Ctrl+Alt+L opens first (up to Run9). A * means any version.
;Run1=C:\BallyTechnologies\AlertGridUI*\AlertGridUI\AlertGridUI.bat
;Run2=C:\BallyTechnologies\SDSUI*\SDSUI\SDSUI.bat
;Run3=C:\BallyTechnologies\CMPDesktop*\CMPDesktop\CMPDesktop.exe

[EndOfShift]
; The programs Ctrl+Alt+Shift+L closes, separated by commas
;Close=outlook.exe, olk.exe, ms-teams.exe, Teams.exe, javaw.exe, CMPDesktop.exe, wfica32.exe, msedge.exe, explorer.exe

[SDS]
; Minutes after an SDS login to sign back in (0 = off)
;ResignMinutes=62

[Break]
;Minutes=60

; v3.37.1: these can come from the team too (own settings.ini still wins)
[Journal]
;Save=full
;KeepDays=30
[Triggers]
;Prefix=;
[Layout]
;SdsWatchSeconds=120
[Look]
;Dark=no
[Forms]
;QuickInsert=no
[CallPad]
;Key=NumpadAdd
;Autocorrect=yes
[Reminder]
;Beep=no
[TimeSaved]
;SecondsPerClick=0.5
[Clock]
;Seconds=yes
;Date=yes
;Monitor=main
[Taskbar]
;PreviewClasses=TaskListThumbnailWnd
[AlertGrid]
;Pause=40
;SelectWait=120
[ITrak]
;Pause=300
;EntryWait=8000
; Save after fill for PCs that haven't chosen in the tray (v3.38.0): yes or no
;SaveAfterFill=no
; App hotkeys (Ctrl+Alt + Key) for everyone who has no [App1] of their own
;[App1]
;Name=SDS
;Key=S
;Path=C:\BallyTechnologies\SDSUI*\SDSUI\SDSUI.bat
;Window=SDS ahk_exe javaw.exe
;[App2]
;Name=CMP
;Key=C
;Path=C:\BallyTechnologies\CMPDesktop*\CMPDesktop\CMPDesktop.exe
;Window=ahk_exe CMPDesktop.exe

[Modules]
; The extras, for a NEW operator who hasn't chosen yet (yes or no). People who
; already use Watchlog keep what they have, and anyone can change their own in
; tray menu > Settings.
;CapsLockClears=no
;NumpadCall=no
;AutoEverywhere=no
;Clock=no
;Previews=no
;LayoutAfterStart=no
    )"
}

; A new operator with no team folder yet: offer one found in OneDrive (first run only)
TeamFolderOffer() {
    if Cfg["SharedTemplates"] != ""
        return
    cands := TeamFolderCandidates()
    if cands.Length && MsgBox("Found a Watchlog team folder in your OneDrive:`n`n" cands[1] "`n`nUse it, so this PC gets the team's wording and settings? (You can change this any time in tray > Advanced > Team setup.)", "Watchlog team setup", "YesNo Icon?") = "Yes"
        UseTeamFolder(cands[1])
}


; Tray: pick a folder of your own for Watchlog.exe updates (settings.ini [Updates] Folder=)
ChooseUpdateFolder() {
    start := Cfg["UpdateFolder"] != "" ? Cfg["UpdateFolder"] : A_MyDocuments
    dir := DirSelect("*" start, 3, "Pick the folder where you put new Watchlog builds (leave it empty and press Cancel to keep things as they are)")
    if dir = "" {
        if Cfg["UpdateFolder"] != "" && MsgBox("Stop using your own update folder (" Cfg["UpdateFolder"] ") and go back to the team folder?", "Watchlog", "YesNo Icon?") = "Yes" {
            IniWrite "", SettingsFile, "Updates", "Folder"
            Activity("Update folder cleared (back to the team folder)")
            Reload
        }
        return
    }
    IniWrite dir, SettingsFile, "Updates", "Folder"
    Activity("Update folder set to " dir)
    MsgBox "Done. Watchlog will now offer updates from:`n" dir "`n`nPut Watchlog.exe in that folder.", "Watchlog"
    Reload
}


; Brings the Edge window with the Citrix page to the front. wait = true
; when the page was just opened: Edge gets up to 15 seconds to show it. No
; tabs are searched; a window counts when its title has CitrixTab
; (settings.ini, default "Citrix|apps.gcgaming.com") in it, and a page still
; loading is named after its address, which has apps.gcgaming.com in it.
EdgeToFront(wait) {
    want := Cfg["CitrixTab"] "|apps.gcgaming.com"
    stopAt := A_TickCount + (wait ? 15000 : 0)
    Loop {
        for id in EdgeWindows() {
            if TabHas(SafeTitle(id), want) {
                try WinActivate "ahk_id " id
                Activity("Citrix page: Edge window brought to the front (" SafeTitle(id) ")")
                return
            }
        }
        if A_TickCount >= stopAt {
            if wait
                Activity("Citrix page: no Edge window with the page appeared")
            if wait && (ids := EdgeWindows()).Length
                try WinActivate "ahk_id " ids[1]
            return
        }
        Sleep 500
    }
}

; A window's title, or "" if the window closed while Edge was opening
; or closing tabs
SafeTitle(id) {
    try return WinGetTitle("ahk_id " id)
    return ""
}

; Every Edge window that has a title (Edge also keeps hidden windows with
; no title in the background), front-most first
EdgeWindows() {
    list := []
    for id in WinGetList("ahk_class Chrome_WidgetWin_1 ahk_exe " Cfg["BrowserExe"])
        if SafeTitle(id) != ""
            list.Push(id)
    return list
}

; True when the title has any of the "|"-separated words in it
TabHas(title, words) {
    for w in StrSplit(words, "|")
        if w != "" && InStr(title, w)
            return true
    return false
}


; =====================================================================
;  END OF SHIFT  -  Ctrl+Alt+Shift+L
;  Asks first, then closes every work app listed in settings.ini
;  ([EndOfShift] Close=...). Apps get a normal close, so anything
;  that needs saving can still ask you.
; =====================================================================
; (set up by RegisterHotkeys, see HotkeyDefs)

EndOfShift() {
    apps := Cfg["CloseApps"]
    answer := MsgBox("Log out of SDS and close all work apps?`n`nThis closes: " apps
        . "`n`nDid you enter your End of Shift log first? (Ctrl+Alt+J has your shift summary.)", "End of Shift", "YesNo Icon? Default2")
    if answer != "Yes"
        return
    ; SDS has to be logged out properly before it's closed, or the account
    ; gets locked out
    if !LogOutSDS() {
        if MsgBox("Watchlog couldn't log you out of SDS by itself.`n`n"
            . "Log out of SDS now (the lock button next to the red X, then Yes), then press OK to close everything.`n`n"
            . "Cancel stops here and closes nothing.", "End of Shift", "OKCancel Icon! Default1") != "OK"
            return
    }
    JournalEnd()
    for exe in StrSplit(apps, ",") {
        exe := Trim(exe)
        if exe = ""
            continue
        for hwnd in WinGetList(CloseTarget(exe)) {
            try WinClose("ahk_id " hwnd)
        }
    }
    CoordMode "ToolTip", "Screen"
    ToolTip "Closing work apps...", A_ScreenWidth // 2 - 70, A_ScreenHeight // 2
    Sleep 5000
    ToolTip()

    ; Anything still showing a window gets offered a force close
    left := [], names := ""
    for exe in StrSplit(apps, ",") {
        exe := Trim(exe)
        if exe != "" && WinExist(CloseTarget(exe)) {
            left.Push(exe)
            names .= "   " SubStr(WinGetTitle(CloseTarget(exe)), 1, 50) "  (" exe ")`n"
        }
    }
    if left.Length {
        answer := MsgBox("These didn't close (check for an `"Are you sure?`" popup):`n`n" names
            . "`nForce them closed? Anything unsaved in them will be lost.", "End of Shift", "YesNo Icon! Default2")
        if answer = "Yes" {
            for exe in left {
                if exe = "explorer.exe" {          ; never kill Explorer - it runs the taskbar
                    for hwnd in WinGetList(CloseTarget(exe))
                        try WinClose("ahk_id " hwnd)
                    continue
                }
                Loop 10 {
                    if !ProcessExist(exe)
                        break
                    ProcessClose exe
                    Sleep 100
                }
            }
        }
    }
    Tip("Done. Have a good one!", 2500, true)
}


; Ctrl+Alt+K: log out of SDS properly (same as end of shift does), leaving
; SDS open at its login screen
; (set up by RegisterHotkeys, see HotkeyDefs)

SDSLogout() {
    if !SDSWindow() {
        Tip("SDS isn't logged in on this PC.")
        return
    }
    if LogOutSDS()
        Tip("Logged out of SDS.", 2500, true)
    else
        MsgBox "Watchlog couldn't log you out of SDS by itself.`n`nLog out by hand: the lock button next to the red X, then Yes.", "Log out of SDS", "Icon!"
}

; Logs out of SDS the way you would by hand: the lock button on its
; toolbar (4th of 5, next to the red X), then Yes on "User ... will be
; logged out of SDS application". True when SDS is logged out or wasn't
; logged in; false when it couldn't do it or couldn't tell, so nothing
; gets closed until you've logged out yourself.
LogOutSDS() {
    sds := SDSWindow()
    if !sds
        return true
    lock := SDSLockButton(sds)
    if !lock
        return false
    if WinGetMinMax("ahk_id " sds) = -1
        WinRestore "ahk_id " sds
    WinActivate "ahk_id " sds
    WinWaitActive "ahk_id " sds, , 2
    ; Click the lock without moving the mouse; if the "logged out" question
    ; doesn't come up, try once more with a real click
    try ControlClick lock.ctrl, "ahk_id " sds, , , , "NA x" lock.x " y" lock.y
    dlg := SDSLogoutQuestion(2000)
    if !dlg {
        try {
            ControlGetPos &cx, &cy, , , lock.ctrl
            WinActivate "ahk_id " sds
            CoordMode "Mouse", "Client"
            Click cx + lock.x, cy + lock.y
        }
        dlg := SDSLogoutQuestion(3000)
    }
    if !dlg {
        Activity("End of shift: SDS logout question didn't appear")
        return false
    }
    ; Yes is the first button
    yes := ""
    try yes := ControlGetText("Button1", "ahk_id " dlg)
    if !InStr(yes, "Yes")
        return false
    ControlClick "Button1", "ahk_id " dlg, , , , "NA"
    ; Logged out once the question has gone and SDS no longer says Welcome
    Loop 100 {
        Sleep 100
        if !WinExist("ahk_id " dlg) && !SDSWindow() {
            Activity("End of shift: logged out of SDS")
            return true
        }
    }
    Activity("End of shift: SDS still looked logged in after Yes")
    return false
}

; The logged-in SDS window ("SDS | Welcome, Jakob @ Belleville"), or 0
SDSWindow() {
    for id in WinGetList("ahk_exe javaw.exe") {
        try {
            if RegExMatch(WinGetTitle(id), "i)^SDS\b.*Welcome")
                return id
        }
    }
    return 0
}

; Where the lock button is on SDS's toolbar: the 4th of its 5 buttons.
; Anything else (a different toolbar) gives 0, so it never clicks a guess.
SDSLockButton(sds) {
    found := ""
    for ctrl in WinGetControlsHwnd("ahk_id " sds) {
        if WinGetClass("ahk_id " ctrl) != "ToolbarWindow32"
            continue
        n := SendMessage(0x418, 0, 0, ctrl)          ; TB_BUTTONCOUNT
        found .= n " "
        if n != 5
            continue
        size := SendMessage(0x43A, 0, 0, ctrl)       ; TB_GETBUTTONSIZE
        w := size & 0xFFFF, h := (size >> 16) & 0xFFFF
        return {ctrl: ctrl, x: w * 3 + w // 2, y: h // 2}
    }
    Activity("End of shift: SDS lock button not found (toolbar buttons: " (found = "" ? "no toolbar" : Trim(found)) ")")
    return 0
}

; Waits up to ms for SDS's "will be logged out" question; its window, or 0
SDSLogoutQuestion(ms) {
    stopAt := A_TickCount + ms
    Loop {
        for id in WinGetList("ahk_class #32770 ahk_exe javaw.exe") {
            try {
                if InStr(WinGetText(id), "logged out")
                    return id
            }
        }
        if A_TickCount >= stopAt
            return 0
        Sleep 100
    }
}

; Which windows to close for a program name. explorer.exe also runs the
; taskbar and desktop, so for it only File Explorer windows are touched.
CloseTarget(exe) {
    if exe = "explorer.exe"
        return "ahk_class CabinetWClass ahk_exe explorer.exe"
    return "ahk_exe " exe
}


; =====================================================================
;  EDIT TEMPLATES  -  Ctrl+Alt+E   (save it and the script reloads)
;  (v3.10.0: Ctrl+Alt+E opens the template editor instead, see TEMPLATE
;  EDITOR. These Notepad ones are under tray menu > Advanced.)
; =====================================================================
; Tray menu > Advanced > Edit my templates in Notepad (makes the file the first time)
EditMine() {
    if MakeMineFile()
        EditFile(MyTemplatesFile)
}

EditFile(path) {
    if !FileExist(path) {
        MsgBox "Can't find:`n" path, "Watchlog", "Icon!"
        return
    }
    Run 'notepad.exe "' path '"'
    ; Windows 11 Notepad can open it as a tab in a window that's behind
    ; everything else, so find that window and bring it to the front
    SplitPath path, &fname
    SetTitleMatchMode 2
    if WinWait(fname " ahk_exe Notepad.exe", , 3)
        WinActivate
}


; =====================================================================
;  TEMPLATE FINDER  -  Ctrl+Alt+Space   (also tray menu > Find a template)
;  Type part of a name, a trigger, the first letters of a name ("cd" =
;  Card Destruction) or any word from the wording, and the matching
;  templates and full-entry daily logs show up with a preview. Enter runs
;  the one picked in the window you were typing in. Up/Down choose, Esc
;  closes.
;  v3.36.0 (quick picker): with the box empty, your pinned ones come first
;  (Ctrl+P pins or unpins the picked row, a star marks them), then the
;  last 10 you ran from anywhere (code word, finder, call pad, Ctrl+Alt+F),
;  then the full-entry daily logs, then the code word templates. The ones you use most get a small boost when you
;  type. Full-entry daily logs (the Ctrl+Alt+F list) are in the same list.
;  A Compact tick hides the preview.
;  Pins: "picker pins.txt" beside templates.txt (OneDrive shares it with
;  your other bays). Recent and how often: picker.ini in
;  %LOCALAPPDATA%\Watchlog, this PC only. Both hold names only: never the
;  filled-in text, never passwords. Logins are never listed, and Watchlog
;  never types into the search box.
; =====================================================================
; (set up by RegisterHotkeys, see HotkeyDefs)

PickerActive() => IsObject(Picker) && WinActive("ahk_id " Picker.hwnd)

; query / target: used when the Compact tick reopens the finder
ShowPicker(query := "", target := 0) {
    global Picker
    if IsObject(Picker) {
        ; Pressed again: close it (or bring it back if it's behind)
        if WinActive("ahk_id " Picker.hwnd)
            ClosePicker(true)
        else
            WinActivate "ahk_id " Picker.hwnd
        return
    }
    ; A form is already open: finish that one first
    if IsObject(CurForm) {
        try WinActivate "ahk_id " CurForm.hwnd
        return
    }
    if !TemplateList.Length && !Entries.Length {
        MsgBox "No templates are loaded. Check templates.txt (Ctrl+Alt+E).", "Find a template", "Icon!"
        return
    }
    if !target
        target := WinExist("A")
    found := {rows: []}         ; what's listed, in order: {kind, i or e, tag}
    uses := PickUsesAll()       ; read once: how often each one was run on this PC
    compact := PickerCompact()

    g := WGui("+AlwaysOnTop", "Find a template  -  v" VERSION)
    g.SetFont("s10", "Segoe UI")
    if !compact
        g.AddText("w560", "Type part of a name, its first letters, a shortcut, or any word from the log:")
    box := g.AddEdit("w560")
    lv := g.AddListView("w560 r" (compact ? 10 : 12) " -Multi NoSortHdr", ["Shortcut", "Template", "Type"])
    lv.ModifyCol(1, 110), lv.ModifyCol(2, 300), lv.ModifyCol(3, 126)
    prev := "", tipTxt := ""
    if !compact {
        g.AddText("w560", "What it writes:")
        prev := g.AddEdit("w560 r5 ReadOnly -TabStop")
        tipTxt := g.AddText("w560 r2", "")
        g.AddButton("w120 Default", "Insert").OnEvent("Click", Go)
        g.AddButton("x+6 w120", "Close").OnEvent("Click", (*) => ClosePicker(true))
        g.AddText("x+14 yp+5", "Enter = insert   Numpad 1-9 = that row   Ctrl+P = pin   Esc = close")
    } else {
        g.AddButton("w0 h0 Default Hidden", "Insert").OnEvent("Click", Go)
        g.AddText("xm", "Enter = insert   Numpad 1-9 = that row   Ctrl+P = pin   Esc = close")
    }
    cb := g.AddCheckbox((compact ? "x+20" : "xm y+8") " -TabStop", "Compact (no preview)")
    cb.Value := compact
    cb.OnEvent("Click", ToggleCompact)
    box.OnEvent("Change", Filter)
    lv.OnEvent("ItemSelect", Preview)
    lv.OnEvent("DoubleClick", (ctl, row) => row ? Go() : 0)
    g.OnEvent("Escape", (*) => ClosePicker(true))
    g.OnEvent("Close", (*) => ClosePicker(true))
    Picker := {hwnd: g.Hwnd, gui: g, box: box, lv: lv, target: target, go: Go, preview: Preview, pin: Pin}
    box.Value := query
    Filter()
    g.Show()
    WinActivate "ahk_id " g.Hwnd
    box.Focus()
    if query != ""
        Send "{End}"

    ; Lists what matches what's typed, best match first. Nothing typed:
    ; pinned, then recent, then the rest.
    Filter(*) {
        found.rows := PickerFind(box.Value, uses)
        star := Chr(0x2605) " "
        lv.Opt("-Redraw")
        lv.Delete()
        empty := Trim(box.Value) = ""
        for n, it in found.rows {
            ; the box empty: the first nine rows show their numpad number (v3.38.0)
            num := empty && n <= 9 ? n "  " : ""
            if it.kind = "e" {
                lv.Add(, "", num (it.pinned ? star : "") it.e.name, (it.tag = "recent" ? "Recent: " : "") "Full daily log")
                continue
            }
            t := TemplateList[it.i]
            kind := (t.repeat ? "Form, several" : t.form ? "Form" : "Instant") (t.src = "mine" ? " (mine)" : "")
            lv.Add(, TrigKey(t.trig), num (it.pinned ? star : "") (t.name != "" ? t.name : t.trig), (it.tag = "recent" ? "Recent: " : "") kind)
        }
        lv.Opt("+Redraw")
        if found.rows.Length
            lv.Modify(1, "Select Focus Vis")
        Preview()
    }

    ; The wording of the picked one, with its blanks in [brackets]
    Preview(*) {
        if compact
            return
        row := lv.GetNext()
        if !row {
            prev.Value := 'Nothing matches "' Trim(box.Value) '". Try one word, like jackpot or medical.'
            tipTxt.Text := ""
            return
        }
        it := found.rows[row]
        if it.kind = "e" {
            e := it.e
            prev.Value := "Location: " e.loc "`r`nTopic: " e.topic "`r`nReference: " e.ref
                . "`r`nSynopsis: " RegExReplace(e.syn, "\{([^{}]+?)\??\}", "[$1]") (e.end ? "`r`nEnd Time: now" : "")
            tipTxt.Text := "A full-entry daily log: it opens a new daily log in iTrak and fills it in (the same as " HK("entrypick") ")."
                . (it.pinned ? "  Pinned (Ctrl+P to unpin)." : "")
            return
        }
        t := TemplateList[it.i]
        prev.Value := RegExReplace(t.text, "\{([^{}:]+)(:[^{}]*)?\}", "[$1]")
        tipTxt.Text := "Next time you can type  " TrigKey(t.trig) "  anywhere instead of opening this. "
            . (t.repeat ? "It opens a form, and Ctrl+Enter adds another." : t.form ? "It opens a form to fill in." : "It goes in straight away.")
            . (t.src = "mine" ? " (One of yours, from my-templates.txt.)" : "")
            . (it.pinned ? "  Pinned (Ctrl+P to unpin)." : "")
    }

    Go(*) {
        row := lv.GetNext()
        if !row {
            box.Focus()
            return
        }
        it := found.rows[row]
        ClosePicker(true)
        if it.kind = "e" {
            RunEntry(it.e)
            return
        }
        t := TemplateList[it.i]
        RunTemplate(t.text, t.name != "" ? t.name : t.trig, t.repeat, t.trig, t.fill)
    }

    ; Ctrl+P: pins the picked row, or unpins it. The list keeps its place.
    Pin(*) {
        row := lv.GetNext()
        if !row
            return
        it := found.rows[row]
        key := PickKey(it)
        pins := PinList()
        if n := IndexOf(pins, key)
            pins.RemoveAt(n)
        else
            pins.Push(key)
        if !SavePins(pins) {
            Tip("Couldn't save the pins (picker pins.txt beside templates.txt).", 3000, true)
            return
        }
        name := it.kind = "e" ? it.e.name : (TemplateList[it.i].name != "" ? TemplateList[it.i].name : TemplateList[it.i].trig)
        Activity("Finder: " (n ? "unpinned " : "pinned ") name)
        Filter()
        ; put the highlight back on the same one
        for j, other in found.rows
            if PickKey(other) = key {
                lv.Modify(0, "-Select")
                lv.Modify(j, "Select Focus Vis")
                Preview()
                break
            }
        Tip(n ? "Unpinned: " name : "Pinned: " name "  (shows at the top when the box is empty)", 1800)
    }

    ; The Compact tick: remembered on this PC, the finder reopens in that look
    ToggleCompact(*) {
        TryIniWrite(cb.Value ? 1 : 0, LastUsedFile, "Picker", "Compact")
        q := box.Value
        ClosePicker(false)
        ShowPicker(q, target)
    }
}

; Closes the finder. back = true puts you back in the window you were
; typing in (Citrix needs a moment longer to take the keyboard back).
ClosePicker(back := false) {
    global Picker
    if !IsObject(Picker)
        return
    p := Picker
    Picker := ""
    p.gui.Destroy()
    if back && p.target {
        ReturnTo(p.target)
    }
}

PickerCompact() {
    try return IniRead(LastUsedFile, "Picker", "Compact", "0") = "1"
    return false
}

; ---- Pins, recent and how often (v3.36.0) -----------------------------
; The name a pick is remembered by: "t:" + its shortcut (;card), or
; "e:" + the full-entry log's name. Lower case, no | or = in it.
PickKey(it) {
    k := it.kind = "e" ? "e:" it.e.name : "t:" TemplateList[it.i].trig
    return StrLower(Trim(StrReplace(StrReplace(k, "|", " "), "=", "-")))
}

; Pinned ones, in the order they were pinned (picker pins.txt, beside
; templates.txt, so OneDrive takes them to your other bays)
PinList() {
    pins := []
    try {
        if FileExist(PinsFile)
            Loop Parse FileRead(PinsFile, "UTF-8"), "`n", "`r" {
                k := StrLower(Trim(A_LoopField))
                if k != "" && SubStr(k, 1, 1) != "#" && !IndexOf(pins, k)
                    pins.Push(k)
            }
    }
    return pins
}

SavePins(pins) {
    out := "# Watchlog: pinned templates for the finder (Ctrl+Alt+Space).`r`n"
        . "# Ctrl+P in the finder pins or unpins. t: = a code word, e: = a full-entry daily log.`r`n"
    for k in pins
        out .= k "`r`n"
    try {
        f := FileOpen(PinsFile, "w", "UTF-8")
        f.Write(out)
        f.Close()
        return true
    }
    return false
}

; The last 10 run, newest first (picker.ini, this PC only)
RecentPicks() {
    keys := []
    try {
        for k in StrSplit(IniRead(PickerFile, "Recent", "List", ""), "|")
            if Trim(k) != "" && !IndexOf(keys, Trim(k))
                keys.Push(Trim(k))
    }
    return keys
}

; How often each was run on this PC: key -> times
PickUsesAll() {
    uses := Map()
    uses.CaseSense := false
    try {
        Loop Parse IniRead(PickerFile, "Uses"), "`n", "`r" {
            eq := InStr(A_LoopField, "=", , -1)
            if eq && IsInteger(SubStr(A_LoopField, eq + 1))
                uses[SubStr(A_LoopField, 1, eq - 1)] := Integer(SubStr(A_LoopField, eq + 1))
        }
    }
    return uses
}

; Remembers a template or full-entry log that just ran, from anywhere
; (code word, finder, call pad, Ctrl+Alt+F). The name only.
NotePick(it) {
    if IsObject(TutorialWin)
        return
    try {
        key := PickKey(it)
        if key = "t:" || key = "e:"
            return
        if !DirExist(DataDir)
            DirCreate DataDir
        list := key
        for k in RecentPicks()
            if k != key && A_Index <= 10 && StrSplit(list, "|").Length < 10
                list .= "|" k
        IniWrite list, PickerFile, "Recent", "List"
        n := 0
        try n := Integer(IniRead(PickerFile, "Uses", key, "0"))
        IniWrite n + 1, PickerFile, "Uses", key
    }
}

; The template (by shortcut) or full-entry log (by name) for a key, or ""
PickFromKey(key) {
    if SubStr(key, 1, 2) = "t:" {
        for i, t in TemplateList
            if StrLower(t.trig) = SubStr(key, 3)
                return {kind: "t", i: i}
    } else if SubStr(key, 1, 2) = "e:" {
        for e in Entries
            if StrLower(e.name) = SubStr(key, 3)
                return {kind: "e", e: e}
    }
    return ""
}

; Every word typed has to be in the shortcut, the name, its first letters
; or the wording. Shortcut matches come first, then first letters, then
; name matches, then wording matches; the ones run most get a small boost.
; Nothing typed: pinned, then recent, then the full-entry logs, then the
; templates in templates.txt order. Equal scores: full-entry logs first.
PickerFind(query, uses := "") {
    if !IsObject(uses)
        uses := Map()
    pins := PinList()
    words := []
    for w in StrSplit(RegExReplace(StrLower(query), "[^a-z0-9#]+", " "), " ")
        if w != ""
            words.Push(w)
    ; full-entry daily logs first, then the code word templates (Jakob, Nov 11)
    all := []
    for e in Entries
        all.Push({kind: "e", e: e})
    for i, t in TemplateList
        all.Push({kind: "t", i: i})
    rows := []
    if !words.Length {
        shown := Map()
        for k in pins
            if IsObject(it := PickFromKey(k)) && !shown.Has(k)
                it.pinned := true, it.tag := "pin", rows.Push(it), shown[k] := 1
        for k in RecentPicks()
            if IsObject(it := PickFromKey(k)) && !shown.Has(k)
                it.pinned := false, it.tag := "recent", rows.Push(it), shown[k] := 1
        for it in all
            if !shown.Has(PickKey(it))
                it.pinned := false, it.tag := "", rows.Push(it)
        return rows
    }
    sorted := []
    for it in all {
        if it.kind = "e" {
            e := it.e
            trig := ""
            name := " " RegExReplace(StrLower(e.name), "[^a-z0-9#]+", " ")
            body := " " RegExReplace(StrLower(e.loc " " e.topic " " e.ref " " e.syn), "[^a-z0-9#]+", " ")
        } else {
            t := TemplateList[it.i]
            trig := RegExReplace(StrLower(t.trig), "[^a-z0-9#]+")
            name := " " RegExReplace(StrLower(t.name != "" ? t.name : t.trig), "[^a-z0-9#]+", " ")
            body := " " RegExReplace(StrLower(t.text), "[^a-z0-9#]+", " ")
        }
        inits := ""
        for nw in StrSplit(Trim(name), " ")
            if nw != ""
                inits .= SubStr(nw, 1, 1)
        score := 0
        for w in words {
            s := WordScore(w, trig, name, body, inits)
            if !s {
                score := -1
                break
            }
            score += s
        }
        if score < 0
            continue
        key := PickKey(it)
        it.pinned := IndexOf(pins, key) > 0
        it.tag := ""
        ; a small boost for the ones used most (at most 6), and for pins
        score += Min(uses.Has(key) ? uses[key] : 0, 30) // 5 + (it.pinned ? 3 : 0)
        ; Higher scores go first; equal scores keep the list order (full logs first)
        pos := sorted.Length + 1
        while pos > 1 && sorted[pos - 1].score < score
            pos--
        sorted.InsertAt(pos, {it: it, score: score})
    }
    for m in sorted
        rows.Push(m.it)
    return rows
}

; inits = the first letter of each word of the name ("cd" = Card Destruction)
WordScore(w, trig, name, body, inits := "") {
    if trig = w
        return 100
    if StrLen(w) >= 2 && StrLen(inits) >= 2 && inits = w
        return 70
    if InStr(trig, w) = 1
        return 60
    if StrLen(w) >= 2 && StrLen(inits) >= 2 && InStr(inits, w) = 1
        return 45
    if InStr(name, " " w)
        return 40
    if InStr(trig, w) || InStr(name, w)
        return 20
    if InStr(body, " " w)
        return 10
    if InStr(body, w)
        return 5
    return 0
}

; Moves the highlight in the finder's list (works while typing in the box)
PickerMove(n) {
    lv := Picker.lv
    count := lv.GetCount()
    if !count
        return
    row := Max(1, Min(count, lv.GetNext() + n))
    lv.Modify(0, "-Select")
    lv.Modify(row, "Select Focus Vis")
    Picker.preview()
}

#HotIf PickerActive()
Up:: PickerMove(-1)
Down:: PickerMove(1)
PgUp:: PickerMove(-10)
PgDn:: PickerMove(10)
Enter:: Picker.go()
NumpadEnter:: Picker.go()
^p:: Picker.pin()
#HotIf

; One hand on the numpad (v3.38.0): while the finder's box is empty, Numpad 1
; to 9 run the first nine rows (your pins come first, then recent). With
; something typed, the numpad types digits as usual.
#HotIf PickerActive() && PickerBoxEmpty()
Numpad1:: PickerRun(1)
Numpad2:: PickerRun(2)
Numpad3:: PickerRun(3)
Numpad4:: PickerRun(4)
Numpad5:: PickerRun(5)
Numpad6:: PickerRun(6)
Numpad7:: PickerRun(7)
Numpad8:: PickerRun(8)
Numpad9:: PickerRun(9)
#HotIf

PickerBoxEmpty() => IsObject(Picker) && Trim(Picker.box.Value) = ""

PickerRun(n) {
    lv := Picker.lv
    if n > lv.GetCount()
        return
    lv.Modify(0, "-Select")
    lv.Modify(n, "Select Focus Vis")
    Picker.go()
}


; =====================================================================
;  SETTINGS  -  tray menu > Settings  (it's also the first-run setup)
;  Tabs: logins, where the templates come from, start and end of shift,
;  Alert Grid, updates, the shift journal, the Caps Lock guard and
;  starting with Windows, without editing settings.ini. Nothing changes until
;  Save. Passwords typed here go straight into Windows Credential Manager
;  on this PC, and removing a login deletes its saved password too.
; =====================================================================
SetSettingsWin(v) {
    global SettingsWin := v
}

; startTab: 1 Logins, 2 Templates, 3 Start / end of shift, 4 Alert Grid,
; 5 Updates, 6 General   (v3.10.0: tabs, and the settings that used to be
; only in settings.ini are here as boxes and ticks)
ShowSettings(welcome := false, startTab := 1) {
    if IsObject(SettingsWin) {
        try WinActivate "ahk_id " SettingsWin.Hwnd
        return
    }
    if IsObject(CurForm) {
        MsgBox "Finish or close the form that's open first.", "Watchlog"
        return
    }
    ClosePicker()
    ; Working copies: nothing changes until Save
    st := {logins: CopyLogins(), shared: Cfg["SharedTemplates"], upd: Cfg["UpdateFolder"]}
    keepDays := [7, 14, 30, 60, 90, 365, 0]
    keepNames := ["7 days", "14 days", "30 days", "60 days", "90 days", "1 year", "Never"]
    if !IndexOf(keepDays, Cfg["KeepDays"])
        keepDays.InsertAt(1, Cfg["KeepDays"]), keepNames.InsertAt(1, Cfg["KeepDays"] " days")
    modes := ["full", "counts", "off"]
    clickGap := CfgRead("AlertGrid", "Pause", "40")
    W := 640

    g := WGui("+AlwaysOnTop", (welcome ? "Welcome to Watchlog" : "Watchlog settings") "  -  v" VERSION)
    SetSettingsWin(g)
    g.BackColor := "FFFFFF"     ; the same white as the tab pages
    g.SetFont("s10", "Segoe UI")
    if welcome {
        g.SetFont("s12 bold")
        g.AddText("w" W, "Welcome! Two quick things and you're set.")
        g.SetFont("s10 norm")
        g.AddText("w" W, "1.   Add the logins you'd like typed for you (or skip this).`n"
            . "2.   If your team keeps its templates on SharePoint, pick that file on the Templates tab.`n"
            . "Then press Save. You can change any of this later: click the teal icon near the clock > Settings.")
    }
    tabs := g.AddTab2("xm w" (W + 36) " h400 Choose" startTab, ["Logins", "Templates", "Start / end of shift", "Alert Grid", "Updates", "General"])

    ; ---- Logins
    tabs.UseTab(1)
    g.AddText("Section w" W, "Type a login's shortcut and it types the username, Tab, the password and Enter. Passwords are kept in Windows Credential Manager on this PC only, never in a file.")
    lv := g.AddListView("xs w" W " r7 -Multi NoSortHdr", ["Shortcut", "Username", "Only in", "Reminder", "Password on this PC"])
    lv.ModifyCol(1, 95), lv.ModifyCol(2, 165), lv.ModifyCol(3, 120), lv.ModifyCol(4, 80), lv.ModifyCol(5, 176)
    g.AddButton("xs w120", "Add...").OnEvent("Click", (*) => LoginBox(0))
    g.AddButton("x+6 w120", "Edit...").OnEvent("Click", (*) => LoginBox(Picked()))
    g.AddButton("x+6 w160", "Change password...").OnEvent("Click", (*) => LoginBox(Picked(), true))
    g.AddButton("x+6 w120", "Remove").OnEvent("Click", RemoveLogin)
    lv.OnEvent("DoubleClick", (ctl, row) => row ? LoginBox(row) : 0)
    sdsCB := g.AddCheckbox("xs y+16" (Cfg["SdsResign"] ? " Checked" : ""), "Sign back into SDS by itself this many minutes after I sign in (replaces its reminder):")
    sdsE := g.AddEdit("xs+18 y+4 w60 Number", Cfg["SdsResign"] ? Cfg["SdsResign"] : 62)
    g.AddText("x+6 yp+3", "minutes (SDS logs out after an hour, so 62)")
    beepCB := g.AddCheckbox("xs y+12" (Cfg["ReminderBeep"] ? " Checked" : ""), "Beep when a log-in-again reminder pops up")

    ; ---- Templates
    tabs.UseTab(2)
    g.AddText("Section w" W, "The team's shared templates file (in SharePoint, synced by OneDrive). Leave it blank to use templates.txt in the Watchlog folder.")
    pathBox := g.AddEdit("xs w420 r1 ReadOnly", st.shared)
    g.AddButton("x+6 w100", "Browse...").OnEvent("Click", Browse)
    g.AddButton("x+6 w100", "Clear").OnEvent("Click", ClearShared)
    info := g.AddText("xs w" W " r2", "")
    g.AddText("xs y+18 w" W, "To change the wording of a template, add one, or change a list like @tables, use the template editor. Your own extra templates (my-templates.txt, just for you) are in there too.")
    g.AddButton("xs w240", "Open the template editor").OnEvent("Click", (*) => (Close(), ShowEditor()))

    ; ---- Start / end of shift
    tabs.UseTab(3)
    g.AddText("Section w" W, "Start of shift (Ctrl+Alt+L) opens your work programs (Alert Grid, SDS, CMP), waits for them, then opens iTrak facial rec and the Citrix page in Edge (Citrix last, so you can start iTrak).")
    signCB := g.AddCheckbox("xs y+10" (Cfg["SignInAfterStart"] ? " Checked" : ""), "Then sign in to the Bally programs it opened with my saved logins (asks first)")
    layCB := g.AddCheckbox("xs" (Cfg["LayoutAfterStart"] ? " Checked" : ""), "Then put my windows back where I saved them (Ctrl+Alt+Shift+S saves)")
    g.AddText("xs y+12", "Wait for the programs for up to")
    waitE := g.AddEdit("x+6 yp-3 w60 Number", Cfg["LaunchWait"])
    g.AddText("x+6 yp+3", "seconds (20 or more)")
    g.AddText("xs y+12 w" W, "The page Ctrl+Alt+L opens in Edge (Citrix Receiver):")
    urlE := g.AddEdit("xs w526 r1", Cfg["CitrixUrl"])
    g.AddText("xs y+10 w" W, "The iTrak facial rec page Ctrl+Alt+L opens first (blank = don't open it):")
    faceE := g.AddEdit("xs w526 r1", Cfg["FaceUrl"])
    g.AddText("xs y+14 w" W, "End of shift (Ctrl+Alt+Shift+L) logs out of SDS, then closes these programs (separate them with commas):")
    closeE := g.AddEdit("xs w" W " r3", Cfg["CloseApps"])

    ; ---- Alert Grid
    tabs.UseTab(4)
    taught := AlertTaught()
    g.AddText("Section w" W, "Ctrl+Alt+A acknowledges every alert in Alert Grid in one go (it never types your password), wherever Alert Grid is and whatever its size. A PC has to be shown where to click once, or it can use a setup shared from another PC.")
    g.SetFont("s10 c" (taught != "" ? "2E7D32" : "B86E00"))
    g.AddText("xs y+12 w" W, taught = "here" ? "●  The clicks are taught on this PC."
        : taught = "team" ? "●  Using the team's shared setup (taught on another PC)." : "●  The clicks aren't taught on this PC yet.")
    g.SetFont("s10 c000000")
    g.AddButton("xs y+8 w240", taught = "here" ? "Teach the clicks again..." : "Teach the clicks now...").OnEvent("Click", TeachNow)
    g.AddButton("x+8 w240", "Share my setup with the team...").OnEvent("Click", (*) => ShareAlertSetup())
    capsClearCB := g.AddCheckbox("xs y+16" (Cfg["CapsClearsAlerts"] ? " Checked" : ""), "Plain Caps Lock clears the alerts too (needs the Caps Lock guard on, General tab)")
    g.AddText("xs y+14", "Wait between clicks:")
    pauseE := g.AddEdit("x+6 yp-3 w60 Number", clickGap)
    g.AddText("x+6 yp+3", "milliseconds (40 is normal; raise it if a clear misses a step)")
    g.AddText("xs y+14", "'Acknowledge as received' is menu line:")
    lineE := g.AddEdit("x+6 yp-3 w40 Number", AlertMenuLine())
    g.AddText("x+6 yp+3", "(1 = top; for the arrow keys when the menu opens upward)")
    g.SetFont("s10 bold")
    g.AddText("xs y+22", "iTrak: new daily log (Ctrl+Alt+D)")
    g.SetFont("s10 norm")
    itTaught := ITrakTaught()
    g.SetFont("s10 c" (itTaught != "" ? "2E7D32" : "B86E00"))
    g.AddText("xs y+6 w" W, itTaught = "here" ? "●  The click is taught on this PC." : itTaught = "team" ? "●  Using the team's shared setup." : "●  The click isn't taught on this PC yet.")
    g.SetFont("s10 c000000")
    g.AddButton("xs y+6 w240", itTaught = "here" ? "Teach the iTrak click again..." : "Teach the iTrak click...").OnEvent("Click", TeachITrakNow)
    g.AddButton("x+8 w240", "Share it with the team...").OnEvent("Click", (*) => ShareITrakSetup())

    ; ---- Updates
    tabs.UseTab(5)
    g.AddText("Section w" W, "When a newer Watchlog is put in the team folder (the folder the team templates file is in), every PC offers to update. You can pick a folder of your own instead, for trying a new version before the team gets it.")
    g.AddText("xs y+12 w" W, "My own update folder (blank = the team folder):")
    updE := g.AddEdit("xs w420 r1 ReadOnly", st.upd)
    g.AddButton("x+6 w100", "Browse...").OnEvent("Click", BrowseUpd)
    g.AddButton("x+6 w100", "Clear").OnEvent("Click", (*) => (st.upd := "", updE.Value := "", ShowUpd()))
    updInfo := g.AddText("xs y+10 w" W " r3 c505050", "")

    ; ---- General
    tabs.UseTab(6)
    g.SetFont("s10 bold")
    g.AddText("Section", "Shift journal")
    g.SetFont("s10 norm")
    modeDD := g.AddDropDownList("xs w330 Choose" Max(1, IndexOf(modes, Cfg["JournalSave"]))
        , ["Save each log's time, name and text", "Save only the time and template name", "Don't keep a shift journal"])
    g.AddText("x+14 yp+4", "Delete shift files after")
    keepDD := g.AddDropDownList("x+6 yp-4 w100 Choose" IndexOf(keepDays, Cfg["KeepDays"]), keepNames)
    g.SetFont("s10 bold")
    g.AddText("xs y+18", "This PC")
    g.SetFont("s10 norm")
    capsCB := g.AddCheckbox("xs y+6" (CapsGuard ? " Checked" : ""), "Caps Lock guard: plain Caps Lock can't turn it on by accident (Shift+Caps Lock does), red tag while it's on")
    startCB := g.AddCheckbox("xs y+6" (StartupShortcuts().Length ? " Checked" : ""), "Start Watchlog when I sign in to Windows")
    g.AddText("xs y+14", "Type this in front of code words and logins:")
    prefE := g.AddEdit("x+8 yp-3 w60 Limit3", Cfg["Prefix"])
    g.AddText("x+8 yp+3 w330", "(a `; by default, 1 to 3 symbols, no letters or digits)")
    g.AddText("xs y+4 w" W, "The templates and shared files keep the `; in them: this PC just types your prefix instead. Press Ctrl+Alt+H after saving to see your shortcuts.")
    tabs.UseTab()

    tabs.GetPos(&tx, &ty, &tw, &th)
    g.AddButton("x" tx " y" (ty + th + 12) " w120 Default", "Save").OnEvent("Click", Save)
    g.AddButton("x+6 w120", "Cancel").OnEvent("Click", Close)
    if welcome
        g.AddText("x+14 yp+4 w380", "Then: type a shortcut like `;jack in iTrak, or click the teal icon by the clock.")
    g.OnEvent("Escape", Close)
    g.OnEvent("Close", Close)
    Refresh()
    ShowInfo()
    ShowUpd()
    g.Show()
    WinActivate "ahk_id " g.Hwnd

    Refresh(sel := 0) {
        lv.Delete()
        for x in st.logins
            lv.Add(, TrigKey(x.trig), x.user, x.win != "" ? x.win : "(any program)", x.remind ? x.remind " min" : ""
                , x.pw != "" ? "new one, saved on Save" : CredExists(x.user) ? "saved" : "not yet (asks once)")
        if sel
            lv.Modify(sel, "Select Focus Vis")
    }

    ShowInfo() {
        if st.shared = "" {
            cnt := 0
            try cnt := CountTemplates(FileRead(TemplatesFile, "UTF-8"))
            info.Text := "Using templates.txt in the Watchlog folder (" cnt " templates)."
            return
        }
        try {
            body := FileRead(st.shared, "UTF-8")
            ver := RegExMatch(body, "im)^#\s*Wording version\s*:\s*(.*?)\s*$", &mv) ? mv[1] : ""
            info.Text := "Found it: " CountTemplates(body) " templates" (ver != "" ? ", wording version " ver : "")
                . ". A copy is kept on this PC in case SharePoint can't be reached."
        } catch {
            info.Text := "Can't open that file right now (is OneDrive running and synced?). The last good copy on this PC is used until it can be."
        }
    }

    ; Where updates would come from with what's picked now, and what's there
    ShowUpd() {
        dir := st.upd
        if dir = "" && st.shared != ""
            SplitPath st.shared, , &dir
        if dir = "" {
            updInfo.Text := "There's no team folder (no team templates file is picked), so updates are only offered from a folder of your own."
            return
        }
        f := dir (A_IsCompiled ? "\Watchlog.exe" : "\Watchlog.ahk")
        v := ProgramVersionOf(f)
        updInfo.Text := "Looking in: " dir "`n"
            . (v = "" ? "No Watchlog there right now." : "Watchlog v" v " is there" (VerCompare(v, VERSION) > 0 ? ", newer than this one (v" VERSION "): it's offered when Watchlog next starts." : ", the same as or older than this one (v" VERSION ")."))
    }

    ; The login picked in the list (-1 if none)
    Picked() {
        g.Opt("+OwnDialogs")
        row := lv.GetNext()
        if !row && st.logins.Length = 1
            row := 1
        if !row {
            MsgBox st.logins.Length ? "Pick a login in the list first." : "There are no logins yet. Press Add to make one.", "Watchlog"
            return -1
        }
        return row
    }

    ; Add (row 0) or edit a login. pwOnly starts on the password box.
    LoginBox(row, pwOnly := false) {
        if row < 0
            return
        if row = 0 && st.logins.Length >= 9 {
            g.Opt("+OwnDialogs")
            MsgBox "There's room for 9 logins.", "Watchlog"
            return
        }
        cur := row ? st.logins[row] : {trig: ";", user: "", win: "", remind: 0, pw: ""}
        d := WGui("+AlwaysOnTop +Owner" g.Hwnd, row ? "Login " cur.trig : "Add a login")
        d.SetFont("s10", "Segoe UI")
        d.AddText("w420", "Shortcut you'll type. Start it with `; so it never fires while you're typing normally:")
        tb := d.AddEdit("w420", cur.trig)
        d.AddText("w420", "Username:")
        ub := d.AddEdit("w420", cur.user)
        d.AddText("w420", row ? "New password (leave it blank to keep the one saved on this PC):" : "Password (or leave it blank and it asks the first time you use it):")
        pb := d.AddEdit("w420 Password")
        d.AddText("w420", "Only works in these windows (use | between several). Pick window fills it in for you:")
        wb := d.AddEdit("w420", cur.win)
        d.AddButton("xm w140", "Pick window...").OnEvent("Click", PickIt)
        d.AddText("w420", "Optional: remind me to log in again after this many minutes:")
        rb := d.AddEdit("w80 Number", cur.remind ? cur.remind : "")
        d.AddButton("xm y+14 w120 Default", "OK").OnEvent("Click", OK)
        d.AddButton("x+6 w120", "Cancel").OnEvent("Click", Done)
        d.OnEvent("Escape", Done)
        d.OnEvent("Close", Done)
        g.Opt("+Disabled")
        d.Show()
        if pwOnly {
            pb.Focus()
        } else {
            tb.Focus()
            SendMessage 0xB1, StrLen(cur.trig), StrLen(cur.trig), tb      ; cursor at the end
        }

        PickIt(*) {
            d.Opt("+OwnDialogs")
            got := PickWindow()
            if got = ""
                return
            have := Trim(wb.Value)
            wb.Value := have != "" ? have " | " got : got
        }

        Done(*) {
            g.Opt("-Disabled")
            d.Destroy()
            try WinActivate "ahk_id " g.Hwnd
        }

        OK(*) {
            d.Opt("+OwnDialogs")
            nt := Trim(tb.Value), nu := Trim(ub.Value), nw := Trim(wb.Value), nr := Trim(rb.Value)
            err := LoginProblem(nt, nu, nw, nr, st.logins, row)
            if err != "" {
                MsgBox err, "Watchlog", "Icon!"
                return
            }
            ; A typed password waits for Save (a new one typed earlier is kept
            ; if the username didn't change)
            npw := pb.Value != "" ? pb.Value : (row && cur.user = nu) ? cur.pw : ""
            rec := {trig: nt, user: nu, win: nw, remind: nr = "" ? 0 : Integer(nr), pw: npw}
            if row
                st.logins[row] := rec
            else
                st.logins.Push(rec)
            Done()
            Refresh(row ? row : st.logins.Length)
        }
    }

    RemoveLogin(*) {
        row := Picked()
        if row < 1
            return
        x := st.logins[row]
        if MsgBox("Remove the login " x.trig " (" x.user ")?`n`nWhen you press Save, its password is deleted from this PC too.", "Watchlog", "YesNo Icon? Default2") != "Yes"
            return
        st.logins.RemoveAt(row)
        Refresh()
    }

    Browse(*) {
        g.Opt("+OwnDialogs")
        startAt := st.shared != "" ? st.shared : EnvGet("USERPROFILE")
        chosen := FileSelect(3, startAt, "Pick the team's templates file (in the synced SharePoint folder)", "Text files (*.txt)")
        if chosen = ""
            return
        if chosen = TemplatesFile {
            ClearShared()
            return
        }
        try body := FileRead(chosen, "UTF-8")
        catch as e {
            MsgBox "Couldn't open that file:`n" e.Message, "Watchlog", "Icon!"
            return
        }
        if !CountTemplates(body) {
            MsgBox "That file doesn't have any templates in it. Pick the team's templates file.", "Watchlog", "Icon!"
            return
        }
        st.shared := chosen
        pathBox.Value := chosen
        ShowInfo()
        ShowUpd()
    }

    ClearShared(*) {
        st.shared := ""
        pathBox.Value := ""
        ShowInfo()
        ShowUpd()
    }

    BrowseUpd(*) {
        g.Opt("+OwnDialogs")
        dir := DirSelect("*" (st.upd != "" ? st.upd : A_MyDocuments), 3, "Pick the folder where you put new Watchlog builds")
        if dir = ""
            return
        st.upd := dir
        updE.Value := dir
        ShowUpd()
    }

    TeachNow(*) {
        Close()
        SetTimer TeachAlerts, -300
    }

    TeachITrakNow(*) {
        Close()
        SetTimer TeachITrak, -300
    }

    Save(*) {
        g.Opt("+OwnDialogs")
        wait := Trim(waitE.Value), gap := Trim(pauseE.Value)
        if !IsInteger(wait) || wait < 1 || wait > 600 {
            tabs.Choose(3)
            MsgBox "Type how many seconds to wait for the programs, like 20.", "Watchlog", "Icon!"
            return
        }
        if !IsInteger(gap) || gap > 2000 {
            tabs.Choose(4)
            MsgBox "Type the wait between Alert Grid clicks in milliseconds, like 40 (2000 at most).", "Watchlog", "Icon!"
            return
        }
        menuLine := Trim(lineE.Value)
        if menuLine != "" && (!IsInteger(menuLine) || menuLine < 1 || menuLine > 20) {
            tabs.Choose(4)
            MsgBox "Type which line of Alert Grid's right-click menu 'Acknowledge as received' is, like 2 (1 = top), or leave it blank.", "Watchlog", "Icon!"
            return
        }
        newPfx := Trim(prefE.Value)
        if newPfx = ""
            newPfx := ";"
        if StrLen(newPfx) > 3 || RegExMatch(newPfx, "[\s:a-zA-Z0-9]") || InStr(newPfx, "``") {
            tabs.Choose(6)
            MsgBox "The prefix must be 1 to 3 symbols, like `; or . or // (no letters, digits, spaces or colons).", "Watchlog", "Icon!"
            return
        }
        failed := ""
        ; New passwords go into Credential Manager first
        for x in st.logins {
            if x.pw = ""
                continue
            if CredSave(x.user, x.pw)
                Activity("Password saved on this PC for " x.user " (Settings)")
            else
                failed .= "   " x.user "`n"
            x.pw := ""
        }
        ; A removed login's password is deleted from this PC
        RemovePasswords(st.logins)
        yn(v) => v ? "yes" : "no"
        try {
            WriteLogins(st.logins)
            IniWrite st.shared, SettingsFile, "Templates", "Shared"
            IniWrite modes[modeDD.Value], SettingsFile, "Journal", "Save"
            IniWrite keepDays[keepDD.Value], SettingsFile, "Journal", "KeepDays"
            IniWrite yn(beepCB.Value), SettingsFile, "Reminder", "Beep"
            sdsMin := sdsCB.Value ? Max(1, Min(600, Integer(sdsE.Value != "" ? sdsE.Value : 62))) : 0
            if sdsMin != Cfg["SdsResign"]
                IniWrite sdsMin, SettingsFile, "SDS", "ResignMinutes"
            ; The rest only when changed, so settings.ini stays short
            if signCB.Value != Cfg["SignInAfterStart"]
                IniWrite yn(signCB.Value), SettingsFile, "StartOfShift", "SignIn"
            if layCB.Value != Cfg["LayoutAfterStart"]
                IniWrite yn(layCB.Value), SettingsFile, "Layout", "AfterStart"
            if wait != Cfg["LaunchWait"]
                IniWrite wait, SettingsFile, "Paths", "LaunchWait"
            if Trim(faceE.Value) != Cfg["FaceUrl"]
                IniWrite Trim(faceE.Value), SettingsFile, "Paths", "FaceUrl"
            if Trim(urlE.Value) != Cfg["CitrixUrl"]
                IniWrite Trim(urlE.Value), SettingsFile, "Paths", "CitrixUrl"
            apps := Trim(RegExReplace(closeE.Value, "\s*[\r\n]+\s*", ", "), " ,")
            if apps != Cfg["CloseApps"]
                IniWrite apps, SettingsFile, "EndOfShift", "Close"
            if capsClearCB.Value != Cfg["CapsClearsAlerts"]
                IniWrite yn(capsClearCB.Value), SettingsFile, "AlertGrid", "CapsLockClears"
            if gap != clickGap
                IniWrite gap, SettingsFile, "AlertGrid", "Pause"
            if menuLine != AlertMenuLine() {
                if menuLine = "" {
                    try IniDelete AlertFile, "Clicks", "MenuLine"
                } else
                    IniWrite Integer(menuLine), AlertFile, "Clicks", "MenuLine"
            }
            if st.upd != Cfg["UpdateFolder"]
                IniWrite st.upd, SettingsFile, "Updates", "Folder"
            if newPfx != Cfg["Prefix"] {
                if newPfx = ";" {
                    try IniDelete SettingsFile, "Triggers", "Prefix"
                } else
                    IniWrite newPfx, SettingsFile, "Triggers", "Prefix"
            }
        } catch as e {
            MsgBox "Couldn't save settings.ini:`n" e.Message "`n`nIf OneDrive is syncing, press Save again in a moment.", "Watchlog", "Icon!"
            return
        }
        if capsCB.Value != CapsGuard {
            try DirCreate DataDir
            TryIniWrite(capsCB.Value ? "1" : "0", LastUsedFile, "Caps", "Guard")
        }
        SetStartup(startCB.Value)
        names := ""
        for x in st.logins
            names .= (names = "" ? "" : ", ") x.trig " " x.user
        Activity("Settings saved: logins " (names = "" ? "none" : names)
            . "; team templates " (st.shared = "" ? "none (templates.txt in this folder)" : st.shared)
            . "; journal " modes[modeDD.Value] ", kept " (keepDays[keepDD.Value] ? keepDays[keepDD.Value] " days" : "forever")
            . "; start with Windows " (startCB.Value ? "on" : "off")
            . "; sign in at start " yn(signCB.Value) ", windows back " yn(layCB.Value) ", wait " wait " s"
            . "; Caps Lock clears alerts " yn(capsClearCB.Value) ", click gap " gap " ms; Caps Lock guard " (capsCB.Value ? "on" : "off")
            . "; update folder " (st.upd = "" ? "team folder" : st.upd)
            . "; code word prefix " newPfx)
        if failed != ""
            MsgBox "These passwords couldn't be saved in Credential Manager, so each one is asked for the first time you use it:`n`n" failed, "Watchlog", "Icon!"
        SetSettingsWin("")
        g.Destroy()
        Tip("Settings saved")
        Sleep 700
        ReloadOnce()
    }

    Close(*) {
        SetSettingsWin("")
        g.Destroy()
    }
}

CopyLogins() {
    list := []
    for l in LoginList
        list.Push({trig: l.trig, user: l.user, win: l.win, remind: l.remind, pw: ""})
    return list
}

IndexOf(arr, val) {
    for i, v in arr
        if v = val
            return i
    return 0
}

; What's wrong with a login typed into Settings ("" if nothing)
LoginProblem(trig, user, win, remind, logins, row) {
    if trig = "" || trig = ";"
        return "Type the shortcut, like `;me"
    if InStr(trig, " ")
        return "The shortcut can't have spaces in it."
    if SubStr(trig, 1, 1) != ";" && win = ""
        return "Start the shortcut with `; (like `;me). Without it, it could fire in a chat or an email and type your password there.`n`n(Or fill in the window box, so it only works in that one program.)"
    if RegExMatch(trig, "i)^(;t|;dd|;dt)")
        return trig " starts like a time/date stamp (;t `;dd `;dt), so it would never fire. Pick another shortcut."
    for i, l in logins {
        if i != row && (InStr(l.trig, trig) = 1 || InStr(trig, l.trig) = 1)
            return trig " and the login " l.trig " start the same way, so the shorter one would fire before you finish typing the longer one. Pick another shortcut."
    }
    for t in TemplateList {
        if InStr(t.trig, trig) = 1 || InStr(trig, t.trig) = 1
            return trig " and the template " t.trig " start the same way, so the shorter one would fire before you finish typing the longer one. Pick another shortcut."
    }
    if user = ""
        return "Type the username."
    if InStr(user, " ")
        return "The username can't have spaces in it."
    if remind != "" && remind != "0" && Integer(remind) > 600
        return "The reminder is in minutes, up to 600 (like 55)."
    return ""
}

; Writes the logins as [Login1] ... [Login9] (no passwords), and removes
; the older single login under [User]
WriteLogins(logins) {
    for key in ["LoginTrigger", "LoginUser", "LoginPassword"]
        try IniDelete SettingsFile, "User", key
    Loop 9 {
        sec := "Login" A_Index
        if A_Index > logins.Length {
            try IniDelete SettingsFile, sec
            continue
        }
        l := logins[A_Index]
        IniWrite l.trig, SettingsFile, sec, "Trigger"
        IniWrite l.user, SettingsFile, sec, "User"
        IniSetOrDelete(sec, "Window", l.win)
        IniSetOrDelete(sec, "Remind", l.remind ? l.remind : "")
        try IniDelete SettingsFile, sec, "Password"
    }
}

IniSetOrDelete(sec, key, val) {
    if val != ""
        IniWrite val, SettingsFile, sec, key
    else
        try IniDelete SettingsFile, sec, key
}

; Deletes the saved password of every login that's gone (unless another
; login still uses the same username)
RemovePasswords(newLogins) {
    keep := Map()
    keep.CaseSense := false
    for x in newLogins
        keep[x.user] := true
    for l in LoginList {
        if keep.Has(l.user)
            continue
        keep[l.user] := true
        if CredExists(l.user) && CredRemove(l.user)
            Activity("Password deleted from this PC for " l.user " (login removed)")
    }
}


; =====================================================================
;  START WITH WINDOWS  (Settings > Windows)
;  A shortcut in your Startup folder (shell:startup) opens the script
;  when you sign in to Windows.
; =====================================================================
StartupShortcuts() {
    found := []
    Loop Files A_Startup "\*.lnk" {
        try {
            FileGetShortcut A_LoopFileFullPath, &target, , &args
            if InStr(target, A_ScriptName) || InStr(args, A_ScriptName) || RegExMatch(target, "i)\\Watchlog\.(exe|ahk)$")
                found.Push(A_LoopFileFullPath)
        }
    }
    return found
}

; v3.35.4: what the Startup shortcut should open. The installed copy on
; this PC's own drive when there is one: a shortcut into OneDrive (or a
; network folder) makes Windows ask "Do you want to run this file?" at
; every sign-in, and it can't remember the answer.
StartupTarget() => (A_IsCompiled && FileExist(INSTALL_EXE)) ? INSTALL_EXE : A_ScriptFullPath

; True for a path in OneDrive or on a network share
IsCloudPath(path) {
    if SubStr(path, 1, 2) = "\\"
        return true
    for v in ["OneDrive", "OneDriveCommercial", "OneDriveConsumer"] {
        d := EnvGet(v)
        if d != "" && StrLower(SubStr(path, 1, StrLen(d) + 1)) = StrLower(d "\")
            return true
    }
    return InStr(path, "\OneDrive") > 0
}

; Removes the "downloaded from the internet" mark Windows keeps beside a
; file (its Zone.Identifier stream). Copying an exe out of a zip or from
; OneDrive brings that mark along, and the mark is what makes Windows ask
; before running it. Returns true when there was a mark to remove.
ClearDownloadMark(path) {
    if path = "" || !FileExist(path)
        return false
    return DllCall("DeleteFileW", "Str", path ":Zone.Identifier", "Int") != 0
}

; Makes the Startup shortcut open StartupTarget() with /startup (so Watchlog
; knows Windows just started). quiet = only fix a Watchlog.exe shortcut,
; never a script one someone pointed somewhere on purpose.
FixStartupShortcut(quiet := true) {
    fixed := 0
    want := StartupTarget()
    SplitPath want, , &wantDir
    for lnk in StartupShortcuts() {
        try {
            FileGetShortcut lnk, &target, , &args
            if StrLower(target) = StrLower(want) && Trim(args) = "/startup"
                continue
            if quiet && !(A_IsCompiled && RegExMatch(target, "i)\\Watchlog\.exe$"))
                continue
            FileCreateShortcut want, lnk, wantDir, "/startup", "Watchlog", FileExist(IconFile) ? IconFile : ""
            Activity("Startup shortcut " lnk " now opens " want " (it opened " target ")")
            fixed += 1
        }
    }
    return fixed
}

; Started by the Startup shortcut, or Windows started under 3 minutes ago
StartedAtSignIn() => (A_Args.Length && A_Args[1] = "/startup") || A_TickCount < 180000

; tray > Advanced > Check start with Windows (v3.35.4)
CheckStartWithWindows() {
    have := StartupShortcuts()
    me := A_ScriptFullPath
    r := "Watchlog is running from:`n" me (IsCloudPath(me) ? "`n  (OneDrive or a network folder: Windows will ask before running it)" : "") "`n`n"
    if A_IsCompiled
        r .= "Installed copy on this PC: " (FileExist(INSTALL_EXE) ? INSTALL_EXE : "none") "`n`n"
    bad := 0
    if !have.Length {
        r .= "Start with Windows: off (no Watchlog shortcut in the Startup folder).`n"
    } else {
        for lnk in have {
            target := "", args := ""
            try FileGetShortcut lnk, &target, , &args
            SplitPath lnk, &name
            r .= "Startup shortcut '" name "' opens:`n" target (args != "" ? "  " args : "") "`n"
            if IsCloudPath(target) {
                r .= "  PROBLEM: that's in OneDrive or a network folder, so Windows asks before running it at every sign-in.`n"
                bad += 1
            } else if !FileExist(target) {
                r .= "  PROBLEM: that file isn't there.`n"
                bad += 1
            } else if StrLower(target) != StrLower(StartupTarget()) || Trim(args) != "/startup" {
                r .= "  Not the installed copy (or missing /startup).`n"
                bad += 1
            } else {
                r .= "  OK.`n"
            }
        }
    }
    if A_IsCompiled {
        marked := DllCall("GetFileAttributesW", "Str", me ":Zone.Identifier", "Int") != -1
        r .= "`nDownloaded-file mark on Watchlog.exe: " (marked ? "yes (Watchlog removes it each time it starts)" : "none") "`n"
    }
    Activity("Checked start with Windows: " (have.Length ? bad " problem(s)" : "off"))
    if !have.Length || !bad {
        MsgBox r, "Watchlog: start with Windows", "Iconi"
        return
    }
    if MsgBox(r "`nFix it? The shortcut will open " StartupTarget() ".", "Watchlog: start with Windows", "YesNo Icon! Default1") = "Yes" {
        FixStartupShortcut(false)
        Tip("Startup shortcut fixed", 2000, true)
    }
}

SetStartup(on) {
    have := StartupShortcuts()
    if on && have.Length {
        FixStartupShortcut(true)
    } else if on {
        try {
            want := StartupTarget()
            SplitPath want, , &wantDir
            FileCreateShortcut want, A_Startup "\Watchlog.lnk", wantDir, "/startup", "Watchlog", FileExist(IconFile) ? IconFile : ""
            Activity("Start with Windows turned on (" want ")")
        } catch as e {
            MsgBox "Couldn't add it to the Startup folder:`n" e.Message, "Watchlog", "Icon!"
        }
    } else if !on && have.Length {
        for f in have
            try FileDelete f
        Activity("Start with Windows turned off")
    }
}


; =====================================================================
;  SECURITY AND STATUS  -  tray menu > Security and status
;  Everything the tool keeps, where it is and what it never keeps,
;  checked live on this PC. Copy report puts it on the clipboard, to
;  send to IT or a supervisor. It never shows a password.
; =====================================================================
ShowSecurity() {
    report := SecurityReport()
    teal := "0F766E", ink := "1F2933", muted := "6B7280"
    g := WGui("+AlwaysOnTop", "Security and status  -  v" VERSION)
    g.BackColor := "F4F7F7"
    g.MarginX := 18, g.MarginY := 14
    g.SetFont("s18 bold c" teal, "Segoe UI")
    g.AddText("w800", "Security and status")
    g.SetFont("s10 norm c" muted, "Segoe UI")
    g.AddText("w800 y+0", "What Watchlog keeps on this PC, where it is, and what it never keeps. Checked just now.")
    ; Traffic lights: green = fine, amber = look at it, red = fix it
    good := "15803D", warn := "B45309", bad := "B91C1C"
    lights := []
    pw := PasswordInSettings()
    lights.Push(pw ? [bad, "A password is typed into settings.ini. Press Ctrl+Alt+R and it is moved out."]
        : [good, "No passwords in settings.ini. Saved passwords live in Windows Credential Manager only."])
    lights.Push([InStr(VersionStatus(), "OUT OF DATE") ? bad : good, "Version v" VERSION ", check code " ProgramCode() ". " VersionStatus()])
    od := !InStr(HomeDir, "OneDrive") ? "The Watchlog folder is not in OneDrive."
        : ProcessExist("OneDrive.exe") ? "OneDrive is running, so this PC gets changes as they sync." : "OneDrive is NOT running, so this PC may have older files."
    lights.Push([InStr(od, "NOT") ? warn : good, od])
    lights.Push([good, "Makes no internet connections and sends nothing anywhere itself."])
    conflicts := ""
    Loop Files HomeDir "\settings-*.ini"
        conflicts .= (conflicts = "" ? "" : ", ") A_LoopFileName
    if conflicts != ""
        lights.Push([warn, "OneDrive made copies of settings.ini: " conflicts ". Compare them, then delete them."])
    g.SetFont("s10 norm c" ink, "Segoe UI")
    for l in lights {
        g.SetFont("s12 bold c" l[1], "Segoe UI")
        g.AddText("x18 y+8 w22", Chr(0x25CF))
        g.SetFont("s10 norm c" ink, "Segoe UI")
        g.AddText("x42 yp+2 w776", l[2])
    }
    ; One tab for each part of the report
    secs := SecuritySections(report)
    names := []
    for sc in secs
        names.Push(sc.tab)
    g.SetFont("s10 norm c" ink, "Segoe UI")
    tabs := g.AddTab3("x18 y+14 w800 h330", names)
    for sc in secs {
        tabs.UseTab(A_Index)
        g.SetFont("s10 norm c" ink, "Consolas")
        g.AddEdit("x30 y+10 w776 h286 ReadOnly -WantReturn -TabStop VScroll BackgroundWhite", sc.body)
    }
    tabs.UseTab()
    g.SetFont("s10 norm c" ink, "Segoe UI")
    g.AddButton("x18 y+14 w150 Default", "Copy full report").OnEvent("Click", CopyIt)
    g.AddButton("x+6 w150", "Open activity log").OnEvent("Click", (*) => OpenActivity())
    g.AddButton("x+6 w150", "Settings...").OnEvent("Click", OpenSettings)
    g.AddButton("x+6 w150", "Close").OnEvent("Click", (*) => g.Destroy())
    g.OnEvent("Escape", (*) => g.Destroy())
    g.Show()

    CopyIt(*) {
        A_Clipboard := report
        Tip("Report copied. Paste it with Ctrl+V.")
    }

    OpenSettings(*) {
        g.Destroy()
        ShowSettings()
    }
}

; Splits the report into tabs: [{tab, body}]. A heading is a line of capital
; letters after a blank line; the first block (before any heading) is Overview.
SecuritySections(report) {
    secs := [{tab: "Overview", body: ""}]
    blank := false          ; the very first line (WATCHLOG v...) is not a heading
    for line in StrSplit(report, "`n", "`r") {
        if blank && RegExMatch(line, "^([A-Z][A-Z ]{3,}[A-Z])(\s|$)", &m) {
            tab := Map("PASSWORDS", "Passwords", "TEMPLATES", "Templates", "SHIFT JOURNAL", "Journal"
                , "EVERYTHING ELSE IT KEEPS", "Kept on this PC", "WHAT IT NEVER DOES", "Never", "TO CHECK", "To check")
            secs.Push({tab: tab.Has(m[1]) ? tab[m[1]] : m[1], body: line "`r`n"})
        } else if line = "" {
            secs[secs.Length].body .= "`r`n"
        } else if RegExMatch(line, "^Start with Windows") {
            secs[1].body .= line "`r`n"
        } else {
            secs[secs.Length].body .= line "`r`n"
        }
        blank := line = ""
    }
    return secs
}

SecurityReport() {
    nl := "`r`n"
    r := "WATCHLOG v" VERSION " (" VERSION_DATE ")  -  security and status" nl
    r .= COPYRIGHT " Used by permission only (tray menu > About Watchlog)." nl
    r .= "Checked " FormatTime(, "yyyy-MM-dd HH:mm") " on " A_ComputerName ", Windows user " A_UserName nl
    r .= "Program:   " A_ScriptFullPath nl
    r .= "Version:   v" VERSION ", program check code " ProgramCode() ". " VersionStatus() nl
    r .= "OneDrive:  " (!InStr(HomeDir, "OneDrive") ? "the Watchlog folder isn't in OneDrive"
        : ProcessExist("OneDrive.exe") ? "running, so this PC gets changes as they sync" : "NOT running, so this PC may have older files") nl

    r .= nl "PASSWORDS" nl
    r .= "  Kept in Windows Credential Manager on this PC only, saved as `"Watchlog: <username>`"." nl
    r .= "  Never written to a file, never synced, never in the shift journal or the activity log." nl
    r .= "  Each PC asks once. Removing a login in Settings deletes its password from this PC." nl
    if LoginList.Length {
        for l in LoginList
            r .= "    " Format("{:-10}", l.trig) " " Format("{:-22}", l.user)
                . (CredExists(l.user) ? "saved on this PC" : "not saved yet (asks the first time)")
                . (l.win != "" ? ", only works in " l.win : ", works in ANY program (no window set)") nl
    } else {
        r .= "    No logins set up." nl
    }
    r .= "  settings.ini: " (PasswordInSettings() ? "HAS A PASSWORD TYPED IN IT. Press Ctrl+Alt+R and it's moved out." : "no passwords in it (checked just now)") nl

    r .= nl "TEMPLATES  (wording only)" nl
    switch Tpl.src {
        case "team": r .= "  Team file:  " Tpl.file nl
        case "team-copy": r .= "  The saved copy of the team file (the shared one couldn't be read):" nl "              " TeamCopyFile nl
        default: r .= "  templates.txt in the program folder" nl
    }
    r .= "  " Tpl.count " templates" (Tpl.version != "" ? ", wording version " Tpl.version : "") ", check code " Tpl.code nl
    r .= "  (Two PCs with the same check code have exactly the same wording.)" nl
    if Tpl.note != ""
        r .= "  Note: " Tpl.note nl
    r .= "  Your own: " (Tpl.mine ? Tpl.mine " in my-templates.txt" : "none (my-templates.txt)") nl
    if Cfg["SharedTemplates"] != ""
        r .= "  Copy kept for when SharePoint can't be reached:  " TeamCopyFile nl

    jf := JournalFiles()
    r .= nl "SHIFT JOURNAL  (a copy of each log you insert, for your shift summary)" nl
    r .= "  Saves:   " (Cfg["JournalSave"] = "off" ? "nothing (turned off)"
        : Cfg["JournalSave"] = "counts" ? "the time and template name only, no log text" : "the time, template name and full log text") nl
    r .= "  Folder:  " JournalDir() nl
    r .= "  Kept:    " (Cfg["KeepDays"] ? Cfg["KeepDays"] " days, then deleted automatically" : "until you delete them (no limit set)") nl
    r .= "  Now:     " jf.count " shift file(s)" (jf.oldest != "" ? ", oldest " jf.oldest : "") nl

    r .= nl "EVERYTHING ELSE IT KEEPS" nl
    r .= "  settings.ini    login shortcuts and usernames, app paths and journal options. No passwords." nl
    r .= "  Last used       " LastUsedFile nl
    r .= "                  the last value typed in boxes that remember one (like the bay), this PC only" nl
    r .= "  Quick notes     " NotesFile nl
    r .= "                  only what you type with Ctrl+Alt+Q, kept until you delete it" nl
    r .= "  Window layout   " LayoutFile nl
    r .= "                  where your windows were (program name, position, size), numbers only, this PC only" nl
    r .= "  Time saved      " SavedFile nl
    r .= "                  counts only (logs, logins, keystrokes saved per day), never log text" nl
    r .= "  Activity log    " ActivityFile nl
    r .= "                  what the tool did and when, this PC only, never passwords or log text" nl
    r .= "  Registry        the time of the last login per username, for the log-in-again reminder" nl
    r .= "                  (" RegKey ")" nl

    r .= nl "WHAT IT NEVER DOES" nl
    r .= "  It makes no internet connections and sends nothing anywhere itself. Files reach other PCs" nl
    r .= "  only through your own OneDrive and SharePoint sync, under your Microsoft 365 permissions." nl
    r .= "  (Ctrl+Alt+L opens your work websites in the browser, the same as clicking their links.)" nl
    r .= "  It doesn't keep what you type: it only watches for its own shortcuts. Nothing is saved" nl
    r .= "  except the logs you insert (journal), your notes, and the activity log above." nl
    r .= "  It types a password only when you type that login's shortcut, never in the template" nl
    r .= "  finder or the Settings window." nl

    conflicts := ""
    Loop Files HomeDir "\settings-*.ini"
        conflicts .= (conflicts = "" ? "" : ", ") A_LoopFileName
    if conflicts != ""
        r .= nl "TO CHECK" nl "  OneDrive made copies of settings.ini: " conflicts ". Compare them with settings.ini, then delete them." nl
    r .= nl "Start with Windows: " (StartupShortcuts().Length ? "on" : "off") nl
    return r
}


; =====================================================================
;  MAKE A COPY TO SHARE  -  tray menu > Make a copy to share
;  Copies only what a new operator needs into a new folder: the program,
;  the templates, the guides, an example settings file and LaunchWork.
;  Never your settings.ini, my-templates.txt, shift journal, quick notes,
;  activity log or passwords.
; =====================================================================
MakeShareCopy() {
    dest := DirSelect("*" A_MyDocuments, 3, "Pick where to put the copy (a SharePoint or Teams folder, for example). A folder called Watchlog v" VERSION " is made inside it.")
    if dest = ""
        return
    out := RTrim(dest, "\") "\Watchlog v" VERSION
    if DirExist(out) && MsgBox("There's already a copy here:`n" out "`n`nReplace the files in it?", "Make a copy to share", "YesNo Icon? Default2") != "Yes"
        return
    res := CopyForSharing(out)
    if res.error != "" {
        MsgBox "Couldn't make the folder:`n" out "`n`n" res.error, "Make a copy to share", "Icon!"
        return
    }
    msg := "Copied to:`n" out "`n`n" res.copied (res.notCopied != "" ? "`nNot copied:`n" res.notCopied : "")
        . "`nLeft out on purpose (they're yours):`n"
        . "   settings.ini  (your logins and settings)`n"
        . "   my-templates.txt  (your own templates)`n"
        . "   your shift journal, quick notes and activity log`n"
        . "   your passwords  (they're in Credential Manager and can't be copied)`n"
        . (res.warn != "" ? "`nThat folder already had these in it, from someone running Watchlog from there. Delete them before you share it:`n" res.warn : "")
        . "`nA new operator copies the folder to their own PC and opens QUICK START.txt first.`n`nOpen the folder now?"
    if MsgBox(msg, "Make a copy to share", "YesNo Iconi") = "Yes"
        Run out
}

; Copies the safe files into the folder out. Returns {copied, notCopied, warn, error}.
CopyForSharing(out) {
    res := {copied: "", notCopied: "", warn: "", error: ""}
    ; The team's wording when it's in use, so a new operator starts with the same templates
    tplFrom := Tpl.src != "local" && FileExist(Tpl.file) ? Tpl.file : TemplatesFile
    files := [[A_ScriptFullPath, A_IsCompiled ? "Watchlog.exe" : "Watchlog.ahk"], [tplFrom, "templates.txt"]
        , [HomeDir "\QUICK START.txt", "QUICK START.txt"], [HomeDir "\README.txt", "README.txt"]
        , [HomeDir "\LICENCE.txt", "LICENCE.txt"], [Cfg["LaunchWork"], "LaunchWork.bat"]]
    if !A_IsCompiled
        files.Push([A_ScriptDir "\settings.example.ini", "settings.example.ini"], [IconFile, "Watchlog.ico"])
    try DirCreate out
    catch as e {
        res.error := e.Message
        return res
    }
    for f in files {
        if !FileExist(f[1]) {
            res.notCopied .= "   " f[2] "  (not found)`n"
            continue
        }
        try {
            FileCopy f[1], out "\" f[2], 1
            res.copied .= "   " f[2] "`n"
        } catch as e {
            res.notCopied .= "   " f[2] "  (" e.Message ")`n"
        }
    }
    for name in ["settings.ini", "my-templates.txt"]
        if FileExist(out "\" name)
            res.warn .= "   " name "`n"
    Activity("Made a copy to share in " out ": " StrReplace(Trim(res.copied, " `n"), "`n   ", ", "))
    return res
}


; =====================================================================
;  CHEAT SHEET  -  Ctrl+Alt+H   (built from templates.txt and settings.ini)
; =====================================================================
; (set up by RegisterHotkeys, see HotkeyDefs)

ShowCheatSheet() {
    teal := "0F766E", ink := "1F2933", muted := "6B7280"
    g := WGui("+AlwaysOnTop", "Shortcut Cheat Sheet  -  v" VERSION)
    g.BackColor := "F4F7F7"
    g.MarginX := 20, g.MarginY := 14
    colW := 340, gap := 26
    ; Three columns of sections. Each row is a shortcut and what it does.
    forms := [], quick := [], apps := []
    for t in TemplateList {
        row := [TrigKey(t.trig), t.name (t.repeat ? "  (adds more)" : "") (t.src = "mine" ? "  (mine)" : "")]
        if t.form
            forms.Push(row)
        else
            quick.Push(row)
    }
    for l in LoginList
        quick.Push([TrigKey(l.trig), "Login: " l.user (l.win != "" ? "  (only in " l.win ")" : "")])
    for a in AppList
        apps.Push([a.key, a.name])
    stamps := [[TrigKey(";t"), "time"], [TrigKey(";dd"), "date"], [TrigKey(";dt"), "date and time"]]
    keys := []
    for d in HotkeyDefs
        keys.Push([HKShort(d.id), d.label])
    keys.Push(["Shift+Caps", "turn Caps Lock on"], ["P or X", "pause / resume"], ["R", "reload"])

    g.SetFont("s20 bold c" teal, "Segoe UI")
    g.AddText("x20 y10 w700", "Watchlog shortcuts")
    g.SetFont("s10 norm c" muted, "Segoe UI")
    g.AddText("x20 y+0 w900", "Can't remember one?  Ctrl+Alt+Space finds a template by name, first letters or any word (Ctrl+P pins).   Forms: Tab = next box, Enter = insert, Esc = cancel.")
    top := 78
    x1 := 20, x2 := x1 + colW + gap, x3 := x2 + colW + gap
    y1 := Section(x1, top, "FORMS", forms, 92)
    y2 := Section(x2, top, "QUICK TEMPLATES AND LOGINS", quick, 92)
    y2 := Section(x2, y2 + 14, "STAMPS", stamps, 92)
    y3 := Section(x3, top, "HOTKEYS   (Ctrl+Alt + the key unless shown in full)", keys, 92)
    y3 := Section(x3, y3 + 14, "APPS   (Ctrl+Alt + the key)", apps, 92)
    bottom := Max(y1, y2, y3) + 14
    g.SetFont("s9 norm c" muted, "Segoe UI")
    foot := "Click the teal Watchlog icon by the clock (or Ctrl+Alt+M) for the home window; right-click it for the menu.`n"
        . "v" VERSION " (" VERSION_DATE ")   Templates: " (Tpl.src = "local" ? "templates.txt in this folder" : "the team file")
        . (Tpl.version != "" ? ", wording " Tpl.version : "") (Tpl.mine ? ", plus " Tpl.mine " of yours" : "")
        . "   Settings: " HomeDir "`n" COPYRIGHT
    g.AddText("x20 y" bottom " w" (colW * 3 + gap * 2), foot)
    g.SetFont("s10 norm c" ink, "Segoe UI")
    g.AddButton("x20 y" (bottom + 62) " Default w90", "OK").OnEvent("Click", (*) => g.Destroy())
    g.OnEvent("Escape", (*) => g.Destroy())
    g.Show()

    ; One titled block of rows at (x, y); returns the y just below it
    Section(x, y, title, rows, keyW) {
        if !rows.Length
            return y
        g.SetFont("s9 bold c" teal, "Segoe UI")
        g.AddText("x" x " y" y " w" colW, title)
        g.AddText("x" x " y" (y + 20) " w" colW " h1 Background" teal)
        y += 28
        for r in rows {
            g.SetFont("s10 bold c" teal, "Consolas")
            g.AddText("x" x " y" y " w" keyW " h20 +0x4000", r[1])
            g.SetFont("s10 norm c" ink, "Segoe UI")
            g.AddText("x" (x + keyW + 4) " y" y " w" (colW - keyW - 4) " h20 +0x4000", r[2])
            y += 22
        }
        return y
    }
}


; =====================================================================
;  SCRIPT CONTROLS (these keep working even while paused)
;  Ctrl+Alt+P  or  Ctrl+Alt+X = pause / resume all shortcuts
;  Ctrl+Alt+R = reload (after editing templates.txt or settings.ini)
; =====================================================================
#SuspendExempt
^!p::
^!x:: TogglePause()

TogglePause() {
    Suspend -1
    SoundBeep A_IsSuspended ? 400 : 900, 150
    Tip(A_IsSuspended ? "Shortcuts PAUSED" : "Shortcuts ON", 1500, true)
}

^!r:: Reload
#SuspendExempt False


; =====================================================================
;  WINDOW LAYOUT  -  Ctrl+Alt+Shift+S saves, Ctrl+Alt+W puts back
;  Arrange your windows how you like them, press Ctrl+Alt+Shift+S, and
;  Ctrl+Alt+W moves them back any time. Ctrl+Alt+L also puts them back
;  by itself at the end of the start of shift (settings.ini [Layout]
;  AfterStart=no turns that off). What's kept: the program name, the
;  position and the size of each window, as numbers, on this PC only
;  (each bay's screens are different, so it isn't synced). No titles,
;  no contents. Windows are matched by program, in the order they sit
;  on screen, so two Edge windows go back to the first and second
;  spots saved. Watchlog's own windows and minimised windows are left alone.
;  v3.19.3: SDS and Alert Grid are both javaw.exe (Java), so front-to-back
;  order alone let them swap spots (the start of shift sign-in brings SDS
;  to the front). Each Java window is now also saved as AlertGrid, SDS or
;  Java (from the start of its title; the title itself isn't saved) and
;  matched on that. Layouts saved before v3.19.3 still work the old way
;  and ask to be saved again.
; =====================================================================
#HotIf
; (set up by RegisterHotkeys, see HotkeyDefs)
; (set up by RegisterHotkeys, see HotkeyDefs)

LayoutSkip(hwnd) {
    if !WinExist("ahk_id " hwnd)
        return true
    if WinGetTitle("ahk_id " hwnd) = ""
        return true
    cls := WinGetClass("ahk_id " hwnd)
    if cls = "Progman" || cls = "WorkerW" || cls = "Shell_TrayWnd" || cls = "Shell_SecondaryTrayWnd"
        return true
    if WinGetExStyle("ahk_id " hwnd) & 0x80      ; tool windows
        return true
    if WinGetPID("ahk_id " hwnd) = ProcessExist()    ; Watchlog's own windows
        return true
    return false
}

; Which Bally app a Java window is, so SDS and Alert Grid can't swap
; spots (both are javaw.exe). "" for every other program.
LayoutKind(hwnd, exe) {
    if exe != "javaw.exe"
        return ""
    t := WinGetTitle("ahk_id " hwnd)
    if RegExMatch(t, "i)^Alert Grid\b")
        return "AlertGrid"
    if RegExMatch(t, "i)^SDS\b")
        return "SDS"
    return "Java"
}

SaveLayout() {
    try DirCreate DataDir
    try FileDelete LayoutFile
    seen := Map()
    n := 0
    for hwnd in WinGetList() {
        try {
            if LayoutSkip(hwnd)
                continue
            exe := WinGetProcessName("ahk_id " hwnd)
            if RegExMatch(exe, "i)^AutoHotkey")
                continue
            mm := WinGetMinMax("ahk_id " hwnd)
            if mm = -1
                continue                         ; minimised: leave alone
            WinGetPos &x, &y, &w, &h, "ahk_id " hwnd
            kind := LayoutKind(hwnd, exe)
        } catch
            continue
        key := exe "|" kind
        seen[key] := seen.Has(key) ? seen[key] + 1 : 1
        n += 1
        sec := "W" n
        try {
            IniWrite exe, LayoutFile, sec, "exe"
            IniWrite kind, LayoutFile, sec, "kind"
            IniWrite seen[key], LayoutFile, sec, "nth"
            IniWrite x, LayoutFile, sec, "x"
            IniWrite y, LayoutFile, sec, "y"
            IniWrite w, LayoutFile, sec, "w"
            IniWrite h, LayoutFile, sec, "h"
            IniWrite mm, LayoutFile, sec, "max"
        } catch {
            Tip("Couldn't save the layout (" LayoutFile ").", 4000, true)
            Activity("Window layout: couldn't write " LayoutFile)
            return
        }
    }
    TryIniWrite(n, LayoutFile, "Layout", "count")
    TryIniWrite(2, LayoutFile, "Layout", "format")
    Activity("Window layout saved: " n " windows")
    Tip("Saved where " n " windows are.", 2500, true)
}

; auto = true when Ctrl+Alt+L does it: says nothing if no layout was saved,
; and leaves the window you were in at the front
RestoreLayout(auto := false) {
    if !FileExist(LayoutFile) {
        if !auto
            MsgBox "No layout saved yet.`n`nArrange your windows, then press Ctrl+Alt+Shift+S.", "Watchlog"
        return
    }
    prev := WinExist("A")
    count := Integer(IniRead(LayoutFile, "Layout", "count", "0"))
    ; Saved before v3.19.3: Java windows (SDS, Alert Grid) were saved by
    ; program only, so they're matched the old way until it's saved again
    old := IniRead(LayoutFile, "Layout", "format", "1") != "2"
    byKey := Map()
    oldJava := false
    for hwnd in WinGetList() {
        try {
            if LayoutSkip(hwnd)
                continue
            exe := WinGetProcessName("ahk_id " hwnd)
            key := exe "|" (old ? "" : LayoutKind(hwnd, exe))
        } catch
            continue
        if old && exe = "javaw.exe"
            oldJava := true
        if !byKey.Has(key)
            byKey[key] := []
        byKey[key].Push(hwnd)
    }
    moved := 0
    loop count {
        sec := "W" A_Index
        exe := IniRead(LayoutFile, sec, "exe", "")
        key := exe "|" (old ? "" : IniRead(LayoutFile, sec, "kind", ""))
        nth := Integer(IniRead(LayoutFile, sec, "nth", "1"))
        if exe = "" || !byKey.Has(key) || byKey[key].Length < nth
            continue
        hwnd := byKey[key][nth]
        x := Integer(IniRead(LayoutFile, sec, "x", "0"))
        y := Integer(IniRead(LayoutFile, sec, "y", "0"))
        w := Integer(IniRead(LayoutFile, sec, "w", "800"))
        h := Integer(IniRead(LayoutFile, sec, "h", "600"))
        mx := Integer(IniRead(LayoutFile, sec, "max", "0"))
        try {
            mm := WinGetMinMax("ahk_id " hwnd)
            if auto && mm = -1
                continue                         ; minimised: leave it
            if mm != 0
                WinRestore "ahk_id " hwnd
            WinMove x, y, w, h, "ahk_id " hwnd
            if mx = 1
                WinMaximize "ahk_id " hwnd
            moved += 1
        }
    }
    if auto && prev && WinExist("ahk_id " prev)
        try WinActivate "ahk_id " prev
    Activity("Window layout put back: " moved " of " count " windows" (auto ? " (after start of shift)" : "") (old ? " (layout saved before v3.19.3)" : ""))
    ; once per old layout file: SDS and Alert Grid could still swap
    if oldJava && IniRead(LayoutFile, "Layout", "asked", "0") != "1" {
        TryIniWrite(1, LayoutFile, "Layout", "asked")
        MsgBox "Watchlog now tells SDS and Alert Grid apart when it puts your windows back, but your layout was saved before that.`n`n"
            . "Put SDS and Alert Grid where they belong, then press Ctrl+Alt+Shift+S to save your layout again. You only need to do this once.", "Watchlog", "Iconi"
    } else if !auto
        Tip("Put " moved " windows back.", 2500, true)
}


; =====================================================================
;  KEEP SDS OUT OF THE ALERT GRID'S SPOT  (v3.35.3)
;  Putting the layout back happens a few seconds after the start of shift
;  sign-in, but SDS keeps changing after that: once signed in it swaps its
;  login screen for the main screen (a new window, or the same one with a
;  new title and size) and Java puts that wherever it likes, which on
;  Jakob's bay was the Alert Grid's spot. So for a while after Ctrl+Alt+L
;  (SdsWatchSeconds, default 120) Watchlog checks SDS once a second and
;  puts it back in its spot when it
;    - opens a new SDS window,
;    - changes its title (login screen -> "SDS | Welcome, ..."), or
;    - sits over the Alert Grid's spot.
;  Dragging SDS somewhere else yourself is left alone (no new title).
;  SDS's spot: [Layout] SdsSpot=x,y,w,h in settings.ini if set, else the
;  SDS window in the saved layout (Ctrl+Alt+Shift+S). The Alert Grid's
;  spot: the saved layout, else wherever the Alert Grid window is now.
;  Small SDS windows (under half the spot's width or height, e.g. the
;  login screen or a message) are only moved, not resized.
; =====================================================================

; The SDS spot to use, {x, y, w, h, max}, or "" if none is known
SdsSpot() {
    if RegExMatch(Cfg["SdsSpot"], "^\s*(-?\d+)\s*,\s*(-?\d+)\s*,\s*(\d+)\s*,\s*(\d+)\s*$", &m)
        return {x: Integer(m[1]), y: Integer(m[2]), w: Integer(m[3]), h: Integer(m[4]), max: 0, from: "settings.ini SdsSpot"}
    return LayoutSpot("SDS")
}

; The first saved window of this kind (SDS, AlertGrid) in layout.ini, or ""
LayoutSpot(kind) {
    if !FileExist(LayoutFile) || IniRead(LayoutFile, "Layout", "format", "1") != "2"
        return ""
    loop Integer(IniRead(LayoutFile, "Layout", "count", "0")) {
        sec := "W" A_Index
        if IniRead(LayoutFile, sec, "exe", "") != "javaw.exe" || IniRead(LayoutFile, sec, "kind", "") != kind
            continue
        if IniRead(LayoutFile, sec, "nth", "1") != "1"
            continue
        return {x: Integer(IniRead(LayoutFile, sec, "x", "0")), y: Integer(IniRead(LayoutFile, sec, "y", "0"))
            , w: Integer(IniRead(LayoutFile, sec, "w", "800")), h: Integer(IniRead(LayoutFile, sec, "h", "600"))
            , max: Integer(IniRead(LayoutFile, sec, "max", "0")), from: "saved layout"}
    }
    return ""
}

; Where the Alert Grid goes: the saved layout, else its window now, or ""
AlertGridSpot() {
    if a := LayoutSpot("AlertGrid")
        return a
    try {
        if hwnd := AlertGridWin() {
            WinGetPos &x, &y, &w, &h, "ahk_id " hwnd
            return {x: x, y: y, w: w, h: h, max: 0, from: "Alert Grid window"}
        }
    }
    return ""
}

; How much of the smaller of the two boxes the other one covers (0 to 1)
SpotOverlap(a, b) {
    w := Min(a.x + a.w, b.x + b.w) - Max(a.x, b.x)
    h := Min(a.y + a.h, b.y + b.h) - Max(a.y, b.y)
    if w <= 0 || h <= 0
        return 0
    small := Min(a.w * a.h, b.w * b.h)
    return small > 0 ? (w * h) / small : 0
}

; Starts (or restarts) the watch: secs = how long, why = for the activity log
SdsKeepInSpot(secs, why) {
    if secs <= 0
        return
    spot := SdsSpot()
    if !spot {
        Activity("SDS spot: no SDS in the saved layout, so SDS isn't kept out of the Alert Grid's spot (open SDS and the Alert Grid where you want them, then Ctrl+Alt+Shift+S)")
        return
    }
    ag := AlertGridSpot()
    ; a layout saved while SDS sat on the Alert Grid would just keep it there
    if ag && SpotOverlap(spot, ag) > 0.25 {
        Activity("SDS spot: the " spot.from " has SDS over the Alert Grid's spot, nothing moved")
        if IniRead(LayoutFile, "Layout", "sdsWarned", "0") != "1" {
            TryIniWrite(1, LayoutFile, "Layout", "sdsWarned")
            MsgBox "Your saved window layout has SDS in the same spot as the Alert Grid, so Watchlog can't keep them apart.`n`n"
                . "Put SDS and the Alert Grid where you want them, then press Ctrl+Alt+Shift+S to save your layout again.", "Watchlog", "Iconi"
        }
        return
    }
    SdsWatch.until := A_TickCount + secs * 1000
    SdsWatch.spot := spot
    SdsWatch.why := why
    SdsWatch.placed := Map()
    ; windows already in the spot (the layout was just put back) count as placed
    for hwnd in SdsWindows()
        try SdsWatch.placed[hwnd] := WinGetTitle("ahk_id " hwnd)
    Activity("SDS spot: keeping SDS at " spot.x "," spot.y " (" spot.w "x" spot.h ", from the " spot.from ") for " secs " s after " why)
    SetTimer SdsWatchTick, 1000
}

; Every SDS window on screen (javaw.exe, title starting with SDS)
SdsWindows() {
    list := []
    for hwnd in WinGetList("ahk_exe javaw.exe") {
        try {
            if LayoutSkip(hwnd) || LayoutKind(hwnd, "javaw.exe") != "SDS"
                continue
            if WinGetMinMax("ahk_id " hwnd) = -1
                continue
            list.Push(hwnd)
        }
    }
    return list
}

SdsWatchTick() {
    if A_TickCount > SdsWatch.until {
        SetTimer SdsWatchTick, 0
        return
    }
    spot := SdsWatch.spot
    ag := AlertGridSpot()
    for hwnd in SdsWindows() {
        try {
            t := WinGetTitle("ahk_id " hwnd)
            mm := WinGetMinMax("ahk_id " hwnd)
            WinGetPos &x, &y, &w, &h, "ahk_id " hwnd
        } catch
            continue
        last := SdsWatch.placed.Has(hwnd) ? SdsWatch.placed[hwnd] : ""
        reason := last = "" ? "new SDS window" : last != t ? "SDS changed screens" : ""
        if reason = "" && ag && mm != 1 && SpotOverlap({x: x, y: y, w: w, h: h}, ag) > 0.25
            reason := "SDS was over the Alert Grid's spot"
        SdsWatch.placed[hwnd] := t
        if reason = ""
            continue
        small := w < spot.w / 2 || h < spot.h / 2
        if small {
            ; a small window: just move it inside SDS's spot, same size
            if Abs(x - spot.x) <= 8 && Abs(y - spot.y) <= 8
                continue
            try WinMove spot.x, spot.y, , , "ahk_id " hwnd
        } else {
            if mm = 0 && !spot.max && Abs(x - spot.x) <= 8 && Abs(y - spot.y) <= 8 && Abs(w - spot.w) <= 8 && Abs(h - spot.h) <= 8
                continue
            try {
                if mm != 0
                    WinRestore "ahk_id " hwnd
                WinMove spot.x, spot.y, spot.w, spot.h, "ahk_id " hwnd
                if spot.max
                    WinMaximize "ahk_id " hwnd
            }
        }
        Activity("SDS spot: moved SDS back to its spot (" reason ", " SdsWatch.why ")")
    }
}


; =====================================================================
;  CAPS LOCK GUARD  (tray menu > Windows, the home window or Settings > General turn it off)
;  Plain Caps Lock can't turn Caps Lock ON by accident: Shift+Caps Lock
;  does. Plain Caps Lock still turns it OFF. While it's on, a red
;  "CAPS LOCK ON" tag sits at the top right of the screen. No sounds.
;  Ctrl+Alt+P (pause) switches the guard off with everything else.
; =====================================================================
#HotIf CapsGuard
$CapsLock:: {
    if GetKeyState("CapsLock", "T")
        SetCapsLockState "Off"
    else if Cfg["CapsClearsAlerts"] && AlertTaught() != "" && AlertGridWin()
        ClearAlerts()    ; Caps Lock was doing nothing, so it clears the Alert Grid alerts
    else
        Tip("Hold Shift and press Caps Lock to turn it on", 1500)
}
$+CapsLock:: SetCapsLockState "On"
#HotIf

BuildCapsTag() {
    global CapsGui
    CapsGui := Gui("+AlwaysOnTop -Caption +ToolWindow +E0x20", "Caps Lock")
    CapsGui.BackColor := "C00000"
    CapsGui.SetFont("s14 bold cWhite", "Segoe UI")
    CapsGui.Add("Text", "x12 y6", "CAPS LOCK ON")
}

CheckCaps() {
    global CapsWasOn
    on := CapsGuard && GetKeyState("CapsLock", "T")
    if on && !CapsWasOn
        CapsGui.Show("NoActivate x" (A_ScreenWidth - 220) " y8 w200 h40")
    else if !on && CapsWasOn
        CapsGui.Hide()
    CapsWasOn := on
}

; The 150 ms Caps Lock check runs only while the guard is on (v3.37.1)
CapsTimer() {
    SetTimer CheckCaps, CapsGuard ? 150 : 0
    if !CapsGuard
        CheckCaps()
}

ToggleCapsGuard(*) {
    global CapsGuard
    CapsGuard := !CapsGuard
    try WinMenu.ToggleCheck(CAPS_MENU)
    try DirCreate DataDir
    TryIniWrite(CapsGuard ? "1" : "0", LastUsedFile, "Caps", "Guard")
    CapsTimer()
    Activity("Caps Lock guard " (CapsGuard ? "on" : "off"))
    Tip("Caps Lock guard " (CapsGuard ? "ON" : "OFF"), 1500, true)
}


; =====================================================================
;  TASKBAR CLOCK  -  bottom-left of the main monitor  (v3.32.0)
;  Windows 11 can't move its own clock, so Watchlog shows one on the
;  left end of the taskbar: 24-hour time with seconds, the date under it.
;  Clicks go straight through it to the taskbar. It follows the taskbar's
;  light/dark colour, puts itself back on top when the taskbar is clicked,
;  and hides while a full-screen window covers that monitor.
;  On/off: tray > Windows > Clock (this PC). settings.ini [Clock]:
;  Seconds=yes  Date=yes  Monitor=main (or a number)  OffsetX=0  OffsetY=0
;  (nudge it right/down in pixels, e.g. if it covers the Widgets button).
; =====================================================================
ClockStart() {
    global ClockGui, ClockTime, ClockDate, ClockLast, ClockGeo, ClockDark
    if !ClockOn {
        ClockStop()
        return
    }
    if IsObject(ClockGui)
        return
    ClockLast := "", ClockGeo := "", ClockDark := -1
    ; layered + click-through (WS_EX_LAYERED 0x80000 | WS_EX_TRANSPARENT 0x20), no taskbar button, never takes focus
    ClockGui := Gui("+AlwaysOnTop -Caption +ToolWindow -DPIScale +E0x80020 +E0x08000000", "Watchlog clock")
    ClockGui.MarginX := 0, ClockGui.MarginY := 0
    ClockGui.SetFont("s9", "Segoe UI")
    ClockTime := ClockGui.AddText("x0 y0 w10 h10 Center BackgroundTrans", "")
    ClockDate := ClockGui.AddText("x0 y0 w10 h10 Center BackgroundTrans", "")
    ClockPlace(true)
    ClockTick()
    SetTimer ClockTick, 250
    Activity("Taskbar clock on")
}

ClockStop() {
    global ClockGui
    SetTimer ClockTick, 0
    if IsObject(ClockGui) {
        try ClockGui.Destroy()
        ClockGui := ""
    }
}

; settings.ini [Clock] Seconds= / Date=  (both on unless set to no)
ClockOpt(key) => !RegExMatch(StrLower(Trim(CfgRead("Clock", key, "yes"))), "^(no|off|0|false)$")

; The monitor it sits on: [Clock] Monitor= a number, or the main one
ClockMonitor() {
    m := Trim(CfgRead("Clock", "Monitor", "main"))
    if IsInteger(m) && m >= 1 && m <= MonitorGetCount()
        return Integer(m)
    return MonitorGetPrimary()
}

; Sizes and places the clock on the taskbar of its monitor. force = always
; move it; otherwise only when the screen or taskbar changed.
ClockPlace(force := false) {
    global ClockGeo, ClockDark
    if !IsObject(ClockGui)
        return
    n := ClockMonitor()
    MonitorGet n, &l, &t, &r, &b
    MonitorGetWorkArea n, &wl, &wt, &wr, &wb
    s := A_ScreenDPI / 96
    tbH := b - wb                                ; the taskbar's height when it's at the bottom
    if tbH < 24 * s || tbH > 200 * s
        tbH := Round(48 * s)                      ; taskbar hidden or elsewhere: a normal taskbar's height
    dx := 0, dy := 0
    try dx := Integer(CfgRead("Clock", "OffsetX", "0"))
    try dy := Integer(CfgRead("Clock", "OffsetY", "0"))
    dark := ClockTaskbarDark()
    geo := n "," l "," b "," tbH "," dx "," dy "," A_ScreenDPI "," ClockOpt("Date") "," ClockOpt("Seconds")
    if !force && geo = ClockGeo && dark = ClockDark
        return
    ClockGeo := geo
    if dark != ClockDark {
        ClockDark := dark
        ClockGui.BackColor := dark ? "1C1C1C" : "EEEEEE"
        ClockTime.SetFont(dark ? "cFFFFFF" : "c000000")
        ClockDate.SetFont(dark ? "cFFFFFF" : "c000000")
    }
    w := Round(84 * s)
    lineH := Round(17 * s)
    if ClockOpt("Date") {
        top := (tbH - 2 * lineH) // 2
        ClockTime.Move(0, top, w, lineH)
        ClockDate.Move(0, top + lineH, w, lineH)
        ClockDate.Visible := true
    } else {
        ClockTime.Move(0, (tbH - lineH) // 2, w, lineH)
        ClockDate.Visible := false
    }
    ClockGui.Show("NA x" (l + Round(6 * s) + dx) " y" (b - tbH + dy) " w" w " h" tbH)
    try WinSetTransparent 255, "ahk_id " ClockGui.Hwnd
}

; True when the taskbar is dark (Settings > Personalization > Colors > Windows mode)
ClockTaskbarDark() {
    try return RegRead("HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "SystemUsesLightTheme") = 0
    return false
}

ClockTick() {
    global ClockLast, ClockHidden
    if !IsObject(ClockGui)
        return
    now := FormatTime(, ClockOpt("Seconds") ? "HH:mm:ss" : "HH:mm")
    if now = ClockLast
        return
    ClockLast := now
    ClockTime.Text := now
    if ClockOpt("Date")
        ClockDate.Text := FormatTime(, "ddd MMM d")
    ; every 5 seconds: has the screen, taskbar or light/dark changed?
    if !ClockHidden && (SubStr(A_Sec, 2) = "0" || SubStr(A_Sec, 2) = "5")
        ClockPlace()
    ; a full-screen window on this monitor hides it, like the taskbar
    full := ClockFullScreen()
    if full != ClockHidden {
        ClockHidden := full
        if full
            ClockGui.Hide()
        else
            ClockPlace(true)
    }
    ; back on top of the taskbar (clicking the taskbar raises it over us)
    if !full
        DllCall("SetWindowPos", "ptr", ClockGui.Hwnd, "ptr", -1, "int", 0, "int", 0, "int", 0, "int", 0, "uint", 0x0013)
}

ClockFullScreen() {
    try {
        a := WinExist("A")
        if !a
            return false
        cls := WinGetClass("ahk_id " a)
        if cls = "Progman" || cls = "WorkerW" || cls = "Shell_TrayWnd" || cls = "Shell_SecondaryTrayWnd"
            return false
        n := ClockMonitor()
        MonitorGet n, &l, &t, &r, &b
        WinGetPos &x, &y, &w, &h, "ahk_id " a
        return x <= l && y <= t && x + w >= r && y + h >= b
    }
    return false
}

ToggleClock(*) {
    global ClockOn
    ClockOn := !ClockOn
    try WinMenu.ToggleCheck(CLOCK_MENU)
    try DirCreate DataDir
    TryIniWrite(ClockOn ? "1" : "0", LastUsedFile, "Clock", "Show")
    if ClockOn
        ClockStart()
    else {
        ClockStop()
        Activity("Taskbar clock off")
    }
    Tip("Taskbar clock " (ClockOn ? "ON" : "OFF"), 1500, true)
}


; =====================================================================
;  HIDE TASKBAR PREVIEWS  (v3.32.0)
;  The little window pictures that pop up over the taskbar when the mouse
;  rests on a button. Windows 11 ignores the old registry tweak and the
;  policy is locked, so Watchlog hides the pop-up the moment it shows.
;  Which windows count as previews: settings.ini [Taskbar]
;  PreviewClasses=TaskListThumbnailWnd (more can be added, | between).
;  Any OTHER pop-up Windows shows near the taskbar is written to the
;  Activity log once ("Taskbar pop-up seen: class ...") so its class can
;  be added there without a new version. On/off: tray > Windows (this PC).
; =====================================================================
PreviewStart() {
    global PreviewHook, PreviewCB, PreviewSeen
    if !PreviewHideOn {
        PreviewStop()
        return
    }
    SetTimer PreviewPoll, 150     ; v3.37.1: only runs while hiding is on
    if PreviewHook
        return
    PreviewSeen := Map()
    PreviewCB := CallbackCreate(PreviewEvent, "F", 7)
    ; EVENT_OBJECT_SHOW (0x8002), out of context (0) and not for our own windows (2)
    PreviewHook := DllCall("SetWinEventHook", "uint", 0x8002, "uint", 0x8002, "ptr", 0, "ptr", PreviewCB
        , "uint", 0, "uint", 0, "uint", 0x0002, "ptr")
    if !PreviewHook {
        CallbackFree(PreviewCB), PreviewCB := 0
        Activity("Hide taskbar previews: Windows refused the window watcher, so previews aren't hidden")
        return
    }
    Activity("Hide taskbar previews on (" PreviewClasses().Count " window type" (PreviewClasses().Count = 1 ? "" : "s") ")")
}

PreviewStop() {
    global PreviewHook, PreviewCB
    SetTimer PreviewPoll, 0
    if PreviewHook
        DllCall("UnhookWinEvent", "ptr", PreviewHook)
    if PreviewCB
        CallbackFree(PreviewCB)
    PreviewHook := 0, PreviewCB := 0
}

PreviewClasses() {
    static cache := "", raw := "-"
    v := Trim(CfgRead("Taskbar", "PreviewClasses", "TaskListThumbnailWnd"))
    if v == raw
        return cache
    raw := v, cache := Map()
    cache.CaseSense := false
    for c in StrSplit(v, "|")
        if Trim(c) != ""
            cache[Trim(c)] := true
    return cache
}

PreviewEvent(hook, event, hwnd, idObject, idChild, thread, time) {
    Critical
    if idObject != 0 || !hwnd
        return
    try {
        cls := WinGetClass("ahk_id " hwnd)
        if PreviewClasses().Has(cls) {
            DllCall("ShowWindow", "ptr", hwnd, "int", 0)      ; SW_HIDE
            return
        }
        ; anything else explorer shows while the mouse is on the taskbar: note its class once
        if PreviewSeen.Has(cls) || WinGetProcessName("ahk_id " hwnd) != "explorer.exe"
            return
        CoordMode "Mouse", "Screen"
        MouseGetPos &mx, &my, &under
        ucls := WinGetClass("ahk_id " under)
        if ucls = "Shell_TrayWnd" || ucls = "Shell_SecondaryTrayWnd" || ucls = cls {
            PreviewSeen[cls] := true
            Activity("Taskbar pop-up seen: class " cls " (if this was the preview, add it to settings.ini [Taskbar] PreviewClasses=)")
        }
    }
}

TogglePreviewHide(*) {
    global PreviewHideOn
    PreviewHideOn := !PreviewHideOn
    try WinMenu.ToggleCheck(PREVIEW_MENU)
    try DirCreate DataDir
    TryIniWrite(PreviewHideOn ? "1" : "0", LastUsedFile, "Taskbar", "HidePreviews")
    if PreviewHideOn
        PreviewStart()
    else {
        PreviewStop()
        Activity("Hide taskbar previews off")
    }
    Tip("Taskbar previews " (PreviewHideOn ? "HIDDEN" : "back on"), 1500, true)
}


; =====================================================================
;  INCIDENT REPORTS  -  Ctrl+Alt+Shift+N  (v3.33.0)
;  "Report opened on behalf of Security" incidents, built off the daily
;  log that is open. The reports are lines in incidents.txt (beside
;  templates.txt):  Name = Incident Type | Specific | Category | Risk | Executive Brief
;  Pick one (type the first letters, Enter), fill any {boxes}, and Watchlog
;  clicks Create Incident in the daily log, waits for the Incident File
;  window, types Incident Type, Specific, Category and Risk (each + Enter),
;  Custom 3 (the daily log's Reference) and the Executive Brief, then clicks
;  into Secondary Operator and stops there for you to type your supervisor.
;  Dates, Narrative, Checklist, Closing Remarks and Save stay yours. An
;  Incident File already in front is filled as it is (no Create click).
;  Teach the spots once per PC: tray > iTrak > Teach the incident report spots.
; =====================================================================
IncidentFields := ["Type", "Specific", "Category", "Risk", "Custom3", "Brief", "Secondary"]
IncidentNames := Map("Type", "Incident Type", "Specific", "Specific", "Category", "Category", "Risk", "Risk Classification"
    , "Custom3", "Custom 3", "Brief", "Executive Brief", "Secondary", "Secondary Operator")
IncidentPickWin := ""

IncidentWins() {
    SetTitleMatchMode 2
    m := Map()
    spec := Trim(CfgRead("ITrak", "IncidentWindow", "Incident File ahk_exe wfica32.exe"))
    for h in WinGetList(spec)
        m[h] := true
    return m
}

; The reports in incidents.txt, as {name, text} (text = everything after =)
LoadIncidents(&problem) {
    list := [], problem := ""
    if !FileExist(IncidentFile) {
        problem := "incidents.txt isn't there. Copy it from the Watchlog zip into`n" HomeDir "`n(beside templates.txt)."
        return list
    }
    try text := FileRead(IncidentFile, "UTF-8")
    catch {
        problem := "Couldn't open incidents.txt (OneDrive may not be running)."
        return list
    }
    for line in StrSplit(text, "`n", "`r") {
        line := Trim(line)
        if line = "" || SubStr(line, 1, 1) = "#"
            continue
        eq := InStr(line, "=")
        if !eq
            continue
        name := Trim(SubStr(line, 1, eq - 1)), right := Trim(SubStr(line, eq + 1))
        if name = "" || SplitTop(right).Length < 5 {
            problem .= 'incidents.txt: "' SubStr(line, 1, 40) '..." needs 5 parts: Type | Specific | Category | Risk | Executive Brief`n'
            continue
        }
        list.Push({name: name, text: right})
    }
    return list
}

; The spots as a Map, or "" when they haven't been taught
IncidentLoad() {
    global ITrakFile
    c := Map()
    try {
        for k in ["CreateX", "CreateY", "DW", "DH", "W", "H"]
            c[k] := Trim(IniRead(ITrakFile, "Incident", k, ""))
        for k in IncidentFields
            for ax in ["X", "Y"]
                c[k ax] := Trim(IniRead(ITrakFile, "Incident", k ax, ""))
    } catch
        return ""
    for k, v in c
        if !IsInteger(v)
            return ""
    return c
}

ShowIncidentPick() {
    global IncidentPickWin
    if IsObject(IncidentPickWin) {
        try WinActivate "ahk_id " IncidentPickWin.gui.Hwnd
        return
    }
    act := WinExist("A")
    incWin := IncidentWins().Has(act) ? act : 0
    dl := 0
    if !incWin {
        ents := EntryWins()
        if ents.Has(act)
            dl := act
        else
            for h in ents {
                dl := h
                break
            }
        if !dl {
            MsgBox "Open the daily log the incident belongs to first (the Daily Log Entry window), then press " HK("incident") " again.", "Incident report", "Icon!"
            return
        }
    }
    list := LoadIncidents(&problem)
    if !list.Length {
        MsgBox (problem != "" ? problem : "incidents.txt has no reports in it.") "`n`nEach report is one line:`nName = Incident Type | Specific | Category | Risk | Executive Brief", "Incident report", "Icon!"
        return
    }
    g := WGui("+AlwaysOnTop +ToolWindow", "Incident report")
    g.SetFont("s10", "Segoe UI")
    g.MarginX := 14, g.MarginY := 12
    g.AddText(, incWin ? "Fills the Incident File in front. Type the first letters, then Enter."
        : "Opens an incident from the daily log and fills it in. Type the first letters, then Enter.")
    ed := g.AddEdit("w420")
    lb := g.AddListBox("w420 r" Min(Max(list.Length, 3), 10))
    g.AddButton("Default w100", "Next").OnEvent("Click", Go)
    g.AddButton("x+8 yp w100", "Cancel").OnEvent("Click", Cancel)
    shown := []
    IncidentPickWin := {gui: g, lb: lb}
    ed.OnEvent("Change", Refill)
    g.OnEvent("Escape", Cancel)
    g.OnEvent("Close", Cancel)
    Refill()
    g.Show()
    if problem != ""
        Tip(problem, 5000, true)

    Refill(*) {
        typed := StrLower(Trim(ed.Text))
        shown := []
        for r in list
            if typed = "" || InStr(StrLower(r.name), typed) = 1
                shown.Push(r)
        for r in list
            if typed != "" && InStr(StrLower(r.name), typed) > 1
                shown.Push(r)
        lb.Delete()
        names := []
        for r in shown
            names.Push(r.name)
        if names.Length {
            lb.Add(names)
            lb.Choose(1)
        }
    }
    Cancel(*) {
        global IncidentPickWin
        IncidentPickWin := ""
        g.Destroy()
    }
    Go(*) {
        global IncidentPickWin
        i := lb.Value
        if !i || i > shown.Length
            return
        r := shown[i]
        IncidentPickWin := ""
        g.Destroy()
        IncidentForm(r, dl, incWin)
    }
}

#HotIf IsObject(IncidentPickWin) && WinActive("ahk_id " IncidentPickWin.gui.Hwnd)
Down:: IncidentPickMove(1)
Up:: IncidentPickMove(-1)
#HotIf

IncidentPickMove(d) {
    lb := IncidentPickWin.lb
    n := SendMessage(0x18B, 0, 0, lb.Hwnd)      ; LB_GETCOUNT
    if n >= 1
        lb.Choose(Max(1, Min(n, lb.Value + d)))
}

; Asks for the {boxes} of the report and Custom 3 when it isn't known
IncidentForm(r, dl, incWin) {
    fields := ParseFields(r.text)
    ref := dl && EntryRefs.Has(dl) ? EntryRefs[dl] : ""
    if !fields.Length && ref != "" {
        IncidentRun(r, FillTemplate(r.text, fields, []), ref, dl, incWin)
        return
    }
    g := WGui("+AlwaysOnTop +ToolWindow", "Incident: " r.name)
    g.SetFont("s10", "Segoe UI")
    g.MarginX := 14, g.MarginY := 12
    ctrls := []
    for f in fields {
        g.AddText(A_Index > 1 ? "y+10" : "", f.label)
        kind := f.HasOwnProp("kind") ? f.kind : ""
        n := f.HasOwnProp("choose") ? f.choose : 1
        rows := f.HasOwnProp("items") ? " r" Min(f.items.Length, 12) : ""
        if kind = "list"
            c := g.AddDropDownList("w420 Choose" n rows, f.items)
        else if f.HasOwnProp("items")
            c := g.AddComboBox("w420 Choose" n rows, f.items)
        else
            c := g.AddEdit("w420", f.HasOwnProp("def") ? f.def : "")
        ctrls.Push(c)
    }
    g.AddText(fields.Length ? "y+10" : "", "Custom 3 (the daily log's Reference; empty = you type it)")
    refBox := g.AddEdit("w420", ref)
    g.AddButton("xm+212 y+14 w100", "Cancel").OnEvent("Click", (*) => g.Destroy())
    g.AddButton("x+8 yp w100 Default", "Fill it in").OnEvent("Click", Ok)
    g.OnEvent("Escape", (*) => g.Destroy())
    g.Show()
    (ctrls.Length ? ctrls[1] : refBox).Focus()

    Ok(*) {
        vals := []
        for c in ctrls
            vals.Push(c.Text)
        out := FillTemplate(r.text, fields, vals)
        cr := Trim(refBox.Text)
        g.Destroy()
        IncidentRun(r, out, cr, dl, incWin)
    }
}

; Clicks Create Incident (unless an Incident File is already in front) and fills it in
IncidentRun(r, out, ref, dl, incWin) {
    global IncidentFields
    sp := IncidentLoad()
    if !sp {
        MsgBox "The incident report spots haven't been taught on this PC yet.`n`nOpen a daily log, then tray > iTrak > Teach the incident report spots.", "Incident report", "Icon!"
        return
    }
    parts := SplitTop(out)
    brief := ""
    loop parts.Length - 4
        brief .= (A_Index > 1 ? "|" : "") parts[A_Index + 4]
    vals := Map("Type", Trim(parts[1]), "Specific", Trim(parts[2]), "Category", Trim(parts[3]), "Risk", Trim(parts[4])
        , "Custom3", ref, "Brief", Trim(brief))
    pause := SpeedMs("ITrak", "Pause", 300, 80)
    CoordMode "Mouse", "Screen"
    MouseGetPos &ox, &oy
    keys := 0, clicks := 0      ; clicks saved (v3.35.5): Create Incident and each box
    if !incWin {
        try WinActivate "ahk_id " dl
        if !WinWaitActive("ahk_id " dl, , 3) {
            Tip("Couldn't bring the daily log to the front. Nothing was clicked.", 4000, true)
            return
        }
        SpeedWait(200, 80)
        if !ITrakSpot(dl, Integer(sp["CreateX"]), Integer(sp["CreateY"]), Integer(sp["DW"]), Integer(sp["DH"]), &x, &y) || !AlertOnScreen(x, y) {
            Tip("The daily log is too small for the Create Incident spot (or off the screen). Stopped.", 4000, true)
            Activity("Incident " r.name ": Create Incident spot outside the daily log window")
            return
        }
        before := IncidentWins()
        MouseMove x, y, 0
        SpeedWait(60, 20)
        Click
        clicks += 1
        wait := Integer(CfgRead("ITrak", "IncidentWait", "10000"))
        deadline := A_TickCount + wait
        while !incWin && A_TickCount < deadline {
            for h in IncidentWins()
                if !before.Has(h)
                    incWin := h
            if !incWin
                Sleep 30
        }
        if !incWin {
            MouseMove ox, oy, 0
            Tip("The Incident File window didn't open. Nothing was filled in.", 4000, true)
            Activity("Incident " r.name ": no new Incident File window within " wait " ms")
            return
        }
        Sleep SpeedMs("ITrak", "IncidentSettle", 900, 250)
    }
    try WinActivate "ahk_id " incWin
    if !WinWaitActive("ahk_id " incWin, , 3) {
        Tip("Couldn't bring the Incident File to the front. Nothing was filled in.", 4000, true)
        return
    }
    w0 := Integer(sp["W"]), h0 := Integer(sp["H"])
    for k in IncidentFields {
        if k != "Secondary" && vals[k] = ""
            continue
        if !ITrakSpot(incWin, Integer(sp[k "X"]), Integer(sp[k "Y"]), w0, h0, &x, &y) || !AlertOnScreen(x, y) {
            Tip("The Incident File is too small for the " IncidentNames[k] " spot. Stopped.", 4000, true)
            Activity("Incident " r.name ": stopped before " k " (spot outside the window)")
            return
        }
        if !WinActive("ahk_id " incWin) {
            Tip("iTrak lost the front. Stopped before " IncidentNames[k] ".", 3000, true)
            Activity("Incident " r.name ": stopped before " k " (window lost the front)")
            return
        }
        MouseMove x, y, 0
        SpeedWait(60, 20)
        Click
        clicks += 1
        Sleep pause
        if k = "Secondary"
            break                       ; the cursor waits there for your supervisor
        if k = "Brief" {
            Paste(vals[k], true)
            keys += StrLen(vals[k]) + 1
        } else if k = "Custom3" {
            EntryType vals[k]
            keys += StrLen(vals[k]) + 1
        } else {
            EntryType vals[k]
            SpeedWait(250, 120)         ; let the list narrow down to the one option
            SendInput "{Enter}"
            keys += 5
            if k = "Type"
                SpeedWait(400, 150)     ; Specific's list follows the Incident Type
        }
        SpeedWait(150, 50)
    }
    MouseMove ox, oy, 0
    Tip("Incident filled in: type your supervisor in Secondary Operator, set the dates, check it and Save.", 5000, true)
    Activity("Incident " r.name ": filled in (" keys " keystrokes and " clicks " clicks counted as saved; speed " SpeedLevel() ")")
    CountSaved("log", keys, "Incident: " r.name, clicks)
    Journal("Incident: " r.name, "Incident Type: " vals["Type"] "`nSpecific: " vals["Specific"] "`nCategory: " vals["Category"]
        . "`nRisk: " vals["Risk"] "`nCustom 3: " vals["Custom3"] "`nExecutive Brief: " vals["Brief"], keys)
}

TeachIncident() {
    global TeachBusy
    if TeachBusy
        return
    TeachBusy := true
    try TeachIncidentRun()
    catch as err
        MsgBox "Teach incident report spots stopped: " err.Message, "Teach incident report spots", "Icon!"
    TeachBusy := false
}

TeachIncidentRun() {
    global ITrakFile, IncidentFields
    if !EntryWin() {
        MsgBox "Open a daily log in iTrak first (the Daily Log Entry window with its Create Incident button), then run this again.", "Teach incident report spots", "Icon!"
        return
    }
    if MsgBox("Two parts. First hover over the daily log's Create Incident button and press F8 (or Ctrl+Alt+Shift+A). Then you click Create Incident yourself, and in the empty Incident File you hover over each box Watchlog fills and press F8. Nothing is clicked or typed for you while teaching (Ctrl+Alt+Esc cancels).`n`nStart?", "Teach incident report spots", "YesNo Icon?") != "Yes"
        return
    total := IncidentFields.Length + 1
    if !TeachWait("1 of " total "`nHover over Create Incident on the daily log and press F8   (do NOT click it)   (Ctrl+Alt+Esc cancels)")
        return
    CoordMode "Mouse", "Screen"
    MouseGetPos , , &h
    dl := EntryWins().Has(h) ? h : EntryWin()
    if !dl || !ITrakPoint(dl, &cx0, &cy0) {
        MsgBox "That spot isn't inside the Daily Log Entry window. Nothing saved. Try again.", "Teach incident report spots", "Icon!"
        return
    }
    WinGetClientPos , , &dw, &dh, "ahk_id " dl
    before := IncidentWins()
    Tip("Now click Create Incident yourself. Waiting for the empty Incident File (2 minutes)...", 0, true)
    inc := 0, deadline := A_TickCount + 120000
    while !inc && A_TickCount < deadline {
        for w in IncidentWins()
            if !before.Has(w)
                inc := w
        if !inc
            Sleep 200
    }
    Tip("")
    if !inc {
        MsgBox "No new Incident File window opened. Nothing saved. (If its title doesn't start with Incident File, set settings.ini [ITrak] IncidentWindow=.)", "Teach incident report spots", "Icon!"
        return
    }
    Sleep 800
    pts := Map()
    for i, k in IncidentFields {
        if !TeachWait((i + 1) " of " total "`nHover over the " IncidentNames[k] " box in the Incident File and press F8   (do NOT click it)   (Ctrl+Alt+Esc cancels)")
            return
        if !ITrakPoint(inc, &x, &y) {
            MsgBox "That spot isn't inside the Incident File window. Nothing saved. Try again.", "Teach incident report spots", "Icon!"
            return
        }
        pts[k] := [x, y]
    }
    WinGetClientPos , , &iw, &ih, "ahk_id " inc
    try {
        IniWrite cx0, ITrakFile, "Incident", "CreateX"
        IniWrite cy0, ITrakFile, "Incident", "CreateY"
        IniWrite dw, ITrakFile, "Incident", "DW"
        IniWrite dh, ITrakFile, "Incident", "DH"
        for k in IncidentFields {
            IniWrite pts[k][1], ITrakFile, "Incident", k "X"
            IniWrite pts[k][2], ITrakFile, "Incident", k "Y"
        }
        IniWrite iw, ITrakFile, "Incident", "W"
        IniWrite ih, ITrakFile, "Incident", "H"
    } catch {
        MsgBox "Couldn't save the spots to " ITrakFile, "Teach incident report spots", "Icon!"
        return
    }
    Activity("iTrak: incident report spots taught (daily log " dw "x" dh ", Incident File " iw "x" ih ")")
    MsgBox "Saved. With a daily log open, " HK("incident") " now opens and fills an incident report.`n`nYou can close this empty Incident File without saving. Keep the windows the same size they are now.", "Teach incident report spots"
}


; =====================================================================
;  AUDITS  -  ;audit fills the iTrak Audit window  (v3.34.0)
;  An audit isn't a daily log: it's its own window ("Audit - GA...").
;  You open the audit yourself and pick the employee on its Audit tab
;  (copying their number), then type ;audit. The form fills the Employee #
;  from the copy and picks Area Audited from the Employee type. Enter
;  clicks the Detail tab (v3.34.1) and fills it: Console # (the monitor), Area Audited, Audit End
;  (the form's To time) and Audit Remarks (the wording), then clicks your
;  taught route to put yourself in Requested By. Audit Start (iTrak sets
;  it to Now), Review Method, Section and Save are left to you.
;  The templates.txt line ends with  >> audit | Area | Console # | End time
;  v3.40.1: the form has no To box. {To: after From} is From + AuditMinutes
;  (20), and Audit End is typed as Start's date and time + 20 minutes.
;  Teach the spots once per PC: tray > iTrak > Teach the audit spots.
;  Spots are kept in itrak.ini [Audit] (numbers only, this PC only).
; =====================================================================
; v3.35.0: Audit Start is typed too (the form's From), so Start to End is
; exactly 20:00. "Start" is optional in itrak.ini: spots taught before
; v3.35.0 still work (Start is skipped; tray > iTrak > Teach the audit Start spot).
AuditFields := ["Detail", "Console", "Area", "Start", "End", "Remarks"]
AuditNames := Map("Detail", "the Detail tab (top left)", "Console", "Console #", "Area", "Area Audited drop-down", "Start", "the time in Audit Start", "End", "the time in Audit End", "Remarks", "Audit Remarks")

; The open Audit windows (newest in front first)
AuditWins() {
    spec := Trim(CfgRead("ITrak", "AuditWindow", "^Audit - "))
    list := []
    SetTitleMatchMode "RegEx"
    try {
        for h in WinGetList(spec) {
            exe := ""
            try exe := WinGetProcessName("ahk_id " h)
            if StrLower(exe) = "wfica32.exe"
                list.Push(h)
        }
    }
    SetTitleMatchMode 2
    return list
}

; The spots as a Map (with "route" = an array of {x, y, n}), or "" when not taught
AuditLoad() {
    global ITrakFile, AuditFields
    c := Map()
    try {
        for k in ["W", "H"]
            c[k] := Trim(IniRead(ITrakFile, "Audit", k, ""))
        for k in AuditFields
            for ax in ["X", "Y"] {
                v := Trim(IniRead(ITrakFile, "Audit", k ax, ""))
                if k = "Start" && v = ""
                    continue            ; taught before v3.35.0: Start is skipped
                c[k ax] := v
            }
        route := Trim(IniRead(ITrakFile, "Audit", "Route", ""))
    } catch
        return ""
    for k, v in c
        if !IsInteger(v)
            return ""
    pts := []
    for p in StrSplit(route, ";") {
        a := StrSplit(p, ",")
        if a.Length = 3 && IsInteger(a[1]) && IsInteger(a[2]) && IsInteger(a[3])
            pts.Push({x: Integer(a[1]), y: Integer(a[2]), n: Integer(a[3])})
    }
    c["route"] := pts
    return c
}

; "22:36" -> a full time stamp (today's date, seconds 00), or "" if not a time
AuditStamp(hhmm) {
    if !RegExMatch(hhmm, "^(\d{1,2}):(\d{2})$", &m)
        return ""
    ts := FormatTime(, "yyyyMMdd") Format("{:02}{:02}00", m[1], m[2])
    d := DateDiff(ts, A_Now, "Hours")
    if d < -12
        ts := DateAdd(ts, 1, "Days")
    else if d > 12
        ts := DateAdd(ts, -1, "Days")
    return ts
}

; Types a time stamp into iTrak's Audit Start/End date-time box (v3.35.0).
; v3.34.x selected all and typed "Nov 05 2026 10:36:00 PM" in one go. A
; date-time box like this one takes each part (month, day, year, hour,
; minute, second, AM/PM) in its own little box and ignores letters such as
; "Nov", so the month stayed on its old value (October) every time.
; Now each part is typed on its own (Jakob, Nov 5: clicking the box
; highlights the month alone; the arrow keys move between parts): Left x8
; goes back to the month, Right moves along to the part, and only numbers
; (and A or P) are typed. The Left presses come before every part, so it
; works whether or not the box jumps to the next part by itself.
; settings.ini [ITrak] AuditTimeParts= the parts left to right (FormatTime
; codes, "t" = A or P). Set it to off to go back to the v3.34 way
; (Ctrl+A and AuditEndFormat typed in one go).
; Returns the text for the journal, like "Nov 05 2026 10:36:00 PM".
AuditTypeTime(ts) {
    shown := FormatTime(ts, Trim(CfgRead("ITrak", "AuditEndFormat", "MMM dd yyyy hh:mm:ss tt")))
    parts := Trim(CfgRead("ITrak", "AuditTimeParts", "MM dd yyyy hh mm ss t"))
    if parts = "" || StrLower(parts) = "off" {
        SendInput "^a"
        Sleep 60
        EntryType shown
        return shown
    }
    gap := SpeedMs("ITrak", "AuditTimePause", 80, 30)
    for i, code in StrSplit(RegExReplace(parts, "\s+", " "), " ") {
        SendInput "{Left 8}"            ; to the month, whichever part a click or auto-advance left us on
        Sleep gap
        if i > 1 {
            SendInput "{Right " (i - 1) "}"
            Sleep gap
        }
        EntryType FormatTime(ts, code)
        Sleep gap
    }
    return shown
}

; Fills the Audit window. False (so the wording is pasted where you were
; instead) when no Audit window is open or the spots aren't taught.
AuditFill(title, syn, area, console, endTime, startTime := "") {
    global AuditFields
    sp := AuditLoad()
    if !sp {
        Tip("The audit spots aren't taught on this PC yet (tray > iTrak > Teach the audit spots).`nThe wording was pasted instead.", 6000, true)
        return false
    }
    act := WinExist("A")
    wins := AuditWins()
    win := 0
    for h in wins
        if h = act
            win := h
    if !win && wins.Length
        win := wins[1]
    if !win {
        Tip("No Audit window is open, so the wording was pasted instead.`nOpen the audit first, then type `;audit.", 6000, true)
        return false
    }
    ; let go of Shift/Ctrl/Alt first so a click isn't a Shift+click
    held := A_TickCount + 400
    while A_TickCount < held && (GetKeyState("Ctrl", "P") || GetKeyState("Alt", "P") || GetKeyState("Shift", "P"))
        Sleep 10
    try WinActivate "ahk_id " win
    if !WinWaitActive("ahk_id " win, , 3) {
        Tip("Couldn't bring the Audit window to the front. Nothing was filled in.", 4000, true)
        return true
    }
    SpeedWait(200, 80)
    ; Start and End: the form's From and To (seconds 00), so the Duration is
    ; exactly 20:00 with the usual From now / To now+20 (v3.35.0). An older
    ; templates.txt line without {From} types End only, from now.
    endTs := AuditStamp(endTime)
    startTs := AuditStamp(startTime)
    ; v3.40.1: End is always AuditMinutes (20) after Start, worked out from
    ; Start's full date and time, so an audit that starts before midnight
    ; ends on the next day
    if startTs != ""
        endTs := DateAdd(startTs, AuditMinutes(), "Minutes")
    vals := Map("Detail", "tab", "Console", console, "Area", area, "Start", startTs, "End", endTs, "Remarks", syn)
    ; v3.35.2: a PC taught before v3.35.0 has no Start spot. The 6-second tip
    ; was easy to miss while the fill ran (Jakob, Nov 6: "doesn't set the
    ; start time"), so it now asks at the end and types Start straight after.
    startSkipped := false
    if startTs != "" && !sp.Has("StartX") {
        vals["Start"] := ""
        startSkipped := true
        Activity("Audit: Start not typed (spot not taught yet)")
    }
    shownTimes := Map()
    pause := SpeedMs("ITrak", "Pause", 300, 80)
    CoordMode "Mouse", "Screen"
    MouseGetPos &ox, &oy
    w0 := Integer(sp["W"]), h0 := Integer(sp["H"])
    keys := 0, clicks := 0, done := []      ; clicks saved (v3.35.5): each box and Requested By click
    for k in AuditFields {
        if vals[k] = "" || !sp.Has(k "X")
            continue
        if !ITrakSpot(win, Integer(sp[k "X"]), Integer(sp[k "Y"]), w0, h0, &x, &y) || !AlertOnScreen(x, y) {
            Tip("The Audit window is too small for the " AuditNames[k] " spot. Stopped.", 4000, true)
            Activity("Audit: stopped before " k " (spot outside the window)")
            return true
        }
        if !WinActive("ahk_id " win) {
            Tip("iTrak lost the front. Stopped before " AuditNames[k] ".", 3000, true)
            Activity("Audit: stopped before " k " (window lost the front)")
            return true
        }
        MouseMove x, y, 0
        SpeedWait(60, 20)
        Click
        clicks += 1
        Sleep pause
        if k = "Detail" {
            ; you're still on the Audit tab after picking the employee (v3.34.1)
            Sleep SpeedMs("ITrak", "AuditTabWait", 500, 150)
            continue
        }
        if k = "Remarks" {
            Paste(vals[k], true)
            keys += StrLen(vals[k]) + 1
        } else if k = "Area" {
            ; v3.35.0: clear the box first, and wait longer before Enter.
            ; Jakob got Pit 1 for Pit 2: iTrak's list still has Pit 1, and over
            ; Citrix Enter came while the list was still on "Pit " (first match
            ; Pit 1). [ITrak] AuditAreaWait= ms (was 250).
            ; v3.35.2: iTrak's list says "Pit #2", not "Pit 2", so typing
            ; "Pit 2" stopped matching at the 2 and left Pit #1 (Jakob, Nov 6).
            ; AuditAreaText() types the name the way iTrak's list has it.
            typed := AuditAreaText(vals[k])
            SendInput "^a"
            Sleep 60
            EntryType typed
            Sleep SpeedMs("ITrak", "AuditAreaWait", 800, 300)     ; floor 300: Pit #1 for Pit #2 came from Enter too soon (v3.38.1)
            SendInput "{Enter}"
            Activity("Audit: Area Audited typed as " typed)
            keys += 5
        } else if k = "Start" || k = "End" {
            shownTimes[k] := AuditTypeTime(vals[k])
            Activity("Audit: " k " typed (" shownTimes[k] ")")
            keys += StrLen(shownTimes[k]) + 1
        } else {
            SendInput "^a"
            Sleep 60
            EntryType vals[k]
            keys += StrLen(vals[k]) + 1
        }
        done.Push(k)
        SpeedWait(150, 50)
    }
    ; Requested By: the taught route of clicks (they can land in pop-up windows)
    route := sp["route"]
    if route.Length {
        ; v3.34.3: quicker again (Jakob: it works but was slow): 500 ms between
        ; clicks, 200 ms more before a double-click.
        ; v3.34.2: slower, because Citrix missed the double-click on the name
        ; (the list may still be loading, and a fast double-click can be
        ; seen as one click). Each click waits AuditRoutePause after the one
        ; before; a double-click waits AuditDoubleWait more first.
        rp := SpeedMs("ITrak", "AuditRoutePause", 500, 200)
        dw := SpeedMs("ITrak", "AuditDoubleWait", 200, 80)
        gap := Integer(CfgRead("ITrak", "AuditDoubleGap", "120"))
        WinGetClientPos &cx, &cy, , , "ahk_id " win
        for p in route {
            x := cx + p.x, y := cy + p.y
            if !AlertOnScreen(x, y) {
                Tip("Requested By click " A_Index " is off the screen. Stopped there.", 4000, true)
                Activity("Audit: Requested By route stopped at click " A_Index " (off the screen)")
                break
            }
            MouseMove x, y, 0
            SpeedWait(150, 50)
            if p.n = 2 {
                Sleep dw
                MouseMove x + 1, y, 0           ; a small move so Citrix sees the mouse over the row
                Sleep 60
                MouseMove x, y, 0
                Sleep 60
                loop 2 {
                    Click "Down"
                    Sleep 40
                    Click "Up"
                    if A_Index = 1
                        Sleep gap
                }
            } else {
                Click "Down"
                Sleep 40
                Click "Up"
            }
            Activity("Audit: Requested By click " A_Index " (" (p.n = 2 ? "double" : "single") ")")
            clicks += 1     ; a double-click counts as one (was 2 keystrokes before v3.35.5)
            Sleep rp
        }
    }
    MouseMove ox, oy, 0
    if startSkipped && AuditAskStart(win, startTs) {
        shownTimes["Start"] := FormatTime(startTs, Trim(CfgRead("ITrak", "AuditEndFormat", "MMM dd yyyy hh:mm:ss tt")))
        MouseMove ox, oy, 0
    }
    Tip("Audit filled in: check it, then Save.", 4000, true)
    Activity("Audit filled in (" keys " keystrokes and " clicks " clicks counted as saved; Requested By route " route.Length " clicks; speed " SpeedLevel() ")")
    CountSaved("log", keys, title, clicks)
    Journal(title, "Console #: " console "`nArea Audited: " area (shownTimes.Has("Start") ? "`nAudit Start: " shownTimes["Start"] : "") "`nAudit End: " (shownTimes.Has("End") ? shownTimes["End"] : "") "`nAudit Remarks: " syn, keys)
    return true
}

; "Pit 2" -> "Pit #2", the way iTrak's Area Audited list writes it (v3.35.2).
; settings.ini [ITrak] AuditPitText= the iTrak name ({n} = the pit number,
; default "Pit #{n}"); set it to  Pit {n}  if iTrak ever drops the #.
; Every other area is typed as it is.
AuditAreaText(area) {
    if !RegExMatch(area, "i)^Pit\s*#?\s*(\d+)$", &m)
        return area
    fmt := Trim(CfgRead("ITrak", "AuditPitText", "Pit #{n}"))
    return StrReplace(fmt = "" ? "Pit #{n}" : fmt, "{n}", m[1])
}

; Audit Start isn't taught (v3.35.2): asks once at the end of ;audit, teaches
; the one spot, then types Start into the audit that's open. True if typed.
AuditAskStart(win, startTs) {
    if MsgBox("Audit Start was left as iTrak set it, because its spot isn't taught on this PC yet.`n`nTeach it now? Hover over the time in Audit Start and press F8 (one spot). Watchlog then types the Start time for this audit and every one after.", "Audit Start", "YesNo Icon?") != "Yes" {
        Tip("Start not typed. Tray > iTrak > Teach the audit Start spot any time.", 5000, true)
        return false
    }
    if !TeachAuditStart(true)
        return false
    sp := AuditLoad()
    if !sp || !sp.Has("StartX") || !WinExist("ahk_id " win)
        return false
    try WinActivate "ahk_id " win
    if !WinWaitActive("ahk_id " win, , 3)
        return false
    Sleep 200
    if !ITrakSpot(win, Integer(sp["StartX"]), Integer(sp["StartY"]), Integer(sp["W"]), Integer(sp["H"]), &x, &y) || !AlertOnScreen(x, y)
        return false
    CoordMode "Mouse", "Screen"
    MouseMove x, y, 0
    SpeedWait(60, 20)
    Click
    Sleep SpeedMs("ITrak", "Pause", 300, 80)
    shown := AuditTypeTime(startTs)
    Activity("Audit: Start typed after teaching (" shown ")")
    return true
}

; One spot only: the time in Audit Start (v3.35.0), for a PC that taught the
; audit spots before Start was typed. Keep the Audit window the size it was.
TeachAuditStart(quiet := false) {
    global TeachBusy, ITrakFile
    if TeachBusy
        return false
    TeachBusy := true
    ok := false
    try {
        sp := AuditLoad()
        if !sp {
            MsgBox "Teach the audit spots first (tray > iTrak > Teach the audit spots). That one includes Audit Start.", "Teach the audit Start spot", "Icon!"
        } else if !AuditWins().Length {
            MsgBox "Open a new audit in iTrak first (its window title starts with Audit -), on the Detail tab, then run this again.", "Teach the audit Start spot", "Icon!"
        } else if TeachWait("Hover over the time in Audit Start and press F8   (do NOT click it)   (Ctrl+Alt+Esc cancels)") {
            CoordMode "Mouse", "Screen"
            MouseGetPos , , &h
            win := 0
            for w in AuditWins()
                if w = h
                    win := w
            if !win
                win := AuditWins()[1]
            if !ITrakPoint(win, &x, &y) {
                MsgBox "That spot isn't inside the Audit window. Nothing saved. Try again.", "Teach the audit Start spot", "Icon!"
            } else {
                IniWrite x, ITrakFile, "Audit", "StartX"
                IniWrite y, ITrakFile, "Audit", "StartY"
                Activity("iTrak: audit Start spot taught")
                ok := true
                if !quiet
                    MsgBox "Saved. `;audit now types Audit Start (the form's From) as well as Audit End, so the Duration is exactly 20:00.", "Teach the audit Start spot"
            }
        }
    } catch as err
        MsgBox "Teach the audit Start spot stopped: " err.Message, "Teach the audit Start spot", "Icon!"
    TeachBusy := false
    return ok
}

TeachAudit() {
    global TeachBusy
    if TeachBusy
        return
    TeachBusy := true
    try TeachAuditRun()
    catch as err
        MsgBox "Teach audit spots stopped: " err.Message, "Teach audit spots", "Icon!"
    TeachBusy := false
}

; Like TeachWait, for the Requested By route: F8 = one click here (1),
; Shift+F8 = a double-click here (2), F9 = finished (3), Ctrl+Alt+Esc or
; 3 minutes = cancel (0)
TeachRouteWait(msg) {
    Tip(msg, 0, true)
    KeyWait "F8"
    KeyWait "F9"
    stop := A_TickCount + 180000
    r := 0
    while A_TickCount < stop {
        if GetKeyState("F8", "P") {
            r := GetKeyState("Shift", "P") ? 2 : 1
            break
        }
        if GetKeyState("F9", "P") {
            r := 3
            break
        }
        if GetKeyState("Esc", "P") && GetKeyState("Ctrl", "P") && GetKeyState("Alt", "P")
            break
        Sleep 30
    }
    Tip("")
    KeyWait "F8", "T2"
    KeyWait "F9", "T2"
    if !r
        Tip("Teaching cancelled. Nothing saved.", 3000, true)
    return r
}

TeachAuditRun() {
    global ITrakFile, AuditFields
    wins := AuditWins()
    if !wins.Length {
        MsgBox "Open a new audit in iTrak first (its window title starts with Audit -), on the Detail tab, then run this again.", "Teach audit spots", "Icon!"
        return
    }
    if MsgBox("Two parts, on a new audit's Detail tab.`n`n1. Hover over the Detail tab (top left), Console #, the Area Audited drop-down (the box, not Add), the time in Audit Start, the time in Audit End, and Audit Remarks, pressing F8 over each. Nothing is clicked for you.`n`n2. Your route to put yourself in Requested By: before EACH click, hover over the spot and press F8 (Shift+F8 if it's a double-click), then do that click yourself. Press F9 when your name is in.`n`nCtrl+Alt+Esc cancels. Start?", "Teach audit spots", "YesNo Icon?") != "Yes"
        return
    total := AuditFields.Length
    pts := Map(), win := 0
    for i, k in AuditFields {
        if !TeachWait("Part 1:  " i " of " total "`nHover over " AuditNames[k] " in the Audit window and press F8   (do NOT click it)   (Ctrl+Alt+Esc cancels)")
            return
        if !win {
            CoordMode "Mouse", "Screen"
            MouseGetPos , , &h
            for w in AuditWins()
                if w = h
                    win := w
            if !win
                win := AuditWins().Length ? AuditWins()[1] : 0
        }
        if !win || !ITrakPoint(win, &x, &y) {
            MsgBox "That spot isn't inside the Audit window. Nothing saved. Try again.", "Teach audit spots", "Icon!"
            return
        }
        pts[k] := [x, y]
    }
    WinGetClientPos &cx, &cy, &cw, &ch, "ahk_id " win
    route := ""
    n := 0
    loop {
        r := TeachRouteWait("Part 2: Requested By, click " (n + 1) "`nHover over the next spot and press F8 (Shift+F8 = double-click), then click it yourself.`nPress F9 when your name is in Requested By.   (Ctrl+Alt+Esc cancels)")
        if !r
            return
        if r = 3
            break
        CoordMode "Mouse", "Screen"
        MouseGetPos &mx, &my
        route .= (route != "" ? ";" : "") (mx - cx) "," (my - cy) "," r
        n++
        if n >= 15 {
            Tip("That's 15 clicks, the most a route can have.", 3000, true)
            break
        }
    }
    try {
        for k in AuditFields {
            IniWrite pts[k][1], ITrakFile, "Audit", k "X"
            IniWrite pts[k][2], ITrakFile, "Audit", k "Y"
        }
        IniWrite cw, ITrakFile, "Audit", "W"
        IniWrite ch, ITrakFile, "Audit", "H"
        IniWrite route, ITrakFile, "Audit", "Route"
    } catch {
        MsgBox "Couldn't save the spots to " ITrakFile, "Teach audit spots", "Icon!"
        return
    }
    Activity("iTrak: audit spots taught (Audit window " cw "x" ch ", Requested By route " n " clicks)")
    MsgBox "Saved (Requested By route: " n " click" (n = 1 ? "" : "s") ").`n`nNow open an audit, pick the employee on its Audit tab and copy their number, then type `;audit. Enter fills the Detail tab; you check it and Save.`n`nKeep the Audit window the same size and in the same place it is now (the Requested By clicks are measured from it).", "Teach audit spots"
}


; =====================================================================
;  AUTOCORRECT IN EVERY PROGRAM  (v3.33.0)
;  The words in autocorrect.txt are fixed as you type anywhere (iTrak in
;  Citrix too), not only in the call pad and the log forms. The fix is
;  typed (backspaces and the right word), never put on the clipboard.
;  Watchlog's own windows keep their own fixing. On/off: tray (this PC);
;  it also follows Settings > Autocorrect on/off. Pause stops it too.
; =====================================================================
AutoEverywhereHere(*) => !WinActive("ahk_pid " DllCall("GetCurrentProcessId"))

AutoEverywhereSync() {
    global AutoHot, AutoHotStamp
    on := AutoEverywhereOn && Cfg["Autocorrect"]
    if on
        LoadAutocorrect()
    AutoCountSync(on)
    stamp := on ? AutoStamp "|" AutoMap.Count : "off"
    if stamp == AutoHotStamp
        return
    AutoHotStamp := stamp
    HotIf AutoEverywhereHere
    gone := []
    for w, r in AutoHot
        if !on || !AutoMap.Has(w)
            gone.Push(w)
    for w in gone {
        try Hotstring(":TSE:" w, , "Off")
        AutoHot.Delete(w)
    }
    if on {
        for w, r in AutoMap {
            if InStr(w, "``") || InStr(w, ":")
                continue
            if AutoHot.Has(w) && AutoHot[w] == r
                continue
            try {
                Hotstring(":TSE:" w, r, "On")
                AutoHot[w] := r
            }
        }
    }
    HotIf
    Activity("Autocorrect in every program: " (on ? AutoHot.Count " words" : "off"))
}

; ---- Autocorrect words in Time saved (v3.36.1) -----------------------
; Jakob (Nov 12): "I have started adding my own custom words to the list to
; save time and I would like that to be reflected". Only words that EXPAND
; count (Jakob, Nov 12: "only expanding words"): the fix has to be at least
; 3 letters longer than what you typed, and only the letters it adds count
; (shrd = Shred-it saves 4 keystrokes). A plain spelling fix (ram = RAM,
; shredit = Shred-it) adds nothing. Each word counts in Time saved and in
; the Shift count as "Autocorrect: <the word you typed>" (the short word
; only, never what you were writing).
AutoGain(typed, rep) => StrLen(rep) - StrLen(typed) >= 3 ? StrLen(rep) - StrLen(typed) : 0

AutoCount(typed, rep) {
    gain := AutoGain(typed, rep)
    if gain > 0
        CountSaved("auto", gain, "Autocorrect: " StrLower(typed))
    return gain
}

; In other programs Windows does the swap through the hotstrings above,
; which can't report back. A quiet key watcher (it sees your own typing
; only, blocks nothing, keeps the last 40 letters in memory and never saves
; them) spots the same words: a word from the list, after a space, Tab,
; Enter or punctuation, typed outside Watchlog's own windows.
AutoCountSync(on) {
    global AutoCountIH, AutoCountBuf
    if on && !IsObject(AutoCountIH) {
        try {
            ih := InputHook("V I1 L0")
            ih.KeyOpt("{Backspace}{Delete}{Left}{Right}{Up}{Down}{Home}{End}{PgUp}{PgDn}{Escape}", "N")
            ih.OnChar := AutoCountChar
            ih.OnKeyDown := AutoCountKey
            ih.Start()
            AutoCountIH := ih
        }
    } else if !on && IsObject(AutoCountIH) {
        try AutoCountIH.Stop()
        AutoCountIH := "", AutoCountBuf := ""
    }
}

; Backspace takes the last letter off (like the hotstrings do); moving the
; cursor starts over, because the letters before it are no longer known
AutoCountKey(ih, vk, sc) {
    global AutoCountBuf
    AutoCountBuf := vk = 8 ? SubStr(AutoCountBuf, 1, -1) : ""
}

AutoCountChar(ih, ch) {
    global AutoCountBuf, AutoCountWin
    w := 0
    try w := WinExist("A")
    if w != AutoCountWin
        AutoCountWin := w, AutoCountBuf := ""
    if ch = "`r"
        ch := "`n"
    ; Ctrl+key and the like: what's on screen is no longer known
    if Ord(ch) < 32 && ch != "`t" && ch != "`n" {
        AutoCountBuf := ""
        return
    }
    static ends := "-()[]{}':;`"/\,.?! `t`n"
    if InStr(ends, ch) && AutoCountBuf != "" && !A_IsSuspended && AutoHot.Count {
        try {
            if AutoEverywhereHere() && RegExMatch(AutoCountBuf, "([\p{L}\d]+)$", &m) && AutoHot.Has(m[1])
                && (StrLen(AutoCountBuf) < 40 || StrLen(m[1]) < StrLen(AutoCountBuf))
                AutoCount(m[1], AutoHot[m[1]])
        }
    }
    AutoCountBuf := SubStr(AutoCountBuf ch, -40)
}

ToggleAutoEverywhere(*) {
    global AutoEverywhereOn
    AutoEverywhereOn := !AutoEverywhereOn
    try DirCreate DataDir
    TryIniWrite(AutoEverywhereOn ? "1" : "0", LastUsedFile, "Autocorrect", "Everywhere")
    AutoEverywhereSync()
    BuildTrayMenu()
    Tip("Autocorrect in every program " (AutoEverywhereOn ? "ON" : "OFF"), 1500, true)
}

; Settings.ini [Forms] QuickInsert: a form whose boxes are all filled in
; already (no pick list waiting) inserts without showing (v3.33.0)
ToggleQuickInsert(*) {
    Cfg["QuickInsert"] := !Cfg["QuickInsert"]
    TryIniWrite(Cfg["QuickInsert"] ? "yes" : "no", SettingsFile, "Forms", "QuickInsert")
    NoteOwnWrites()
    BuildTrayMenu()
    Tip("Skip forms that are already filled in: " (Cfg["QuickInsert"] ? "ON" : "OFF"), 1500, true)
}

; Taskbar previews that were already showing when the hook missed them (v3.33.0)
PreviewPoll() {
    if !PreviewHideOn
        return
    for cls in PreviewClasses() {
        try {
            for h in WinGetList("ahk_class " cls)
                DllCall("ShowWindow", "ptr", h, "int", 0)
        }
    }
}


; =====================================================================
;  THE EXE: INSTALLING ON THIS PC  (v3.5.0)
;  Watchlog.exe copies itself to %LOCALAPPDATA%\Programs\Watchlog (no
;  administrator rights), adds a Start menu entry and the Start with
;  Windows shortcut, and registers itself under Settings > Apps so it
;  can be removed like any program. Running a newer Watchlog.exe later
;  offers to update the installed copy. Settings, templates and the
;  journal stay where they are (Documents), so uninstalling never
;  deletes anyone's work.
; =====================================================================
#HotIf
IsInstalledCopy() {
    return A_IsCompiled && StrLower(A_ScriptFullPath) = StrLower(INSTALL_EXE)
}

StartupLink() => A_Startup "\Watchlog.lnk"
MenuLink() => A_Programs "\Watchlog.lnk"

; Returns true when this copy installed itself or handed over to the
; installed one, and should exit
CheckInstall() {
    if IsInstalledCopy()
        return false
    if FileExist(INSTALL_EXE) {
        have := RegRead(UNINSTALL_KEY, "DisplayVersion", "")
        if have = "" || VerCompare(VERSION, have) > 0 {
            if MsgBox("Watchlog " (have != "" ? "v" have " " : "") "is installed on this PC. Update it to v" VERSION "?", "Watchlog setup", "YesNo Iconi Default1") = "Yes"
                return InstallSelf(false)
        }
        try Run '"' INSTALL_EXE '"'
        return true
    }
    askedFile := DataDir "\install.ini"
    if IniRead(askedFile, "Install", "Asked", "") = VERSION
        return false
    TryIniWrite(VERSION, askedFile, "Install", "Asked")
    if MsgBox("Install Watchlog on this PC?`n`n"
        . "It adds Watchlog to the Start menu, starts it when Windows starts, and can be removed in Settings > Apps. It doesn't need administrator rights.`n`n"
        . "Your settings and templates go in:`n" HomeDir "`n`n"
        . "No = just run it from where it is this time.", "Watchlog setup", "YesNo Iconi Default1") = "Yes"
        return InstallSelf(true)
    return false
}

InstallSelf(fresh) {
    CloseOtherCopies()
    try DirCreate INSTALL_DIR
    copied := false
    Loop 10 {
        try {
            FileCopy A_ScriptFullPath, INSTALL_EXE, 1
            copied := true
            break
        }
        Sleep 300
    }
    if copied
        ClearDownloadMark(INSTALL_EXE)
    if !copied {
        MsgBox "Watchlog couldn't install itself to:`n" INSTALL_EXE "`n`nIt will keep running from where it is.", "Watchlog setup", "Icon!"
        return false
    }
    try {
        RegWrite "Watchlog", "REG_SZ", UNINSTALL_KEY, "DisplayName"
        RegWrite VERSION, "REG_SZ", UNINSTALL_KEY, "DisplayVersion"
        RegWrite INSTALL_EXE, "REG_SZ", UNINSTALL_KEY, "DisplayIcon"
        RegWrite INSTALL_DIR, "REG_SZ", UNINSTALL_KEY, "InstallLocation"
        RegWrite '"' INSTALL_EXE '" /uninstall', "REG_SZ", UNINSTALL_KEY, "UninstallString"
        RegWrite 1, "REG_DWORD", UNINSTALL_KEY, "NoModify"
        RegWrite 1, "REG_DWORD", UNINSTALL_KEY, "NoRepair"
        RegWrite Integer(FileGetSize(INSTALL_EXE) / 1024), "REG_DWORD", UNINSTALL_KEY, "EstimatedSize"
    }
    SetShortcut(StartupLink(), fresh || FileExist(StartupLink()) != "")
    SetShortcut(MenuLink(), true)
    ; (a fresh install writes no log line yet: the activity log existing would make the new copy think Watchlog ran here before)
    if !fresh
        Activity("Updated the installed copy to v" VERSION " in " INSTALL_DIR)
    try Run '"' INSTALL_EXE '"'
    return true
}

; Closes any other running Watchlog (an older exe being replaced, or the
; script version this exe takes over from)
CloseOtherCopies() {
    hidden := A_DetectHiddenWindows
    DetectHiddenWindows true
    me := ProcessExist()
    for hwnd in WinGetList("ahk_class AutoHotkey") {
        try {
            pid := WinGetPID("ahk_id " hwnd)
            if pid = me
                continue
            if StrLower(WinGetProcessName("ahk_id " hwnd)) = "watchlog.exe" || InStr(WinGetTitle("ahk_id " hwnd), "\Watchlog.ahk") {
                ProcessClose pid
                ProcessWaitClose pid, 3
            }
        }
    }
    DetectHiddenWindows hidden
}

Uninstall() {
    if MsgBox("Remove Watchlog from this PC?`n`nYour settings, templates and shift journal stay in:`n" HomeDir, "Watchlog uninstall", "YesNo Icon? Default2") != "Yes"
        return false
    if MsgBox("Also delete the passwords Watchlog saved on this PC (in Windows Credential Manager)?`n`n"
        . "Yes = delete them`nNo = keep them, in case you install Watchlog again", "Watchlog uninstall", "YesNo Icon? Default2") = "Yes" {
        Loop 9 {
            u := Trim(IniRead(SettingsFile, "Login" A_Index, "User", ""))
            if u != ""
                try CredRemove(u)
        }
    }
    CloseOtherCopies()
    SetShortcut(StartupLink(), false)
    SetShortcut(MenuLink(), false)
    try RegDeleteKey UNINSTALL_KEY
    MsgBox "Watchlog has been removed from this PC.", "Watchlog uninstall", "Iconi"
    if IsInstalledCopy()
        ; run from Temp: Windows won't delete a folder something is working in
        Run A_ComSpec ' /c ping -n 3 127.0.0.1 >nul & rmdir /s /q "' INSTALL_DIR '"', A_Temp, "Hide"
    else if DirExist(INSTALL_DIR)
        try DirDelete INSTALL_DIR, true
    return true
}

SetShortcut(lnk, want) {
    try {
        if !want {
            if FileExist(lnk)
                FileDelete lnk
            return
        }
        FileCreateShortcut INSTALL_EXE, lnk, INSTALL_DIR, lnk = StartupLink() ? "/startup" : "", "Watchlog - log templates"
    } catch as err {
        MsgBox "Watchlog couldn't update the shortcut:`n" lnk "`n`n" err.Message, "Watchlog", "Icon!"
    }
}

; Puts the files built into the exe in the Watchlog folder: templates.txt
; and LaunchWork.bat only when they're missing (they may have been edited),
; the guides every time (so they match the version)
InstallBuiltIns() {
    try DirCreate HomeDir
    try {
        if !FileExist(TemplatesFile)
            FileInstall "templates.txt", TemplatesFile, 0
        if !FileExist(HomeDir "\LaunchWork.bat")
            FileInstall "LaunchWork.bat", HomeDir "\LaunchWork.bat", 0
        FileInstall "README.txt", HomeDir "\README.txt", 1
        FileInstall "QUICK START.txt", HomeDir "\QUICK START.txt", 1
        FileInstall "LICENCE.txt", HomeDir "\LICENCE.txt", 1
    } catch as e {
        Activity("Couldn't put the built-in files in " HomeDir ": " e.Message)
    }
}

; An exe in the team folder (next to the team templates) replaces this one.
; A running exe can be renamed but not overwritten, so this one is moved
; aside as the backup, the new one is copied into its place, and started.
UpdateExeFrom(f, v) {
    tmp := A_Temp "\Watchlog update check.exe"
    ok := false
    try {
        FileCopy f, tmp, true
        ClearDownloadMark(tmp)
        ok := RunWait('"' tmp '" /selftest', , "Hide") = 0
    }
    try FileDelete tmp
    if !ok {
        Activity("Update to v" v " stopped: the team folder's Watchlog.exe didn't start")
        MsgBox "The new Watchlog.exe in the team folder didn't start, so this PC stays on v" VERSION ".`n`nTell whoever looks after the tool.", "Watchlog update", "Icon!"
        return
    }
    backup := DataDir "\Watchlog v" VERSION " (backup).exe"
    moved := false
    try {
        if !DirExist(DataDir)
            DirCreate DataDir
        try FileDelete backup
        FileMove A_ScriptFullPath, backup, 1
        moved := true
        FileCopy f, A_ScriptFullPath, 1
        ClearDownloadMark(A_ScriptFullPath)
    } catch as err {
        if moved
            try FileMove backup, A_ScriptFullPath, 1
        Activity("Update to v" v " failed: " err.Message)
        MsgBox "Couldn't update: " err.Message "`n`nThis PC stays on v" VERSION ".", "Watchlog update", "Icon!"
        return
    }
    if IsInstalledCopy()
        try RegWrite v, "REG_SZ", UNINSTALL_KEY, "DisplayVersion"
    Activity("Updated from v" VERSION " to v" v " from " f " (old copy kept: " backup ")")
    Run '"' A_ScriptFullPath '"'
    ExitApp
}


; =====================================================================
;  TUTORIAL  (first run on a new PC, and tray > Tutorial)
;  A short guided tour with two practice boxes. Nothing typed here goes
;  in the shift journal or the time saved numbers.
; =====================================================================
; Tray menu / home window > About Watchlog: version, owner and the licence
LicenceText() {
    return "WATCHLOG LICENCE`r`n`r`n"
        . COPYRIGHT "`r`n`r`n"
        . "Watchlog (the program and its guides) is not free or open software.`r`n`r`n"
        . "1. You may use Watchlog only with the copyright holder's permission.`r`n`r`n"
        . "2. You may not copy, share, sell, change, decompile, take apart or redistribute Watchlog, in whole or in part, or make anything from it, without the copyright holder's written permission.`r`n`r`n"
        . "3. Permission can be withdrawn at any time. When it is, stop using Watchlog and delete your copies.`r`n`r`n"
        . "4. Watchlog is provided `"as is`", without any warranty. The copyright holder is not liable for any loss or damage from using it. Always check an entry before you save it.`r`n`r`n"
        . "Your own settings, logins and log entries are not part of Watchlog and aren't covered by this licence."
}

ShowAbout() {
    g := WGui(, "About Watchlog")
    g.SetFont("s10", "Segoe UI")
    g.MarginX := 20, g.MarginY := 16
    g.SetFont("s15 bold")
    g.AddText("w520", "Watchlog v" VERSION)
    g.SetFont("s10 norm")
    g.AddText("w520 y+2", VERSION_DATE "`n" COPYRIGHT)
    g.AddEdit("w520 r14 y+12 ReadOnly Multi -WantReturn", LicenceText())
    b := g.AddButton("xm y+14 w100 Default", "Close")
    b.OnEvent("Click", (*) => g.Destroy())
    g.OnEvent("Escape", (*) => g.Destroy())
    g.Show()
    b.Focus()
}

ShowTutorial(first := false) {
    global TutorialWin
    if IsObject(TutorialWin) {
        try WinActivate "ahk_id " TutorialWin.Hwnd
        return
    }
    steps := [
        {head: "Welcome to Watchlog"
            , body: "Watchlog types your standard log entries for you.`n`nYou type a short code that starts with a semicolon, like `;interior, and the whole entry appears. Codes that need details open a small form first.`n`nThis takes about two minutes. Nothing you do here is saved to your shift journal."
            , practice: false, logins: false, start: false, check: "", done: ""}
        , {head: "Your logins"
            , body: "Watchlog can also type your usernames and passwords. Each login has its own code, like `;me, and can be locked to the program it belongs to, so it never types a password anywhere else.`n`nPasswords are kept in Windows Credential Manager on this PC, never in a file.`n`nAdd your logins now, or skip this and do it later: click the teal icon by the clock > Settings."
            , practice: false, logins: true, start: false, check: "", done: ""}
        , {head: "Try a quick entry"
            , body: "Click in the box below and type:   `;interior`n`nThe whole line appears the moment you finish typing the code. There's no Enter to press."
            , practice: true, logins: false, start: false, check: "interior door check", done: "That's a quick entry. Most codes work like that."}
        , {head: "Try a form"
            , body: "Some entries need details. Click in the box and type:   `;evict`n`nA form opens. Tab moves between the boxes, Enter inserts the entry, Esc cancels. The preview at the bottom shows how it will look."
            , practice: true, logins: false, start: false, check: "Trespass", done: "That's a form. The log is ready to paste into iTrak."}
        , {head: "Finding a code"
            , body: "Can't remember a code? Press Ctrl+Alt+Space, type any word (like jackpot or audit) and pick the template from the list. Enter inserts it.`n`nTry it in the box below.`n`nCtrl+Alt+H shows every code on one page."
            , practice: true, logins: false, start: false, check: "", done: ""}
        , {head: "Handy keys, and you're set"
            , body: "Ctrl+Alt+M   the Watchlog home window: everything as buttons`nCtrl+Alt+Space   find a template`nCtrl+Alt+H   cheat sheet of every code`nCtrl+Alt+L   start of shift (opens your work programs)`nCtrl+Alt+J   this shift's journal`n`nOr just click the teal Watchlog icon by the clock: it opens the home window. Right-click it for the menu."
            , practice: false, logins: false, start: true, check: "", done: ""}
    ]
    st := {i: 1}
    g := WGui(, "Watchlog tutorial")
    g.SetFont("s10", "Segoe UI")
    g.MarginX := 20, g.MarginY := 16
    g.SetFont("s15 bold")
    hd := g.AddText("w560 h34", "")
    g.SetFont("s10 norm")
    bd := g.AddText("w560 h150 y+6", "")
    pr := g.AddEdit("w560 r6 Multi y+4")
    stt := g.AddText("w560 h24 y+6 cGreen", "")
    sw := g.AddCheckbox("w560 y+8", "Start Watchlog when Windows starts")
    sw.Value := StartupShortcuts().Length ? 1 : 0
    bBack := g.AddButton("xm y+14 w90", "Back")
    bNext := g.AddButton("x+8 w110 Default", "Next")
    bAdd := g.AddButton("x+8 w150", "Add logins...")
    bClose := g.AddButton("x+8 w120", "Close")
    g.SetFont("s8 c707070")
    g.AddText("xm y+12 w560", COPYRIGHT " Used by permission only: tray menu > About Watchlog has the licence.")
    g.SetFont("s10 c000000")
    bBack.OnEvent("Click", (*) => Go(-1))
    bNext.OnEvent("Click", (*) => Go(1))
    bAdd.OnEvent("Click", (*) => ShowSettings())
    bClose.OnEvent("Click", Done)
    g.OnEvent("Close", Done)
    g.OnEvent("Escape", Done)
    pr.OnEvent("Change", Check)
    TutorialWin := g
    Render()
    g.Show()

    Render() {
        s := steps[st.i]
        hd.Text := s.head
        bd.Text := s.body
        stt.Text := ""
        pr.Visible := s.practice
        sw.Visible := s.start
        bAdd.Visible := s.logins
        bBack.Enabled := st.i > 1
        bNext.Text := st.i = steps.Length ? "Finish" : "Next"
        g.Title := "Watchlog tutorial  (" st.i " of " steps.Length ")"
        if s.practice {
            pr.Value := ""
            pr.Focus()
        } else
            bNext.Focus()
    }

    Check(*) {
        s := steps[st.i]
        if s.check != "" && InStr(pr.Value, s.check)
            stt.Text := "✓  " s.done
    }

    Go(d) {
        if d > 0 && st.i = steps.Length {
            Done()
            return
        }
        if st.i + d < 1
            return
        st.i += d
        Render()
    }

    Done(*) {
        global TutorialWin
        if sw.Visible
            SetStartup(sw.Value)
        TutorialWin := ""
        try g.Destroy()
        if first
            Activity("Tutorial finished on this PC")
    }
}


; =====================================================================
;  ICONS  (v3.10.0)
;  The small pictures on the tray menu and on the home window's buttons
;  are drawn from Windows' own icon font (Segoe Fluent Icons on Windows
;  11, Segoe MDL2 Assets on Windows 10), so there are no icon files to
;  ship. On a PC with neither font the menus just have no pictures.
; =====================================================================
IconFont() {
    static font := ""
    if font = ""
        font := FileExist(A_WinDir "\Fonts\SegoeIcons.ttf") ? "Segoe Fluent Icons"
            : FileExist(A_WinDir "\Fonts\segmdl2.ttf") ? "Segoe MDL2 Assets" : "-"
    return font = "-" ? "" : font
}

; An icon of one picture from the icon font, in a colour (0xRRGGBB), size
; pixels square. 0 when the font isn't there. Each one is made once.
GlyphIcon(code, color := 0x0E746E, size := 16) {
    static made := Map()
    key := code "|" color "|" size
    if made.Has(key)
        return made[key]
    made[key] := 0
    font := IconFont()
    if font = ""
        return 0
    hdc := DllCall("CreateCompatibleDC", "Ptr", 0, "Ptr")
    bi := Buffer(40, 0)
    NumPut("UInt", 40, "Int", size, "Int", -size, "UShort", 1, "UShort", 32, bi)
    bits := 0
    hbm := DllCall("CreateDIBSection", "Ptr", hdc, "Ptr", bi, "UInt", 0, "Ptr*", &bits, "Ptr", 0, "UInt", 0, "Ptr")
    if !hbm || !bits {
        DllCall("DeleteDC", "Ptr", hdc)
        return 0
    }
    oldBm := DllCall("SelectObject", "Ptr", hdc, "Ptr", hbm, "Ptr")
    hf := DllCall("CreateFontW", "Int", -Round(size * 0.9), "Int", 0, "Int", 0, "Int", 0, "Int", 400
        , "UInt", 0, "UInt", 0, "UInt", 0, "UInt", 1, "UInt", 0, "UInt", 0, "UInt", 4, "UInt", 0, "Str", font, "Ptr")
    oldF := DllCall("SelectObject", "Ptr", hdc, "Ptr", hf, "Ptr")
    DllCall("SetTextColor", "Ptr", hdc, "UInt", 0xFFFFFF)
    DllCall("SetBkMode", "Ptr", hdc, "Int", 1)
    rc := Buffer(16, 0)
    NumPut("Int", size, "Int", size, rc, 8)
    ; centred, one line, & is not special
    DllCall("DrawTextW", "Ptr", hdc, "Str", Chr(code), "Int", -1, "Ptr", rc, "UInt", 0x825)
    DllCall("GdiFlush")
    ; White on black becomes the colour, with the brightness as how solid it is
    rgb := color & 0xFFFFFF
    Loop size * size {
        off := (A_Index - 1) * 4
        p := NumGet(bits, off, "UInt")
        a := Max(p & 0xFF, (p >> 8) & 0xFF, (p >> 16) & 0xFF)
        NumPut("UInt", a ? (a << 24) | rgb : 0, bits, off)
    }
    DllCall("SelectObject", "Ptr", hdc, "Ptr", oldF)
    DllCall("DeleteObject", "Ptr", hf)
    DllCall("SelectObject", "Ptr", hdc, "Ptr", oldBm)
    DllCall("DeleteDC", "Ptr", hdc)
    maskBits := Buffer(((size + 15) // 16) * 2 * size, 0)
    mask := DllCall("CreateBitmap", "Int", size, "Int", size, "UInt", 1, "UInt", 1, "Ptr", maskBits, "Ptr")
    ii := Buffer(A_PtrSize = 8 ? 32 : 20, 0)                  ; ICONINFO
    NumPut("Int", 1, ii, 0)
    mo := A_PtrSize = 8 ? 16 : 12
    NumPut("Ptr", mask, ii, mo)
    NumPut("Ptr", hbm, ii, mo + A_PtrSize)
    h := DllCall("CreateIconIndirect", "Ptr", ii, "Ptr")
    DllCall("DeleteObject", "Ptr", mask)
    DllCall("DeleteObject", "Ptr", hbm)
    made[key] := h
    return h
}

; Adds a menu item with a picture from the icon font
MenuItem(m, name, fn, glyph := 0) {
    m.Add(name, fn)
    if glyph && (h := GlyphIcon(glyph, 0x0E746E, DllCall("GetSystemMetrics", "Int", 49)))
        try m.SetIcon(name, "HICON:*" h)
}

; A big button with a picture on the left and one or two lines of text
IconButton(g, opt, text, glyph, color, fn) {
    b := g.AddButton(opt " +0x2000 +0x100", text)       ; several lines, left-aligned
    color := Integer("0x" LookText(Format("{:06X}", color)))
    if glyph && (h := GlyphIcon(glyph, color, 24))
        SendMessage 0xF7, 1, h, b                       ; BM_SETIMAGE
    b.OnEvent("Click", fn)
    return b
}


; =====================================================================
;  TRAY MENU  (v3.10.0)
;  Click the teal icon by the clock = the Watchlog home window.
;  Right-click = this menu: everyday things on top, the rest in small
;  sub-menus (Alert Grid, Windows, Advanced). AutoHotkey's own items
;  (Window Spy, Edit Script...) are gone; Reload and Pause are under
;  Advanced.
; =====================================================================
BuildTrayMenu() {
    global WinMenu
    tm := A_TrayMenu
    tm.Delete()
    MenuItem(tm, "Watchlog v" VERSION "  (" VERSION_DATE ")" (OutOfDate() ? "  - update needed" : ""), (*) => ShowVersion(), 0xE946)
    tm.Add()
    MenuItem(tm, HOME_MENU, (*) => ShowHome(), 0xE80F)
    MenuItem(tm, "Find a template  (" HK("find") ")", (*) => ShowPicker(), 0xE721)
    MenuItem(tm, "Cheat sheet  (" HK("cheat") ")", (*) => ShowCheatSheet(), 0xE8FD)
    MenuItem(tm, "Shift journal  (" HK("journal") ")", (*) => ShowJournal(), 0xE8F1)
    MenuItem(tm, "Call pad  (Numpad +)", (*) => ShowCallPad(), 0xE717)
    MenuItem(tm, "Quick notes  (" HK("notes") ")", (*) => ShowNotes(), 0xE70B)
    MenuItem(tm, "Time saved", (*) => ShowTimeSaved(), 0xE916)
    MenuItem(tm, "Shift count", (*) => ShowShiftCount(), 0xE9D2)
    MenuItem(tm, "Shift dashboard  (" HK("dashboard") ")", (*) => ShowDashboard(), 0xE9D9)
    MenuItem(tm, "Change break time...", (*) => BreakEdit(), 0xE916)
    MenuItem(tm, "Count sheet  (" HK("countsheet") ")", (*) => ShowCountSheet(), 0xE9D5)
    tm.Add()
    MenuItem(tm, "Start of shift  (" HK("start") ")", (*) => StartOfShift(), 0xE768)
    MenuItem(tm, "End of shift  (close apps)", (*) => EndOfShift(), 0xE7E8)

    ag := Menu()
    MenuItem(ag, "Clear all alerts  (" HK("alertclear") ")", (*) => ClearAlerts(), 0xE894)
    MenuItem(ag, "Teach the clicks  (" HK("alertteach") ")", (*) => TeachAlerts(), 0xE7C9)
    MenuItem(ag, "Share my setup with the team", (*) => ShareAlertSetup(), 0xE72D)
    MenuItem(tm, "Alert Grid", ag, 0xEA8F)

    itm := Menu()
    MenuItem(itm, "New daily log  (" HK("itraknew") ")", (*) => ITrakNewLog(), 0xE710)
    MenuItem(itm, "Teach the click  (" HK("itrakteach") ")", (*) => TeachITrak(), 0xE7C9)
    MenuItem(itm, "Full-entry log  (" HK("entrypick") ")", (*) => ShowEntryPick(), 0xE8F1)
    MenuItem(itm, "Teach the daily log fields  (" HK("entryteach") ")", (*) => TeachEntryFields(), 0xE7C9)
    itm.Add("Save after fill  (clicks Save when the log is complete)", (*) => ToggleSaveAfterFill())
    if SaveAfterFillOn()
        itm.Check("Save after fill  (clicks Save when the log is complete)")
    MenuItem(itm, "Teach the Save button", (*) => TeachSaveSpot(), 0xE7C9)
    spd := Menu()
    for lv in ["normal", "fast", "fastest"] {
        label := (lv = "normal" ? "Normal  (the v3.38.0 waits)" : lv = "fast" ? "Fast  (waits at 60%, standard)" : "Fastest  (waits at 40%)")
        spd.Add(label, ((l) => (*) => SetSpeedLevel(l))(lv))
        if SpeedLevel() = lv
            spd.Check(label)
    }
    MenuItem(itm, "Speed  (how quick the iTrak fills run)", spd, 0xEC4A)
    MenuItem(itm, "Incident report  (" HK("incident") ")", (*) => ShowIncidentPick(), 0xE8F1)
    MenuItem(itm, "Teach the incident report spots", (*) => TeachIncident(), 0xE7C9)
    MenuItem(itm, "Teach the audit spots", (*) => TeachAudit(), 0xE7C9)
    MenuItem(itm, "Teach the audit Start spot", (*) => TeachAuditStart(), 0xE7C9)
    MenuItem(itm, "Share my setup with the team", (*) => ShareITrakSetup(), 0xE72D)
    MenuItem(tm, "iTrak", itm, 0xE8F1)

    WinMenu := Menu()
    MenuItem(WinMenu, "Save window layout  (" HK("savelayout") ")", (*) => SaveLayout(), 0xE74E)
    MenuItem(WinMenu, "Put windows back  (" HK("restorelayout") ")", (*) => RestoreLayout(), 0xE7C4)
    WinMenu.Add(CAPS_MENU, (*) => ToggleCapsGuard())
    if CapsGuard
        WinMenu.Check(CAPS_MENU)
    WinMenu.Add(CLOCK_MENU, (*) => ToggleClock())
    if ClockOn
        WinMenu.Check(CLOCK_MENU)
    WinMenu.Add(PREVIEW_MENU, (*) => TogglePreviewHide())
    if PreviewHideOn
        WinMenu.Check(PREVIEW_MENU)
    MenuItem(tm, "Windows", WinMenu, 0xE7F4)
    tm.Add()

    MenuItem(tm, "Template editor  (" HK("editor") ")", (*) => ShowEditor(), 0xE70F)
    MenuItem(tm, "Customize Watchlog...", (*) => ShowCustomize(), 0xE713)
    tm.Add("Dark look", (*) => SetDarkLook(!Cfg["Dark"]))
    if Cfg["Dark"]
        tm.Check("Dark look")
    tm.Add("Autocorrect in every program", (*) => ToggleAutoEverywhere())
    if AutoEverywhereOn
        tm.Check("Autocorrect in every program")
    tm.Add("Skip forms that are already filled in", (*) => ToggleQuickInsert())
    if Cfg["QuickInsert"]
        tm.Check("Skip forms that are already filled in")
    MenuItem(tm, "Settings", (*) => ShowSettings(), 0xE713)
    MenuItem(tm, "Tutorial", (*) => ShowTutorial(), 0xE7BE)
    MenuItem(tm, "About Watchlog", (*) => ShowAbout(), 0xE946)

    more := Menu()
    MenuItem(more, "Security and status", (*) => ShowSecurity(), 0xE72E)
    MenuItem(more, "Activity log", (*) => OpenActivity(), 0xE81C)
    MenuItem(more, "Make a copy to share", (*) => MakeShareCopy(), 0xE8C8)
    MenuItem(more, "Team setup...", (*) => ShowTeamSetup(), 0xE716)
    more.Add()
    MenuItem(more, (Cfg["SharedTemplates"] != "" ? "Edit team templates" : "Edit templates") " in Notepad", (*) => EditFile(Cfg["SharedTemplates"] != "" ? Cfg["SharedTemplates"] : TemplatesFile), 0xE8A5)
    MenuItem(more, "Edit my templates in Notepad", (*) => EditMine(), 0xE8A5)
    MenuItem(more, "Edit settings file", (*) => EditFile(SettingsFile), 0xE8A5)
    MenuItem(more, "Edit the autocorrect list", (*) => EditAutocorrect(), 0xE8A5)
    MenuItem(more, "Remembered boxes (Reference, Asset #...)", (*) => RecallEdit(), 0xE8A5)
    MenuItem(more, "This PC's bay...", (*) => PcBayEdit(), 0xE7F4)
    MenuItem(more, "Open Watchlog folder", (*) => Run(HomeDir), 0xE8B7)
    MenuItem(more, "Check start with Windows", (*) => CheckStartWithWindows(), 0xE7E8)
    MenuItem(more, "Choose my own update folder", (*) => ChooseUpdateFolder(), 0xE896)
    more.Add()
    MenuItem(more, "Back up my settings and templates now", (*) => BackupNow(), 0xE74E)
    MenuItem(more, "Restore from a backup...", (*) => ShowRestore(), 0xE777)
    MenuItem(more, "Go back to the previous version...", (*) => GoBackVersion(), 0xE72B)
    if SkippedVersion() != ""
        MenuItem(more, "Offer the skipped update again (v" SkippedVersion() ")", (*) => ClearSkippedVersion(), 0xE896)
    more.Add()
    MenuItem(more, "Pause all shortcuts  (Ctrl+Alt+P)", (*) => TogglePause(), 0xE769)
    MenuItem(more, "Reload Watchlog  (Ctrl+Alt+R)", (*) => Reload(), 0xE72C)
    MenuItem(tm, "Advanced", more, 0xE712)
    tm.Add()
    MenuItem(tm, "Exit Watchlog", (*) => ExitApp(), 0xE711)

    ; One click on the tray icon opens the home window
    tm.Default := HOME_MENU
    tm.ClickCount := 1
}


; =====================================================================
;  CUSTOMIZE WATCHLOG  (v3.21.0)  -  tray menu > Customize Watchlog,
;  or the Customize button on the home window
;  Screens for the things that used to mean editing a file: the full-entry
;  daily logs, the shortcut keys, the programs Ctrl+Alt+L opens and
;  Ctrl+Alt+Shift+L closes, the shared lists, the autocorrect words and
;  the waits behind Alert Grid and iTrak. Each saves when you press Save.
; =====================================================================
CustomWin := ""

ShowCustomize() {
    global CustomWin
    if IsObject(CustomWin) {
        try WinActivate "ahk_id " CustomWin.Hwnd
        return
    }
    g := WGui("+AlwaysOnTop", "Customize Watchlog  -  v" VERSION)
    CustomWin := g
    g.BackColor := "FFFFFF"
    g.MarginX := 20, g.MarginY := 16
    g.SetFont("s16 bold c0E746E", "Segoe UI")
    g.AddText(, "Customize Watchlog")
    g.SetFont("s10 norm c606060")
    g.AddText("w560", "Change how Watchlog works from these screens, with no files to edit. Each one opens in its own window and applies when you save.")
    g.SetFont("s10 norm c000000")
    items := [["Full-entry daily logs", "Add, change or remove the logs Ctrl+Alt+F fills in.", () => ShowEntryEditor()]
        , ["Shortcut keys", "Pick different keys for Watchlog's shortcuts.", () => ShowHotkeyEditor()]
        , ["Start and end of shift", "Which programs open first, and which close at the end.", () => ShowShiftEditor()]
        , ["Shared lists", "Tables, machines and the other pick lists.", () => ShowEditor(2)]
        , ["Autocorrect words", "Acronyms and words fixed as you type.", () => ShowAutoEditor()]
        , ["Speed and timing", "The waits behind Alert Grid and iTrak, if one ever misses a step.", () => ShowTimingEditor()]
        , ["Logins and reminders", "Logins, the SDS sign-in and the log-in-again reminder.", () => ShowSettings(false, 1)]
        , ["Caps Lock, journal, updates", "The Caps Lock guard, the shift journal and update folder.", () => ShowSettings(false, 6)]]
    for it in items {
        g.AddButton("xm y+10 w220 h36", it[1]).OnEvent("Click", Open.Bind(it[3]))
        g.AddText("x+14 yp+8 w330", it[2])
    }
    darkCB := g.AddCheckbox("xm y+22" (Cfg["Dark"] ? " Checked" : ""), "Dark look  (also in the tray menu; applies to windows opened from now on)")
    darkCB.OnEvent("Click", SetDark)
    g.AddButton("xm y+14 w120 Default", "Close").OnEvent("Click", Close)
    g.OnEvent("Escape", Close)
    g.OnEvent("Close", Close)
    g.Show()

    SetDark(*) {
        SetDarkLook(darkCB.Value ? true : false)
    }
    Open(fn, *) {
        Close()
        fn()
    }
    Close(*) {
        global CustomWin
        CustomWin := ""
        g.Destroy()
    }
}

; ---- Shortcut keys -----------------------------------------------------
; Every Ctrl+Alt shortcut that can be changed, with its standard key. A
; key picked in Customize is kept in settings.ini [Hotkeys] id=key. The
; pause and reload keys, the app keys (Ctrl+Alt + a letter from [AppN]) and
; the keys inside forms stay as they are.
HotkeyKey(id) {
    for d in HotkeyDefs
        if d.id = id {
            v := ""
            try v := Trim(IniRead(SettingsFile, "Hotkeys", id, ""))
            return v != "" ? v : d.key
        }
    return ""
}

HotkeyNorm(k) => StrLower(LTrim(k, "$~*"))

; "^!+s" -> "Ctrl+Alt+Shift+S"
HotkeyLabel(k) {
    k := LTrim(k, "$~*")
    out := ""
    while k != "" && InStr("^!+#<>", SubStr(k, 1, 1)) {
        c := SubStr(k, 1, 1), k := SubStr(k, 2)
        out .= c = "^" ? "Ctrl+" : c = "!" ? "Alt+" : c = "+" ? "Shift+" : c = "#" ? "Win+" : ""
    }
    return out (StrLen(k) = 1 ? StrUpper(k) : k)
}

HK(id) => HotkeyLabel(HotkeyKey(id))

; "Shift+S" for Ctrl+Alt+Shift+S, the whole thing for any other combination
HKShort(id) {
    l := HK(id)
    return SubStr(l, 1, 9) = "Ctrl+Alt+" ? SubStr(l, 10) : l
}

RegisterHotkeys() {
    HotIf()
    used := Map()
    for a in AppList
        used["^!" StrLower(a.key)] := true
    for k in ["^!p", "^!x", "^!r", "numpadadd"]
        used[k] := true
    bad := ""
    for d in HotkeyDefs {
        k := HotkeyKey(d.id)
        if used.Has(HotkeyNorm(k)) && HotkeyNorm(k) != HotkeyNorm(d.key) {
            bad .= "   " d.label ":  " HotkeyLabel(k) " is already used, so the standard " HotkeyLabel(d.key) " is used instead`n"
            k := d.key
        }
        if used.Has(HotkeyNorm(k)) {
            bad .= "   " d.label ":  " HotkeyLabel(k) " is also taken, so it has no shortcut (Customize > Shortcut keys)`n"
            continue
        }
        try {
            Hotkey k, d.fn, "On"
        } catch {
            bad .= "   " d.label ":  " HotkeyLabel(k) " isn't a key Watchlog can use, so the standard " HotkeyLabel(d.key) " is used instead`n"
            k := d.key
            if used.Has(HotkeyNorm(k))
                continue
            try Hotkey k, d.fn, "On"
        }
        used[HotkeyNorm(k)] := true
    }
    if bad != "" {
        Activity("Shortcut keys: " StrReplace(Trim(bad, "`n "), "`n", " / "))
        MsgBox "Some shortcut keys couldn't be used:`n`n" bad "`nFix them in Customize Watchlog > Shortcut keys.", "Watchlog", "Icon!"
    }
}

HotkeyWin := ""

ShowHotkeyEditor() {
    global HotkeyWin
    if IsObject(HotkeyWin) {
        try WinActivate "ahk_id " HotkeyWin.Hwnd
        return
    }
    g := WGui("+AlwaysOnTop", "Shortcut keys")
    HotkeyWin := g
    g.BackColor := "FFFFFF"
    g.SetFont("s10", "Segoe UI")
    g.MarginX := 18, g.MarginY := 14
    g.AddText("w720", "Click a box and press the keys you want. Use Ctrl, Alt or Win with them, so a shortcut can't fire while you type. These stay as they are: pause (Ctrl+Alt+P or X), reload (Ctrl+Alt+R), the app keys and the keys inside forms.")
    ctrls := []
    half := Ceil(HotkeyDefs.Length / 2)
    top := 78
    for i, d in HotkeyDefs {
        col := i <= half ? 0 : 1
        row := i <= half ? i - 1 : i - half - 1
        x := 18 + col * 370, y := top + row * 32
        g.AddText("x" x " y" (y + 4) " w170", StrUpper(SubStr(d.label, 1, 1)) SubStr(d.label, 2))
        ctrls.Push(g.AddHotkey("x" (x + 172) " y" y " w170", LTrim(HotkeyKey(d.id), "$")))
    }
    by := top + half * 32 + 14
    g.AddButton("x18 y" by " w120 Default", "Save").OnEvent("Click", Save)
    g.AddButton("x+8 w120", "Cancel").OnEvent("Click", Close)
    g.AddButton("x+8 w200", "Back to the standard keys").OnEvent("Click", Standard)
    g.AddText("x18 y+12 w720 c707070", "Messages elsewhere in Watchlog may still show the standard key names. Saving restarts Watchlog.")
    g.OnEvent("Escape", Close)
    g.OnEvent("Close", Close)
    g.Show()

    Standard(*) {
        for i, d in HotkeyDefs
            ctrls[i].Value := LTrim(d.key, "$")
    }
    Close(*) {
        global HotkeyWin
        HotkeyWin := ""
        g.Destroy()
    }
    Save(*) {
        global HotkeyWin
        g.Opt("+OwnDialogs")
        reserved := Map()
        for a in AppList
            reserved["^!" StrLower(a.key)] := "an app key"
        for k in ["^!p", "^!x", "^!r"]
            reserved[k] := "pause / reload"
        reserved["numpadadd"] := "the call pad's + key"
        seen := Map()
        keys := []
        for i, d in HotkeyDefs {
            v := Trim(ctrls[i].Value)
            if v = ""
                v := LTrim(d.key, "$")
            if !InStr(v, "^") && !InStr(v, "!") && !InStr(v, "#") {
                MsgBox d.label ": " HotkeyLabel(v) " has no Ctrl, Alt or Win in it. Add one so it can't fire while you type.", "Shortcut keys", "Icon!"
                return
            }
            n := HotkeyNorm(v)
            if reserved.Has(n) {
                MsgBox d.label ": " HotkeyLabel(v) " is used for " reserved[n] ". Pick another key.", "Shortcut keys", "Icon!"
                return
            }
            if seen.Has(n) {
                MsgBox d.label " and " seen[n] " both use " HotkeyLabel(v) ". Give one of them another key.", "Shortcut keys", "Icon!"
                return
            }
            seen[n] := d.label
            keys.Push(v)
        }
        try {
            for i, d in HotkeyDefs {
                if HotkeyNorm(keys[i]) = HotkeyNorm(d.key)
                    IniDelete SettingsFile, "Hotkeys", d.id
                else
                    IniWrite keys[i], SettingsFile, "Hotkeys", d.id
            }
        } catch as e {
            MsgBox "Couldn't save to settings.ini:`n" e.Message, "Shortcut keys", "Icon!"
            return
        }
        Activity("Shortcut keys saved from Customize")
        HotkeyWin := ""
        g.Destroy()
        if MsgBox("Saved. Watchlog restarts now to use the new keys.", "Shortcut keys", "OKCancel Iconi") = "OK"
            Reload
    }
}

; ---- Start and end of shift --------------------------------------------
ShiftEdWin := ""

ShowShiftEditor() {
    global ShiftEdWin
    if IsObject(ShiftEdWin) {
        try WinActivate "ahk_id " ShiftEdWin.Hwnd
        return
    }
    apps := []
    for a in Cfg["StartApps"]
        apps.Push({path: a.path, win: a.win})
    g := WGui("+AlwaysOnTop", "Start and end of shift")
    ShiftEdWin := g
    g.BackColor := "FFFFFF"
    g.SetFont("s10", "Segoe UI")
    g.MarginX := 18, g.MarginY := 14
    g.AddText("w680", "Start of shift (" HK("start") ") opens these programs in this order, waits for them, then opens the work websites. A * in a path means any version (the newest is used). A program that's already open is left alone.")
    lv := g.AddListView("xm y+10 w680 r7 -Multi NoSortHdr", ["#", "Program", "Spot it as already open by"])
    lv.ModifyCol(1, 30), lv.ModifyCol(2, 400), lv.ModifyCol(3, 230)
    g.AddButton("xm y+8 w100", "Add...").OnEvent("Click", (*) => EditRow(0))
    g.AddButton("x+6 w100", "Edit...").OnEvent("Click", EditPicked)
    g.AddButton("x+6 w100", "Remove").OnEvent("Click", Remove)
    g.AddButton("x+6 w100", "Move up").OnEvent("Click", (*) => Move(-1))
    g.AddButton("x+6 w100", "Move down").OnEvent("Click", (*) => Move(1))
    g.AddText("xm y+16 w680", "End of shift (" HK("end") ") logs out of SDS, then closes these programs (separate them with commas):")
    closeE := g.AddEdit("xm w680 r3", Cfg["CloseApps"])
    g.AddButton("xm y+14 w120 Default", "Save").OnEvent("Click", Save)
    g.AddButton("x+8 w120", "Cancel").OnEvent("Click", Close)
    g.OnEvent("Escape", Close)
    g.OnEvent("Close", Close)
    Fill()
    g.Show()

    Fill(sel := 0) {
        lv.Delete()
        for i, a in apps
            lv.Add(, i, a.path, a.win)
        if sel && sel <= apps.Length
            lv.Modify(sel, "Select Focus Vis")
    }
    EditPicked(*) {
        g.Opt("+OwnDialogs")
        row := lv.GetNext()
        if !row {
            MsgBox "Pick a program in the list first.", "Start and end of shift"
            return
        }
        EditRow(row)
    }
    EditRow(row) {
        g.Opt("+OwnDialogs")
        if row = 0 && apps.Length >= 9 {
            MsgBox "There's room for 9 programs.", "Start and end of shift"
            return
        }
        cur := row ? apps[row] : {path: "", win: ""}
        d := WGui("+AlwaysOnTop +Owner" g.Hwnd, row ? "Edit program" : "Add a program")
        d.SetFont("s10", "Segoe UI")
        d.AddText("w520", "The program or batch file to open (a * means any version):")
        pe := d.AddEdit("w420 r1", cur.path)
        d.AddButton("x+6 w90", "Browse...").OnEvent("Click", Browse)
        d.AddText("xm w520", "How to tell it's already open (optional; for example  SDS ahk_exe javaw.exe  or  ahk_exe CMPDesktop.exe). Leave it blank for the Bally programs:")
        we := d.AddEdit("xm w520 r1", cur.win)
        d.AddButton("xm y+14 w110 Default", "OK").OnEvent("Click", OK)
        d.AddButton("x+8 w110", "Cancel").OnEvent("Click", Done)
        d.OnEvent("Escape", Done)
        d.OnEvent("Close", Done)
        g.Opt("+Disabled")
        d.Show()

        Browse(*) {
            d.Opt("+OwnDialogs")
            f := FileSelect(1, "C:\", "Pick the program or batch file", "Programs (*.exe; *.bat; *.cmd; *.lnk)")
            if f != ""
                pe.Value := f
        }
        OK(*) {
            p := Trim(pe.Value, " `t`"")
            if p = "" {
                d.Opt("+OwnDialogs")
                MsgBox "Type or browse to the program first.", "Start and end of shift"
                return
            }
            w := Trim(we.Value)
            if row
                apps[row] := {path: p, win: w}
            else
                apps.Push({path: p, win: w})
            Done()
            Fill(row ? row : apps.Length)
        }
        Done(*) {
            g.Opt("-Disabled")
            d.Destroy()
            WinActivate "ahk_id " g.Hwnd
        }
    }
    Remove(*) {
        g.Opt("+OwnDialogs")
        row := lv.GetNext()
        if !row {
            MsgBox "Pick a program in the list first.", "Start and end of shift"
            return
        }
        apps.RemoveAt(row)
        Fill(Min(row, apps.Length))
    }
    Move(d) {
        row := lv.GetNext()
        if !row || row + d < 1 || row + d > apps.Length
            return
        t := apps[row], apps[row] := apps[row + d], apps[row + d] := t
        Fill(row + d)
    }
    Close(*) {
        global ShiftEdWin
        ShiftEdWin := ""
        g.Destroy()
    }
    Save(*) {
        global ShiftEdWin
        g.Opt("+OwnDialogs")
        if !apps.Length {
            MsgBox "Keep at least one program in the list (with none, Watchlog goes back to Alert Grid, SDS and CMP).", "Start and end of shift", "Icon!"
            return
        }
        try {
            Loop 9 {
                IniDelete SettingsFile, "StartOfShift", "Run" A_Index
                IniDelete SettingsFile, "StartOfShift", "Window" A_Index
            }
            for i, a in apps {
                IniWrite a.path, SettingsFile, "StartOfShift", "Run" i
                if a.win != ""
                    IniWrite a.win, SettingsFile, "StartOfShift", "Window" i
            }
            IniWrite Trim(closeE.Value), SettingsFile, "EndOfShift", "Close"
        } catch as e {
            MsgBox "Couldn't save to settings.ini:`n" e.Message, "Start and end of shift", "Icon!"
            return
        }
        Cfg["StartApps"] := []
        for a in apps
            Cfg["StartApps"].Push({path: a.path, win: a.win != "" ? a.win : DefaultStartWindow(a.path)})
        Cfg["CloseApps"] := Trim(closeE.Value)
        NoteOwnWrites()
        Activity("Start and end of shift programs saved from Customize (" apps.Length " to open)")
        ShiftEdWin := ""
        g.Destroy()
        Tip("Saved.", 1500, true)
    }
}

; ---- Autocorrect words ---------------------------------------------------
AutoEdWin := ""

ShowAutoEditor() {
    global AutoEdWin
    if IsObject(AutoEdWin) {
        try WinActivate "ahk_id " AutoEdWin.Hwnd
        return
    }
    pairs := AutoParse(FileExist(AutoFile) ? FileRead(AutoFile, "UTF-8") : AutoDefault())
    shown := []
    g := WGui("+AlwaysOnTop", "Autocorrect words")
    AutoEdWin := g
    g.BackColor := "FFFFFF"
    g.SetFont("s10", "Segoe UI")
    g.MarginX := 18, g.MarginY := 14
    onCB := g.AddCheckbox("xm" (Cfg["Autocorrect"] ? " Checked" : ""), "Fix these words as I type in the call pad and the log forms")
    g.AddText("xm y+8 w560", "A word is fixed when you finish it with a space, Enter or punctuation, never in the middle of a word. Ctrl+Z puts the old word back. A ticked row is on.")
    search := g.AddEdit("xm y+8 w300")
    SendMessage 0x1501, 1, StrPtr("Search the list"), search
    lv := g.AddListView("xm y+6 w560 r14 Checked -Multi", ["When I type", "It becomes"])
    lv.ModifyCol(1, 200), lv.ModifyCol(2, 330)
    g.AddButton("xm y+8 w100", "Add...").OnEvent("Click", (*) => EditRow(0))
    g.AddButton("x+6 w100", "Edit...").OnEvent("Click", EditPicked)
    g.AddButton("x+6 w100", "Delete").OnEvent("Click", Remove)
    g.AddButton("x+6 w180", "Back to the built-in list").OnEvent("Click", Reset)
    g.AddButton("xm y+16 w120 Default", "Save").OnEvent("Click", Save)
    g.AddButton("x+8 w120", "Cancel").OnEvent("Click", Close)
    search.OnEvent("Change", (*) => Fill())
    lv.OnEvent("ItemCheck", Checked)
    lv.OnEvent("DoubleClick", (ctl, row) => row ? EditRow(row) : 0)
    g.OnEvent("Escape", Close)
    g.OnEvent("Close", Close)
    Fill()
    g.Show()

    Fill() {
        q := StrLower(Trim(search.Text))
        lv.Delete()
        shown := []
        for i, p in pairs {
            if q != "" && !InStr(StrLower(p.w), q) && !InStr(StrLower(p.r), q)
                continue
            shown.Push(i)
            lv.Add(p.on ? "Check" : "", p.w, p.r)
        }
    }
    Checked(ctl, item, isChecked) {
        if item >= 1 && item <= shown.Length
            pairs[shown[item]].on := isChecked ? true : false
    }
    EditPicked(*) {
        g.Opt("+OwnDialogs")
        row := lv.GetNext()
        if !row {
            MsgBox "Pick a row in the list first.", "Autocorrect words"
            return
        }
        EditRow(row)
    }
    EditRow(row) {
        g.Opt("+OwnDialogs")
        idx := row ? shown[row] : 0
        cur := idx ? pairs[idx] : {w: "", r: "", on: true}
        d := WGui("+AlwaysOnTop +Owner" g.Hwnd, row ? "Edit a word" : "Add a word")
        d.SetFont("s10", "Segoe UI")
        d.AddText("w380", "When I type (one word, no spaces):")
        we := d.AddEdit("w380 r1", cur.w)
        d.AddText("w380", "It becomes:")
        re := d.AddEdit("w380 r1", cur.r)
        d.AddButton("xm y+14 w110 Default", "OK").OnEvent("Click", OK)
        d.AddButton("x+8 w110", "Cancel").OnEvent("Click", Done)
        d.OnEvent("Escape", Done)
        d.OnEvent("Close", Done)
        g.Opt("+Disabled")
        d.Show()
        OK(*) {
            w := Trim(we.Value), r := Trim(re.Value)
            d.Opt("+OwnDialogs")
            if w = "" || r = "" || InStr(w, " ") || InStr(w, "=") {
                MsgBox "Both boxes need something, and the word you type can't have spaces or an = sign in it.", "Autocorrect words"
                return
            }
            if idx {
                pairs[idx].w := w, pairs[idx].r := r
            } else
                pairs.Push({w: w, r: r, on: true})
            Done()
            Fill()
        }
        Done(*) {
            g.Opt("-Disabled")
            d.Destroy()
            WinActivate "ahk_id " g.Hwnd
        }
    }
    Remove(*) {
        g.Opt("+OwnDialogs")
        row := lv.GetNext()
        if !row {
            MsgBox "Pick a row in the list first.", "Autocorrect words"
            return
        }
        pairs.RemoveAt(shown[row])
        Fill()
    }
    Reset(*) {
        g.Opt("+OwnDialogs")
        if MsgBox("Replace the whole list with the built-in one? Your own words are lost.", "Autocorrect words", "YesNo Icon? Default2") != "Yes"
            return
        pairs := AutoParse(AutoDefault())
        Fill()
    }
    Close(*) {
        global AutoEdWin
        AutoEdWin := ""
        g.Destroy()
    }
    Save(*) {
        global AutoEdWin, AutoStamp
        g.Opt("+OwnDialogs")
        out := "# Watchlog casino autocorrect. One fix per line:  what you type = what it becomes`n"
            . "# A fix happens when you finish the word with a space, Enter or punctuation.`n"
            . "# Ctrl+Z puts the old word back. A line starting with # is switched off.`n"
            . "# Customize Watchlog > Autocorrect words edits this file for you.`n`n"
        for p in pairs
            out .= (p.on ? "" : "# ") p.w " = " p.r "`n"
        try {
            if FileExist(AutoFile)
                FileCopy AutoFile, AutoFile ".bak", 1
            f := FileOpen(AutoFile, "w", "UTF-8-RAW")
            f.Write(out)
            f.Close()
            IniWrite onCB.Value ? "yes" : "no", SettingsFile, "CallPad", "Autocorrect"
        } catch as e {
            MsgBox "Couldn't save:`n" e.Message, "Autocorrect words", "Icon!"
            return
        }
        Cfg["Autocorrect"] := onCB.Value ? true : false
        AutoStamp := "-"
        LoadAutocorrect()
        NoteOwnWrites()
        Activity("Autocorrect list saved from Customize (" pairs.Length " words, " (onCB.Value ? "on" : "off") ")")
        AutoEdWin := ""
        g.Destroy()
        Tip("Saved.", 1500, true)
    }
}

; Reads autocorrect text into [{w, r, on}]. A "# word = fix" line is a word that's switched off.
AutoParse(text) {
    pairs := []
    for line in StrSplit(text, "`n", "`r") {
        line := Trim(line)
        on := true
        if SubStr(line, 1, 1) = "#" {
            on := false
            line := Trim(SubStr(line, 2))
        }
        eq := InStr(line, "=")
        if !eq
            continue
        w := Trim(SubStr(line, 1, eq - 1)), r := Trim(SubStr(line, eq + 1))
        if w = "" || r = "" || InStr(w, " ")
            continue
        if !on && !RegExMatch(w, "^[\p{L}\d'-]+$")
            continue
        pairs.Push({w: w, r: r, on: on})
    }
    return pairs
}

; ---- Speed and timing --------------------------------------------------
TimingWin := ""

ShowTimingEditor() {
    global TimingWin
    if IsObject(TimingWin) {
        try WinActivate "ahk_id " TimingWin.Hwnd
        return
    }
    rows := [{sec: "AlertGrid", key: "Pause", def: 40, label: "Alert Grid: wait between clicks", note: "Raise it if a clear misses a step."}
        , {sec: "AlertGrid", key: "SelectWait", def: 120, label: "Alert Grid: most it waits for Select All", note: "Raise it if only the top alert is cleared."}
        , {sec: "ITrak", key: "Pause", def: 300, label: "iTrak: wait between clicks", note: "Between the clicks that open a new daily log."}
        , {sec: "ITrak", key: "EntryWait", def: 8000, label: "iTrak: most it waits for a new log", note: "How long a full-entry log waits for the new form to open."}
        , {sec: "ITrak", key: "EntrySettle", def: 600, label: "iTrak: wait once the form is open", note: "Raise it if the first field is missed."}]
    g := WGui("+AlwaysOnTop", "Speed and timing")
    TimingWin := g
    g.BackColor := "FFFFFF"
    g.SetFont("s10", "Segoe UI")
    g.MarginX := 18, g.MarginY := 14
    g.AddText("w640", "All in milliseconds (1000 = one second). The standard values are right for most PCs; change one only if something misses a step. Lower is faster.`nSpeed is " SpeedLevel() " (tray > iTrak > Speed): at Fast and Fastest the standard iTrak waits are cut to 60% / 40% on their own. A number you type here is used exactly as written, whatever the speed.")
    edits := []
    for r in rows {
        cur := ""
        try cur := Trim(IniRead(SettingsFile, r.sec, r.key, r.def))
        if !IsInteger(cur)
            cur := r.def
        g.AddText("xm y+14 w280", r.label)
        edits.Push(g.AddEdit("x+6 yp-3 w80 Number", cur))
        g.AddText("x+10 yp+3 w260 c707070", "standard " r.def ".  " r.note)
    }
    g.AddButton("xm y+22 w120 Default", "Save").OnEvent("Click", Save)
    g.AddButton("x+8 w120", "Cancel").OnEvent("Click", Close)
    g.AddButton("x+8 w200", "Back to the standard values").OnEvent("Click", Standard)
    g.OnEvent("Escape", Close)
    g.OnEvent("Close", Close)
    g.Show()

    Standard(*) {
        for i, r in rows
            edits[i].Value := r.def
    }
    Close(*) {
        global TimingWin
        TimingWin := ""
        g.Destroy()
    }
    Save(*) {
        global TimingWin
        g.Opt("+OwnDialogs")
        try {
            for i, r in rows {
                v := Trim(edits[i].Value)
                if !IsInteger(v) || v < 0 || v > 60000
                    v := r.def
                if Integer(v) = r.def
                    IniDelete SettingsFile, r.sec, r.key
                else
                    IniWrite v, SettingsFile, r.sec, r.key
            }
        } catch as e {
            MsgBox "Couldn't save to settings.ini:`n" e.Message, "Speed and timing", "Icon!"
            return
        }
        NoteOwnWrites()
        Activity("Speed and timing saved from Customize")
        TimingWin := ""
        g.Destroy()
        Tip("Saved.", 1500, true)
    }
}

; ---- Full-entry daily logs ----------------------------------------------
EntryEdWin := ""

; The file an entry from src is kept in, or "" when it can't be changed from
; here (the team's shared templates file)
EntryFileFor(src) => src = "mine" ? MyTemplatesFile : (Tpl.src = "local" ? TemplatesFile : "")

ShowEntryEditor() {
    global EntryEdWin
    if IsObject(EntryEdWin) {
        try WinActivate "ahk_id " EntryEdWin.Hwnd
        return
    }
    work := []
    for e in Entries
        work.Push({name: e.name, loc: e.loc, topic: e.topic, ref: e.ref, syn: e.syn, end: e.end, src: e.src})
    g := WGui("+AlwaysOnTop", "Full-entry daily logs")
    EntryEdWin := g
    g.BackColor := "FFFFFF"
    g.SetFont("s10", "Segoe UI")
    g.MarginX := 18, g.MarginY := 14
    g.AddText("w760", "Logs for " HK("entrypick") ": type the first letters of a name, Enter, and Watchlog opens a new daily log in iTrak and fills it in with no questions. Only logs that never need extra input belong here. Pick a log, then Edit, or Add a new one.")
    lv := g.AddListView("xm y+10 w760 r9 -Multi NoSortHdr", ["Name", "Location", "Topic", "Reference", "Clicks Now", "Kept in"])
    lv.ModifyCol(1, 130), lv.ModifyCol(2, 140), lv.ModifyCol(3, 120), lv.ModifyCol(4, 170), lv.ModifyCol(5, 70), lv.ModifyCol(6, 110)
    g.AddButton("xm y+8 w100", "Add...").OnEvent("Click", (*) => EditRow(0))
    g.AddButton("x+6 w100", "Edit...").OnEvent("Click", EditPicked)
    g.AddButton("x+6 w100", "Copy").OnEvent("Click", CopyRow)
    g.AddButton("x+6 w100", "Delete").OnEvent("Click", Remove)
    g.AddButton("x+22 w200", "Try it in iTrak...").OnEvent("Click", TryIt)
    g.AddText("xm y+14 w760 c707070", "In a synopsis, {Bay} is the bay entered at the start of shift and {Bay?} asks which bay (and keeps it for the shift). Teach the field spots once with " HK("entryteach") ".")
    g.AddButton("xm y+14 w120 Default", "Save").OnEvent("Click", Save)
    g.AddButton("x+8 w120", "Cancel").OnEvent("Click", Close)
    lv.OnEvent("DoubleClick", (ctl, row) => row ? EditRow(row) : 0)
    g.OnEvent("Escape", Close)
    g.OnEvent("Close", Close)
    Fill()
    g.Show()

    Fill(sel := 0) {
        lv.Delete()
        for e in work
            lv.Add(, e.name, e.loc, e.topic, e.ref, e.end ? "yes" : "", EntryFileFor(e.src) = "" ? "team file (read only)" : e.src = "mine" ? "my-templates.txt" : "templates.txt")
        if sel && sel <= work.Length
            lv.Modify(sel, "Select Focus Vis")
    }
    Picked() {
        g.Opt("+OwnDialogs")
        row := lv.GetNext()
        if !row
            MsgBox "Pick a log in the list first.", "Full-entry daily logs"
        return row
    }
    EditPicked(*) {
        row := Picked()
        if row
            EditRow(row)
    }
    EditRow(row) {
        g.Opt("+OwnDialogs")
        if row && EntryFileFor(work[row].src) = "" {
            MsgBox "That log is in the team's shared templates file, which can't be changed from here. Copy it and change the copy.", "Full-entry daily logs"
            return
        }
        cur := row ? work[row] : {name: "", loc: "", topic: "", ref: "", syn: "", end: false, src: Tpl.src = "local" ? "main" : "mine"}
        d := WGui("+AlwaysOnTop +Owner" g.Hwnd, row ? "Edit " cur.name : "Add a full-entry log")
        d.SetFont("s10", "Segoe UI")
        d.AddText("w520", "Name (what you type in the list):")
        ne := d.AddEdit("w520 r1", cur.name)
        d.AddText("w520", "Location (typed in full, then Enter):")
        le := d.AddEdit("w520 r1", cur.loc)
        d.AddText("w520", "Topic (typed in full, then Enter):")
        te := d.AddEdit("w520 r1", cur.topic)
        d.AddText("w520", "Reference:")
        re := d.AddEdit("w520 r1", cur.ref)
        d.AddText("w520", "Synopsis:")
        se := d.AddEdit("w520 r4 WantReturn", cur.syn)
        nowCB := d.AddCheckbox("xm" (cur.end ? " Checked" : ""), "Click End Time's Now button when the log is filled (the log is complete)")
        d.AddButton("xm y+14 w110 Default", "OK").OnEvent("Click", OK)
        d.AddButton("x+8 w110", "Cancel").OnEvent("Click", Done)
        d.OnEvent("Escape", Done)
        d.OnEvent("Close", Done)
        g.Opt("+Disabled")
        d.Show()
        OK(*) {
            n := Trim(ne.Value), l := Trim(le.Value), t := Trim(te.Value), r := Trim(re.Value)
            s := Trim(StrReplace(StrReplace(se.Value, "`r`n", " "), "`n", " "))
            d.Opt("+OwnDialogs")
            if n = "" || l = "" || t = "" || r = "" || s = "" {
                MsgBox "Every box needs something (use NA in Reference if there's nothing).", "Full-entry daily logs"
                return
            }
            for v in [n, l, t, r, s]
                if InStr(v, "|") {
                    MsgBox "A | can't be used in these boxes.", "Full-entry daily logs"
                    return
                }
            if InStr(n, "=") || SubStr(n, 1, 1) = "+" {
                MsgBox "The name can't have an = sign in it or start with +.", "Full-entry daily logs"
                return
            }
            for i, w in work
                if i != row && StrLower(w.name) = StrLower(n) {
                    MsgBox "There's already a log called " n ".", "Full-entry daily logs"
                    return
                }
            item := {name: n, loc: l, topic: t, ref: r, syn: s, end: nowCB.Value ? true : false, src: cur.src}
            if row
                work[row] := item
            else
                work.Push(item)
            Done()
            Fill(row ? row : work.Length)
        }
        Done(*) {
            g.Opt("-Disabled")
            d.Destroy()
            WinActivate "ahk_id " g.Hwnd
        }
    }
    CopyRow(*) {
        row := Picked()
        if !row
            return
        e := work[row]
        n := e.name " copy"
        while HasName(n)
            n .= " 2"
        work.InsertAt(row + 1, {name: n, loc: e.loc, topic: e.topic, ref: e.ref, syn: e.syn, end: e.end, src: Tpl.src = "local" ? "main" : "mine"})
        Fill(row + 1)
    }
    HasName(n) {
        for w in work
            if StrLower(w.name) = StrLower(n)
                return true
        return false
    }
    Remove(*) {
        row := Picked()
        if !row
            return
        if EntryFileFor(work[row].src) = "" {
            MsgBox "That log is in the team's shared templates file, which can't be changed from here.", "Full-entry daily logs"
            return
        }
        if MsgBox("Delete " work[row].name "?", "Full-entry daily logs", "YesNo Icon?") != "Yes"
            return
        work.RemoveAt(row)
        Fill(Min(row, work.Length))
    }
    TryIt(*) {
        row := Picked()
        if !row
            return
        if MsgBox("This opens a NEW daily log in iTrak and fills it in, as if you had picked " work[row].name " from the list.`n`nGo ahead?", "Full-entry daily logs", "YesNo Icon?") != "Yes"
            return
        e := work[row]
        g.Hide()
        RunEntry(e)
        g.Show()
    }
    Close(*) {
        global EntryEdWin
        EntryEdWin := ""
        g.Destroy()
    }
    Save(*) {
        global EntryEdWin
        g.Opt("+OwnDialogs")
        byFile := Map()
        for e in work {
            f := EntryFileFor(e.src)
            if f = ""
                continue
            if !byFile.Has(f)
                byFile[f] := []
            byFile[f].Push(e)
        }
        for src in ["main", "mine"] {
            f := EntryFileFor(src)
            if f != "" && !byFile.Has(f) && FileExist(f)
                byFile[f] := []
        }
        for f, list in byFile {
            if !WriteEntryLines(f, list) {
                MsgBox "Couldn't save to " f, "Full-entry daily logs", "Icon!"
                return
            }
        }
        ReloadEntries()
        NoteOwnWrites()
        Activity("Full-entry logs saved from Customize (" work.Length " logs)")
        EntryEdWin := ""
        g.Destroy()
        Tip("Saved. " Entries.Length " full-entry logs.", 2000, true)
    }
}

; Rewrites the + lines of a templates file with list, leaving every other line
; as it was (the old file is kept as .bak). Returns true when it saved.
WriteEntryLines(file, list) {
    text := ""
    if FileExist(file)
        try text := FileRead(file, "UTF-8")
    nl := InStr(text, "`r`n") ? "`r`n" : "`n"
    lines := StrSplit(StrReplace(text, "`r`n", "`n"), "`n")
    block := []
    for e in list
        block.Push("+" e.name " = " e.loc " | " e.topic " | " e.ref " | " e.syn (e.end ? " | end" : ""))
    out := [], placed := false
    for ln in lines {
        if SubStr(Trim(ln), 1, 1) = "+" {
            if !placed {
                for b in block
                    out.Push(b)
                placed := true
            }
            continue
        }
        out.Push(ln)
    }
    if !placed && block.Length {
        while out.Length && out[out.Length] = ""
            out.Pop()
        out.Push("", "# ----- FULL DAILY LOGS (Customize Watchlog > Full-entry daily logs) -----")
        for b in block
            out.Push(b)
        out.Push("")
    }
    s := ""
    for i, ln in out
        s .= ln (i < out.Length ? nl : "")
    try {
        if FileExist(file)
            FileCopy file, file ".bak", 1
        f := FileOpen(file, "w", "UTF-8-RAW")
        f.Write(s)
        f.Close()
        return true
    }
    return false
}

; Reads the full-entry logs again after the editor saved
ReloadEntries() {
    global Entries
    Entries := []
    p := ""
    main := ""
    try main := FileRead(Tpl.src = "local" ? TemplatesFile : Tpl.file, "UTF-8")
    ReadEntries(main, "templates.txt", &p, "main")
    mine := ""
    if FileExist(MyTemplatesFile)
        try mine := FileRead(MyTemplatesFile, "UTF-8")
    ReadEntries(mine, "my-templates.txt", &p, "mine")
}


; =====================================================================
;  WATCHLOG HOME  -  click the tray icon, or Ctrl+Alt+M   (v3.10.0)
;  Everything in one window, as buttons with pictures, for anyone who
;  doesn't know the shortcuts yet. Each button shows its shortcut, so
;  it doubles as a way to learn them. Along the bottom: how this PC is
;  doing (version, templates, Alert Grid, this shift's time saved),
;  and the Caps Lock guard and pause switches.
;  It closes as soon as a button is pressed, and anything that types (a
;  template, a login) goes into the window you were in before.
;  Ctrl+Alt+M again (or Esc) closes it.
; =====================================================================
; (set up by RegisterHotkeys, see HotkeyDefs)

ShowHome() {
    global HomeWin
    if IsObject(HomeWin) {
        if WinActive("ahk_id " HomeWin.Hwnd)
            CloseHome()
        else
            try WinActivate "ahk_id " HomeWin.Hwnd
        return
    }
    target := WorkWindow()
    W := 180, gap := 8, per := 5
    g := WGui("-MinimizeBox", "Watchlog  -  v" VERSION)
    g.BackColor := "F7FAFA"
    g.MarginX := 18, g.MarginY := 14
    g.SetFont("s18 bold c0E746E", "Segoe UI")
    g.AddText("xm", "Watchlog")
    g.SetFont("s10 norm c606060")
    g.AddText("x+12 yp+11", "Press a button, or learn the shortcut shown on it.")

    cardY := 0
    sh0 := SavedShift()
    fullW := per * W + (per - 1) * gap
    cardW := (fullW - 2 * 12) // 3
    Card(1, sh0.log, "logs this shift")
    Card(2, sh0.login, sh0.login = 1 ? "login this shift" : "logins this shift")
    Card(3, SavedTime(sh0.keys, sh0.clicks), "time saved this shift")

    Group("Logs", 0x0E746E, [
        ["Call pad", "Numpad +", 0xE717, () => ShowCallPad(), true]
        , ["Find a template", HK("find"), 0xE721, () => ShowPicker(), false]
        , ["Cheat sheet", HK("cheat"), 0xE8FD, () => ShowCheatSheet(), false]
        , ["Shift journal", HK("journal"), 0xE8F1, () => ShowJournal(), false]
        , ["Quick notes", HK("notes"), 0xE70B, () => ShowNotes(), false]
        , ["Time saved", "this shift and before", 0xE916, () => ShowTimeSaved(), false]
        , ["Shift count", "exact tally of this shift", 0xE9D2, () => ShowShiftCount(), false]
        , ["Shift dashboard", HK("dashboard"), 0xE9D9, () => ShowDashboard(), false]])

    logins := []
    for rec in LoginList
        logins.Push(["Sign in  " rec.trig, rec.user, 0xE77B, HomeLogin.Bind(rec), true])
    if logins.Length
        Group("Logins  (types the username and password, like typing the shortcut)", 0x1565C0, logins)

    Group("Set up", 0x555555, [
        ["Template editor", HK("editor"), 0xE70F, () => ShowEditor(), false]
        , ["Customize", "logs, keys, lists, programs", 0xE713, () => ShowCustomize(), false]
        , ["Settings", "logins, shift, updates", 0xE713, () => ShowSettings(), false]
        , ["Tutorial", "a two-minute tour", 0xE7BE, () => ShowTutorial(), false]
        , ["Security and status", "what's kept where", 0xE72E, () => ShowSecurity(), false]
        , ["About Watchlog", "version, licence", 0xE946, () => ShowAbout(), false]
        , ["Save window layout", HK("savelayout"), 0xE74E, () => SaveLayout(), false]])

    ; How this PC is doing
    g.AddText("xm y+18 w" fullW " h1 0x10")
    Status(OutOfDate() ? "C62828" : "2E7D32", "Watchlog v" VERSION
        . (OutOfDate() ? ": UPDATE NEEDED, the team is on v" Tpl.program
        : UpdateWaiting() ? ": v" TeamProgramVersion() " is waiting in the update folder"
        : Tpl.program != "" ? ": up to date" : ""))
    Status(Tpl.src = "team-copy" || !Tpl.count ? "C62828" : "2E7D32"
        , Tpl.count " templates" (Tpl.mine ? " + " Tpl.mine " of your own" : "")
        . (Tpl.version != "" ? ", wording " Tpl.version : "")
        . (Tpl.src = "team" ? " (team file)" : Tpl.src = "team-copy" ? " (saved copy: the team file can't be reached)" : ""))
    taught := AlertTaught()
    Status(taught != "" ? "2E7D32" : "B86E00", taught = "here" ? "Alert Grid clicks are taught on this PC"
        : taught = "team" ? "Alert Grid clicks: using the team's shared setup"
        : "Alert Grid clicks aren't taught on this PC yet (Settings > Alert Grid)")
    it := ITrakTaught()
    Status(it != "" ? "2E7D32" : "B86E00", it = "here" ? "iTrak new daily log is taught on this PC"
        : it = "team" ? "iTrak new daily log: using the team's shared setup"
        : "iTrak new daily log isn't taught on this PC yet (Ctrl+Alt+Shift+I)")
    Status(BreakLeftSecs() < 0 ? "C62828" : "0E746E", BreakText())
    if TablesText() != ""
        Status("0E746E", TablesText())
    sh := SavedShift()
    Status("0E746E", "This shift: " sh.log " log" (sh.log = 1 ? "" : "s") ", " sh.login " login" (sh.login = 1 ? "" : "s")
        . ", " SavedTime(sh.keys, sh.clicks) " saved")

    g.SetFont("s10 c303030")
    capsCB := g.AddCheckbox("xm y+12" (CapsGuard ? " Checked" : ""), "Caps Lock guard")
    capsCB.OnEvent("Click", (*) => ToggleCapsGuard())
    pauseCB := g.AddCheckbox("x+24 yp" (A_IsSuspended ? " Checked" : ""), "Pause all shortcuts")
    pauseCB.OnEvent("Click", (*) => TogglePause())
    g.AddButton("x" (g.MarginX + fullW - 110) " yp-6 w110 Default", "Close").OnEvent("Click", (*) => CloseHome())
    g.OnEvent("Escape", (*) => CloseHome())
    g.OnEvent("Close", (*) => CloseHome())
    HomeWin := g
    g.Show()

    ; A heading and a row (or two) of buttons
    Group(title, color, tiles) {
        g.SetFont("s11 bold c" Format("{:06X}", color), "Segoe UI")
        g.AddText("xm y+16", title)
        g.SetFont("s10 norm c202020")
        for i, t in tiles {
            pos := Mod(i - 1, per) = 0 ? "xm y+6" : "x+" gap " yp"
            IconButton(g, pos " w" W " h52", t[1] "`n" t[2], t[3], color, Go.Bind(t[4], t[5]))
        }
    }

    ; A number with a caption under it, on a panel
    Card(i, big, small) {
        if i = 1 {
            panel := g.AddText("xm y+14 w" cardW " h66 Background" LookCard(), "")
            panel.GetPos(&px, &cardY)
        } else
            panel := g.AddText("x" (g.MarginX + (i - 1) * (cardW + 12)) " y" cardY " w" cardW " h66 Background" LookCard(), "")
        panel.GetPos(&px, &py)
        g.SetFont("s20 bold c0E746E", "Segoe UI")
        g.AddText("x" (px + 14) " y" (py + 4) " w" (cardW - 28) " h34 BackgroundTrans", big)
        g.SetFont("s9 norm c606060", "Segoe UI")
        g.AddText("x" (px + 14) " y" (py + 40) " w" (cardW - 28) " BackgroundTrans", small)
        g.SetFont("s10 norm c202020")
    }

    Status(color, text) {
        g.SetFont("s10 c" color)
        g.AddText("xm y+6", "●")
        g.SetFont("s10 c303030")
        g.AddText("x+8 yp", text)
    }

    ; Closes the home window, puts the keyboard back where it was when the
    ; button types something, then does what the button says
    Go(fn, back, *) {
        CloseHome()
        if back && target
            ReturnTo(target)
        fn()
    }
}

CloseHome() {
    global HomeWin
    if IsObject(HomeWin) {
        try HomeWin.Destroy()
        HomeWin := ""
    }
}

; The window you were working in: the active one, or (after a click on the
; tray icon, which makes the taskbar active) the top one under it
WorkWindow() {
    a := WinExist("A")
    try {
        if a && !LayoutSkip(a) && !(WinGetClass("ahk_id " a) ~= "^(Shell_TrayWnd|Shell_SecondaryTrayWnd|NotifyIconOverflowWindow|TopLevelWindowForOverflowXamlIsland|Windows\.UI\.Core\.CoreWindow)$")
            return a
    }
    for id in WinGetList() {
        try {
            if LayoutSkip(id) || WinGetMinMax("ahk_id " id) = -1
                continue
            if WinGetClass("ahk_id " id) ~= "^(NotifyIconOverflowWindow|TopLevelWindowForOverflowXamlIsland|Windows\.UI\.Core\.CoreWindow)$"
                continue
            return id
        }
    }
    return 0
}

; A login button in the home window. A login locked to a program brings
; that program to the front first; one that isn't locked asks before it
; types, since it would type into whatever window is in front.
HomeLogin(rec) {
    SetTitleMatchMode 2
    if rec.win != "" {
        if !LoginWindowActive(rec.win) {
            for part in StrSplit(rec.win, "|") {
                part := Trim(part)
                if part != "" && (id := WinExist(part)) {
                    try WinActivate "ahk_id " id
                    WinWaitActive "ahk_id " id, , 2
                    break
                }
            }
        }
        if !LoginWindowActive(rec.win) {
            MsgBox "The program " rec.trig " works in isn't open:`n`n" rec.win "`n`nOpen it, then try again.", "Watchlog", "Icon!"
            return
        }
    } else {
        here := WinExist("A"), title := ""
        try title := WinGetTitle("ahk_id " here)
        if !here || title = "" || MsgBox("Type the " rec.trig " login (" rec.user ") into this window?`n`n" title, "Watchlog", "YesNo Icon? Default2") != "Yes"
            return
        ReturnTo(here)
    }
    Sleep 150
    DoLogin(rec.trig, rec.user, rec.pw, rec)
}


; =====================================================================
;  TEMPLATE EDITOR  -  Ctrl+Alt+E, the home window or the tray menu
;  (v3.10.0) Change the templates without opening templates.txt: pick
;  one on the left, change its shortcut, name or wording on the right,
;  and add or change its boxes with a small form instead of typing
;  {Name: a | b} by hand. The preview shows how the log comes out. The
;  Shared lists tab changes lists like @tables.
;  Nothing is written until Save. Save keeps a copy of the file as it
;  was (%LOCALAPPDATA%\Watchlog\template backups, the last 20), bumps
;  the "# Wording version" line, and Watchlog picks up the new wording
;  when the editor closes. Lines it doesn't touch (the notes at the top,
;  the section headings) stay exactly as they were.
;  Shortcuts don't fire while the editor is in front, so typing ;jack
;  into it doesn't open the jackpot form.
; =====================================================================
; (set up by RegisterHotkeys, see HotkeyDefs)

; The kinds of box, in the order the box form lists them
BoxKinds() {
    static kinds := [["plain", "Text you type"]
        , ["list", "A list of choices"]
        , ["shared", "A shared list (like @tables)"]
        , ["next", "Steps: opens on the one after last time"]
        , ["now", "The time now (can be changed)"]
        , ["time", "A time you type (2130 becomes 21:30)"]
        , ["money", "Money (10000 becomes 10,000)"]
        , ["percent", "A percentage (67 becomes 67%)"]
        , ["clip", "A copied number (copy it first)"]
        , ["last", "Remembers what was typed last time"]
        , ["alertcopy", "Facial rec alert # (copied in Edge)"]
        , ["matchcopy", "Facial rec match % (copied in Edge)"]]
    return kinds
}

; ---- Reading and writing the file ------------------------------------
; A templates file as lines, plus where its templates, lists and section
; headings are. Only the lines that change are ever rewritten.
EdRead(file) {
    raw := FileRead(file, "RAW")
    bom := raw.Size >= 3 && NumGet(raw, 0, "UChar") = 0xEF && NumGet(raw, 1, "UChar") = 0xBB && NumGet(raw, 2, "UChar") = 0xBF
    text := FileRead(file, "UTF-8")
    doc := {file: file, crlf: InStr(text, "`r`n") > 0, bom: bom, time: FileTimeOf(file)
        , lines: StrSplit(StrReplace(text, "`r`n", "`n"), "`n")}
    EdScan(doc)
    return doc
}

EdScan(doc) {
    doc.tpls := [], doc.lists := [], doc.sections := []
    section := ""
    for i, raw in doc.lines {
        line := Trim(raw)
        if line = ""
            continue
        c := SubStr(line, 1, 1)
        if c = "#" {
            ; a heading like  # ----- FORMS -----
            if RegExMatch(line, "^#\s*-{3,}\s*(.+?)\s*-*\s*$", &m) {
                section := EdSectionName(m[1])
                doc.sections.Push({name: section, line: i})
            }
            continue
        }
        eq := InStr(line, "=")
        if !eq
            continue
        if c = "@" {
            doc.lists.Push({line: i, name: Trim(SubStr(line, 2, eq - 2)), items: EdItems(SubStr(line, eq + 1))})
            continue
        }
        left := Trim(SubStr(line, 1, eq - 1)), body := Trim(SubStr(line, eq + 1))
        trig := left, name := ""
        if RegExMatch(left, "^(\S+)\s*\((.*)\)$", &m)
            trig := m[1], name := Trim(m[2])
        rep := RegExMatch(body, "i)\{repeat\}") > 0
        body := RegExReplace(body, "i)\s*\{repeat\}")
        doc.tpls.Push({line: i, trig: trig, name: name, body: StrReplace(body, "\n", "`n"), repeat: rep, section: section})
    }
}

; "START / END OF SHIFT  (asks which bay)" -> "Start / end of shift"
EdSectionName(s) {
    s := Trim(RegExReplace(s, "\s*\(.*$"))
    return StrUpper(SubStr(s, 1, 1)) StrLower(SubStr(s, 2))
}

EdItems(s) {
    items := []
    for it in StrSplit(s, "|")
        if Trim(it) != ""
            items.Push(Trim(it))
    return items
}

; A template back into its line:  ;trig (Name) = wording {repeat}
EdLine(t) {
    body := Trim(StrReplace(StrReplace(t.body, "`r`n", "`n"), "`n", "\n"), " `t")
    return t.trig (t.name != "" ? " (" t.name ")" : "") " = " body (t.repeat ? " {repeat}" : "")
}

EdListLine(l) {
    s := ""
    for it in l.items
        s .= (s = "" ? "" : " | ") it
    return "@" l.name " = " s
}

; "# Wording version: Oct 25, 2026 (2)" -> today's date, (3) if it's
; still the same day, otherwise (1)
EdBumpVersion(doc) {
    today := FormatTime(, "MMM d, yyyy")
    for i, line in doc.lines {
        if !RegExMatch(line, "i)^(#\s*Wording version\s*:\s*)(.*?)\s*$", &m)
            continue
        n := RegExMatch(m[2], "^(.*?)\s*\((\d+)\)$", &v) && v[1] = today ? Integer(v[2]) + 1 : 1
        doc.lines[i] := m[1] today " (" n ")"
        return today " (" n ")"
    }
    return ""
}

; Writes the file, after keeping a copy of what was there
EdWrite(doc) {
    dir := DataDir "\template backups"
    try {
        DirCreate dir
        SplitPath doc.file, , , , &stem
        FileCopy doc.file, dir "\" stem " " FormatTime(, "yyyy-MM-dd HHmmss") ".txt", 1
        ; keep the last 20
        old := []
        Loop Files dir "\*.txt"
            old.Push(A_LoopFileTimeModified "|" A_LoopFileFullPath)
        if old.Length > 20 {
            sorted := ""
            for o in old
                sorted .= o "`n"
            sorted := Sort(RTrim(sorted, "`n"))
            for o in StrSplit(sorted, "`n")
                if A_Index <= old.Length - 20
                    try FileDelete SubStr(o, InStr(o, "|") + 1)
        }
    }
    text := ""
    for i, line in doc.lines
        text .= (i > 1 ? (doc.crlf ? "`r`n" : "`n") : "") line
    f := FileOpen(doc.file, "w", doc.bom ? "UTF-8" : "UTF-8-RAW")
    f.Write(text)
    f.Close()
    doc.time := FileTimeOf(doc.file)
}

; ---- Checking a template -----------------------------------------------
; What's wrong with a template ("" if nothing). others = the shortcuts of
; the other file (team templates when editing your own, and the other way)
EdProblems(doc, idx, others) {
    t := doc.tpls[idx], trig := t.trig, p := ""
    if trig = "" || trig = ";"
        p .= "Type a shortcut, like `;jack`n"
    else if RegExMatch(trig, "[\s=(){}|]")
        p .= "The shortcut can't have spaces or = ( ) { } | in it.`n"
    else {
        if SubStr(trig, 1, 1) != ";"
            p .= "Start the shortcut with `; so it never fires while you're typing normally.`n"
        if RegExMatch(trig, "i)^(;t|;dd|;dt)")
            p .= trig " starts like a time or date stamp (;t `;dd `;dt), so it would never fire.`n"
        for j, o in doc.tpls {
            if j = idx || o.trig = ""
                continue
            if o.trig == trig
                p .= trig " is used twice in this file.`n"
            else if InStr(o.trig, trig) = 1 || InStr(trig, o.trig) = 1
                p .= trig " and " o.trig " start the same way, so the shorter one fires before you finish typing the longer one.`n"
        }
        for o in others.trigs
            if InStr(o, trig) = 1 || InStr(trig, o) = 1
                p .= trig (o == trig ? " is" : " and " o " start the same way: " o " is") " already " others.what ".`n"
        for l in LoginList
            if InStr(l.trig, trig) = 1 || InStr(trig, l.trig) = 1
                p .= trig " clashes with the login shortcut " l.trig ".`n"
    }
    if RegExMatch(t.name, "[=()]")
        p .= "The name can't have = ( or ) in it.`n"
    body := t.body
    if Trim(body, " `t`r`n") = ""
        p .= "The wording is empty.`n"
    depth := 0, bad := false
    Loop Parse body {
        if A_LoopField = "{"
            depth += 1, bad := bad || depth > 1
        else if A_LoopField = "}"
            depth -= 1, bad := bad || depth < 0
    }
    if bad || depth != 0
        p .= "A { has no matching } (or the other way round).`n"
    have := Map()
    have.CaseSense := false
    for l in doc.lists
        have[l.name] := true
    for k in Lists
        have[k] := true
    for tok in EdTokens(body) {
        if tok.key = ""
            p .= "A box has no name: " tok.code "`n"
        for opt in StrSplit(tok.opts, "|")
            if SubStr(Trim(opt), 1, 1) = "@" && !have.Has(SubStr(Trim(opt), 2))
                p .= "There's no shared list called " Trim(opt) ".`n"
    }
    return RTrim(p, "`n")
}

; The boxes in some wording: [{pos, len, code, key, opts}] ({repeat} left out)
EdTokens(body) {
    toks := [], pos := 1
    while p := RegExMatch(body, "\{([^{}]*)\}", &m, pos) {
        spec := m[1], c := InStr(spec, ":")
        key := Trim(c ? SubStr(spec, 1, c - 1) : spec)
        if !(StrLower(key) = "repeat" && !c)
            toks.Push({pos: p, len: m.Len, code: m[0], key: key, opts: c ? SubStr(spec, c + 1) : ""})
        pos := p + m.Len
    }
    return toks
}

; ---- One box, as the box form shows it -------------------------------
BoxParse(spec) {
    c := InStr(spec, ":")
    b := {name: Trim(c ? SubStr(spec, 1, c - 1) : spec), kind: "plain", mins: 0, thousands: false, pick: false
        , fromcopy: false, list: "", items: [], caps: false, upper: false, blankMode: 1, blank: ""
        , prefix: "", suffix: "", numprefix: "", condWhen: "", condVal: "", keep: []}
    if !c
        return b
    kinds := []
    for opt in StrSplit(SubStr(spec, c + 1), "|") {
        opt := Trim(opt), low := StrLower(opt)
        if opt = ""
            continue
        if RegExMatch(low, "^(now|time|money|percent|clip|alertcopy|matchcopy|last|next)$")
            kinds.Push({k: low, opt: opt})
        else if RegExMatch(low, "^now\s*\+\s*(\d+)$", &n)
            kinds.Push({k: "now", opt: opt, mins: Integer(n[1])})
        else if low = "thousands"
            b.thousands := true
        else if low = "pick"
            b.pick := true
        else if low = "fromcopy"
            b.fromcopy := true
        else if low = "caps"
            b.caps := true
        else if low = "upper"
            b.upper := true
        else if low = "tidy" || low = "several" || low = "saved" || low = "under10k" || low = "openfirst" || low = "closedfirst" || RegExMatch(low, "^recall\s") || RegExMatch(low, "^after\s") || RegExMatch(low, "^only\s") || low = "auto"
            b.keep.Push(opt)       ; bvs -> BVs, several (no tick box for them): kept as they are
        else if SubStr(opt, 1, 1) = "@" && b.list = ""
            b.list := SubStr(opt, 2)
        else if b.condWhen = "" && RegExMatch(opt, "i)^if\s+(.+?)\s*=\s*(.*)$", &cm)
            b.condWhen := cm[1], b.condVal := cm[2]
        else if SubStr(low, 1, 6) = "blank="
            b.blank := SubStr(opt, 7), b.blankMode := b.blank = "" ? 2 : 3
        else if SubStr(low, 1, 7) = "prefix="
            b.prefix := SubStr(opt, 8)
        else if SubStr(low, 1, 7) = "suffix="
            b.suffix := SubStr(opt, 8)
        else if SubStr(low, 1, 13) = "numberprefix="
            b.numprefix := SubStr(opt, 14)
        else if SubStr(opt, 1, 1) = "@" || RegExMatch(low, "^if\s")
            b.keep.Push(opt)       ; a second list or condition: kept as it is
        else
            b.items.Push(opt)
    }
    ; The kind is the first kind word; any other one is kept as it is
    for i, k in kinds {
        if i = 1 {
            b.kind := k.k
            if k.HasOwnProp("mins")
                b.mins := k.mins
        } else
            b.keep.Push(k.opt)
    }
    if b.kind = "plain"
        b.kind := b.list != "" ? "shared" : b.items.Length ? "list" : "plain"
    return b
}

BoxListy(kind) => kind = "list" || kind = "shared" || kind = "next"

BoxBuild(b) {
    o := []
    switch b.kind {
        case "now": o.Push(b.mins ? "now+" b.mins : "now")
        case "plain", "list", "shared":
        default: o.Push(b.kind)
    }
    if b.kind = "money" && b.thousands
        o.Push("thousands")
    if BoxListy(b.kind) {
        if b.pick
            o.Push("pick")
        if b.fromcopy
            o.Push("fromcopy")
        if b.kind = "shared" && b.list != ""
            o.Push("@" b.list)
        for it in b.items
            o.Push(it)
    }
    if b.caps
        o.Push("caps")
    if b.upper
        o.Push("upper")
    if b.numprefix != ""
        o.Push("numberprefix=" b.numprefix)
    if b.prefix != ""
        o.Push("prefix=" b.prefix)
    if b.suffix != ""
        o.Push("suffix=" b.suffix)
    if b.blankMode = 2
        o.Push("blank=")
    else if b.blankMode = 3 && b.blank != ""
        o.Push("blank=" b.blank)
    if b.condWhen != ""
        o.Push("if " b.condWhen "=" b.condVal)
    for k in b.keep
        o.Push(k)
    s := ""
    for x in o
        s .= (s = "" ? "" : " | ") x
    return "{" b.name (s != "" ? ": " s : "") "}"
}

; What a box is, in words, for the list of boxes
BoxKindName(b) {
    for k in BoxKinds()
        if k[1] = b.kind
            name := k[2]
    if b.kind = "now" && b.mins
        name := "The time now + " b.mins " minutes"
    if BoxListy(b.kind) && b.pick
        name .= " (must pick)"
    return name
}

BoxDetails(b) {
    d := []
    if b.kind = "shared"
        d.Push("@" b.list)
    if BoxListy(b.kind) && b.items.Length
        d.Push(b.items.Length = 1 ? b.items[1] : b.items.Length " choices")
    if b.thousands && b.kind = "money"
        d.Push("3.3 = 3,300")
    if b.caps
        d.Push("capitals in machine #s")
    if b.upper
        d.Push("ALL CAPITALS")
    if b.prefix != "" || b.suffix != ""
        d.Push("adds " b.prefix "..." b.suffix)
    if b.numprefix != ""
        d.Push(b.numprefix " before a number")
    if b.blankMode = 2
        d.Push("empty = nothing")
    else if b.blankMode = 3
        d.Push("empty = " b.blank)
    if b.condWhen != ""
        d.Push(b.condVal " when a box starts with " b.condWhen)
    if b.fromcopy && BoxListy(b.kind)
        d.Push("job title from the copy")
    s := ""
    for x in d
        s .= (s = "" ? "" : ",  ") x
    return s
}

; The log as it comes out with the boxes as they open (a list on its first
; choice, the time now, the rest left as XX). Never reads the clipboard.
EdPreview(body, doc) {
    known := Map()
    known.CaseSense := false
    for k, v in Lists
        known[k] := v
    for l in doc.lists
        known[l.name] := l.items
    fields := [], vals := [], seen := Map()
    for tok in EdTokens(body) {
        if seen.Has(tok.key)
            continue
        seen[tok.key] := true
        b := BoxParse(SubStr(tok.code, 2, -1))
        ph := b.blankMode = 2 ? "" : b.blankMode = 3 ? b.blank
            : b.kind = "now" || b.kind = "time" ? "XX:XX" : b.kind = "money" ? "XX,XXX" : b.kind = "percent" || b.kind = "matchcopy" ? "XX%" : "XX"
        v := ""
        if b.kind = "now"
            v := FormatTime(DateAdd(A_Now, b.mins, "Minutes"), "HH:mm")
        else if BoxListy(b.kind) {
            items := b.items
            if b.kind = "shared" && known.Has(b.list) && known[b.list].Length
                items := known[b.list]
            v := items.Length ? items[1] : ""
        }
        if v = ""
            v := ph
        else {
            if b.caps
                v := RegExReplace(v, "(\w*\d\w*)", "$U1")
            v := b.prefix v b.suffix
            if b.upper
                v := StrUpper(v)
            if b.numprefix != "" && RegExMatch(v, "^\d")
                v := b.numprefix v
        }
        fields.Push({key: tok.key})
        vals.Push(v)
    }
    return FillTemplate(body, fields, vals)
}

; ---- The editor window ------------------------------------------------
ShowEditor(startTab := 1) {
    global EditorWin
    if IsObject(EditorWin) {
        try WinActivate "ahk_id " EditorWin.Hwnd
        return
    }
    if IsObject(CurForm) {
        MsgBox "Finish or close the form that's open first.", "Template editor"
        return
    }
    ClosePicker()
    ; The two files: the team's (or templates.txt) and your own
    teamFile := Cfg["SharedTemplates"] != "" ? Cfg["SharedTemplates"] : TemplatesFile
    teamName := Cfg["SharedTemplates"] != "" ? "Team templates" : "templates.txt"
    canTeam := Tpl.src != "team-copy" && FileExist(teamFile)
    ed := {doc: "", which: canTeam ? 1 : 2, cur: 0, rows: [], dirty: false, saved: false, teamOk: false, curList: 0
        , loading: false, boxes: [], others: {trigs: [], what: ""}}

    g := WGui("+AlwaysOnTop", "Template editor  -  v" VERSION)
    EditorWin := g
    g.BackColor := "FFFFFF"     ; the same white as the tab pages
    g.SetFont("s10", "Segoe UI")
    g.MarginX := 14, g.MarginY := 12
    g.AddText("xm y+2", "Editing:")
    fileDD := g.AddDropDownList("x+8 yp-3 w380", [teamName (Cfg["SharedTemplates"] != "" ? " (everyone's)" : ""), "My own templates (my-templates.txt, just me)"])
    fileT := g.AddText("x+12 yp+3 w440 c707070", "")
    tabs := g.AddTab2("xm y+12 w960 h650 Choose" startTab, ["Templates", "Shared lists"])

    ; ---- Templates tab
    tabs.UseTab(1)
    search := g.AddEdit("Section w300")
    SendMessage 0x1501, 1, StrPtr("Search: a shortcut, name or any word"), search    ; grey hint
    lv := g.AddListView("xs y+6 w300 h470 -Multi NoSortHdr", ["Shortcut", "Name", "Section"])
    lv.ModifyCol(1, 90), lv.ModifyCol(2, 120), lv.ModifyCol(3, 70)
    bNew := g.AddButton("xs y+8 w96", "New")
    bCopy := g.AddButton("x+6 w96", "Copy")
    bDel := g.AddButton("x+6 w96", "Delete")

    rx := "xs+320"
    g.AddText(rx " ys+3", "Shortcut:")
    trigE := g.AddEdit("x+6 yp-3 w130")
    g.AddText("x+16 yp+3", "Name:")
    nameE := g.AddEdit("x+6 yp-3 w318")
    g.AddText(rx " y+12", "Section:")
    secDD := g.AddDropDownList("x+6 yp-3 w210")
    repCB := g.AddCheckbox("x+16 yp+4", "Several in one log (an Add another button)")
    g.AddText(rx " y+14 w600", "Wording. Type the log as it should read; the boxes are the parts in { }.")
    bodyE := g.AddEdit(rx " y+4 w610 r5 Multi WantReturn")
    g.AddText(rx " y+10", "Boxes in this log (double-click one to change it):")
    boxLV := g.AddListView(rx " y+4 w610 r5 -Multi NoSortHdr", ["Box", "What goes in it", "Details"])
    boxLV.ModifyCol(1, 130), boxLV.ModifyCol(2, 230), boxLV.ModifyCol(3, 230)
    bAddBox := g.AddButton(rx " y+6 w150", "Add a box...")
    bEditBox := g.AddButton("x+6 w150", "Change box...")
    bDelBox := g.AddButton("x+6 w150", "Remove box")
    g.SetFont("s9 c707070")
    g.AddText(rx " y+10", "How it will look (lists on their first choice, empty boxes as XX):")
    g.SetFont("s10 c000000")
    prevE := g.AddEdit(rx " y+4 w610 r4 ReadOnly -TabStop BackgroundF1F5F5")
    probT := g.AddText(rx " y+6 w610 r3 cC62828", "")

    ; ---- Shared lists tab
    tabs.UseTab(2)
    llv := g.AddListView("Section w300 h470 -Multi NoSortHdr", ["List", "Choices"])
    llv.ModifyCol(1, 150), llv.ModifyCol(2, 120)
    bNewList := g.AddButton("xs y+8 w96", "New list")
    bRenList := g.AddButton("x+6 w96", "Rename")
    bDelList := g.AddButton("x+6 w96", "Delete")
    g.AddText("xs+320 ys", "A shared list is used by every box that names it, so changing it here")
    g.AddText("xs+320 y+0", "changes all of them (like @tables for every table template).")
    lnameT := g.AddText("xs+320 y+14 w600", "")
    g.AddText("xs+320 y+8", "Choices, one per line:")
    litemsE := g.AddEdit("xs+320 y+4 w400 r16 Multi WantReturn")
    lusedT := g.AddText("xs+320 y+8 w600 r3 c505050", "")
    tabs.UseTab()

    tabs.GetPos(&tx, &ty, &tw, &th)
    bSave := g.AddButton("x" tx " y" (ty + th + 10) " w120", "Save")
    bClose := g.AddButton("x+6 w120", "Close")
    statT := g.AddText("x+14 yp+5 w680", "")

    fileDD.OnEvent("Change", SwitchFile)
    search.OnEvent("Change", (*) => Filter())
    lv.OnEvent("ItemSelect", (ctl, row, sel) => sel ? Load(row) : 0)
    for c in [trigE, nameE, bodyE]
        c.OnEvent("Change", Changed)
    repCB.OnEvent("Click", Changed)
    secDD.OnEvent("Change", MoveSection)
    bNew.OnEvent("Click", NewTpl)
    bCopy.OnEvent("Click", CopyTpl)
    bDel.OnEvent("Click", DeleteTpl)
    bAddBox.OnEvent("Click", (*) => BoxDlg(0))
    bEditBox.OnEvent("Click", (*) => BoxDlg(boxLV.GetNext() ? boxLV.GetNext() : -1))
    boxLV.OnEvent("DoubleClick", (ctl, row) => row ? BoxDlg(row) : 0)
    bDelBox.OnEvent("Click", RemoveBox)
    llv.OnEvent("ItemSelect", (ctl, row, sel) => sel ? LoadList(row) : 0)
    litemsE.OnEvent("Change", ListChanged)
    bNewList.OnEvent("Click", NewList)
    bRenList.OnEvent("Click", RenameList)
    bDelList.OnEvent("Click", DeleteList)
    bSave.OnEvent("Click", (*) => Save())
    bClose.OnEvent("Click", CloseEd)
    g.OnEvent("Close", CloseEd)
    g.OnEvent("Escape", CloseEd)

    if !Open(ed.which) {
        EditorWin := ""
        g.Destroy()
        return
    }
    fileDD.Value := ed.which
    if !canTeam
        fileT.Text := "The team file can't be reached right now, so only your own templates can be changed."
    g.Show()
    search.Focus()

    ; -- loading a file
    Open(which) {
        file := which = 1 ? teamFile : MyTemplatesFile
        if which = 1 && !canTeam {
            g.Opt("+OwnDialogs")
            MsgBox "The team templates file can't be reached right now (is OneDrive running?), so it can't be changed.", "Template editor", "Icon!"
            return false
        }
        if which = 2 && !FileExist(MyTemplatesFile) && !MakeMineFile()
            return false
        try doc := EdRead(file)
        catch as e {
            g.Opt("+OwnDialogs")
            MsgBox "Couldn't open " file ":`n" e.Message, "Template editor", "Icon!"
            return false
        }
        ed.doc := doc, ed.which := which, ed.dirty := false, ed.cur := 0, ed.curList := 0
        ; the other file's shortcuts, to warn about clashes
        ed.others := {trigs: [], what: which = 1 ? "one of your own templates (my-templates.txt)" : "a team template"}
        for t in TemplateList
            if (which = 1) = (t.src = "mine")
                ed.others.trigs.Push(t.trig)
        fileT.Text := file
        secs := []
        for s in doc.sections
            secs.Push(s.name)
        secDD.Delete()
        if secs.Length
            secDD.Add(secs)
        secDD.Enabled := secs.Length > 0
        search.Value := ""
        Filter()
        FillLists()
        Status()
        return true
    }

    SwitchFile(*) {
        want := fileDD.Value
        if want = ed.which
            return
        if !AskSave() || !Open(want)
            fileDD.Value := ed.which
    }

    ; Unsaved changes: Yes saves, No drops them, Cancel stays. True = go on.
    AskSave() {
        if !ed.dirty
            return true
        g.Opt("+OwnDialogs")
        r := MsgBox("Save your changes first?", "Template editor", "YesNoCancel Icon? Default1")
        if r = "Cancel"
            return false
        return r = "No" || Save()
    }

    ; -- the list on the left
    Filter(keep := 0) {
        q := StrLower(Trim(search.Value))
        ed.rows := []
        lv.Opt("-Redraw")
        lv.Delete()
        for i, t in ed.doc.tpls {
            if q != "" && !InStr(StrLower(t.trig " " t.name " " t.body " " t.section), q)
                continue
            ed.rows.Push(i)
            lv.Add(, t.trig, t.name, t.section)
        }
        lv.Opt("+Redraw")
        row := 0
        for r, i in ed.rows
            if i = keep
                row := r
        if !row && ed.rows.Length
            row := 1
        if row {
            lv.Modify(row, "Select Focus Vis")
            Load(row)
        } else
            Load(0)
    }

    Load(row) {
        ed.cur := row ? ed.rows[row] : 0
        on := ed.cur > 0
        for c in [trigE, nameE, bodyE, repCB, boxLV, bAddBox, bEditBox, bDelBox, bCopy, bDel]
            c.Enabled := on
        secDD.Enabled := on && ed.doc.sections.Length
        if !on {
            ed.loading := true
            trigE.Value := "", nameE.Value := "", bodyE.Value := "", repCB.Value := 0
            ed.loading := false
            boxLV.Delete(), prevE.Value := "", probT.Text := ""
            return
        }
        t := ed.doc.tpls[ed.cur]
        ed.loading := true
        trigE.Value := t.trig
        nameE.Value := t.name
        bodyE.Value := StrReplace(t.body, "`n", "`r`n")
        repCB.Value := t.repeat
        if ed.doc.sections.Length {
            for i, s in ed.doc.sections
                if s.name = t.section
                    secDD.Choose(i)
        }
        ed.loading := false
        Refresh()
    }

    ; What's in the boxes now, into the template and its line
    Changed(*) {
        if ed.loading || !ed.cur
            return
        t := ed.doc.tpls[ed.cur]
        nt := Trim(trigE.Value), nn := Trim(nameE.Value), nb := StrReplace(bodyE.Value, "`r`n", "`n"), nr := repCB.Value
        if nt == t.trig && nn == t.name && nb == t.body && nr = t.repeat
            return
        t.trig := nt, t.name := nn, t.body := nb, t.repeat := nr
        ed.doc.lines[t.line] := EdLine(t)
        for r, i in ed.rows
            if i = ed.cur
                lv.Modify(r, , t.trig, t.name)
        Dirty()
        Refresh()
    }

    Refresh() {
        t := ed.doc.tpls[ed.cur]
        boxLV.Opt("-Redraw")
        boxLV.Delete()
        ed.boxes := []
        seen := Map()
        for tok in EdTokens(t.body) {
            if seen.Has(tok.key)
                continue
            seen[tok.key] := true
            b := BoxParse(SubStr(tok.code, 2, -1))
            ed.boxes.Push(tok)
            boxLV.Add(, b.name, BoxKindName(b), BoxDetails(b))
        }
        boxLV.Opt("+Redraw")
        try prevE.Value := StrReplace(EdPreview(t.body, ed.doc), "`n", "`r`n")
            . (t.repeat ? "`r`n(Add another puts more lines like this one in the same log)" : "")
        catch
            prevE.Value := "(can't show this yet: check the { } boxes)"
        probT.Text := EdProblems(ed.doc, ed.cur, ed.others)
    }

    Dirty() {
        ed.dirty := true
        Status()
    }

    Status(msg := "") {
        statT.Text := msg != "" ? msg : ed.dirty ? "Changes not saved yet." : ed.doc.tpls.Length " templates, " ed.doc.lists.Length " shared lists. Nothing changed yet."
        bSave.Enabled := ed.dirty
    }

    ; -- new, copy, delete, move to another section
    ; The line number a new template goes in at: the end of its section
    InsertAt(section) {
        last := 0, head := 0
        for t in ed.doc.tpls
            if t.section = section
                last := t.line
        for s in ed.doc.sections
            if s.name = section
                head := s.line
        if last
            return last + 1
        if head
            return head + 1
        return ed.doc.lines.Length + 1
    }

    AddLine(at, line) {
        ed.doc.lines.InsertAt(Min(at, ed.doc.lines.Length + 1), line)
        EdScan(ed.doc)
        Dirty()
        search.Value := ""
        for i, t in ed.doc.tpls
            if t.line = at {
                Filter(i)
                return
            }
        Filter()
    }

    NewTpl(*) {
        section := ed.cur ? ed.doc.tpls[ed.cur].section : ed.doc.sections.Length ? ed.doc.sections[ed.doc.sections.Length].name : ""
        trig := ";new", n := 1
        while UsedTrig(trig)
            trig := ";new" (++n)
        AddLine(InsertAt(section), trig " (New template) = Type the log here.")
        trigE.Focus()
        SendMessage 0xB1, 0, -1, trigE
    }

    CopyTpl(*) {
        if !ed.cur
            return
        t := ed.doc.tpls[ed.cur]
        trig := t.trig "2", n := 2
        while UsedTrig(trig)
            trig := t.trig (++n)
        c := {trig: trig, name: t.name != "" ? t.name " (copy)" : "", body: t.body, repeat: t.repeat}
        AddLine(t.line + 1, EdLine(c))
        trigE.Focus()
        SendMessage 0xB1, 0, -1, trigE
    }

    UsedTrig(trig) {
        for t in ed.doc.tpls
            if t.trig = trig
                return true
        return false
    }

    DeleteTpl(*) {
        if !ed.cur
            return
        t := ed.doc.tpls[ed.cur]
        g.Opt("+OwnDialogs")
        if MsgBox("Delete " t.trig (t.name != "" ? " (" t.name ")" : "") "?`n`nIt's gone once you Save (a copy of the old file is kept in the backups).", "Template editor", "YesNo Icon? Default2") != "Yes"
            return
        ed.doc.lines.RemoveAt(t.line)
        next := ed.cur
        EdScan(ed.doc)
        Dirty()
        Filter(Min(next, ed.doc.tpls.Length))
    }

    MoveSection(*) {
        if ed.loading || !ed.cur || !secDD.Value
            return
        t := ed.doc.tpls[ed.cur]
        want := ed.doc.sections[secDD.Value].name
        if want = t.section
            return
        line := ed.doc.lines[t.line]
        ed.doc.lines.RemoveAt(t.line)
        EdScan(ed.doc)
        at := InsertAt(want)
        ed.doc.lines.InsertAt(Min(at, ed.doc.lines.Length + 1), line)
        EdScan(ed.doc)
        Dirty()
        for i, x in ed.doc.tpls
            if x.line = at
                Filter(i)
    }

    ; -- boxes
    ; row 0 = add a new box at the cursor; -1 = the box the cursor is in
    BoxDlg(row) {
        if !ed.cur
            return
        t := ed.doc.tpls[ed.cur]
        raw := StrReplace(StrReplace(bodyE.Value, "`r`n", "`n"), "`n", "`r`n")
        selA := 0, selB := 0
        DllCall("SendMessage", "Ptr", bodyE.Hwnd, "UInt", 0xB0, "UInt*", &selA, "UInt*", &selB)   ; EM_GETSEL
        tok := ""
        if row = -1 {
            ; the box the cursor is in, if any
            ; the cursor's place counted without the line breaks' extra character
            StrReplace(SubStr(raw, 1, selA), "`r`n", , , &breaks)
            at := selA - breaks
            for x in EdTokens(StrReplace(raw, "`r`n", "`n"))
                if at >= x.pos - 1 && at <= x.pos - 1 + x.len
                    tok := x
            if !tok {
                g.Opt("+OwnDialogs")
                MsgBox "Pick a box in the list first (or click inside one in the wording).", "Template editor"
                return
            }
        } else if row > 0
            tok := ed.boxes[row]
        b := tok ? BoxParse(SubStr(tok.code, 2, -1)) : BoxParse("")
        names := []
        for l in ed.doc.lists
            names.Push(l.name)
        for k in Lists
            if !HasVal(names, k)
                names.Push(k)
        BoxForm(g, b, names, tok ? "" : NamesInUse(t.body), Done)

        Done(code) {
            body := StrReplace(bodyE.Value, "`r`n", "`n")
            if tok {
                nb := BoxParse(SubStr(code, 2, -1))
                ; the first one is replaced; any other spot with the same box gets the new name
                body := SubStr(body, 1, tok.pos - 1) code SubStr(body, tok.pos + tok.len)
                if nb.name !== tok.key {
                    for x in EdTokens(body)
                        if x.key == tok.key
                            body := StrReplace(body, x.code, "{" nb.name SubStr(x.code, 2 + StrLen(x.key)), , , 1)
                }
                bodyE.Value := StrReplace(body, "`n", "`r`n")
                Changed()
                return
            }
            ; a new box goes where the cursor was
            raw := StrReplace(body, "`n", "`r`n")
            bodyE.Value := SubStr(raw, 1, selA) code SubStr(raw, selB + 1)
            Changed()
            bodyE.Focus()
            SendMessage 0xB1, selA + StrLen(code), selA + StrLen(code), bodyE
        }
    }

    NamesInUse(body) {
        names := Map()
        names.CaseSense := false
        for x in EdTokens(body)
            names[x.key] := true
        return names
    }

    RemoveBox(*) {
        row := boxLV.GetNext()
        if !ed.cur || !row
            return
        key := ed.boxes[row].key
        body := StrReplace(bodyE.Value, "`r`n", "`n")
        for x in EdTokens(body)
            if x.key == key
                body := StrReplace(body, x.code, "", , , 1)
        body := RegExReplace(body, " {2,}", " ")
        bodyE.Value := StrReplace(body, "`n", "`r`n")
        Changed()
    }

    ; -- shared lists
    FillLists(keep := 0) {
        llv.Opt("-Redraw")
        llv.Delete()
        for l in ed.doc.lists
            llv.Add(, "@" l.name, l.items.Length)
        llv.Opt("+Redraw")
        if ed.doc.lists.Length {
            row := keep && keep <= ed.doc.lists.Length ? keep : 1
            llv.Modify(row, "Select Focus Vis")
            LoadList(row)
        } else
            LoadList(0)
    }

    LoadList(row) {
        ed.curList := row
        litemsE.Enabled := row > 0, bRenList.Enabled := row > 0, bDelList.Enabled := row > 0
        ed.loading := true
        if !row {
            lnameT.Text := "No shared lists in this file yet. New list makes one.", litemsE.Value := "", lusedT.Text := ""
            ed.loading := false
            return
        }
        l := ed.doc.lists[row]
        s := ""
        for it in l.items
            s .= it "`r`n"
        litemsE.Value := s
        ed.loading := false
        lnameT.Text := "@" l.name "   (in a box it's written  {Table: @" l.name "})"
        used := UsedBy(l.name)
        lusedT.Text := used != "" ? "Used by: " used : "Not used by any template in this file yet."
    }

    UsedBy(name) {
        used := ""
        for t in ed.doc.tpls
            if RegExMatch(t.body, "i)[:|]\s*@\Q" name "\E\s*[|}]")
                used .= (used = "" ? "" : ", ") t.trig
        return used
    }

    ListChanged(*) {
        if ed.loading || !ed.curList
            return
        l := ed.doc.lists[ed.curList]
        items := []
        for it in StrSplit(StrReplace(litemsE.Value, "`r`n", "`n"), "`n")
            if Trim(it) != ""
                items.Push(Trim(StrReplace(StrReplace(StrReplace(it, "|"), "{"), "}")))
        l.items := items
        ed.doc.lines[l.line] := EdListLine(l)
        llv.Modify(ed.curList, , "@" l.name, items.Length)
        Dirty()
        if ed.cur
            Refresh()
    }

    NewList(*) {
        g.Opt("+OwnDialogs")
        ib := InputBox("Name of the new list (one word, like tables or pits):", "New shared list", "w360 h140")
        if ib.Result != "OK"
            return
        name := Trim(ib.Value, " @`t")
        if !RegExMatch(name, "^[\w-]+$") {
            MsgBox "A list name is one word: letters, numbers, - or _.", "Template editor", "Icon!"
            return
        }
        for l in ed.doc.lists
            if l.name = name {
                MsgBox "There's already a list called @" name ".", "Template editor", "Icon!"
                return
            }
        ; after the last list, or before the first template
        at := ed.doc.lists.Length ? ed.doc.lists[ed.doc.lists.Length].line + 1
            : ed.doc.tpls.Length ? ed.doc.tpls[1].line : ed.doc.lines.Length + 1
        ed.doc.lines.InsertAt(Min(at, ed.doc.lines.Length + 1), "@" name " = ")
        EdScan(ed.doc)
        Dirty()
        for i, l in ed.doc.lists
            if l.name = name
                FillLists(i)
        litemsE.Focus()
    }

    RenameList(*) {
        if !ed.curList
            return
        l := ed.doc.lists[ed.curList]
        g.Opt("+OwnDialogs")
        ib := InputBox("New name for @" l.name " (every template that uses it is changed too):", "Rename list", "w380 h150", l.name)
        if ib.Result != "OK"
            return
        name := Trim(ib.Value, " @`t")
        if name == l.name
            return
        if !RegExMatch(name, "^[\w-]+$") {
            MsgBox "A list name is one word: letters, numbers, - or _.", "Template editor", "Icon!"
            return
        }
        old := l.name
        l.name := name
        ed.doc.lines[l.line] := EdListLine(l)
        for t in ed.doc.tpls {
            nb := RegExReplace(t.body, "i)([:|]\s*)@\Q" old "\E(?=\s*[|}])", "$1@" name)
            if nb != t.body {
                t.body := nb
                ed.doc.lines[t.line] := EdLine(t)
            }
        }
        EdScan(ed.doc)
        Dirty()
        FillLists(ed.curList)
        Filter(ed.cur)
    }

    DeleteList(*) {
        if !ed.curList
            return
        l := ed.doc.lists[ed.curList]
        g.Opt("+OwnDialogs")
        if (used := UsedBy(l.name)) != "" {
            MsgBox "@" l.name " is used by " used ". Change those boxes first, then delete the list.", "Template editor", "Icon!"
            return
        }
        if MsgBox("Delete the list @" l.name "?", "Template editor", "YesNo Icon? Default2") != "Yes"
            return
        ed.doc.lines.RemoveAt(l.line)
        EdScan(ed.doc)
        Dirty()
        FillLists(ed.curList)
        Filter(ed.cur)
    }

    ; -- saving and closing
    Save() {
        g.Opt("+OwnDialogs")
        probs := ""
        for i, t in ed.doc.tpls
            if (p := EdProblems(ed.doc, i, ed.others)) != ""
                probs .= t.trig ":  " StrReplace(p, "`n", "`n      ") "`n"
        if probs != "" && MsgBox("These need fixing:`n`n" probs "`nWatchlog skips a template with a problem (and says why) until it's fixed. Save anyway?", "Template editor", "YesNo Icon! Default2") != "Yes"
            return false
        if ed.which = 1 && Cfg["SharedTemplates"] != "" && !ed.teamOk {
            if MsgBox("This is the team's templates file. Saving changes the wording on every bay once OneDrive syncs it.`n`nSave it?", "Template editor", "YesNo Icon? Default1") != "Yes"
                return false
            ed.teamOk := true
        }
        if FileTimeOf(ed.doc.file) != ed.doc.time
            && MsgBox("Someone (or OneDrive) changed this file since the editor opened it.`n`nSave over it anyway? (No = keep theirs: close the editor and open it again.)", "Template editor", "YesNo Icon! Default2") != "Yes"
            return false
        ver := ed.which = 1 ? EdBumpVersion(ed.doc) : ""
        try EdWrite(ed.doc)
        catch as e {
            MsgBox "Couldn't save " ed.doc.file ":`n" e.Message "`n`nIf OneDrive is syncing, press Save again in a moment.", "Template editor", "Icon!"
            return false
        }
        ed.dirty := false, ed.saved := true
        Activity("Template editor: saved " ed.doc.file " (" ed.doc.tpls.Length " templates" (ver != "" ? ", wording version " ver : "") ")")
        Status("Saved" (ver != "" ? " (wording version " ver ")" : "") ". The new wording works as soon as you close the editor.")
        return true
    }

    CloseEd(*) {
        global EditorWin
        if !AskSave()
            return true
        EditorWin := ""
        g.Destroy()
        if ed.saved {
            Tip("Loading the new templates...", 1500, true)
            Sleep 300
            ReloadOnce()
        }
    }
}

; The box form: what a box is called, what goes in it, and the extras.
; done(code) gets the finished box, like {Amount: money | thousands}.
BoxForm(owner, b, listNames, inUse, done) {
    d := WGui("+AlwaysOnTop +Owner" owner.Hwnd, b.name = "" ? "Add a box" : "Box: " b.name)
    d.SetFont("s10", "Segoe UI")
    d.MarginX := 16, d.MarginY := 12
    d.AddText("w520", "Name (shown above the box on the form):")
    nameE := d.AddEdit("w300", b.name)
    d.AddText("w520 y+12", "What goes in it:")
    names := [], idx := 1
    for i, k in BoxKinds() {
        names.Push(k[2])
        if k[1] = b.kind
            idx := i
    }
    kindDD := d.AddDropDownList("w360 r12 Choose" idx, names)

    d.SetFont("s10 bold")
    d.AddText("xm y+14", "Choices")
    d.SetFont("s10 norm")
    listT := d.AddText("xm y+6", "Shared list:")
    choices := listNames.Clone()
    lidx := 0
    for i, n in choices
        if n = b.list
            lidx := i
    if !lidx && b.list != ""
        choices.Push(b.list), lidx := choices.Length
    listDD := d.AddDropDownList("x+8 yp-3 w200" (lidx ? " Choose" lidx : ""), choices)
    itemsT := d.AddText("xm y+10 w520", "Choices, one per line:")
    s := ""
    for it in b.items
        s .= it "`r`n"
    itemsE := d.AddEdit("xm w520 r6 Multi WantReturn", s)
    pickCB := d.AddCheckbox("xm" (b.pick ? " Checked" : ""), "Must pick one of the choices (no typing your own)")
    fromCB := d.AddCheckbox("xm" (b.fromcopy ? " Checked" : ""), "Open on the job title found in the copied text")
    minsT := d.AddText("xm y+8", "Plus this many minutes:")
    minsE := d.AddEdit("x+8 yp-3 w60 Number", b.mins ? b.mins : "")
    thouCB := d.AddCheckbox("xm y+8" (b.thousands ? " Checked" : ""), "A decimal point means thousands (3.3 becomes 3,300)")

    d.SetFont("s10 bold")
    d.AddText("xm y+14", "Extras (optional)")
    d.SetFont("s10 norm")
    capsCB := d.AddCheckbox("xm y+6" (b.caps ? " Checked" : ""), "Capitals in machine numbers (b1410 becomes B1410)")
    upperCB := d.AddCheckbox("xm" (b.upper ? " Checked" : ""), "ALL CAPITALS (rn becomes RN)")
    d.AddText("xm y+10", "If it's left empty, leave:")
    blankDD := d.AddDropDownList("x+8 yp-3 w150 Choose" b.blankMode, ["XX", "nothing", "this text:"])
    blankE := d.AddEdit("x+8 yp w140", b.blank)
    d.AddText("xm y+10", "When filled in, put in front:")
    prefixE := d.AddEdit("x+8 yp-3 w70", b.prefix)
    d.AddText("x+12 yp+3", "and after:")
    suffixE := d.AddEdit("x+8 yp-3 w70", b.suffix)
    d.AddText("xm y+10", "Put in front of a number only:")
    numE := d.AddEdit("x+8 yp-3 w120", b.numprefix)
    d.AddText("xm y+10", "Fill in")
    condValE := d.AddEdit("x+8 yp-3 w100", b.condVal)
    d.AddText("x+8 yp+3", "when another box starts with")
    condWhenE := d.AddEdit("x+8 yp-3 w80", b.condWhen)

    d.SetFont("s9 c707070")
    d.AddText("xm y+14", "In the wording it's written:")
    d.SetFont("s10 c000000", "Consolas")
    codeE := d.AddEdit("xm w520 r2 ReadOnly -TabStop BackgroundF1F5F5")
    d.SetFont("s10", "Segoe UI")
    okB := d.AddButton("xm y+12 w120 Default", "OK")
    d.AddButton("x+6 w120", "Cancel").OnEvent("Click", Cancel)
    okB.OnEvent("Click", OK)
    d.OnEvent("Escape", Cancel)
    d.OnEvent("Close", Cancel)
    for c in [nameE, itemsE, minsE, blankE, prefixE, suffixE, numE, condValE, condWhenE]
        c.OnEvent("Change", Update)
    for c in [kindDD, listDD, blankDD]
        c.OnEvent("Change", Update)
    for c in [pickCB, fromCB, thouCB, capsCB, upperCB]
        c.OnEvent("Click", Update)
    owner.Opt("+Disabled")
    Update()
    d.Show()
    nameE.Focus()

    ; Reads the form into the box, greys out what doesn't apply
    Read() {
        b.name := Trim(StrReplace(StrReplace(StrReplace(StrReplace(nameE.Value, ":"), "{"), "}"), "|"))
        b.kind := BoxKinds()[kindDD.Value][1]
        b.list := listDD.Text
        b.items := []
        for it in StrSplit(StrReplace(itemsE.Value, "`r`n", "`n"), "`n")
            if (it := Trim(Clean(it))) != ""
                b.items.Push(it)
        b.pick := pickCB.Value, b.fromcopy := fromCB.Value
        b.mins := IsInteger(minsE.Value) ? Integer(minsE.Value) : 0
        b.thousands := thouCB.Value, b.caps := capsCB.Value, b.upper := upperCB.Value
        b.blankMode := blankDD.Value, b.blank := Clean(blankE.Value)
        b.prefix := Clean(prefixE.Value), b.suffix := Clean(suffixE.Value), b.numprefix := Clean(numE.Value)
        b.condVal := Clean(condValE.Value), b.condWhen := Trim(StrReplace(Clean(condWhenE.Value), "="))
        return b
    }

    Clean(s) => StrReplace(StrReplace(StrReplace(s, "|"), "{"), "}")

    Update(*) {
        Read()
        listy := BoxListy(b.kind)
        listT.Enabled := listDD.Enabled := b.kind = "shared"
        itemsT.Enabled := itemsE.Enabled := listy
        itemsT.Text := b.kind = "shared" ? "Extra choices besides the list (optional), one per line:" : b.kind = "next" ? "Steps, in order, one per line:" : "Choices, one per line:"
        pickCB.Enabled := fromCB.Enabled := listy
        minsT.Enabled := minsE.Enabled := b.kind = "now"
        thouCB.Enabled := b.kind = "money"
        blankE.Enabled := blankDD.Value = 3
        codeE.Value := BoxBuild(b)
    }

    OK(*) {
        Read()
        d.Opt("+OwnDialogs")
        err := ""
        if b.name = ""
            err := "Give the box a name, like Machine or Amount."
        else if StrLower(b.name) = "repeat"
            err := "repeat is a special word. Pick another name."
        else if (b.kind = "list" || b.kind = "next") && !b.items.Length
            err := "Type at least one choice."
        else if b.kind = "shared" && b.list = ""
            err := "Pick a shared list (make one on the Shared lists tab first)."
        if err != "" {
            MsgBox err, "Box", "Icon!"
            return
        }
        if IsObject(inUse) && inUse.Has(b.name)
            && MsgBox("This log already has a box called " b.name ". Both spots get the same answer.`n`nUse the same name anyway?", "Box", "YesNo Icon? Default2") != "Yes"
            return
        code := BoxBuild(b)
        Cancel()
        done(code)
    }

    Cancel(*) {
        owner.Opt("-Disabled")
        d.Destroy()
        try WinActivate "ahk_id " owner.Hwnd
    }
}

; Makes my-templates.txt with its notes at the top (the first time)
MakeMineFile() {
    if FileExist(MyTemplatesFile)
        return true
    text := "
    (
# =====================================================================
#  MY TEMPLATES - your own extra templates
#  These go on top of the team's templates, for you only. Same format
#  as templates.txt (the notes at the top of it explain it all).
#  If the team file already uses a trigger, yours is skipped, so the
#  team wording always wins. Save this file and the script reloads.
#  The template editor (Ctrl+Alt+E) changes this file for you too.
#
#  Example (take the # off the start of the line to use it):
#  ;mynote (My note) = Operator note at {Time: now}: {Note}
# =====================================================================

    )"
    try FileAppend text, MyTemplatesFile, "UTF-8"
    catch as e {
        MsgBox "Couldn't make my-templates.txt:`n" e.Message, "Watchlog", "Icon!"
        return false
    }
    WatchTimes[MyTemplatesFile] := FileTimeOf(MyTemplatesFile)
    return true
}


; =====================================================================
;  LOOK  (v3.22.0)  -  the dark theme with a blue accent
;  Every window is made with WGui instead of Gui. It works out the colours
;  from the ones the window asks for (dark text becomes light, white
;  panels become dark, the old teal becomes the blue accent), so the
;  windows stay readable either way. Customize > "Dark look" turns it off
;  ([Look] Dark=no in settings.ini).
; =====================================================================

LookOn() => Cfg.Has("Dark") && Cfg["Dark"]

; Dark or light for the windows opened from now on
SetDarkLook(on) {
    Cfg["Dark"] := on
    TryIniWrite(on ? "yes" : "no", SettingsFile, "Look", "Dark")
    NoteOwnWrites()
    Tip("Saved. Windows you open from now on use the " (on ? "dark" : "light") " look.", 2500, true)
    BuildTrayMenu()
}

; The panel colour behind the numbers on the home window
LookCard() => LookOn() ? "262C34" : "E3EEEE"

LookRGB(c) {
    if !RegExMatch(c, "i)^[0-9A-F]{6}$")
        return ""
    v := Integer("0x" c)
    return [v >> 16, (v >> 8) & 255, v & 255]
}

LookLum(rgb) => (0.299 * rgb[1] + 0.587 * rgb[2] + 0.114 * rgb[3]) / 255

; A text colour for the dark look
LookText(c) {
    if (rgb := LookRGB(c)) = ""
        return c
    if !LookOn()                                                                       ; light look: only the old teal changes
        return rgb[1] + 40 < rgb[2] && rgb[1] + 40 < rgb[3] && Abs(rgb[2] - rgb[3]) < 40 ? "1F6FEB" : c
    mx := Max(rgb[1], rgb[2], rgb[3]), mn := Min(rgb[1], rgb[2], rgb[3])
    lum := LookLum(rgb)
    if mx - mn < 40
        return lum < 0.3 ? LOOK_FG : lum < 0.7 ? LOOK_MUTED : c
    if rgb[1] + 40 < rgb[2] && rgb[1] + 40 < rgb[3] && Abs(rgb[2] - rgb[3]) < 40     ; the old teal
        return LOOK_ACCENT
    if rgb[3] > rgb[1] + 60 && rgb[3] > rgb[2]                                        ; blues
        return "7DB8FF"
    return Format("{:02X}{:02X}{:02X}", rgb[1] + (255 - rgb[1]) * 0.5, rgb[2] + (255 - rgb[2]) * 0.5, rgb[3] + (255 - rgb[3]) * 0.5)
}

; A window colour for the dark look: the light backgrounds turn dark
LookBack(c) {
    if !LookOn() || (rgb := LookRGB(c)) = ""
        return c
    return LookLum(rgb) > 0.8 ? LOOK_BG : c
}

; "s10 norm c606060" -> the same with the colour fixed
LookFontOpts(o) {
    out := "", pos := 1
    while RegExMatch(o, "i)(?<![A-Za-z0-9])c([0-9A-F]{6})(?![A-Za-z0-9])", &m, pos) {
        out .= SubStr(o, pos, m.Pos - pos) "c" LookText(m[1])
        pos := m.Pos + m.Len
    }
    return out SubStr(o, pos)
}

LookInit() {
    static done := false
    if done || !LookOn()
        return
    done := true
    try {
        ux := DllCall("GetModuleHandle", "Str", "uxtheme", "Ptr")
        DllCall(DllCall("GetProcAddress", "Ptr", ux, "Ptr", 135, "Ptr"), "Int", 2)      ; dark controls and menus
        DllCall(DllCall("GetProcAddress", "Ptr", ux, "Ptr", 136, "Ptr"))
    }
}

LookTheme(hwnd, name) {
    try DllCall("uxtheme\SetWindowTheme", "Ptr", hwnd, "Str", name, "Ptr", 0)
}

; Dark title bar, then dark controls
LookWindow(g) {
    if !LookOn()
        return
    try {
        v := Buffer(4, 0)
        NumPut("Int", 1, v)
        DllCall("dwmapi\DwmSetWindowAttribute", "Ptr", g.Hwnd, "Int", 20, "Ptr", v, "Int", 4)
        DllCall("dwmapi\DwmSetWindowAttribute", "Ptr", g.Hwnd, "Int", 19, "Ptr", v, "Int", 4)
    }
    for hwnd, c in g
        try LookControl(c)
}

LookControl(c) {
    switch c.Type, false {
        case "Edit", "ListBox", "TreeView":
            c.Opt("+Background" LOOK_FIELD)
            LookTheme(c.Hwnd, "DarkMode_Explorer")
        case "ComboBox", "DDL":
            c.Opt("+Background" LOOK_FIELD)
            LookTheme(c.Hwnd, "DarkMode_CFD")
        case "ListView":
            bgr := (v) => ((v & 255) << 16) | (v & 0xFF00) | (v >> 16)
            SendMessage(0x1001, 0, bgr(Integer("0x" LOOK_FIELD)), c)       ; background
            SendMessage(0x1026, 0, bgr(Integer("0x" LOOK_FIELD)), c)       ; text background
            SendMessage(0x1024, 0, bgr(Integer("0x" LOOK_FG)), c)          ; text
            LookTheme(c.Hwnd, "DarkMode_Explorer")
            if hdr := SendMessage(0x101F, 0, 0, c)
                LookTheme(hdr, "DarkMode_ItemsView")
        case "Button", "CheckBox", "Radio", "GroupBox":
            LookTheme(c.Hwnd, "DarkMode_Explorer")
    }
}

class WGui extends Gui {
    __New(o?, t?, e?) {
        super.__New(o?, t?, e?)
        if LookOn() {
            LookInit()
            super.BackColor := LOOK_BG
            super.SetFont("c" LOOK_FG)
        }
        SetTimer(LookWindow.Bind(this), -60)           ; once more, for anything added after Show
    }
    SetFont(o := "", f := "") {
        if o = "" && f = "" && LookOn()
            return super.SetFont("c" LOOK_FG)
        return super.SetFont(LookFontOpts(o), f)
    }
    BackColor {
        get => super.BackColor
        set => super.BackColor := LookBack(value)
    }
    AddTab2(o := "", p := "") => super.AddTab2(LookOn() ? o " Buttons" : o, p)
    AddTab3(o := "", p := "") => super.AddTab3(LookOn() ? o " Buttons" : o, p)
    Show(o?) {
        LookWindow(this)
        return super.Show(o?)
    }
}
