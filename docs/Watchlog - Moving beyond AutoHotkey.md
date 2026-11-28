# Watchlog: moving beyond AutoHotkey

Written Nov 28, 2026. Updated the same evening with Jakob's answers (section 0). Jakob said the move can start (Nov 29, 2026). Nothing in today's Watchlog changes.

---

## 0. Decisions (Jakob, Nov 28, 2026)

| Question | Answer | What it changes |
|---|---|---|
| What "more substantial" means | Mostly a **more professional look**; sturdier and easier to grow is a bonus | The look comes first. Stage 1 is built to show the new look, because it's what your manager will judge. |
| Who it's for | **The whole surveillance team** in the end; a personal tool until then | Built for several operators from the start (own settings per Windows account, team folder), but nothing team-only is needed to use it yourself. |
| Home PC | **Yes, Windows** | You can install Visual Studio Community (free) at home to follow along, optional. |
| Who approves | **IT**, after your **manager** likes the look and pitches it | A short "for your manager" page and an IT summary come with Stage 1. |
| Code signing subscription | **Avoid it** | No paid signing. See section 7: unsigned while it's your personal tool (as today), then ask IT to sign or allow it with the company's own certificate once approved. |
| When to start | **Now** (from Nov 29) | Stage 0 and Stage 1 run side by side with confirming v3.38.0 to v3.40.4 on your bay. |
| Features to drop | **None. Keep absolutely everything.** | The new app must match every feature before the old one is retired. The full list is in "Watchlog - Feature list for the new app.md". |
| Team pilot with Michael | **Wait for the new app** | No team rollout of the AutoHotkey version. |
| Java Access Bridge | **Off** on your work PC | Alert Grid keeps using taught click spots, same as today. |

You asked whether Watchlog could stop being "just an AutoHotkey program" and become something more substantial. Short answer: yes, and there is a safe way to do it. The best route is a real Windows app written in C#, built a piece at a time while today's Watchlog keeps running on your bay. Some parts of Watchlog gain a lot from the move. Others gain nothing, and the plan is honest about which is which.

---

## 1. The short version

- **Recommended (Option B):** build a new Watchlog as a C# Windows app, one piece at a time. Today's AutoHotkey version stays installed and keeps doing your logs the whole time. Each piece moves over only after it works on your bay, and you can switch any piece back.
- **What you get:** a proper program with its own installer, nicer and sturdier windows, real data storage, automatic tests that catch mistakes before you ever see them, and a code base you can learn to read and change yourself.
- **What you do not get:** faster iTrak fills. iTrak runs through Citrix, and the waits for Citrix are what take the time. No language makes Citrix answer faster.
- **First step if you say yes:** a small, harmless companion app (time saved, shift dashboard, journal viewer) that only reads the files Watchlog already writes. It changes nothing in your logging and lets us sort out the building, signing and IT side with something that can't hurt you.

---

## 2. What Watchlog actually is today

Watchlog v3.40.4 is one AutoHotkey v2 script of about 15,100 lines with about 480 functions and 37 windows, turned into Watchlog.exe. It does four different kinds of work, and they matter differently for a move.

**A. Typing helpers (the "hands" on the keyboard)**
- Code words like `;jack` and `;face`, the `;t` / `;dd` stamps, and autocorrect in every program. These listen to every key you type and swap in text.
- Logins typed from Windows Credential Manager (passwords never sit in a file).
- Caps Lock guard and the other hotkeys (Ctrl+Alt+...).

**B. Driving other programs (the "hands" on other windows)**
- iTrak through Citrix: new daily log, full-entry logs, audits, incident reports, Save after fill. Citrix sends only a picture of the remote screen, so Watchlog can only press keys and click at the spots you taught it. There are no buttons or boxes it can "see".
- Alert Grid (a Java program): clear all, Caps Lock clear, taught click spots.
- SDS signing back in, start and end of shift (open and close programs), window layout, keeping SDS out of the Alert Grid's spot, the taskbar clock, hiding taskbar previews.

