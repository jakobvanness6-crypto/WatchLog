# Watchlog v3.40.1 - Test Checklist (built, NOT run)

Heads up: v3.35.3 to v3.40.0 have not been run on a bay yet either, so this zip also carries those untested changes (SDS spot, start with Windows fix, clicks in Time saved, quick picker, team setup, speed pass, shorthand for every code word, machine fills one line each, count sheet, recall boxes, bay per PC, open tables). If something other than the audit acts up, say which and roll back with tray > Advanced > Go back a version. The v3.40.0 steps are in archive/Watchlog v3.40.0 - Test Checklist.md.

Copy the templates.txt from the zip too. With the old one the form still shows the To box.

## The audit end time (the only change in v3.40.1)
1. Open an audit in iTrak, pick the employee on the Audit tab and copy their number, type `;audit`. Expect the form with Employee type, Employee #, From and Location. There is no To box any more.
2. "How it will look" shows `from 21:30 - 21:50` (From plus 20 minutes).
3. Change From to `2210`. The preview changes to `22:10 - 22:30` straight away.
4. Enter. In iTrak: Audit Start = From, Audit End = 20 minutes later, Duration 20:00. Console #, Area Audited, Remarks and the Requested By route as before.
5. Past midnight (any time, just type it): From `2350`. Preview says `23:50 - 00:10`. If you fill it in iTrak, Audit End has the NEXT day's date. (Cancel the audit after if it was only a test.)
6. Shift+Enter on the form pastes only the wording, with the worked-out end time.
7. Esc on the form, type `;audit` again within 10 minutes: what you typed comes back and the end time still follows From.
8. Optional: settings.ini `[ITrak]` add `AuditMinutes=15`, save, `;audit`: the preview ends 15 minutes after From. Take the line out again after.

If the end time is wrong or missing, send me the lines from tray > Advanced > Activity log that start with "Audit:".
