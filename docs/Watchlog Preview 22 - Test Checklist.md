# Watchlog Preview 22 - Test Checklist (built, NOT run)

For the new app, "Watchlog Preview 4.0 preview 22.zip" (in the new app folder). The build passed on GitHub, but nobody has run it on a bay yet.

Already confirmed on your bay with preview 21, so not on this sheet: Alert Grid clear, full-entry daily logs, SDS sign back in, the taskbar clock coming back.

How to use this sheet:
- Tick each box as it works. If a step misbehaves, write what happened on the "Problem" line.
- Activity log: tray > Advanced > **Activity log** (it opens in Notepad; newest lines are at the bottom). Copy the lines from around the time it went wrong onto the "Log line" line.
- Use made-up logins and passwords for testing (like `;zz` / `test123`). Never write a real password on this sheet or send it to me.
- Keep a copy of the preview 22 zip somewhere safe before you start. You need it for the updates test at the end.

## 0. Start
- [ ] Unzip preview 22 over your current copy (or into its own folder) and start **Watchlog Preview.exe**. If Windows says "protected your PC": More info, Run anyway.
  Expect: the window opens. The first start after a new version says which version you are on.
- [ ] Read the grey note under the mode line on the left (the preview 22 change).
  Expect: it does NOT say the count sheet is still in your old Watchlog.
- [ ] In a count log, press **Ctrl+Alt+T**.
  Expect: the count sheet asks tables/slots and which pod first, then stamps lines. **Ctrl+Alt+Shift+T** shows the sheet.
  Problem: ______________________  Log line: ______________________

## 1. Tray
- [ ] Find the Watchlog icon by the clock (it may be under the ^ arrow). Left click.
  Expect: Home opens. Right click opens the menu.
- [ ] Right click > look at the shortcut list, then click **Find a template**, **Cheat sheet**, **Count sheet**.
  Expect: each does the same as pressing its key.
- [ ] Click **Dark look**, then click it again.
  Expect: the look switches to dark and back.
- [ ] Tick **Start with Windows**. Press Win+R, type `shell:startup`, Enter.
  Expect: a "Watchlog Preview" shortcut is in that folder. (If the exe is in OneDrive, the shortcut points to a copy in %LOCALAPPDATA%\Programs\Watchlog Preview.) Leave it ticked, since the old Watchlog is off now.
- [ ] Make sure the OLD Watchlog's shortcut is NOT in that Startup folder.
  Expect: only "Watchlog Preview" is there.
- [ ] Advanced > **Check start with Windows**.
  Expect: it says what is set and that it is fine.
- [ ] Advanced > **Pause all shortcuts**, press Ctrl+Alt+H, then click Pause again and press Ctrl+Alt+H.
  Expect: nothing while paused, the cheat sheet after.
- [ ] Advanced > **Open Watchlog folder**.
  Expect: Explorer opens the folder.
  Problem: ______________________  Log line: ______________________

## 2. Settings
- [ ] Click **Settings** on the left.
  Expect: start and end of shift, Alert Grid, Updates and General sections, filled with your current settings.
- [ ] Change the Alert Grid wait between clicks (write down the old number: ____ ), press **Save**.
  Expect: it saves. Close and reopen the app: the new number is still there. Put it back to the old number and Save.
- [ ] Change something, then press **Cancel**.
  Expect: back to Home, nothing saved.
  Problem: ______________________  Log line: ______________________

## 3. Logins
Use a made-up login only.
- [ ] Click **Logins** on the left.
  Expect: your logins are listed with shortcut, program, reminder and "password saved" yes/no. No passwords are shown.
- [ ] Add a test login: shortcut `;zz`, username `test`, password `test123`, no program. Press **Save** on the page.
  Expect: it appears in the list.
- [ ] Try a bad shortcut (one with a space, or one that starts like a template, e.g. `;jack2`).
  Expect: it says why and doesn't add it.
- [ ] In Notepad type `;zz`.
  Expect: it refuses on purpose in Notepad (logins only type into their own program).
- [ ] Change the test login's password, Save. Then **Remove** it, Save.
  Expect: it's gone from the list.
