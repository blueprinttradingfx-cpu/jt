# Session state

## Current milestone
Phase H — first UI polish slice committed to `main`: generated uGUI buttons now receive restrained pointer/keyboard/gamepad press feedback through `UiButtonFeedback`, valid piece placements receive a short scale-pop response, and the Level Complete reward stars animate in sequence. A shared `UiMotionPreferences.ReduceMotion` switch suppresses decorative scale animations and screen/modal fades; it is not yet exposed in Settings or persisted. `CanvasGroupTransition` now fades primary screens and modals over 0.16 seconds while changing input ownership immediately. Unity verification remains pending. Phase G — Hard Mode domain and runtime integration committed to `main`. Approved rules: exact per-cell hit counts, stacking only on numbered cells, three random coin cells at +5 each, completion at exact hit counts, +25 base reward plus collected coin bonus, and unlimited retries without timer/move cap/Game Over. Implemented isolated HardModeLevel/Session/Generator, shared presenter/drag support, a four-piece Hard generator, numbered/coin board markers, red HARD HUD badge, Hard dialog routing, separate Hard progression, Hard completion reward/result presentation, and EditMode tests for domain plus reward idempotency/rollback. Unity compilation, EditMode/PlayMode execution, and Editor visual verification remain pending. The public Hard entry is `ScreenFlowController.OpenHardDialog()`; no selector control was added because the official mockup does not define one. Phase D Hint-only Shop/power-up inventory foundation remains committed; Unity tests are still pending. The user previously confirmed the normal playable loop works in Unity Editor.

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
- [x] Added `GameAudioService` and `AudioChannelSource` for independent SoundEffect/Music muting; corrected the channel routing so Sound controls only effects and Music controls only music.
- [x] Added `AudioChannelSourceTests` for independent channel preference behavior; Unity execution is pending.
- [x] Applied the saved vibration preference to successful placement haptics on supported mobile platforms.
- [x] Connected HUD hint use to free hints first, then a 10-coin cost; connected the 25-coin level reward and live coin balance to the HUD/navigation chips.
- [x] Added `ai/implementation-roadmap.md` and Phase A/B verification checklists.
- [x] Added UTC daily date keys and stable FNV-1a daily seed generation.
- [x] Added persisted daily completion records, one-time 25-coin reward, and consecutive-day streak calculation.
- [x] Added isolated Daily gameplay mode; daily runs do not overwrite endless level/seed/placements or award endless XP.
- [x] Wired Daily calendar history, streak display, Play Today, and completed-today state to persisted records.
- [x] Added Daily-specific gameplay HUD and completion-modal copy; completion returns to Daily instead of advancing endless progression.
- [x] Added `ai/phase-c-daily-challenge-verification.md`.

