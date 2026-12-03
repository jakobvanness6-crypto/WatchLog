# Watchlog 4.1.0 - Test Checklist

Smoother auto-fill. Built, NOT run on a bay. Tick what you try and send me anything that doesn't match, with the Activity log lines (tray > Advanced > Activity log).

## Install (1 minute)
1. Unzip "Watchlog 4.1.0.zip" somewhere new and start **Watchlog.exe**. It replaces the running one. Home or About says **4.1.0**.

## Facial rec (;face)
2. On the facial rec page in Edge, copy the alert # and then the match %. Click into any program and type `;face`. **No form opens**: iTrak opens a new daily log and fills it, End Time Now included.
3. Do the same with an alert # that is lower than, or the same as, the last one you logged. It goes in the same way, with no SAME / LOWER stop.
4. Copy only the alert #, type `;face`. The form opens with the alert # filled and the **cursor in Match** (not on Result). Type the match, Enter.
5. Copy the alert #, wait 5 minutes, copy the match, type `;face`. Both are still used (they now last 10 minutes).
6. If the page lets you, copy a block that has both the alert # and the match % in it. `;face` should get both from that one copy.
7. Open `;face` with nothing copied and press Esc. Copy a new alert # and match, type `;face` again. The new numbers go in, not what was in the closed form.

## Every code word
8. In Notepad, type `;Interior`, then turn Caps Lock on and type `;INTERIOR`. Both work.
9. `;fill`: type `10k` in Amount. The log says $10,000. `;jack`: type `5k`, the log says $5,000 (not 5,000,000).
10. `;audit` or any form with a time: type `21.30`. It becomes 21:30.

## If something here isn't wanted
- Case-sensitive code words back: settings.ini `[Triggers]` `AnyCase=no`.
- Copies kept for a different time: settings.ini `[Forms]` `FaceCopyMinutes=2` (any number of minutes).