**C. Its own windows (the "face")**
- Forms, call pad, quick picker, shift journal, shift dashboard, time saved, shift count, count sheet, break tracker, template editor, settings, Customize, tutorial, home window, cheat sheet.

**D. Its data and housekeeping (the "memory")**
- templates.txt, my-templates.txt, incidents.txt, settings.ini, team-settings.ini and about a dozen other .ini files (spots, remembered boxes, picker, time saved).
- The shift journal, daily backups, restore and go back a version, updates from the team folder, the activity log.

---

## 3. What gains from a different language, and what doesn't

| Part | Gains from moving? | Why |
|---|---|---|
| **C. Windows (forms, pad, picker, dashboard, editor, settings)** | **Yes, a lot** | C# windows look like a modern Windows program, scale properly on any screen, handle long lists and tables easily, and are far easier to keep tidy than 37 hand-built AutoHotkey windows. |
| **D. Data (journal, time saved, counts, settings)** | **Yes** | A small database file (SQLite) instead of a dozen .ini files: no half-written files, easy reports by day, week or month, easy export for your manager. |
| **Testing** | **Yes, a lot** | C# can have automatic tests: the template rules, call pad shorthand, time math (like the audit end wrapping past midnight) get checked by a computer on every change, before a zip ever reaches you. Today v3.38.0 to v3.40.4 are all "built, not run" because the only real test is your bay. |
| **Structure** | **Yes** | One 15,000-line file is getting hard to change safely. A C# project is split into many small files with clear jobs, and the tools catch typos and wrong names before the program runs (the `joined` / `Joined` mix-up that broke v3.27.0 could not happen). |
| **Installer, updates, signing** | **Some** | A normal Windows installer and a signed exe look more ordinary to IT and antivirus. AutoHotkey exes tend to get flagged by antivirus more often, because AutoHotkey is also popular with bad actors. |
| **B. iTrak fills through Citrix** | **No** | Still a picture of a remote screen. Any language still presses keys and clicks taught spots, and still waits for Citrix. Same speed, same reliability. |
| **Alert Grid** | **No** | The Java Access Bridge (which would let a program see Alert Grid's real buttons) is off on your work PC, so it stays taught click spots, same as today. |
| **A. Code words, stamps, autocorrect, hotkeys** | **No** | This is exactly what AutoHotkey is best at. C# can do it (it uses the same Windows keyboard hook underneath), but it takes more code for the same result. |
| **Speed in general** | **No** | Asked before (a "low-level" language): the waits for other programs take the time, not Watchlog's own thinking. Still true. |

So the honest picture: the move is worth it for the face, the memory, testing and structure. It is not worth it for speed.

---

## 4. The choices of language

**C# (with .NET 10 and WPF windows): recommended.**
- Microsoft's own language for Windows programs. Best fit for "a real Windows app".
- Free tools (Visual Studio Community) and a huge amount of free learning material.
- Can be built as one self-contained exe: nothing extra to install on the bays, no admin rights needed, same as today.
- Downside: the exe is bigger (tens of MB rather than under 1 MB) and you learn a "proper" language, which is a steeper start than AutoHotkey.

**Python: possible, second choice.**
- The easiest language to learn and read.
- Weaker for Windows desktop windows, slower to start, and Python programs packed into an exe are flagged by antivirus a lot, which is a real problem on locked-down work PCs.

**Not recommended:**
- **Electron or a web app** (programs built like websites): 150 MB+, heavy on memory next to Alert Grid, SDS, CMP and Citrix, and still needs extra native parts for the keyboard work. A web server would also put surveillance log data on a server, which brings in IT and privacy questions far beyond this.
- **C, C++, Rust** (low-level languages): much harder to learn and no speed gain here (see the table).
- **Rewriting everything at once**: months with no working new version, then one risky switch-over day. The staged path below avoids that.

**Keeping AutoHotkey as the hands.** A real option, and part of the plan: the new app can show the windows and hold the data, and hand the finished text to the AutoHotkey part to type into iTrak. Whether the hands ever move to C# can be decided later, with real experience.

---

## 5. The staged path (keeps today's Watchlog running)

The rule for every stage: **your working Watchlog is never switched off to make room for an untested piece.** Both live side by side, in separate folders, and only one of them ever owns a given job. Watchlog already has module switches ([Modules] in settings, added in v3.37.0). When the new app takes over a job, the old one's switch for that job is turned off, and turning it back on is the way back.

**Stage 0: Settle the AutoHotkey version (runs alongside Stage 1).**
- Confirm v3.38.0 to v3.40.4 on your bay, so the old version is a known good base to fall back on.
- The full feature list (every hotkey, code word, window, setting and file) is written down as the checklist the new app must meet: "Watchlog - Feature list for the new app.md".
- Write down exactly how templates.txt and the settings files work (a "file rule book"), because the new app will read the same files. Your templates don't get retyped.
- You: install Visual Studio Community at home if you want to follow along and learn.

**Stage 1: The companion app, read only, built to show the new look. (Roughly 1 to 2 weeks of work.)**
- A new "Watchlog" window app that shows time saved, the shift dashboard and the journal, reading the files the AutoHotkey version already writes. Its job is also to be the thing you show your manager: the professional look, with your real numbers.
- It never types, clicks or changes a file. Zero risk to logging.
- The real point: we learn how to build, sign, install and get IT's okay for the new exe on something harmless.

**Stage 2: Editing moves over. (Roughly 2 to 3 weeks.)**
- Template editor, settings and Customize move to the new app. They write the same files, and the AutoHotkey version already reloads by itself when those files change.
- The data starts moving to the database here (journal, time saved), with the old files kept as a backup.

**Stage 3: The face moves over. (Roughly 4 to 6 weeks.)**
- Forms, call pad, quick picker, count sheet and break tracker are shown by the new app.
- When you press Enter, the new app hands the finished log to the AutoHotkey part, which fills iTrak exactly as it does today. Nothing about iTrak timing changes.

**Stage 4: Decide about the hands.**
- Option 1: keep AutoHotkey as a small "hands" helper for good (typing, iTrak, Alert Grid, code words). Much smaller and simpler than today's script.
- Option 2: move the hands into C# too, one job at a time, same switch-back rule. Then AutoHotkey is retired.
- Decide this with real experience from stages 1 to 3, not now.

**Total:** roughly 2 to 4 months of steady work to reach today's features. These are guesses, not promises. The slowest part is not writing code, it's testing each piece on a bay, because iTrak, Alert Grid and SDS only exist at work.

---

## 6. Risk to your daily tool

| Risk | How the plan handles it |
|---|---|
| New app breaks a log mid-shift | Old version stays installed; flip the job's switch back. Nothing is removed until the new piece has worked on your bay for a while. |
| Two programs fight over the same hotkey | Only one owner per job, set by the module switches. The new app checks and warns if both are on. |
| Your templates and settings get lost | New app reads the same files; it never deletes them; backups as today. |
| Work goes into the new app while the old one needs a fix | Bug fixes to the AutoHotkey version continue as normal through the whole move. |
| The move stalls halfway | Every stage leaves you with a working setup. Stopping after stage 1 or 2 is fine. |
| Everything is untested on a bay | Automatic tests cover the rules and math before you get a zip; you still test the iTrak parts on the bay, but with fewer surprises. |

---

## 7. IT, AppLocker, antivirus and signing

- **A new exe is a new conversation with IT.** Today Watchlog runs from %LOCALAPPDATA%\Programs\Watchlog and nothing blocks it. A new exe may be treated the same, or Defender, SmartScreen or AppLocker may stop it. Stage 1 exists partly to find this out on something harmless.
- **Signing, without a subscription (your choice).** A signed exe shows a publisher name instead of "unknown publisher". Paid signing (for example Azure Artifact Signing, about US$10 a month) is not needed. The plan instead:
  - **While it's your personal tool:** unsigned, exactly like Watchlog.exe today, which runs fine on your bay. Installed to your own app folder so Windows doesn't ask "run this file?" at sign-in (the fix from v3.35.4 carries over).
  - **Once IT approves it for the team:** IT either signs it with the company's own code-signing certificate, or adds it to their allow list. Both are normal for in-house tools and cost you nothing. This is a question for IT at pitch time.
  - A free "self-signed" certificate only works on PCs where IT installs it, so it's the same conversation with IT; not worth doing alone.
- **No admin rights needed.** Like today, the new app installs just for your Windows account.
- **No network, no server.** The new app works on files and the screen, like today. No log data leaves the PC except through the team folder you already use.
- **The script inside today's exe is plain text** (anyone with 7-Zip can read it). A C# exe is compiled, which is harder to read, though not impossible.
- **Your manager and IT** will want a short description in your own words. When the time comes, an IT summary for the new app can be written like the current one.

---

## 8. If you want to learn to code along the way

C# is a good first "real" language and fits this plan.

- **Start at home**, not on the bays: Visual Studio Community (free) on a home Windows PC.
- **Free learning:** Microsoft Learn's C# beginner path, and the C# Yellow Book by Rob Miles (free PDF, written for complete beginners).
- **How we'd work:** Claude keeps writing the code, but in small, well-named files with plain comments. Each stage you can read what changed and why, and try small changes yourself (a new box option, a new dashboard number) with the automatic tests telling you if something broke.
- It also works if you never write a line yourself. The plan doesn't depend on you learning.

---

## 9. The three options side by side

| | **A. Sturdier AutoHotkey** | **B. Staged move to C# (recommended)** | **C. Staged move to Python** |
|---|---|---|---|
| What it is | Keep AutoHotkey, split the script into ~12 files, add tests that run under Wine, signed exe and installer | New C# Windows app built in stages; AutoHotkey keeps running and may stay as the hands | Same staged idea, in Python |
| Feels like a "real program" | A bit more | Yes | Mostly |
| Effort | Small (a few weeks, spread out) | Large (2 to 4 months, spread out) | Large (similar to B) |
| Risk to daily logging | Lowest | Low (staged, switch back) | Low to medium (antivirus on packed Python exes) |
| IT and antivirus | Same as today | New approval; signed .NET apps look ordinary | New approval; packed Python is flagged often |
| Good for learning to code | Only AutoHotkey | Yes, a widely used language | Yes, easiest to read |
| Faster logs | No | No | No |

**Recommendation: B**, starting with Stage 0 and the read-only companion app in Stage 1. If, after Stage 1, IT won't allow a new exe or it feels like too much, fall back to A with nothing lost. **Jakob's answers (section 0) fit B: start Nov 29.**

---

## 10. Questions only you can answer (answered Nov 28, see section 0)

1. **What does "more substantial" mean most to you?** A more professional look for your manager and IT, something sturdier and easier to grow, something you can learn to work on yourself, or all of these?
2. **Who is it for in the end?** Your casino's surveillance team only, or something you'd want to take further one day? This changes how general the new app should be.
3. **Do you have a Windows PC at home** where Visual Studio could go, and would you like to follow along and learn, or just test?
4. **Who at work approves a new program on the bays,** and is it worth asking them now, before Stage 1, whether a new signed exe would be allowed?
5. **Are you willing to pay for code signing** (around US$10 a month, price to be checked)? (No: see section 7.)
6. **Should the move wait** until v3.38.0 to v3.40.4 are confirmed on your bay? (Recommended: yes, so the fallback is known good.)
7. **Is anything in today's Watchlog something you'd rather drop than move?** (For example the taskbar clock or hiding taskbar previews.) Fewer features to move means a faster move.
8. **The team pilot with Michael:** go ahead on the AutoHotkey version as planned, or wait for the new app?
9. **Is the Java Access Bridge switched on at work?** (Unknown is fine; it can be checked during Stage 1.)