- [x] Phase G rules approved and documented in `ai/phase-g-hard-mode-rules.md`.
- [x] Added isolated Hard domain model/session/generator in `Assets/JT/Scripts/Domain/HardModeRules.cs`; normal-mode domain behavior remains unchanged.
- [x] Added `GameProgression.RecordHardLevelCompletion` for one-time +25 base reward, +5 per collected coin cell, and +10 XP.
- [x] Added `Assets/JT/Tests/EditMode/HardModeTests.cs`; Unity execution is pending.
- [x] Added `Assets/JT/Tests/EditMode/UiTransitionTests.cs` for reduced-motion immediate CanvasGroup visibility/input state; Unity execution is pending.
- [x] Added `UiTextCatalog` with source-copy fallback, culture-aware format templates, runtime translation dictionary replacement, and malformed-template fallback; `LocalizedUiText.BindFormat` retains runtime arguments for locale refresh. Generated screens and dynamic currency, level, progress, Hint count, Shop, Daily, and gameplay status values now use the catalog. Tests cover fallback, live refresh, dynamic source replacement, reset, formatted arguments, and malformed-template fallback. Unity execution is pending.
- [x] Added `UiAccessibilityAudit` for development-only reports on 44 × 44 touch-target sizing, missing target graphics, keyboard/gamepad navigation exclusion, potential text truncation/horizontal overflow, and estimated text contrast. It reports findings only; no approved mockup controls are resized or recolored. Seven EditMode tests cover target sizing, scaled controls, text-overflow thresholds, and WCAG contrast calculations; Unity execution is pending.
- [x] Phase E and Phase F provider-neutral integration contracts documented in `ai/phase-e-monetization-contract.md` and `ai/phase-f-leaderboard-contract.md`; external provider/product decisions remain blockers.
- [x] Phase I consolidated Android/store release checklist documented in `ai/phase-i-release-gate.md`; execution remains deferred until feature completion.
- [x] Phase H: added `CanvasGroupTransition` for primary-screen/modal fades; added `UiButtonFeedback` and installed it on runtime-generated buttons without changing button action routing; added a short success-only piece placement pop and a sequential Level Complete star celebration. Unity verification pending; see `ai/phase-h-polish.md`.
- [x] Phase D foundation: backward-compatible Hint inventory, overflow-safe soft-currency purchase methods, Shop confirmation/prices/inventory/insufficient-funds feedback, and controller-level Hint activation entry points with success/failure events.
- [x] Added nine `GameProgressionTests` EditMode checks for Hint Shop transactions, rollback, and legacy save compatibility; Unity test execution remains pending. Bomb and Swap have been removed from runtime product scope and Shop; obsolete saved Bomb/Swap data is ignored. Unity compile/runtime verification pending. See `ai/phase-d-power-up-rules.md`.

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
4. Phase D: saved Hint inventory, overflow-safe purchases, Hint action, Shop confirmation, inventory feedback, charge-before-presentation ordering, and nine EditMode regression tests are implemented. Remaining: run the EditMode suite and Unity verification. Bomb and Swap are removed from product scope and omitted from the runtime Shop. Details: `ai/phase-d-power-up-rules.md`.
5. Phase E: provider-neutral monetization contract is documented in `ai/phase-e-monetization-contract.md`; provider/account, placement IDs, billing product configuration, and consent/verification decisions are required before SDK integration.
6. Phase F: provider-neutral leaderboard contract is documented in `ai/phase-f-leaderboard-contract.md`; provider, identity, ranking metric, tie-break, period, and season rules are required before integration.
7. Phase G: approved Hard rules and domain/runtime integration are implemented. Remaining: Unity compile/EditMode/PlayMode verification, Editor visual acceptance, and a mode-selection UI entry point if/when the product defines one. See `ai/phase-g-hard-mode-rules.md`.
8. Phase H: button press/focus feedback, success-only placement pop, completion-star sequence, reduced-motion suppression switch, and primary-screen/modal CanvasGroup fades are implemented; remaining work is Unity verification, approved font/art import, production audio, remaining static-copy and locale/date-format review/localization UX, review of accessibility audit findings and actual visual contrast/text scaling, Fredoka binary import/assignment (source and OFL provenance documented), approved art/audio, user-facing reduced-motion preference, and mockup comparison. See `ai/phase-h-polish.md`.
9. Phase I: consolidated Android build, physical-device QA, store/privacy/release checks.

## Phase H asset inventory
- Railey's blank-face source image is already integrated from `Assets/JT/Resources/Branding/railey_blank.png`; face expressions, block-character features, board cells, and HUD ornaments are currently generated by original runtime sprite helpers.
- Fredoka source/license provenance is verified, but no font binary has been imported into Unity.
- No production audio clips or authored AudioSource scene assignments exist yet. Audio preference routing is implemented and independent channel behavior has EditMode coverage.
- Additional mascot/block/board art must come from an approved asset pack; no substitute artwork should be invented.

## External dependencies / decisions still required
- Ad network and monetization SDK configuration.
- Store billing product IDs and Remove Ads entitlement verification.
- Online leaderboard provider and player identity approach.
- Final audio assets/mixer and haptics adapter.
No credentials, signing keys, service accounts, or store secrets may be committed.

## Verification status
- Phase D foundation: source structure checked after Bomb and Swap removal; only Hint remains as a gameplay assistance feature. EditMode regression tests have been added but not run; no Unity compile or PlayMode verification has run.
- User-reported Unity Editor checks: initial playable flow and responsive touch/layout checks passed.
- Phase A progression/persistence: source committed, not yet verified by the user in Unity.
- Phase B settings/audio/haptics preference wiring: source committed, not yet verified by the user in Unity.
- Phase C Daily Challenge: source committed, not yet verified by the user in Unity. A basic source delimiter check passed; no Unity compile or PlayMode verification has run.
- No claim is made that the new save service has compiled or passed runtime tests.
- Android build/device QA: explicitly deferred by the user until feature completion.

## Next action
Continue Phase H polish on `main`. Verify `UiButtonFeedback` in Unity when the Editor is available; then implement placement/screen/completion motion and production asset integration only from approved/licensed sources. Phase G Unity verification remains pending. Do not modify normal-mode placement semantics. Keep Android build/device QA deferred until feature completion.
