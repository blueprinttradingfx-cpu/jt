# Session state

## Current milestone

**Current focus:** Phase 3 Editor verification is owner-confirmed passed in Unity `6000.6.5f1`, including compilation and the full EditMode TestRunner. The owner has now reconfirmed that compilation and all tests pass after the Settings preference-save failure feedback change; the focused regression test is included in that passing suite. Phase 4 Release Integration source preflight and planning continues. Phase 1 is passed; Phase 2 Android build/device hardening remains explicitly skipped. GPGS plugin work remains deferred until the owner installs the plugin. Android build/signing/device work is not being performed in this source-only pass. Remaining release blockers include unresolved target Android API, exact final SDK/plugin and merged-manifest review, GPGS resource/plugin setup, owner-supplied privacy/support inputs, final store assets/listing, Data Safety review, signing, and Android device QA. Audio listening and final visual/device QA also remain open. See `Docs/Release/Phase-4-Release-Integration.md`.

Phase H — runtime polish, localization-ready dynamic labels, accessibility diagnostics, font provenance, independent audio-channel routing, and the updated 12-screen Jigsaw design package are committed to `main`. The Railey blank-face source image is integrated; other character/board ornaments use original runtime sprite helpers. `ProceduralSynth` and `SoundDirector` now generate 11 SFX cue slots and looping music at runtime, with runtime-created AudioSources and independent Sound/Music preferences; listening and device QA remain open. Fredoka static TTF faces 500/600/700 and OFL notice are committed under `Assets/JT/Resources/Fonts/Fredoka/`; runtime uGUI layouts resolve Medium 500 and Bold 700 through `UiFont`, with Semibold 600 available for explicit use. Unity-generated `.meta` import/runtime verification, 600-weight hierarchy assignment, further approved art if supplied, and mockup comparison remain open. Optional external audio prompts remain drafts only; no external assets are required by the current runtime. See `ai/phase-h-audio-asset-spec.md` and `ai/phase-h-font-provenance.md`. `UiMotionPreferences.ReduceMotion` is implemented internally but not exposed in Settings because the official mockup does not define that control. Phase G — Hard Mode domain and runtime integration committed to `main`. Approved rules: exact per-cell hit counts, stacking only on numbered cells, three random coin cells at +5 each, completion at exact hit counts, +25 base reward plus collected coin bonus, and unlimited retries without timer/move cap/Game Over. Implemented isolated HardModeLevel/Session/Generator, shared presenter/drag support, a 6-12-piece Hard generator using ordinary polyominoes, numbered/coin board markers, red HARD HUD badge, Hard dialog routing, separate Hard progression, Hard completion reward/result presentation, and EditMode tests for domain plus reward idempotency/rollback. Unity compilation, EditMode/PlayMode execution, and Editor visual verification remain pending. Hard Mode is scheduled into normal progression every tenth level (10, 20, 30, ...); the Level Complete Next level action opens its intro, and completion advances to the following normal level. Phase D Hint-only Shop/power-up inventory foundation remains committed; Unity tests are still pending. The user previously confirmed the normal playable loop works in Unity Editor.

Android APK builds and physical-device validation are intentionally deferred until the planned feature set is implemented.

## Product constraints
- Unity Editor: confirmed `6000.6.5f1`.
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
- [x] Home, Gameplay HUD, Level Complete, Pause, Daily, Ranks, Shop, and Settings screen scaffolds. The former Remove Ads screen was later deleted for the ad-free launch.
- [x] Unity runtime compile/runtime issues reported by the user were fixed in earlier commits; the user subsequently confirmed the current playable loop works.
- [x] Added `GameProgression`: versioned local JSON profile, backup recovery, coins, hints, XP, completed-level count, settings preferences, and active puzzle placement snapshots.
- [x] Made normal-level and Daily Challenge completion reward writes transactional: failed saves restore reward balances, completion guards, dates, and relevant in-memory state; added two EditMode regression tests (Unity execution pending).
- [x] Connected `PuzzleGameFlow` to restore level/seed/placements, preserve a completed result after relaunch, and award completion only once.
- [x] Added interactive Sound, Music, and Vibration toggles to the official Settings modal and persisted their preferences.
- [x] Added `GameAudioService` and `AudioChannelSource` for independent SoundEffect/Music muting; corrected the channel routing so Sound controls only effects and Music controls only music.
- [x] Added `AudioChannelSourceTests` for independent channel preference behavior; Unity execution is pending.
- [x] Applied the saved vibration preference to successful placement haptics; requests are additionally gated by mobile-platform and `SystemInfo.supportsVibration` checks, with EditMode coverage for unsupported cases.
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
- [x] Added `UiButtonFeedbackTests` for inactive-button discovery, duplicate-install protection, interactable-only press feedback, and reduced-motion suppression; Unity execution is pending.
- [x] Updated Level Complete Daily/Hard title, action, and reward setters to refresh localized bindings; added `LevelCompleteLocalizationTests` for both modes.
- [x] Updated Game Over and Hard-dialog dynamic message setters to preserve localization bindings; added `DynamicModalMessageLocalizationTests`. Unity execution is pending.
- [x] Added `UiTextCatalog` with source-copy fallback, culture-aware format templates, runtime translation dictionary replacement, and malformed-template fallback; `LocalizedUiText.BindFormat` retains runtime arguments for locale refresh. Generated screens and dynamic currency, level, progress, Hint count, Shop, Daily, and gameplay status values now use the catalog. Tests cover fallback, live refresh, dynamic source replacement, reset, formatted arguments, and malformed-template fallback. Unity execution is pending.
- [x] Added `UiAccessibilityAudit` for development-only reports on 44 × 44 touch-target sizing, missing target graphics, keyboard/gamepad navigation exclusion, potential text truncation/horizontal overflow, and estimated text contrast. It reports findings only; no approved mockup controls are resized or recolored. Seven EditMode tests cover target sizing, scaled controls, text-overflow thresholds, and WCAG contrast calculations; Unity execution is pending.
- [x] Phase E skipped by product decision. Phase F GPGS provider approved; source bridge and Ranks timeframe actions implemented. Play Console/plugin/scene configuration and Android verification remain.
- [x] Phase I consolidated Android/store release checklist documented in `ai/phase-i-release-gate.md`; execution remains deferred until feature completion.
- [x] Phase H: added `CanvasGroupTransition` for primary-screen/modal fades; added `UiButtonFeedback` and installed it on runtime-generated buttons without changing button action routing; added a short success-only piece placement pop and a sequential Level Complete star celebration. Unity verification pending; see `ai/phase-h-polish.md`.
- [x] Phase D foundation: backward-compatible Hint inventory, overflow-safe soft-currency purchase methods, Shop confirmation/prices/inventory/insufficient-funds feedback, and controller-level Hint activation entry points with success/failure events.
- [x] Added twelve `GameProgressionTests` EditMode checks for Hint Shop transactions, rollback, legacy save compatibility, and HUD activation failure paths; Unity test execution remains pending. Hint activation now fails closed without a progression service and preflights the presenter before charging. Bomb and Swap have been removed from runtime product scope and Shop; obsolete saved Bomb/Swap data is ignored. Unity compile/runtime verification pending. See `ai/phase-d-power-up-rules.md`.

## Economy defaults (tunable)
- Starting balance: 655 coins.
- Starting free hints: 1.
- Level completion: +25 coins and +10 XP, once per level number.
- Hint: consume a free hint first; otherwise cost 50 coins.
These are implementation defaults, not immutable economy-balance decisions.

## Remaining implementation
1. Phase A verification in Unity Editor: fresh profile, reward idempotency, save/relaunch restoration, hint spending, backup recovery, and the new completion-save rollback tests.
2. Verify Phase A and Phase B in Unity Editor; attach `AudioChannelSource` to production audio sources as sound assets are added.
3. Phase C verification in Unity Editor: deterministic UTC seed, endless-save isolation, reward idempotency, relaunch persistence, and streak/calendar behavior.
4. Phase D source implementation: saved Hint inventory, overflow-safe purchases, Shop confirmation, durable inventory feedback, presenter preflight, and twelve EditMode regression tests are implemented. Remaining: run the EditMode suite, Unity compilation/PlayMode verification, and Shop/Hint relaunch QA. Bomb and Swap are removed from product scope and omitted from the runtime Shop. Details: `ai/phase-d-power-up-rules.md`.
5. Phase E: provider-neutral monetization contract is documented in `ai/phase-e-monetization-contract.md`; provider/account, placement IDs, billing product configuration, and consent/verification decisions are required before SDK integration.
6. Phase F: GPGS is approved; source bridge, durable normal-completion event, and native Daily/All Time actions are implemented. Play Console resource, plugin import, GameRoot configuration, and Android QA remain.
7. Phase G: approved Hard rules and domain/runtime integration are implemented. Remaining: Unity EditMode/PlayMode verification and Editor visual acceptance of the tenth-level Hard transition and Hard gameplay. See `ai/phase-g-hard-mode-rules.md`.
8. Phase H: button press/focus feedback, success-only placement pop, completion-star sequence, reduced-motion suppression switch, and primary-screen/modal CanvasGroup fades are implemented; remaining work is Unity verification, Fredoka `.meta` generation and runtime import checks, explicit Semibold 600 hierarchy assignment, production audio, remaining static-copy and locale/date-format review/localization UX, review of accessibility audit findings and actual visual contrast/text scaling, approved additional art/audio if supplied, user-facing reduced-motion preference only if approved by the UX specification, and mockup comparison. See `ai/phase-h-polish.md`.
9. Phase I: consolidated Android build, physical-device QA, store/privacy/release checks.

