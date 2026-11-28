# Watchlog v3.40.4 - Test Checklist (built, NOT run)

Heads up: v3.35.3 to v3.40.3 have not been run on a bay yet either (earlier steps in archive/). If something acts up, tray > Advanced > Go back a version.

Copy the templates.txt from the zip too (wording Nov 28, 2026 (5)).

## ;face with no form
1. Copy a NEW alert # and its match %, type `;face`. Expect no form: a new daily log opens, fills Location, Topic, Reference NA and the Synopsis, and clicks End Time Now.
2. Copy only the alert # (no match %), `;face`: the form opens as before, so you can type the match.
3. `;face` again with the same alert # still copied: the form opens and says SAME as the last one logged. Nothing goes in by itself.
4. Wait over 2 minutes after copying, `;face`: the form opens (copies only count for 2 minutes).
5. Several alerts at once: the first goes straight in. For the next one, copy it and `;face` again (each gets its own log).
6. Check the Activity log and Time saved still count the face logs.
