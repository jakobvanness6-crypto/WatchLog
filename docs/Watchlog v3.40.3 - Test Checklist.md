# Watchlog v3.40.3 - Test Checklist (built, NOT run)

Heads up: v3.35.3 to v3.40.2 have not been run on a bay yet either (steps for v3.40.1 and v3.40.2 are in archive/). If something acts up, tray > Advanced > Go back a version.

Copy the templates.txt from the zip too (wording Nov 28, 2026 (4)).

## ;face opens a new daily log
1. With NO daily log open: copy the alert # and match %, type `;face`, Enter. Expect a new daily log to open, Location Security Desk - Main Lobby, Topic Facial Recognition Alert Rejected, Reference NA, the Synopsis, and End Time's Now clicked.
2. With a daily log ALREADY open (another log half done): `;face`, Enter. Expect a NEW daily log for the face alert; the open one is not touched.
3. Several alerts with Add another (Ctrl+Enter): all go into the one new log.
4. Shift+Enter on the form still just pastes the wording.
5. Other code words (;cards, ;fill...) still fill a daily log that is already open, as before.
6. End Time Now not clicked? Teach it with Ctrl+Alt+Shift+F (5th spot) and check the Activity log.