## Phase H asset inventory
- Railey's blank-face source image is already integrated from `Assets/JT/Resources/Branding/railey_blank.png`; face expressions, block-character features, board cells, and HUD ornaments are currently generated by original runtime sprite helpers.
- Fredoka source/license provenance and static TTF assets are committed; Unity must generate `.meta` files and verify import, runtime Resources loading, font metrics, and visual hierarchy before the font work is accepted.
- Procedural audio runtime is implemented: 11 SFX cues plus looping music, with runtime-created Sound/Music AudioSources and independent preference routing. Listening/device QA remains open.
- Additional mascot/block/board art must come from an approved asset pack; no substitute artwork should be invented.

## External dependencies / decisions still required
- Ad network and monetization SDK configuration.
- Store billing product IDs and Remove Ads entitlement verification.
- GPGS Play Console leaderboard resource ID, Android app linkage/signing SHA-1, tester setup, plugin import, and Android verification.
- Final audio assets/mixer and haptics adapter.
No credentials, signing keys, service accounts, or store secrets may be committed.

## Verification status
- Phase D source implementation: Hint inventory/purchases and HUD activation failure handling are covered by twelve EditMode regression tests. Presenter preflight is required before the saved charge is consumed, and activation fails closed without progression persistence. Tests remain unexecuted; no Unity compile or PlayMode verification has run.
- User-reported Unity Editor checks: initial playable flow and responsive touch/layout checks passed.
- Phase A progression/persistence: source committed, not yet verified by the user in Unity.
- Phase B settings/audio/haptics preference wiring: source committed, not yet verified by the user in Unity.
- Phase C Daily Challenge: source committed, not yet verified by the user in Unity. A basic source delimiter check passed; no Unity compile or PlayMode verification has run.
- No claim is made that the new save service has compiled or passed runtime tests.
- Android build/device QA: explicitly deferred by the user until feature completion.

## Next action
Continue Phase 4 release-integration source preflight on `main`; the obsolete Remove Ads UI cleanup is complete. Phase 1 is owner-confirmed passed; Phase 2 Android build/device work remains explicitly skipped. The owner-reported accessibility audit is 48 buttons / 137 labels / 0 findings and the full TestRunner passed after audit-precision changes. Two newer navigation regression tests and the scene-validator input fallback change still need Unity execution. Current `main` includes the primary-screen transition lock fix, coordinated Level Complete modal exception, and validator warning for missing PlayerInput when legacy Escape fallback is enabled. No Android Back device behavior is certified.

Phase H source-level work now includes the Fredoka static assets and runtime resolver. Remaining gates require opening Unity to generate font `.meta` files and verify import/rendering, supplying any further approved art, approving and generating production audio (the saved MegaScenes prompts estimate 9 credits; no generation has started), then running Unity 6000.6.5f1 compilation, the latest navigation regression tests, PlayMode smoke checks, accessibility review, and mockup comparison. Phase G and all earlier feature suites also need Unity verification. Phase I Android build/device QA remains deferred until feature completion and monetization decisions are resolved; GPGS Play Console setup, plugin import, GameRoot configuration, and Android leaderboard verification are still pending. Keep all work on `main` and do not modify normal-mode placement semantics.


## Updated level-mode screen design implementation — 2026-12-01
- Re-reviewed all 12 screen designs plus shared Mascot and Board references in `ai/design/level-mode-screens/`. The full package uses the light aqua Jigsaw theme; the README's previous note claiming only Home used the light theme has been corrected.
- Updated `SecondaryScreenLayout`: Settings is now a true overlay over the owning screen, omits the secondary-page header/currency chip, and presents the centered Settings card with Sound/Music/Vibration toggles, display-only English language row, and Close action.
- Shop now presents only the retained Hints ×5 and Remove Ads offers in a two-column first row. Swap and Bomb remain removed. Ranks now has native GPGS Daily/All Time actions; the UI does not show illustrative mockup leaderboard identities/scores.
- Daily now follows the mockup's month/calendar/streak/Play Today vertical composition without a weekday header. The Home Daily card now uses UTC and reflects persisted today's completion as 0/40 or 40/40.
- Modal dimmer opacity now matches the mockup's 45% treatment across Pause, Complete, Game Over, Hard Dialog, Remove Ads, Settings, and the Shop purchase confirmation. Main, Progress, and Hard gameplay now replace the legacy navy scene background with the light aqua base plus top-glow/bottom-shade layers. Home and all Secondary screens keep backgrounds/dimmers full-screen while fitting their 390 × 844 content under runtime `SafeAreaRoot` components; `SafeAreaFitter` falls back to full-screen bounds if the Editor reports an empty safe area. Shop purchase confirmation now uses a full-screen dimmer with a safe-area dialog, and Android Back dismisses that transient overlay before navigating the screen/modal stack.
- Added `SecondaryScreenLayoutDesignTests` for Settings modal structure/close behavior, Shop retained offers/positions, Daily composition/month rollover, and native GPGS Ranks timeframe actions; `HomeScreenLayoutDesignTests` covers the UTC date/progress card and subtle 44 px Home background grid; `GameplayHudLayoutDesignTests` covers the light aqua gameplay background layers. All four suites are in the release gate; `ModalScreenLayoutDesignTests` covers Level Complete, Hard Dialog, Game Over, Remove Ads, and Pause structure/actions. Unity execution remains pending.
- Daily now displays the month name only, matches the mockup's 7-column calendar positions, and refreshes/reuses day tiles when UTC crosses a month boundary. The Ranks has actionable Today and All Time tabs that open the corresponding native GPGS timeframe. Shop price displays the numeric Hint pack cost without an extra `COINS` suffix. Home's date chip and 0/40 progress reset automatically when UTC crosses midnight. Game Over's default copy now matches the mockup (`No space left for your pieces`); score/best-score rows remain omitted because the current game has no score system.
- Source changes are committed on `main`; Unity compile, EditMode/PlayMode execution, and 390 × 844 visual comparison remain pending. No claim of runtime verification is made.


## Scheduled Hard Mode progression correction — 2026-12-01
- User clarified that Hard Mode must be every tenth progression level, not a standalone Home mode.
- Removed the incorrect Home HARD MODE CTA and restored the single full-width PLAY action.
- After completing levels 9, 19, 29, etc., Next level opens the Hard introduction dialog. Confirming starts Hard level 10, 20, 30, etc.; completing it advances to the following normal level.
- Added a schedule helper/EditMode cases and persistence for the active Hard level/mode and completion state. Hard sessions resume after returning from Home or Daily. Existing profiles already beyond level 30 now receive a one-time Hard 30 catch-up when normal level 30 was rewarded but Hard 30 was not; the exact Chapter 31 level, seed, completion flag, and placements are suspended and restored after the catch-up. Fresh profiles and the first playable scene start at Chapter 1; untouched legacy profiles created with the old Chapter 11 default are migrated to Chapter 1 without rewinding progressed profiles.
- Unity execution and runtime QA remain pending.


## Persistence recovery hardening — 2026-12-01
- Fixed the recovery-save path: when the primary profile is unreadable and the backup is loaded, the next successful save replaces the corrupt primary without rotating it over the known-good backup.
- Added an EditMode regression test that loads a valid backup beside a corrupt primary, mutates the profile, and verifies both the new primary and preserved backup remain readable.
- Unity compile and EditMode execution remain pending; no runtime verification is claimed.


## Active puzzle save rollback — 2026-12-01
- `GameProgression.SaveActivePuzzle` now reports persistence success and restores the previous in-memory level, seed, and placements when writing the new snapshot fails.
- Added an EditMode regression test that simulates an unwritable save path and verifies the previous durable snapshot remains represented in memory.
- Existing callers may continue invoking the method as a statement; Unity compile and EditMode execution remain pending.

## Placement save failure recovery — 2026-12-01

- Normal-mode placement commits now check the result of `GameProgression.SaveActivePuzzle`.
- When a placement snapshot cannot be written, the flow rebuilds the active `PuzzleSession` from the last durable saved placements and re-presents it, reverting the unsaved move instead of leaving the board ahead of the save file.
- Haptic feedback is emitted only after a successful save (or for modes that intentionally do not use the normal active-puzzle snapshot).
- The existing save-failure regression test now also verifies that the previous durable placements remain available through `TryGetSavedPlacements`.
- Unity compilation and EditMode/PlayMode execution remain pending.

## Persistence hardening — 2026-12-01

- `GameProgression.SetActiveLevel` and `SetActiveHardLevel` now return success and roll back every progression field they mutate when the profile save fails.
- `PuzzleGameFlow` now waits for the active-level snapshot to persist before publishing a newly generated normal or Hard level, changing its local level state, or raising level-change events.
- Normal and Hard restart now require a successful durable reset before resetting the in-memory session. Hard restart uses `ResetActiveHardLevel`, which preserves the suspended normal progression metadata during the one-time Hard 30 catch-up.
- Reprocessing a previously rewarded normal or Hard level can persist its completion state again without awarding coins or XP twice; already-completed persisted states remain idempotently successful.
- EditMode coverage added for failed normal/Hard level transitions, Hard 30 restart preservation, and idempotent Hard completion.
- Unity compilation and EditMode/PlayMode execution remain pending; do not treat source edits as verified runtime behavior.

## GitHub Actions status

- The repository root currently has no `.github` directory and no `.github/workflows` definitions, so there are no workflow files in this repository to trigger.
- The connected GitHub operations available in this session do not expose the repository-level Actions enable/disable setting. If that setting itself must be switched off, use **Repository Settings → Actions → General → Disable Actions** in GitHub.

## Hard Mode session persistence — 2026-12-01