- [ ] Shared templates: look at what it shows (don't change it).
  Expect: it names the templates file in use.
  Problem: ______________________  Log line: ______________________

## 4. Security
- [ ] Click **Security** on the left.
  Expect: a report of what is kept where, which logins have a saved password (yes/no only), and the never-list. No password anywhere.
- [ ] Press **Copy report** and paste it into Notepad.
  Expect: the same report, still no passwords.
  Problem: ______________________  Log line: ______________________

## 5. Teach screens
On a quiet moment, not mid-shift. Ctrl+Alt+Esc cancels any of them with nothing saved. These overwrite the spots you already have, so if one goes wrong, restore today's backup (step 8).
- [ ] Tray > Alert Grid > **Teach the clicks** (Ctrl+Alt+Shift+A). Hover each spot and press F8, answer the menu question.
  Expect: six steps, then "saved". Then **Ctrl+Alt+A** clears alerts with the new spots.
- [ ] Tray > iTrak > **Teach the click** (Ctrl+Alt+Shift+I).
  Expect: one or two points, then **Ctrl+Alt+D** opens a new daily log.
- [ ] **Teach the daily log fields** (Ctrl+Alt+Shift+F): Location, Topic, Reference, Synopsis, End Time's Now. Then **Teach the Save button**.
  Expect: a code word with a daily log (like ;cards) still fills every box.
- [ ] **Teach the incident report spots**: hover Create Incident, click it yourself, then hover each Incident File box.
  Expect: Ctrl+Alt+Shift+N fills the Incident File in order.
- [ ] **Teach the audit spots** and **Teach the audit Start spot**: Detail tab, Console #, Area, Start, End, Remarks, then your Requested By route (F8 before each click, Shift+F8 for a double-click, F9 when your name is in).
  Expect: ;audit fills the Audit window like before.
- [ ] Skip **Share my setup with the team** for now (there is no team folder yet).
  Problem: ______________________  Log line: ______________________

## 6. Clock
The clock came back for you already. Just check the options.
- [ ] Tray > Windows > **Clock at the bottom left of the taskbar**: off, then on.
  Expect: it goes and comes back, 24-hour with the date, follows light/dark.
- [ ] Open something full screen.
  Expect: the clock hides under it.
- [ ] Tray > Windows > **Hide taskbar window previews**: on, hover a taskbar button, then off.
  Expect: no preview picture while on, previews back when off.
  Problem: ______________________  Log line: ______________________

## 7. Team setup
Look only. Don't set up a team folder yet (Michael's pilot waits).
- [ ] Click **Team setup** on the left.
  Expect: green/amber/red lines for team folder, team-settings.ini, taught clicks, logins and screen scaling. Amber for the team folder is fine.
- [ ] Note anything red: ______________________
- [ ] Tray > Advanced > **Make a copy to share**, pick a new empty folder on the desktop.
  Expect: the folder gets the app, templates, guides and LaunchWork. Check that settings, notes, the journal and passwords are NOT in it. Delete the folder after.
  Problem: ______________________  Log line: ______________________

## 8. Backups
- [ ] Tray > Advanced > **Back up my settings and templates now**.
  Expect: it says how many files. A new folder is in %LOCALAPPDATA%\Watchlog\Backups.
- [ ] **Restore from a backup...**, pick the one you just made, Yes.
  Expect: it says it saved a "before restore" copy first, then restores. Your logs, spots and settings are the same as before.
  Problem: ______________________  Log line: ______________________

## 9. Tutorial
- [ ] Tray > **Tutorial**.
  Expect: six short steps. The typing steps need Take over typed code words on (it should be on already).
  Problem: ______________________  Log line: ______________________

## 10. Pause and restart keys
The old Watchlog is off, so these keys are free now.
- [ ] **Ctrl+Alt+P**, then Ctrl+Alt+H, then Ctrl+Alt+P again.
  Expect: paused (nothing happens), then resumed.
- [ ] **Ctrl+Alt+R**.
  Expect: the app closes and comes back in a few seconds, code words still work (`;t` in Notepad).
  Problem: ______________________  Log line: ______________________

## 11. Updates (last)
Riskiest one: it swaps the exe. Have your copy of the zip ready. Only if you have a folder you can use as a test team folder (Settings > Updates > own folder); otherwise skip and tell me.
- [ ] Tray > Advanced > **Check for an update now** with nothing newer in the folder.
  Expect: "you're up to date" (or "no team folder set").
- [ ] Put a newer `Watchlog Preview.exe` in that folder (I can send a preview 23 for this), check again, Yes.
  Expect: the app restarts on the new version and says which one. The old exe is kept in %LOCALAPPDATA%\Watchlog as "Watchlog Preview 22 (backup).exe".
- [ ] **Go back to the previous version...**
  Expect: preview 22 comes back, and "Offer the skipped update again" appears in the menu.
- [ ] If anything breaks here: unzip your saved preview 22 copy and start it.
  Problem: ______________________  Log line: ______________________

## Done
- [ ] Send me this sheet, or just the steps with something on their Problem line.
