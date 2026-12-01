# Phase C — Daily Challenge verification

Run these checks in the Unity Editor after pulling the latest `main` and allowing Unity to compile/import new scripts. Android builds remain deferred until the feature set is complete.

## UTC identity and deterministic generation

- [ ] Open Daily and confirm the month/calendar are based on UTC, not the device's local date.
- [ ] Start Today's Challenge twice from a clean profile on the same UTC date; confirm the generated board and tray are identical.
- [ ] Confirm the gameplay level label reads `DAILY CHALLENGE`.
- [ ] Confirm the daily seed is stable for a given `yyyy-MM-dd` key and differs for adjacent dates.
- [ ] Confirm the daily run uses the existing translation-only placement rules; no rotation or flipping is introduced.

## Isolation from endless progression

- [ ] Start an endless level and place at least one piece. Return Home, start Daily, then return to Home and press Play.
- [ ] Confirm the endless level number, seed, and partial placements are restored exactly.
- [ ] Complete a daily challenge and confirm endless level number, seed, completed-level count, and XP do not change.
- [ ] Restart a daily challenge and confirm it restarts the same date's puzzle without changing endless save data.

## Daily session recovery

- [ ] Start today's challenge, place multiple pieces, return Home, then reopen Daily and Play Today; confirm the same placements are restored.
- [ ] Close/relaunch the app during an unfinished Daily run; open Daily and Play Today; confirm the same date, deterministic board, and partial placements are restored.
- [ ] Restart the Daily run; confirm only the Daily snapshot is cleared and the endless level, seed, and placements remain unchanged.
- [ ] Simulate a Daily placement save failure; confirm the unsaved move is reverted to the last durable Daily snapshot.
- [ ] Complete a Daily run; confirm its active snapshot is cleared in the same save as the completion date and +25 coin reward.

## Reward idempotency and persistence

- [ ] Complete today's daily challenge and confirm the coin balance increases by 25 once.
- [ ] Confirm the Daily calendar marks today's date completed and the button changes to `COMPLETED`.
- [ ] Relaunch the app; confirm today's completed state remains and Play Today is disabled.
- [ ] Confirm reopening Daily or attempting to start today's challenge cannot award another reward.
- [ ] Confirm the completion modal says `DAILY COMPLETE!` and its action says `Back to Daily`.
- [ ] Complete a challenge on a later UTC date; confirm the next reward is granted once for that new date.

## Streak and calendar history

- [ ] With a fresh profile, complete one day and confirm the streak is 1.
- [ ] Complete the next consecutive UTC date and confirm the streak increments to 2.
- [ ] Skip one UTC date, then complete a later date; confirm the active streak restarts at 1.
- [ ] Confirm only dates actually completed are green in the calendar; unplayed past dates are not shown as completed.
- [ ] Confirm streak and calendar records survive app relaunch.

## Known limitation

Daily date identity is local-device UTC time. Manual clock changes can influence which date a client believes is current; preventing clock manipulation requires a trusted online date service/backend.