- Added a dedicated hardActivePlacements snapshot to the version-1 profile. Normal placements and suspended Chapter 31 catch-up placements remain in their existing fields and are not overwritten by Hard gameplay.
- Hard placements are saved after each committed move and restored when a persisted Hard level is resumed. Replaying saved placements reconstructs per-cell hit counts and collected coin cells from the authoritative HardModeSession rules.
- A failed Hard placement save restores the last durable Hard session and reverts the unsaved move. Hard restart/retry clears both the live session and durable Hard snapshot; completion clears the snapshot transactionally with the reward record.
- Persisted Hard placements that fail validation against the regenerated Hard level are discarded through the transactional Hard reset path rather than being presented as a partially restored board.
- Daily Challenge now stores its active date, deterministic seed, and placements in a separate snapshot. It resumes the same day's run after relaunch, saves each committed placement, and clears that snapshot atomically with the one-time completion reward. Daily restart clears only the Daily snapshot. Endless and Hard progression snapshots remain untouched; leaving Daily and returning to Gameplay resumes the prior endless or Hard session.
- Added EditMode coverage for separate Hard snapshot persistence, save-failure rollback, and Hard reset clearing. Unity compilation and EditMode/PlayMode execution remain pending.

## Navigation after persistence failure — 2026-12-01

- `PuzzleGameFlow.RestartLevel` and `RetryCurrentSeed` now return a success result. A failed durable reset or generation/transition save does not report success to navigation.
- `ScreenFlowController` closes Pause/Game Over only after the requested restart or retry succeeds. On failure, the modal stays open and gameplay remains paused so the player can retry without interacting with stale state.
- The standalone `MockupHudController` restart fallback follows the same rule and no longer hides Pause after a failed reset.
- Unity compilation and UI/runtime verification remain pending.

## Completion overlay recovery — 2026-12-01

- Added `PuzzleGameFlow.IsCompletionPersisted` as the UI-facing gate for a completed board. It verifies the matching durable normal/Hard completion record or the completed Daily date; an in-memory full board alone is not sufficient.
- `ScreenFlowController` now opens or restores the Level Complete modal only when that durable record exists. The completion event handler applies the same guard, preventing duplicate or stale overlays after failed saves and mode transitions.
- When completion persistence fails, the completed board remains paused without a result overlay, but Back/Pause can still open recovery navigation so Restart or Home remains reachable. Closing Pause does not resume the completed unsaved board.
- Relaunch restoration retries the idempotent completion persistence path from the durable completed placement snapshot; rewards are not re-awarded when the record already exists.
- Unity compilation and EditMode/PlayMode/UI verification remain pending.


## Progression transition preflight — 2026-12-01

- `GameProgression.TryGetSuspendedNormalProgression` exposes the Hard 30 catch-up's suspended normal level/seed without mutating the profile.
- Returning from Hard 30 now generates the suspended normal level before committing the durable restore. A generation failure therefore leaves the completed Hard session and suspended normal snapshot intact for another attempt.
- `GenerateNextLevel` now returns success. Completion navigation and the standalone HUD close their overlays only after the next session is generated and any required active-level save succeeds.
- Daily → endless restoration now returns an explicit result. Home → Play aborts if the prior endless/Hard session cannot be restored, rather than navigating into a stale Daily session under the wrong screen state.
- Added EditMode coverage for reading the suspended target without changing the active Hard catch-up profile.
- Unity compilation and EditMode/PlayMode/UI verification remain pending.

- Hard-session restoration now stages the reconstructed `HardModeSession` locally and commits the in-memory mode only after any invalid-snapshot reset is durably saved. A failed Hard restore no longer partially overwrites the Daily session held in memory; Daily-exit failure also restores its previous Hard-level metadata.

## Placement snapshot validation — 2026-12-01

- Normal, Hard, Daily, and suspended-normal placement readers now reject malformed arrays before constructing domain placements: null entries, blank or oversized piece IDs, duplicate piece IDs, negative translations, and snapshots exceeding the 64-placement safety limit are rejected.
- Snapshot validation is mode-local. A malformed Hard or Daily snapshot does not cause another mode's placements to be cleared or rewritten. Valid placement entries still undergo authoritative piece-membership, overlap, and level-bound checks through the relevant session's `TryPlace` method during restoration.
- Unity compilation and EditMode/PlayMode execution remain pending. Corruption-recovery UI and transactional reset behavior still require runtime verification.

## Transactional placement snapshot recovery — 2026-12-01

- Profile normalization no longer silently replaces malformed normal, Hard, Daily, or suspended-normal placement arrays with empty arrays. Invalid data remains available until the owning mode can commit a durable repair.
- Added mode/identity-scoped invalid-snapshot checks. Normal recovery uses `ResetInvalidNormalPlacements`, Daily recovery replaces only its own active snapshot, and Hard recovery uses `ResetInvalidHardPlacements`; each repair preserves the other modes' snapshots.
- Hard and suspended-normal restoration now stage the repaired state and commit it only after the save succeeds. A failed repair save restores the previous in-memory state, including the malformed snapshot, so the player can retry after storage recovers.
- `PuzzleGameFlow` routes malformed snapshots through the corresponding transactional repair path before presenting the recovered session. It does not present a partially restored board.
- EditMode regression coverage now includes null arrays/entries, blank IDs, negative coordinates, duplicate IDs, oversized snapshots, mode isolation, and save-failure rollback for normal, Hard, Daily, and suspended-normal recovery.
- Unity compilation and EditMode/PlayMode execution remain pending.

## Profile schema and missing-field safety — 2026-12-01

- Version-1 JSON is now applied over a freshly initialized `SaveData` instance so fields omitted by older version-1 saves retain declared defaults rather than being overwritten with CLR zero values.
- When neither the primary nor backup profile can be read with the supported schema, the service initializes a temporary in-memory default profile but blocks disk writes. Unsupported or unreadable source files are preserved instead of being rotated over by a new default save.
- If the primary is unsupported but the backup is valid, the backup is loaded and the next successful save replaces the primary while retaining the known-good backup.
- EditMode coverage added for missing-field defaults, unsupported-schema preservation, and recovery from a valid backup beside an unsupported primary. Unity execution remains pending.


### Progression metadata and completion identity guards

- Hard 30 catch-up can begin only from normal progression above level 30 with a nonzero active seed and no orphaned catch-up/suspended metadata. Contradictory persisted flags are retained for diagnosis; they do not trigger an implicit destructive repair or a new catch-up.
- Suspended normal progression is readable/restorable only when the active profile is coherently in Hard 30 catch-up, the Hard seed is nonzero, and the suspended normal level is above 30 with a nonzero seed. Invalid metadata is rejected without clearing the suspended snapshot.
- Normal/Hard level-switch APIs also refuse to clear orphaned catch-up or suspended metadata; only the dedicated successful suspended-progress restore can consume that snapshot.
- Startup checks progression metadata coherence before presenting a puzzle. An inconsistent profile is held with input disabled and a preservation status message instead of starting a potentially mismatched mode.
- Initialization does not synthesize default level/seed identity values when catch-up or suspended metadata is present; malformed identities remain visible to the startup guard rather than being silently converted into a different session.
- Normal and Hard completion writes now have session-aware entry points that require the active level, mode, and seed to match the completing session. A stale callback cannot award a newly generated session's reward merely because it reuses a level number.
- Normal completion also rejects a level number that is not the active normal level. Reward watermarks are normalized to nonnegative values; no broader inferred migration is performed.
- Startup also rejects a completed active session whose matching normal/Hard reward watermark is missing, and rejects a Hard reward watermark that is not zero or a multiple of ten. Hard completion writes enforce the same watermark invariant.
- Verification pending: run the added mismatched-level/seed, orphaned catch-up flag, invalid suspended identity, and existing idempotent reward rollback tests in Unity EditMode.

### Daily completion history and snapshot invariants

- Profile normalization no longer filters, sorts, or rewrites Daily completion history. Malformed entries, duplicate dates, stale last-completed keys, and invalid active-run metadata remain intact until an explicit Daily-owned repair can be persisted.
- `HasCoherentDailyMetadata` validates that completion dates are valid and unique, the last-completed key matches the latest retained date, and an active Daily snapshot has a valid date-derived seed, is not already completed, and has a structurally valid placement array.
- Entering Daily first runs `TryRepairDailyMetadata`. It canonicalizes completion history, derives the last-completed date, and clears only an invalid Daily active snapshot. The entire repair is transactional; save failure restores all original Daily fields and blocks Daily entry.
- Daily completion now requires coherent history and snapshot metadata before awarding coins or clearing the active run. Normal and Hard progression snapshots are not modified by Daily repair. The Home-facing streak reports zero rather than deriving a streak from inconsistent history, and month-calendar projection filters invalid/duplicate dates without mutating the stored history.
- Verification pending: run the new history preservation, transactional repair rollback, mode-isolation, and Daily reward guard EditMode tests in Unity.

### Daily runtime resume and completion retry

- Daily snapshot reads now distinguish a persisted empty run from a missing snapshot. A fresh Daily run with zero placements can be restored without repeatedly rewriting its initial snapshot.
- Daily snapshot reads require a canonical date-derived seed and coherent completion history. Daily writes reject incoherent completion history and invalid placement arrays before replacing the prior snapshot.
- Screen-level Daily entry repairs metadata before short-circuiting on an already-completed date, so malformed history cannot bypass the durable repair path.
- A Daily completion save failure leaves the completed board and active snapshot intact. Returning to Daily restores that completed board and retries the completion transaction; reward and completion history remain idempotent.

### UTC Daily date rollover

