# Session state

## Current milestone
Phase D — Shop and power-up inventory foundation committed to `main`; Swap and Hint action entry points are available. Shop purchase, consumption, and coin-spend transactions now roll back in-memory mutations when profile persistence fails, and inventory overflow is rejected. Bomb remains visible but unavailable for purchase or consumption pending targeting/removal rules; the in-game Swap affordance remains a product decision. Phase G Hard-mode design evidence has also been extracted and documented; implementation remains blocked on rule decisions. The user has tested the current playable loop in Unity Editor and reported the following as working: Home/Daily card rendering, piece placement, hints, completion, Next Level, Pause/Resume, Restart, touch interaction, and responsive portrait layout.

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
- [x] Added `ai/implementation-roadmap.md` and Phase A/B verification checklists.
- [x] Added UTC daily date keys and stable FNV-1a daily seed generation.
- [x] Added persisted daily completion records, one-time 25-coin reward, and consecutive-day streak calculation.
- [x] Added isolated Daily gameplay mode; daily runs do not overwrite endless level/seed/placements or award endless XP.
- [x] Wired Daily calendar history, streak display, Play Today, and completed-today state to persisted records.
- [x] Added Daily-specific gameplay HUD and completion-modal copy; completion returns to Daily instead of advancing endless progression.
- [x] Added `ai/phase-c-daily-challenge-verification.md`.

- [x] Phase G design extraction: documented confirmed Hard-mode evidence (numbered targets require multiple hits; coin cells are present; separate HARD state/dialog) and explicit unresolved hit/coin/completion/failure rules in `ai/phase-g-hard-mode-rules.md`. No Hard gameplay rules were guessed or implemented.
- [x] Phase D foundation: backward-compatible Swap/Bomb/Hint inventory fields, overflow-safe Swap/Hint soft-currency purchase methods, tray-only Swap action, Shop confirmation/prices/inventory/insufficient-funds feedback, and controller-level Swap/Hint activation entry points with success/failure events. Bomb's official 3×3 clear description is preserved, but purchase is disabled until targeting and piece-removal semantics are approved and implemented. Swap has no HUD control because the official Main mockup only shows Hint. Unity compile/runtime verification pending. See `ai/phase-d-power-up-rules.md`.

## Economy defaults (tunable)
- Starting balance: 655 coins.
- Starting free hints: 1.
- Level completion: +25 coins and +10 XP, once per level number.
- Hint: consume a free hint first; otherwise cost 10 coins.
These are implementation defaults, not immutable economy-balance decisions.

## Remaining implementation
1. Phase A verification in Unity Editor: fresh profile, reward idempotency, save/relaunch restoration, hint spending, and backup recovery.
2. Verify Phase A and Phase B in Unity Editor; attach `AudioChannelSource` to production audio sources as sound assets are added.
3. Phase C verification in Unity Editor: deterministic UTC seed, endless-save isolation, reward idempotency, relaunch persistence, and streak/calendar behavior.
4. Phase D: saved inventory, overflow-safe Swap/Hint purchases, tray-only Swap action, Hint action, Shop confirmation, and inventory feedback are implemented. Remaining: approve an in-game Swap affordance; define Bomb targeting and whether affected pieces are removed whole or partially, then implement Bomb; run Unity verification. Bomb is visible in the Shop at its official 200-coin price but cannot be purchased until it has a working action. Details: `ai/phase-d-power-up-rules.md`.
5. Phase E: banner/rewarded ads and Remove Ads purchase/restore. Provider and store configuration required.
6. Phase F: real online leaderboard integration. Provider, identity, ranking metric, and season rules required.
7. Phase G: Hard mode rules extracted from the official mockups; implementation pending approved hit, coin-cell, completion, and failure semantics. Keep it separate from the untimed core mode.
8. Phase H: final Fredoka/font/art import, animations, audio, polish, and visual comparison against mockups.
9. Phase I: consolidated Android build, physical-device QA, store/privacy/release checks.

## External dependencies / decisions still required
- Ad network and monetization SDK configuration.
- Store billing product IDs and Remove Ads entitlement verification.
- Online leaderboard provider and player identity approach.
- Final audio assets/mixer and haptics adapter.
No credentials, signing keys, service accounts, or store secrets may be committed.

## Verification status
- Phase D foundation: source structure checked and modified C# files have balanced braces; controller-level Swap/Hint activation entry points are committed. No Unity compile or PlayMode verification has run.
- User-reported Unity Editor checks: initial playable flow and responsive touch/layout checks passed.
- Phase A progression/persistence: source committed, not yet verified by the user in Unity.
- Phase B settings/audio/haptics preference wiring: source committed, not yet verified by the user in Unity.
- Phase C Daily Challenge: source committed, not yet verified by the user in Unity. A basic source delimiter check passed; no Unity compile or PlayMode verification has run.
- No claim is made that the new save service has compiled or passed runtime tests.
- Android build/device QA: explicitly deferred by the user until feature completion.

## Next action
Continue Phase D without changing the approved HUD: obtain the product decision for the Swap activation affordance and Bomb targeting/removal semantics, then implement the approved Bomb action. The official Hard-mode rule extraction is recorded in `ai/phase-g-hard-mode-rules.md`; do not implement Hard mode until hit, coin-cell, completion, and failure rules are approved. Unity verification remains part of the consolidated feature verification; Android build/device QA stays deferred until feature completion.
