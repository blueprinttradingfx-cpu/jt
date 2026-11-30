# Session state

## Current milestone
Phase B — local progression, save-game foundation, and Settings preference wiring committed to `main`. The user has tested the current playable loop in Unity Editor and reported the following as working: Home/Daily card rendering, piece placement, hints, completion, Next Level, Pause/Resume, Restart, touch interaction, and responsive portrait layout.

Android APK builds and physical-device validation are intentionally deferred until the planned feature set is implemented.

## Product constraints
- Unity Editor: user-reported `6000.5.1f1`.
- Portrait puzzle game; square-grid polyomino silhouette packing.
- Pieces translate only; no rotation or flipping.
- Procedural levels from the beginning; deterministic seeds and independent solver validation.
- Original brand, UI, art, effects, audio, and level content.
- Official mockups in `ai/design/level-mode-screens/` are the canonical visual reference.
- Tetra Blocks is an architecture reference only, not a gameplay or asset source.
- Work on `main`; do not create unnecessary branches.
- Never hand-author Unity scene/prefab YAML or `.meta` files.

## Completed source work
- [x] Domain model, placement validation, bounded independent solver, deterministic PRNG, constructive procedural generator, and EditMode domain tests.
- [x] Puzzle session state, drag/drop presentation, board/tray fitting, hint witness flow, and central screen navigation.
- [x] Home, Gameplay HUD, Level Complete, Pause, Daily, Ranks, Shop, Settings, and Remove Ads screen scaffolds.
- [x] Unity runtime compile/runtime issues reported by the user were fixed in earlier commits; the user subsequently confirmed the current playable loop works.
- [x] Added `GameProgression`: versioned local JSON profile, backup recovery, coins, hints, XP, completed-level count, settings preferences, and active puzzle placement snapshots.
- [x] Connected `PuzzleGameFlow` to restore level/seed/placements, preserve a completed result after relaunch, and award completion only once.
- [x] Added interactive Sound, Music, and Vibration toggles to the official Settings modal and persisted their preferences.
- [x] Added `GameAudioService` and `AudioChannelSource` for independent SoundEffect/Music muting.
- [x] Applied the saved vibration preference to successful placement haptics on supported mobile platforms.
- [x] Connected HUD hint use to free hints first, then a 10-coin cost; connected the 25-coin level reward and live coin balance to the HUD/navigation chips.
- [x] Added `ai/implementation-roadmap.md` and `ai/phase-a-progression-verification.md`.

## Economy defaults (tunable)
- Starting balance: 655 coins.
- Starting free hints: 1.
- Level completion: +25 coins and +10 XP, once per level number.
- Hint: consume a free hint first; otherwise cost 10 coins.
These are implementation defaults, not immutable economy-balance decisions.

## Remaining implementation
1. Phase A verification in Unity Editor: fresh profile, reward idempotency, save/relaunch restoration, hint spending, and backup recovery.
2. Verify Phase A and Phase B in Unity Editor; attach `AudioChannelSource` to production audio sources as sound assets are added.
3. Phase C: deterministic UTC daily challenge, one-time daily reward, calendar history, and streak persistence.
4. Phase D: saved Swap/Bomb/Hint inventory, validated power-up actions, and coin purchases. Bomb behavior must be reconciled with the official gameplay design before implementation.
5. Phase E: banner/rewarded ads and Remove Ads purchase/restore. Provider and store configuration required.
6. Phase F: real online leaderboard integration. Provider, identity, ranking metric, and season rules required.
7. Phase G: Hard mode rules extracted from the official mockups and implemented as a separate mode; no invented Game Over condition in the untimed core mode.
8. Phase H: final Fredoka/font/art import, animations, audio, polish, and visual comparison against mockups.
9. Phase I: consolidated Android build, physical-device QA, store/privacy/release checks.

## External dependencies / decisions still required
- Ad network and monetization SDK configuration.
- Store billing product IDs and Remove Ads entitlement verification.
- Online leaderboard provider and player identity approach.
- Final audio assets/mixer and haptics adapter.
No credentials, signing keys, service accounts, or store secrets may be committed.

## Verification status
- User-reported Unity Editor checks: initial playable flow and responsive touch/layout checks passed.
- Phase A progression/persistence: source committed, not yet verified by the user in Unity.
- Phase B settings/audio/haptics preference wiring: source committed, not yet verified by the user in Unity.
- No claim is made that the new save service has compiled or passed runtime tests.
- Android build/device QA: explicitly deferred by the user until feature completion.

## Next action
User should pull latest `main`, allow Unity to import the new scripts and generate their `.meta` files, then run `ai/phase-a-progression-verification.md` and `ai/phase-b-settings-verification.md`. Fix compile/runtime issues before starting the Daily Challenge vertical slice.