- Daily challenge identity is derived from the UTC calendar date, not the device's local date. Date-key rollover occurs at UTC midnight, including month/year and leap-day boundaries.
- An unfinished prior-day snapshot is not replayed as the next day's puzzle. Starting the new date saves a new date/seed snapshot; a failed write preserves the previous snapshot for recovery.
- Completion callbacks remain bound to the active date key and its deterministic seed. A stale callback for the previous date cannot grant a reward after the active snapshot has moved to the new date.
- The Daily streak is calculated over consecutive UTC completion dates. Completing yesterday still contributes to the streak today; a gap of more than one day resets the displayed streak.
- ScreenFlowController detects UTC date changes in LateUpdate and refreshes the Home/Daily date state once per date, including after returning from background.


### Daily puzzle determinism contract

- Daily date keys are parsed and formatted with invariant culture. The date seed uses FNV-1a over the ASCII namespace `jt-daily-generator-v1-yyyyMMdd`; it does not use runtime-dependent `string.GetHashCode()`. Seed zero is remapped to one because zero is reserved as an unset save identity.
- `PuzzleGenerator` uses its own xorshift32 `DeterministicRandom` instance. It does not read or mutate `UnityEngine.Random`, wall-clock time, locale, or platform state. The solver traverses sorted target cells and ordered piece/shape arrays; HashSet/Dictionary iteration is not used to choose generated geometry.
- Daily generation uses a fixed 3–5 piece, 2–4 cells-per-piece, 8×8 board, 40 generation-attempt, 100,000 solver-node settings. Per-device Inspector tuning affects normal progression but not Daily generation.
- The generator reports version 1 on each generated `PuzzleLevel`. The Daily seed namespace is also versioned `v1`. If the Daily settings or generation algorithm changes, bump the Daily seed namespace/version together so a previous active snapshot fails its date/seed identity check and is safely rebuilt rather than replayed against a different board. Preserve completion history.
- Same UTC date + same Daily seed namespace + same Daily settings + same generator/solver implementation produces the same ordered piece definitions, target cells, and constructive witness across fresh generator instances and devices running the same compatible build. Different app versions are not guaranteed to produce identical puzzles unless they retain the same versioned generation contract.
- EditMode coverage compares the complete generated definition and witness after recreating the generator under different Unity global random states; seed tests include a fixed golden value, leap-day boundaries, current-culture changes, and malformed/noncanonical dates.
- Unity compilation and EditMode execution remain pending.


### Daily generation reliability coverage

- Added a calendar-spread generation regression using 20 date-derived Daily seeds across 2024–2026, including leap day and year boundaries. Each generated result must carry the current generator version, pass solver validation, and expose a complete non-overlapping witness that covers the target exactly once.
- Added a bounded-budget failure contract test: generation must return an explicit failed result with no partial level or witness when solver validation cannot complete within its budget.
- Daily generation failure now has a mode-specific status and logs the date key, seed, generator version, and reason. It does not substitute another seed, mutate the active mode/session, or commit a replacement Daily snapshot; retry uses the same date-derived seed.
- Unity EditMode execution is still pending; the date sweep is test coverage, not a claim that all 20 dates have already passed in Unity.


### Daily calendar / streak presentation follow-up

- Daily month headings now show the localized month and year with an explicit `UTC` suffix; the streak card is labelled `Daily streak · UTC`.
- Streak copy now distinguishes a streak already maintained today from one that still needs today's completion.
- `DailyCalendarDateUtility` centralizes Sunday-first cell placement and UTC date-kind normalization. EditMode tests cover representative month offsets, leap day, a six-row month, invalid dates, and month-label culture.
- The same utility owns the UTC date-key change predicate used by `ScreenFlowController`; EditMode coverage verifies initial refresh, no repeat within a UTC date, and refresh at year-boundary midnight.
- The controller's existing UTC date-key `LateUpdate` refresh remains the rollover mechanism; it refreshes once per changed date and catches up on resume without rebuilding the calendar each frame.
- New source and EditMode coverage are committed; Unity compilation and test execution remain pending.

### Daily completion-to-calendar persistence audit

- `RecordDailyCompletion` stages the completion date, reward, and active-snapshot clearing as one profile mutation. If the profile write fails, it restores the previous date history, reward balance, and active Daily snapshot.
- `SaveAndNotify` raises `GameProgression.Changed` only after the profile has been written successfully. `ScreenFlowController` subscribes through `RefreshCurrency`, which refreshes the Daily calendar and Play Today state from the saved progression data. Failed writes therefore emit no calendar/UI refresh event.
- EditMode coverage now observes the `Changed` event: failed completion writes notify zero times; a successful retry notifies once and the persisted JSON already contains the completion date and reward when the event fires; duplicate completion attempts do not notify again.
- When a Daily completion save fails, the gameplay status now directs the player to return Home and retry Daily. Reopening today's challenge restores the still-persisted completed board and retries the completion transaction. Choosing Restart remains an explicit board reset, not a save retry.
- Unity compilation and EditMode execution remain pending.

### Daily completion reload verification coverage

- Added an EditMode regression that completes today's Daily challenge, reloads a fresh `GameProgression` instance from the saved profile, and checks the durable reward balance, completion date, calendar projection, coherent Daily metadata, and cleared active Daily snapshot.
- This covers profile persistence across service recreation; it does not claim that Unity app lifecycle, scene navigation, or visual UI behavior has been executed. Unity compilation and EditMode execution remain pending.

- Follow-up lifecycle coverage now also reloads an unfinished Daily snapshot and verifies its UTC date key, deterministic seed, placement coordinates, and metadata coherence. Together with the completed-run reload test, this covers both durable resume and completion state after service recreation; Unity execution remains pending.


### Daily / Endless / Hard mode boundary audit

- `PuzzleGameFlow.GenerateAndPresent` commits the Daily/normal mode flag and active in-memory session only after generation, restoration, and the corresponding mode-owned snapshot save succeed. `GenerateHardLevel` follows the same commit-after-save pattern and clears the Daily date key only on successful Hard-mode commit.
- Daily snapshot writes and completion rewards use Daily-owned fields. They do not replace the active Endless/Hard level identity, Hard placements, or suspended normal catch-up snapshot. Existing coverage proves isolation from a normal Endless snapshot; new coverage exercises the stronger Hard catch-up case through both Daily save and completion.
- Completion routing is selected from the currently committed mode (`Hard`, `Daily`, or normal) and additionally requires the current session to be complete. Durable completion APIs validate their own mode-specific identity (level/seed or Daily date/seed), preventing a mismatched identity from awarding a reward.
- No asynchronous presenter callback mechanism was found in the inspected flow; placement/completion events are consumed synchronously by the active flow. A delayed external callback carrying a stale mode identity would require an event payload/session token to distinguish, but no such asynchronous source is currently wired.
- Unity compilation, EditMode execution, and scene-level mode-switch verification remain pending.


### Daily completion result navigation audit

- The completed Daily board is only promoted to a success result after `RecordDailyCompletion` has durably saved the completion date and +25 coin reward. The controller also rechecks `IsCompletionPersisted` before showing the modal and immediately before handling its primary action.
- The Daily result action is `Back to Daily`; it refreshes the calendar from persisted completion history and routes to `PrimaryScreen.Daily`. The calendar's completed-today state disables Play Today. The result presenter only displays `+25` and never mutates currency; `GameProgression` remains the sole reward authority.
- Android Back cannot dismiss terminal completion results. The explicit action is required, so the completed gameplay screen cannot be accidentally exposed as an unfinished board.
- Added regression coverage for the durable-completion route predicate and Daily result reward/copy. Unity compilation, EditMode execution, and scene navigation verification remain pending.


### Daily calendar presentation audit

- The screen controller now owns all UTC rollover refreshes and supplies date, current streak, month-scoped completion history, and today's completed flag together. The layout no longer changes the highlighted date independently in `Update`, avoiding a mixed old-history/new-date frame.
- `SetDailyChallengeState` now rebuilds/repositions its reusable 31 day tiles when the supplied month/year changes, then refreshes completion markers, today's highlight, streak message, and Play Today state from the same snapshot.
- Added presentation tests for saved completed-day markers, Play Today enabled/disabled states, streak copy, and February month-length cleanup. Existing progression tests already cover valid unique month-filtered completion keys and UTC streak expiration. Unity execution remains pending.


### Home Daily card rollover audit

- Removed the Home layout's independent UTC-midnight polling and local `0/40` reset. The central screen controller now passes the current UTC date and persisted completed-today flag together to `HomeScreenLayout.SetDailyProgress`.
- Home's month/day badge and `40/40` or `0/40` progress are updated from the same snapshot as the Daily calendar. Added regression coverage across a month boundary. Unity execution remains pending.


## Phase A persistence readiness closure — 2026-12-02

- `GameProgression.IsPersistenceReady` becomes true only after `Initialize` successfully writes a durable profile snapshot. This covers both first-run profile creation and existing-profile recovery.
- `PuzzleGameFlow.Start` now refuses to present a playable board when initialization cannot persist. It pauses the flow, disables board interaction, and displays a storage-unavailable status. Unsupported or unreadable source files remain untouched.
- Added EditMode regression coverage for unsupported-profile startup, first-profile-write failure, normal incomplete-board profile reload, restart preserving level/seed while clearing placements, and completed-normal-level reload without duplicate rewards.
- Renamed the old “ReplayAfterRestart” test to describe its actual same-identity replay behavior; it did not recreate the progression service.
- Phase A source implementation is complete. Unity compilation, EditMode execution, scene-level navigation, and physical-device persistence verification remain pending. GitHub Actions were not run.


## Phase B settings and accessibility audit closure — 2026-12-02

