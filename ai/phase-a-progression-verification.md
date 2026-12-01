# Phase A — Progression and persistence verification

Status: source implementation committed; run these checks in Unity Editor after pulling the latest `main`. Android build is intentionally deferred.

## First launch
- [ ] Clear the app's local data only when you are ready to test a fresh profile.
- [ ] Launch and confirm the saved default level/seed are used.
- [ ] Confirm the HUD and Home/secondary currency chips show the same coin balance.
- [ ] Confirm the hint badge shows the saved free-hint count.

## Economy
- [ ] Complete the current level.
- [ ] Confirm exactly 25 coins and 10 XP are added.
- [ ] Return to the completed result or relaunch before pressing Next Level; confirm no duplicate reward.
- [ ] Press Next Level and confirm the new level and seed are saved.
- [ ] Use a hint while a free hint remains; confirm the hint count decreases and coins do not.
- [ ] Use another hint with zero free hints; confirm 10 coins are deducted.
- [ ] With fewer than 10 coins and no free hints, confirm Hint is disabled and no balance changes.

## Session persistence
- [ ] Place one or more pieces and exit Play Mode, then relaunch.
- [ ] Confirm the same level, seed, and exact placements are restored.
- [ ] Restart and confirm the same puzzle returns empty.
- [ ] Complete the level, exit Play Mode, relaunch, and press Play.
- [ ] Confirm the completed result is restored and the reward is not granted again.

## Save recovery
- Source-level regression tests now cover failed normal-level and Daily completion writes: rewards, completion guards, and in-memory profile state must roll back. Unity execution remains pending.
- [ ] Confirm the profile is written under `Application.persistentDataPath`.
- [ ] Confirm a previous valid save is retained as `jt-profile-v1.backup.json` after subsequent writes.
- [ ] Do not manually corrupt production profile data; recovery can be tested with a disposable Editor profile only.

## Evidence and known limits
- The service uses local device storage only. It is not cloud-synced or tamper-proof.
- Daily challenge records, shop inventory, store entitlements, and online ranks are not implemented in Phase A.
- Source commits do not count as Unity compilation or runtime verification.