- Fixed settings persistence transaction: `SetAudioSettings` now returns success, refuses changes until profile persistence is ready, and rolls all three preference fields back when a save fails.
- Sound/Music runtime channel routing is updated only after a successful durable write. On failure, the prior audio preferences are restored.
- `ScreenFlowController` now refreshes the Settings toggles from the durable profile after a failed write, preventing UI/model divergence.
- Added EditMode regression tests for successful persistence of all three preferences, rollback after failed writes, and rejecting preference changes when persistence is unavailable.
- Sound and Music routing tests and Vibration platform-support guards already exist. Accessibility diagnostics and calculation tests already exist; the audit is diagnostic-only and does not alter approved mockup layout.
- Settings Language remains display-only (English); explicit locale selection and persistence require a product decision. Reduced-motion remains internal because no control is specified in the official mockup.
- Phase B source work is complete after this fix. Unity EditMode execution, runtime toggle interaction, actual scene audio source assignments, device haptic behavior, and visual accessibility review remain pending.

- Added GameAudioService EditMode regression coverage for preference propagation to registered channels and channels registered after service startup. Unity execution remains pending.


## Phase F leaderboard product rules — 2026-12-02 (superseded)

- Initial rules selected UTC Today and an earliest-achievement tie-break, and initially recommended GPGS without approval.
- The later Phase F GPGS implementation section records the user's approval of native GPGS Daily (UTC−7 year-round) and All Time timeframes, provider-native tie behavior, and the source integration. Use that later section as the current contract.


## Phase F GPGS implementation — 2026-12-02

- User approved Google Play Games Services and selected native provider timeframes (option 1); the previous UTC Today product rule is superseded. GPGS Daily resets at UTC−7 year-round (midnight Pacific Daylight Time); All Time is lifetime. One Play Console leaderboard resource supplies both periods.
- Added `GameProgression.NormalLevelCompleted`, raised only after the normal completion save succeeds. Event-handler exceptions are caught so a platform failure cannot roll back a durable completion. Failed writes do not raise the event; Daily and Hard completion paths do not use it.
- Added `GooglePlayGamesLeaderboardService`: reflection-based plugin activation, Google Play Games authentication through Unity Social APIs, score submission for the completed normal level, and native Daily/All Time UI via the plugin's timeframe API. One leaderboard ID is configured on the component.
- Added Today/All Time buttons and status text to `SecondaryScreenLayout`; wired them through `ScreenFlowController`.
- Added EditMode tests for completion event durability/failure and Ranks tab actions. These tests have not been run in Unity.
- Plugin import, Play Console leaderboard creation/publication, app/package/signing linkage, tester setup, adding/configuring the service on GameRoot, and Android end-to-end verification remain pending. The GPGS package is not committed; Google documents importing its Unity package through the Editor and pasting Play Console Android resources into the GPGS setup window.
- Option 1 is client-submitted and not cheat-proof; no trusted backend is included. Scores are submitted only if the player is authenticated when the normal completion is saved. There is no offline queue, so offline completions are not backfilled into their original Daily period. Provider-native tie behavior and native UI visibility/pagination are accepted.
- Phase F source integration is implemented, but Phase F is not live/release-verified until the external setup and Android checks pass. No Unity compilation, EditMode/PlayMode execution, Android build/device QA, CI, or GitHub Actions were run.
- Official references: Google Unity setup/authentication https://developer.android.com/games/pgs/unity/unity-start ; GPGS leaderboard timeframe behavior https://developer.android.com/games/pgs/leaderboards ; plugin https://github.com/playgameservices/play-games-plugin-for-unity .


## Cozy cat gameplay restyle, effects and procedural audio — 2026-12-03

- User asked to implement the cozy cat gameplay screen (from `design/railey-cozy-cats/`) with effects and sounds, as a full restyle plus a list of manual Editor steps, with procedural (code-synthesized) audio. This replaces the aqua gameplay look on the gameplay screen only; Home, dialogs and other screens are unchanged. See ADR 0004.
- Added `Audio/ProceduralSynth` (pure C# synth: 11 SFX cues and a ~23 s lo-fi music loop), `SoundDirector` (renders on a worker thread, plays through two `AudioChannelSource` sources so Sound/Music settings still apply) and `GameplayFeedback` (static event hub). `GameProgression.Awake` adds `SoundDirector` in Play mode only.
- Added `Presentation/` `CozyPalette`, `CozySprites`, `CatFaceRig`, `CatPieceView` (ears, face, tail, coat, idle/pulled/plotted/rejected animation), `MascotCatView` (HUD cat with auto mood loop and reactions) and `UiFxLayer` (puffs, sparkles, hearts, confetti).
- Edited `PieceView` (cat style on by default, `Build` takes a coat index), `PieceDragController` (pick, hover, plot, reject feedback), `PuzzleLevelPresenter` (cat coats, hint and level-presented events), `PuzzleGameFlow` (restart event), `UiButtonFeedback` (tap event), `BoardView` (pink rug), `GameplayHudLayout` and `MockupHudController` (wood plank HUD, mascot, speaker toggle that mutes/restores Sound and Music together), `AudioChannelSource` (`SetChannel`).
- Tests added/updated: `ProceduralSynthTests`, `GameplayFeedbackTests`, `CozyPaletteTests`, `GameplayHudLayoutDesignTests` (now asserts the wood floor, mascot and speaker button).
- Nothing was compiled or run: no Unity, EditMode/PlayMode, device or visual check. New files have no `.meta` yet; open the project once in the Editor so Unity generates them, then commit them. Expect to tune sprite sizes, animation feel, mix levels and the tray cushion on a device.
- Other screens (Home, dialogs) still use Railey avatars and the aqua palette; the music plays on all screens while Music is enabled.


## Gameplay footer cushions, undo and No-Ads fix — 2026-12-03

- Footer now matches the cozy design: `PieceTrayLayout.Arrange` builds one cream cushion tile per cat (equal slots that never move, so a placed cat leaves an empty tile). The old wide tray panel is made transparent in `GameplayHudLayout.PlacePlayfield`.
- Undo: new round button left of the hint bulb (`GameplayHudLayout.UndoButton`, dimmed when unavailable via `MockupHudController`). `PuzzleLevelPresenter` keeps a placement-order stack; `UndoLastPlacement` returns the last cat to its tile and rebuilds the session without it (domain sessions have no remove API, so it `Reset`s and replays the other placements, which also fixes Hard-mode hit counts and coins). `PuzzleGameFlow.UndoLastMove` saves the shorter list through the new `PersistProgress`. Undo is refused when paused or complete and only covers pieces placed since the level was presented. Raises `GameplayFeedback.PlacementUndone` (soft swish, mascot nod).
- `PieceDragController.TryAutoPlace` is now quiet by default (no sound, puffs or confetti for AutoPlay); drag drops still announce.
- No-Ads tab rebuilt as a compact pill fully inside the 390 design width, with the ring, slash and label centred on it. The dev-only AUTO button moved to the right of the hint.
- Not yet implemented from the design: yarn-ball and plant decorations. Nothing was compiled or run; the undo arrow icon and tile sizing need a visual check on device.


## Cozy restyle of the remaining screens — 2026-12-04

- Home, Daily, Ranks, Shop, Settings, Pause, Level complete, Game over, Hard dialog and Remove ads now use the cozy palette: wood floor background (Home, Daily, Ranks, Shop), cream panels (FFFBF2/FFEFD6), tan edges (D9A877), brown ink (4A2A1A/7A5238) and a brown secondary accent in place of teal. Done as a colour remap of each layout's `Hex` literals plus warm dimmers; orange, gold, green and pink accents are unchanged.
- `RaileyAvatarView` is replaced on every screen by `MascotCatView` (`BuildLocked(size, mood)` holds a mood on dialogs; Home runs the mood loop). Home's block cluster now uses the cat coat colours; the puzzle cap and the grid overlay are gone.
- Title is now "Jiga Cats" (Home) and "RAILEY'S JIGA CATS" (Pause). The camera clear colour is wood brown.
- Secondary layout test updated for the new active-tab colours. Not compiled, run or visually checked. The design's per-screen details beyond colour (e.g. new decorations) are not ported; expect a polish pass after looking at each screen on a device.

- Follow-up (2026-12-04): added `Presentation/CozyProps` (yarn ball, potted flower; decorative, no raycasts) to the gameplay HUD and Home. Home now has the pink rug under the block cluster, the mascot peeking over its corner, round yellow/pink/teal nav buttons with brown icons, and "Same cats for everyone". The dev AUTO button moved under the yarn ball. Level-complete and game-over titles keep their current wording because localization and tests are keyed to it. Still unverified in Unity.

- Follow-up 2 (2026-12-04): copy now matches the cozy design ("ALL CATS PURRING!" for normal level complete, "No room left for your cats", "Purrs & music" toggle; Daily/Hard complete titles unchanged because tests pin them). Shop cards use drawn icon tiles (bulb, no-ads) instead of block faces. The Daily streak card shows three cats (orange, gray, cream) via `MascotCatView.BuildLocked(size, mood, furIndex)`. Swap and Bomb offers from the design are intentionally NOT added: they were removed from the product. Design Home title is now "Jiga Cats" (artifact, repo copy and PNG). Unverified in Unity.

- Follow-up 3 (2026-12-04): animations and sound beyond gameplay. Every button already gets the press animation and tap sound (`UiButtonFeedback`); the mascot cats animate on every screen (blink, ears, bob; mood loop on Home and HUD). Added `GameplayFeedback.ScreenChanged` (soft swish on navigation and dialog open) and `GameOverShown` (sad "nope" cue, and the HUD mascot shakes). Music already plays on all screens. Unverified in Unity.
## Procedural stage profile update — 2026-12-04

- Normal progression is now fixed at 6x6 generation bounds with 4-12 ordinary polyomino pieces. PuzzleGenerationSettings defaults to this normal profile, and PuzzleGameFlow.NormalizeGenerationSettings enforces it at runtime so legacy scene serialization cannot override the approved values.
- Hard progression is fixed at 8x8 with 6-12 ordinary polyomino pieces. HardPuzzleGenerator creates 4-10 base pieces and adds two connected ordinary polyominoes that contribute the additional hits on numbered cells. These are standard PieceDefinition polyominoes with generic piece-N IDs, not a separate special-piece type.
- Hard keeps six numbered cells requiring 1-3 exact hits and three separate coin cells. The existing Hard session rules still permit overlap only on numbered cells and only until the displayed hit count is met.
- Daily remains unchanged at 8x8, 3-5 pieces, 2-4 cells per piece, and its fixed date-derived seed contract.
- Updated Hard generator and progression tests plus the Editor autoplay validator defaults. The validator still covers normal and every tenth-level Hard milestone.
- Unity compilation, EditMode execution, batch autoplay, PlayMode, visual review, and device validation have not been run for this change. Run Window > JT > Level Auto Play Validator after opening the project in Unity; inspect both normal and Hard milestones.
- Existing unfinished normal/Hard placement snapshots may be incompatible with the new generated boards. If the restore path rejects an old placement, it resets the in-memory board; start a fresh level or clear local progression before evaluating the new profiles.
- Follow-up: PieceTrayLayout now arranges 1-6 pieces in one row and 7-12 in two balanced rows (up to six per row). PieceView adds a transparent root raycast target so compact tray pieces remain draggable across their full bounds. This needs portrait visual/touch QA in Unity.

## Reposition placed pieces — 2026-12-04

- Placed pieces remain raycastable and can be picked up from the board.
- Picking up a placed piece temporarily removes its domain placement so normal occupancy or Hard numbered-hit counts and coin collection can be recalculated during preview.
- A valid drop commits the new translation. An invalid drop or cancelled drag restores the exact previous placement.
- Normal and Hard domain sessions expose placement lookup/removal; Hard removal recalculates hit counts and coin collection.
- The runtime Undo button is no longer built in the gameplay HUD. The underlying rollback methods remain unused for now.
- Added EditMode regression coverage for normal cell release and Hard hit/coin recalculation. Unity compilation and EditMode execution remain pending.

- Hint fix (2026-12-04): hints follow the level's witness, so a wrong placed piece that overlaps the remaining witness spots left no valid hint and the button did nothing. `PuzzleGameFlow.TryGetMisplacedHint` now finds the placed piece blocking an unplaced witness piece; `MockupHudController.TryActivateHint` falls back to it (consumes one hint) and `PuzzleLevelPresenter.ShowMisplacedHint` highlights that piece's cells with the status "TRY MOVING THE HIGHLIGHTED CAT". Not compiled or run; no EditMode coverage because it needs a live presenter.

- Hint rework (2026-12-04): normal-mode hints no longer follow the generator witness. `Domain/PartialHintSolver` solves the remaining target from the placements currently on the board (`Place` = next move, `Blocked` = a placed piece that must move, found by removing one placed piece at a time). `PuzzleGameFlow.TryGetHint` / `TryGetMisplacedHint` use it for normal mode and fall back to the witness logic for Hard mode or when the node budget (60000) runs out. This fixes valid alternate placements being flagged as errors. Covered by `PartialHintSolverTests`; nothing compiled or run.

- Hint pricing (2026-12-04): hint cost is now 50 coins once free hints run out (`GameProgression.DefaultHintCost`). The HUD badge is red with the white free-hint count; at zero it turns gold and shows 50. Paying coins flashes a gold "-50" (`FloatingText`) beside the coin counter. At zero hints with fewer than 50 coins the hint button opens the Shop. Tests updated to use the constant; unverified in Unity.



## Phase 4 release configuration preflight — 2026-12-05

- Audited serialized PlayerSettings and EditorBuildSettings on main. Company/product identity, Android application ID, bundle version, and Android version code match the owner-approved values; none were changed.
- EditorBuildSettings contains exactly one enabled scene, Assets/JT/Scenes/JT_FirstPlayable.unity. The scene exists and contains GameRoot and ScreenFlowController. This is a repository check, not Unity build/startup verification.
- GPGS plugin integration remains deferred: the scene has no GooglePlayGamesLeaderboardService component reference, plugin is not installed, and leaderboard ID is not configured.
- AndroidTargetArchitectures is serialized as 2; its enum/bitmask was not decoded. scriptingBackend and managedStrippingLevel have empty per-platform maps. Confirm ABI, backend, and stripping in Unity 6000.6.5f1.
- AndroidTargetSdkVersion remains 0/unresolved; minimum API remains 26. Prior Android permission preflight remains applicable.
- Player log output is enabled; enableCrashReportAPI is disabled. Runtime logs include actionable save, placement, generation, event-subscriber, and optional GPGS failures. No app-owned Application.logMessageReceived handler was found in bounded source search. Review release-player log volume and content; do not remove diagnostics blindly.
- Android icon texture arrays are empty. Unity splash is enabled but custom splash logos and Android splash image are unassigned. Runtime mascot source art exists but is not app/store icon artwork. Final Play Store icon, feature graphic, and screenshots remain owner/release inputs.
- Updated Docs/Release/Phase-4-Release-Integration.md and Docs/Release/Privacy-and-Data-Inventory.md with the findings and follow-ups.
- No project settings, scene, build target, signing, or asset assignments were changed. No Unity Editor/build/device verification was performed.
- Phase 1 passed; Phase 2 remains skipped; Phase 3 still awaits Editor compile, full EditMode TestRunner, PlayMode, visual, and audio verification. GPGS plugin installation remains deferred until the owner installs it.



## Phase 4 branding and store asset audit — 2026-12-05

- Audited the repository raster/vector/font asset inventory and serialized Unity splash/icon settings.
- Existing assets: runtime Railey blank-face mascot source image; Fredoka Medium/SemiBold/Bold TTFs with OFL notice; current and earlier UI mockup screenshots; third-party/reference screenshots. Mockups and reference captures are not final store screenshots.
- Missing release assets: production launcher icon, adaptive icon artwork/layers, branded splash logo (or explicit approval of default splash), Play Store listing icon/feature graphic, and approved final in-game screenshots.
- ProjectSettings confirms Android platform icon texture assignments are empty; Unity splash is enabled with no custom splash logos; androidSplashScreen is null.
- Created Docs/Release/Branding-and-Store-Asset-Checklist.md and linked it from Docs/Release/Phase-4-Release-Integration.md.
- No artwork generated or changed; no Unity settings or asset assignments changed. Unity import/build/device verification not performed.
- Phase 1 passed; Phase 2 remains skipped; Phase 3 Editor verification remains pending. GPGS plugin installation and Android build/signing/device QA remain deferred.



## Active Jiga Cats branding alignment — 2026-12-05

- Runtime Home title already displays Jiga Cats and Pause uses RAILEY'S JIGA CATS; PlayerSettings product identity remains Railey's Jiga Cats Puzzle.
- Renamed active Unity Editor menu paths to Tools/Railey's Jiga Cats for scene create/validate and local progression reset. Updated associated Editor and scene setup documentation.
- Updated current cozy-cats design README to identify it as the Jiga Cats restyle of earlier Jigsaw Blocks mockups. Historical design references remain unchanged.
- No runtime gameplay, save schema/keys, namespaces, package ID, or PlayerSettings identity was changed.
- Unity refresh/compile and Editor menu visibility remain unverified. Pull and confirm the updated Tools menu in Unity 6000.6.5f1 when resuming Editor checks.
## UI crispness pass
- Procedural sprites (`FaceSprites`, `CozySprites.Bake`) now bake at 4x design resolution (was 2x).
- 9-slice panels (`CozySprites.Slice`) were baked at 1x with PPU 100, so corners/rims were soft. Now baked at 4x with PPU 400 and a 4x border, so they still render at design size.
- Wood floor tile baked at 4x (384px) with PPU 400.
- Not compiled or checked on device. Please check crispness on the phone. If still soft, next steps are mipmaps/trilinear and checking the CanvasScaler reference resolution in the scene.

## Shaded cat tiles (Block Pals style)
- New `FaceSprites.ShadedTile(up, down, left, right)`: outer corners only rounded, bright top bevel, dark bottom bevel, soft gloss on the top-left cell, hairline seams between fused cells. Greys only, so `Image.color` tints it.
- `PieceView.ApplyFusedTile` now uses it for tray and dragged pieces (was flat `CornerBox`). The board's target silhouette still uses `CornerBox`.
- Not compiled or checked on device. Look at piece edges, gloss and seams in the tray and on the board. The red alert tint and hint green should still work since they only tint.


## Phase 4 copy and localization audit — 2026-12-05

- Audited active runtime screen copy, brand/mode terminology, Shop, gameplay HUD, leaderboard wording, and localization bindings.
- Confirmed the runtime Home title is Railey's / Jiga Cats / Puzzle and Pause branding uses RAILEY'S JIGA CATS. Runtime mode labels use Daily Challenge and Hard. Swap and Bomb offers remain absent.
- The audit found a release-blocking Remove Ads mismatch. The follow-up ad-free launch cleanup removed the HUD tab, Shop card, modal route/layout, purchase/restore copy, Editor builder references, and obsolete scene objects. The Shop now contains only the centered Hints ×5 offer.
- Ranks copy claims Today resets at midnight UTC−7 year-round. Verify this against the actual configured GPGS resource/plugin before retaining the player-facing timezone claim.
- English is the current supported language. UiTextCatalog/LocalizedUiText provide source-copy fallback and translation hooks, but no additional approved locale set, bundled translations, locale selector, or culture policy is present.
- Created Docs/Release/Copy-and-Localization-Audit.md and linked it from Docs/Release/Phase-4-Release-Integration.md.
- Runtime UI/flow, scene, regression tests, and active documentation were updated. Puzzle gameplay, progression, save schema, and ad/billing SDK dependencies were not changed. Unity compilation, EditMode/PlayMode tests, and visual copy verification remain pending.
- Phase 2 remains skipped; Phase 3 Editor verification remains pending; GPGS plugin work remains deferred until owner installation.


## Ad-free launch UI cleanup — 2026-12-05

- Removed the generated No Ads/ADS tab from `GameplayHudLayout`; removed its button binding, `NoAdsRequested` event, and `OpenRemoveAds` action from `MockupHudController`.
- Removed the Remove Ads Shop card and its event. The Shop now presents only the centered Hints ×5 offer; the existing coin purchase, confirmation, inventory, and Hint activation flow are preserved.
- Removed `ModalScreen.RemoveAds`, the serialized modal reference, modal-stack pause/transition handling, and the dynamic Remove Ads layout attachment from `ScreenFlowController`.
- Deleted `RemoveAdsLayout.cs` and its Unity metadata file.
- Updated `FirstPlayableSceneBuilder`: no longer creates or requires a Remove Ads modal or No Ads button.
- Cleaned `JT_FirstPlayable.unity`: removed the obsolete NoAdsButton GameObject and its label/components, plus the empty RemoveAdsModal CanvasGroup and controller reference.
- Updated regression tests: gameplay HUD asserts no No Ads control; Shop asserts Hints ×5 is the sole centered offer; modal tests assert no Remove Ads enum entry or public navigation route.
- Updated active runtime, Editor, screen-flow, release, and QA documentation. Historical mockups and prior test-result XML remain as history/reference, not runtime authority.
- No ads SDK, billing SDK, ad placement, purchase flow, save schema, progression rule, or puzzle gameplay behavior was added or changed.
- Unity compilation, full EditMode TestRunner, PlayMode checks, scene opening, and visual verification have not been run after these changes. The source changes are committed on `main`; verify them in Unity 6000.6.5f1.
- Phase 2 remains skipped. Phase 3 Editor verification remains pending. GPGS plugin installation/configuration remains deferred until owner installation.

## Phase 4 leaderboard copy correction — 2026-12-05

- Removed the player-facing claim that the Today leaderboard resets at midnight UTC−7 year-round. Ranks now describes the highest-normal-level metric and the provider's Today / All Time views without asserting a client-visible reset timezone.
- Replaced the premature “Sign in with Google Play Games” instruction with neutral provider attribution. Missing service component, leaderboard ID, plugin, and authentication states remain surfaced by the existing status callback when a player selects a timeframe.
- Updated the copy/localization audit, Phase 4 tracker, and runtime README. The internal Phase F contract still selects native GPGS Daily; provider timeframe semantics must be confirmed after plugin/resource setup and Android verification.
- No plugin, leaderboard resource, scene component, gameplay rule, save schema, or Android setting was changed. No Unity compilation, EditMode/PlayMode execution, or visual verification was performed.
- Phase 2 remains skipped; Phase 3 Editor verification remains pending; GPGS plugin work remains deferred until owner installation.


## Phase 4 privacy/legal/support surface audit — 2026-12-05

- Inspected the active Settings builder in SecondaryScreenLayout.cs: it currently exposes Sound, Music, Vibration, display-only Language: English, and Close; no privacy policy, terms, support/contact, or legal-information route is present.
- Bounded repository source searches found no app-owned Application.OpenURL/mailto link action and no verified public privacy-policy or support destination.
- Recorded the gap and owner inputs in Docs/Release/Privacy-and-Data-Inventory.md and Docs/Release/Phase-4-Release-Integration.md.
- No URL, email address, legal copy, placeholder link, or Settings control was invented or added. Owner must provide the public privacy-policy URL and developer support contact, decide whether Terms apply, and decide whether in-app links are required.
- Policy review and Play Data safety declarations remain blocked on the exact final SDK/plugin set and actual package data flow. This was source inspection only; no Unity execution or legal review.
- Phase 2 remains skipped; Phase 3 Editor verification remains pending; GPGS plugin integration remains deferred until owner installation.


## Phase 4 Settings and leaderboard UX audit — 2026-12-05

- Confirmed Settings loads persisted Sound/Music/Vibration values and attempts to save the full preference snapshot after each toggle. On write failure, model values are restored and visible toggles revert. Current rollback has no player-facing explanation; recorded as a UX limitation.
- Updated leaderboard player-facing errors to avoid exposing Unity Inspector/GameRoot setup instructions. Missing service/ID, provider unavailable, sign-in failure, and native UI/API failure now use neutral retry-oriented copy. Developer diagnostics remain in logs.
- Score submission failure remains non-blocking and is logged; it does not undo durable local completion. Startup auth failure is logged; status is surfaced when the player requests the leaderboard.
- Removed one stale source comment referring to the retired Remove Ads layout.
- Updated Docs/Release/Copy-and-Localization-Audit.md and Docs/Release/Phase-4-Release-Integration.md.
- Changes are source-only. Unity compile, EditMode/PlayMode, visual QA, and plugin callback/device verification remain pending. Phase 2 remains skipped; Phase 3 Editor verification remains pending; GPGS plugin integration remains deferred until owner installation.


## Phase 4 audio/haptics audit — 2026-12-05

- Traced runtime bootstrap: GameProgression creates GameAudioService and SoundDirector when absent, applies persisted Sound/Music preferences, and routes separate SoundEffect/Music AudioSources through AudioChannelSource.
- Confirmed successful placement haptics are called only after durable placement persistence and are gated by the saved Vibration preference, mobile platform, and SystemInfo.supportsVibration.
- Confirmed profile persistence on app pause and active-drag cancellation on pause/focus loss.
- No source defect requiring a safe change was found. Audio interruption behavior is not explicitly controlled in SoundDirector and requires Android device QA. Listening approval, all cue/mix checks, independent mute behavior, and actual vibration behavior remain unverified.
- Settings persistence failure currently rolls the toggle back silently; this remains a known UX limitation.
- Phase 4 repository source preflight is complete. Phase 4 is **not release-complete**: GPGS plugin/resource setup, owner privacy/support inputs, Unity Editor verification, resolved Android target SDK review, final store assets/listing, Data safety review, signing, and Android device QA remain open. Phase 2 stays skipped; no Android build/signing/device work has been performed.


## Phase 5 foundation — 2026-12-05

- Created `Docs/Operations/Phase-5-Live-Operations.md` and added Phase 5 to `ai/implementation-roadmap.md`.
- Scope covers launch incident response, a privacy-minimized analytics proposal (specification only; no SDK or transmission approved), progression/economy review, Android performance matrix, player feedback triage, content quality gates, and staged update/rollback operations.
- Phase 5 is documentation and operational preparation only. No runtime source, telemetry SDK, remote endpoint, ads, billing, cloud save, account, push notification, or Play Console setting was changed.
- Production activation remains gated on Phase 4 release acceptance. Phase 3 Unity verification remains pending; GPGS plugin integration and owner privacy/support inputs remain open. Phase 2 remains skipped.


## Phase 5 operational preparation — 2026-12-05

- Completed the repository-side operational foundation in `Docs/Operations/`: phase plan, release/incident runbook, operational metrics dictionary, weekly quality review, and reusable templates for release records, incident records, player feedback, Android device QA, economy/progression review, content-batch acceptance, release notes, and telemetry approval.
- Updated `ai/implementation-roadmap.md`: all offline/documentation preparation items are complete. Phase 5 is not production-active.
- No runtime source, Unity scene/prefab, project setting, package, SDK, analytics/crash endpoint, telemetry transmission, ads, billing, cloud save, accounts, push notifications, Play Console configuration, Android build, signing, or device test was added/performed.
- Phase 5 tasks blocked on external readiness remain open: Phase 4 Unity/device/plugin/store/privacy acceptance, owner-approved public support destination and operations owner, device performance baselines, any telemetry decision, and authorized rollout.
- Phase 3 Unity verification remains pending. Phase 4 release integration is not release-complete. Phase 2 remains explicitly skipped.
- Repository-side Phase 5 preparation is complete to the safe extent possible before a verified release candidate and owner-supplied external inputs.

## Mipmaps and trilinear for baked UI textures
- New `Presentation/BakedTexture.Create`: colour-bleeds transparent pixels, builds a mip chain, Trilinear. Used by `FaceSprites.Bake`, `CozySprites` (Bake, Slice, WoodFloor) and `RoundedCellSpriteFactory`.
- Why: the Editor Game view (and low-res phones) shows the 4x art at about a third of its size; plain bilinear without mips samples too few texels and looks jagged and shimmery.
- Not compiled or checked. Check the Editor Game view and the device. Text (legacy Text) is untouched.

## Board rug and grid matched to the Mat design
- Rug: body F6A9BC with 5px EE86A0 rim, masked 48px zigzag (`CozySprites.Chevron`, white 20%), 3px white-50% inset ring (`RugTrim`, `CozySprites.Outlined`), 8px B85A74 base. Pad is now 0.45 pitch.
- Target cells in the cozy look: separate rounded squares (pitch-4, white 14%) with a `SlotRing` child (white 2.5px ring), like the design.
- TextMeshPro: not started. The project has no TMP Essential Resources imported (`Assets/TextMesh Pro` missing), which TMP needs; human step in Unity: Window > TextMeshPro > Import TMP Essential Resources.
- Not compiled or checked on device.

## TextMeshPro rendering for UI text
- TMP Essentials are imported (commit "tmp"). `JT.Runtime.asmdef` now references `Unity.TextMeshPro`.
- New `Presentation/TmpMirror`: attached by `UiFont.Apply`. The legacy `Text` stays on the object as the data holder (all layouts, tests and `LocalizedUiText` unchanged) and is disabled; a TMP child mirrors text, colour, size, alignment, wrap, italic/bold, rich text, best fit, and each Outline/Shadow effect becomes offset TMP copies (no shader keywords, so build stripping can't remove them). Fredoka SDF font assets are created at runtime from the Resources TTFs with TMP's default font as fallback. Play mode only; EditMode tests see plain `Text`.
- `UiAccessibilityAudit` still audits mirrored (disabled) Text.
- Texts not created through `UiFont.Apply` (old scene objects) are untouched.
- Not compiled or checked on device. Look at text size, vertical position and the outline/shadow look on Home title, hard-mode numbers and the "-50" float.

## Block Pals style buttons and panels
- New `CozySprites.Face(w,h,radius,top,bottom,highlightPx,highlightAlpha)` (exact-size baked gradient face with a light top band) and `CozySprites.Soft(...)` (blurred ambient shadow).
- `HomeScreenLayout.Panel` now draws a flat darker lip 5px below plus a `Face` (was the shared tinted rounded cell). PLAY has an ambient shadow; Ranks/Shop/Settings are round `Face` buttons with a lip and ambient shadow.
- `RoundedCellSpriteFactory` is now flat white (no 0.76-to-1 grey fade), so every screen that tints it (modals, shop, pause, game over, HUD) loses the grey bottom.
- Other screens still use the tinted sprite, flat. Next, if wanted: move their buttons to `Face` too.
- Not compiled or checked on device.


## Owner-confirmed Unity verification and Settings feedback follow-up — 2026-12-05

- Owner reports Unity `6000.6.5f1` compilation succeeds, complete EditMode TestRunner passes, scene opens without missing references, and Home/navigation, Normal gameplay, Pause/completion/Game Over, Daily/Hard, Shop Hint purchase, Settings persistence, and ad-free UI cleanup all work.
- Phase 3 Editor verification is now marked owner-confirmed passed in `Docs/Release/Phase-4-Release-Integration.md`.
- Implemented a concise Settings status label. If `GameProgression.SetAudioSettings` fails, `ScreenFlowController` restores all visible toggles to the persisted profile and displays `Couldn't save settings. Try again.` A subsequent successful preference write clears the message.
- Added `Settings_ShowsAndClearsPreferenceSaveFailureStatus` EditMode coverage.
- Commits: `91b1742` (Settings status layout/API), `c1bdc5c` (failure/success feedback wiring), `229e436` (focused regression test), `dcc121f` (release verification record).
- The latest Settings feedback change has not yet been compiled or run through TestRunner in Unity. Owner should pull latest `main`, wait for compilation, and rerun EditMode TestRunner.
- Phase 2 remains skipped. No Android build, signing, physical-device QA, Play Console mutation, or GPGS plugin integration was performed. Plugin installation remains deferred until owner installs it.


## Latest owner verification — 2026-12-05

- Owner confirms Unity compilation and the complete EditMode TestRunner pass after the Settings save-failure feedback implementation.
- The latest Settings feedback regression test is therefore covered by the owner-confirmed passing suite.
- Phase 3 Editor verification remains passed. This confirmation does not imply Android build/signing/device QA, GPGS integration, Play Console configuration, or final release acceptance.
- Phase 2 remains explicitly skipped. Plugin-specific work remains deferred until the owner installs the plugins.

## Home screen ported from the new design (artifact version 25)
- `HomeScreenLayout`: cocoa coin chip moved right (x 262); Block Pals style title ("Jiga" cream, "Cats" teal, stacked 7px extrusion via Shadow components, which `TmpMirror` renders as TMP copies); cocoa PUZZLE tab; hero is now Railey (`RaileyAvatarView`, centre) plus five separate cats (`MascotCatView`: cream, brown, orange, gray, black) peeking over a wooden platform; no rug, grid pieces, yarn or flower. The 44px grid overlay stays (a test expects 29 children).
- Daily card: cocoa face, cream date tile with coral band, gold pill. PLAY: teal. Nav buttons: 68px rounded squares (gold, pink, lavender) with new `CozyIcons` vector icons (trophy, bag with heart, 8-tooth gear), baked at 6 texels per unit.
- Removed the old CreatePal/BuildCap block characters and the old box-built nav icons.
- Not compiled or checked on device. Positions of Railey and the cats are from the artifact and need a look: Railey's picture is cut at the bottom of its square, so check his chest sits behind the platform.

## Home fixes after first device look
- Coin chip icon is now a gold coin (rim and inner ring) instead of the jigsaw piece.
- Title is bigger (66) with a wider gap; extrusion depth 8; PUZZLE tab moved down.
- `MascotCatView` proportions now follow the design (head 0.76 x 0.66, body 0.6 x 0.46, ears at 0.29/0.71, paws 0.37/0.63, face 0.64). This also changes the gameplay HUD cat.
- `MascotCatView.EnableTouch()` adds a tap area: each tap plays a mood and motion (cheer/jump, surprised/pop, wink/nod, happy/jump) and a soft UI tap sound. Home cats use it; Railey already hops on tap.
- Railey is bigger (190) so the shirt and shoulders show above the platform.
- Not compiled or checked on device.

## Gameplay screen polish
- HARD badge word is now a child of the badge, so it hides with it on non-Hard stages.
- Removed yarn and flower floor props (`BuildFloorProps`).
- Sound button uses drawn `CozyIcons.Speaker`/`SpeakerWaves` (waves hide when muted; slash kept).
- Progress track is dashed connectors with a soft glow behind the current node.
- Board slot rings thicker (3px), target cell alpha 0.2.
- Not compiled or checked on device. Open: header mascot, hint button and undo button annotations need clarification.

## Gameplay: header cat proportions, hint/undo buttons
- `MascotCatView`: head larger (0.80 x 0.68), body smaller (0.50 x 0.30), smaller paws, so the head dominates like the mock. Affects Home cats too.
- Hint button: 72px, centred on the screen, drawn `CozyIcons.Bulb`; badge sits on its top-right corner. Undo button: drawn `CozyIcons.Undo` arrow, same centre line, 14px gap.
- Not compiled or checked on device.

## Shop / Ranks / Daily / Settings restyle (SecondaryScreenLayout)
- `Panel` now uses crisp baked `CozySprites.Face` (white-to-grey gradient) tinted by `Image.color`, with a flat lip; tests and state code that read/set `Image.color` still work.
- Primary buttons (Play Today, Buy, shop pill) are teal with white text. Currency chip is cocoa with a two-ring gold coin. Shop card icon uses `CozyIcons.Bulb`; Ranks empty state uses `CozyIcons.Trophy` instead of a star glyph.
- Not compiled, not run through TestRunner, not checked on device. Look at: tab/calendar tints (tint multiplies the grey gradient, so colours read slightly darker at the bottom), contrast of white text on teal.

## Dialogs restyle (Complete, Game Over, Hard, Pause)
- New `CozySprites.Tintable(w, h, radius, gradient)`: crisp exact-size face in white, tinted via `Image.color`. The four dialogs' panels and buttons use it with a flat lip, instead of the 9-slice rounded cell.
- Primary buttons (Next level, Play again, Let's go, Resume) are teal with white text.
- Not compiled, not run through TestRunner, not checked on device.

## Settings toggles
- Pill switches (66x34): teal when on, brown when off, white knob with shadow, ON/OFF word on the empty side. Refresh moves knob, text and lip. Not compiled or checked on device.

## VFX upgrade and SFX plan
- `UiFxLayer`: pool 160; added `Ring` (placement pop), `Burst` (win star burst with glow and ring), `Cannons` (two confetti cannons), `Coins`; sparkles now twinkle (grow then shrink); particles support drag. `PieceDragController.AnnouncePlacement` calls Ring on every placement and Burst + Cannons + Confetti on completion. `Coins` is not wired yet.
- `ai/sfx-plan.md`: gap list, mix rules and implementation order for new cues. Nothing implemented for SFX.
- Not compiled or checked on device.

## SFX: new procedural cues
- Added `SfxCue` Star1-3, Coin, Purchase, ToggleOn/Off, Undo, Aww, HardWarn (synth in `ProceduralSynth`); new `GameplayFeedback` events raised from LevelCompleteLayout (stars, coins), SecondaryScreenLayout (purchase, toggles) and ScreenFlowController (Hard dialog). Game over now plays `Aww` instead of `Nope`; undo plays `Undo`.
- `SoundDirector.CueCount` now derives from the enum; a small guard skips quiet cues fired in a burst.
- EditMode `ProceduralSynthTests` loop all cues, so the new ones are covered once run. Not compiled, not run, not listened to.

## SFX mapping table
- Added `ai/sfx-mapping.md`: every cue with description, trigger, level and status, plus gaps and listening risks. Keep it in sync when cues are added.

## Production audit 2026-12-07
- Added `Docs/Production/Production-Audit-2026-12-07.md` (source and config inspection only; nothing compiled or run). Key findings: tests stale (7 failing in the last report, about 18 commits since), no Android build, defaults in player settings, no icon or store setup, Ranks blocked on GPGS, performance and frame rate unmeasured.
