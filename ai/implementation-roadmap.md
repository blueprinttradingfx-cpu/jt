# Implementation roadmap — Railey's Jigsaw Blocks Puzzle

This roadmap turns the approved screen package into working game systems. The official mockups remain the visual acceptance source; gameplay behavior must remain consistent with the fixed-orientation, translation-only polyomino rules.

## Delivery policy

- Implement in vertical slices: domain/service logic, runtime wiring, UI state, then Editor acceptance checks.
- Keep the Unity Editor and physical-device build out of the frequent development loop. Use Editor compile/runtime checks as features land; perform Android build/device QA once the planned feature set is integrated.
- Do not represent a placeholder as a live service, inventory item, purchase, leaderboard, or daily streak.
- Do not add SDKs/packages or commit credentials without an explicit provider decision and license/configuration review.
- Keep all changes on `main` unless the user explicitly requests another branch.
- Do not hand-author Unity scene/prefab YAML or `.meta` files. Let Unity generate metadata for new scripts/assets.

## Phase A — Player progression and local persistence

Status: source implementation and Phase A persistence-safety fixes committed; Unity Editor verification pending.

- Versioned local profile JSON with a recoverable backup.
- Persist current level and deterministic seed.
- Persist incomplete piece placements and restore them on relaunch.
- Persist completed-level state and avoid duplicate completion rewards.
- Track completed levels and experience.
- Award 25 coins per newly completed level.
- Give one starting hint; consume free hints first, then charge 50 coins per hint.
- Persist audio/haptic preference values for the Settings phase.
- Roll back normal and Daily completion rewards, completion guards, saved state, and active-puzzle level/seed/placements when the profile write fails.
- Expose live coin and hint values to the HUD and navigation screens.

Acceptance:
- [x] Fresh profile and the first playable scene default to Chapter 1, with the configured seed, 655 coins, and one hint.
- [x] Completing a level awards 25 coins and 10 XP exactly once; completion reward and watermark survive profile reload without a second payout (Unity execution pending).
- [x] Next Level commits the saved level and seed only after generation and persistence succeed; generation/save failures leave the prior session active (Unity execution pending).
- [x] Restart clears placements but keeps the same level/seed; regression coverage verifies the durable reset (Unity execution pending).
- [x] Add normal-mode profile-reload regression coverage for saved level/seed and exact placement restoration (Unity execution pending).
- [x] Relaunch after completion restores the completed level identity and reward watermark without a second payout (Unity execution pending).
- [x] Free hints are consumed before coins; later hints cost 50 coins, with transaction rollback coverage (Unity execution pending).
- [x] An unreadable primary save recovers from the backup where possible; unsupported/unreadable primary and backup files remain preserved when recovery is impossible (Unity execution pending).
- [x] Add EditMode regression coverage for normal and Daily completion save-failure rollback, backup recovery, unsupported-profile preservation, initial-profile-write failure, and normal-mode snapshot reload; Unity execution remains pending.
- [x] Gate gameplay startup on a successfully written profile snapshot. When storage is unavailable, gameplay input remains disabled and a recovery status is shown; original profile files are not overwritten.
- [ ] Run the Phase A EditMode suite and verify normal Restart / Next Level transitions in Unity Editor; all Phase A source and regression-test work is committed, but no Unity execution has been performed as part of this source-only pass.

## Phase B — Settings and accessibility

Status: source implementation and persistence-failure handling committed; procedural audio runtime is implemented; Unity listening and Android haptic QA remain pending.

- [x] Replace the Settings placeholder with real Sound, Music, and Vibration controls.
- [x] Persist preferences through the profile service.
- [x] Route opted-in AudioSources through a lightweight sound/music channel service.
- [x] Trigger placement haptics through the platform adapter when enabled.
- [x] Keep SoundEffect and Music channel muting independent; add EditMode regression tests for both preference paths (Unity execution pending).
- [x] Procedural SFX/music runtime is implemented by `ProceduralSynth` / `SoundDirector`; runtime AudioSources use independent Sound/Music channel routing. Unity listening and device QA remain pending.
- [ ] Verify settings behavior in Unity Editor; verify vibration during final device QA.
- [x] Keep the existing enabled-by-default preference values and gate haptic requests on `SystemInfo.supportsVibration`; unsupported platforms/devices skip the request without affecting placement.
- Add a reset-preferences action only if the official design supports it.
- See `ai/phase-b-settings-verification.md`.

Acceptance:
- [x] Each control changes its preference immediately; EditMode regression coverage verifies durable save and profile reload (Unity execution pending).
- [x] Sound and music can be controlled independently through separate AudioChannelSource routing (EditMode regression coverage added; Unity execution pending).
- [x] Vibration requests are gated by the saved setting, mobile platform, and device capability (EditMode decision-logic coverage added; Unity/device execution pending).
- [x] Settings preferences are connected to durable profile storage; Sound/Music preferences propagate through GameAudioService to registered AudioChannelSource components. `SoundDirector` creates and owns the runtime AudioSources; listening and device QA remain open.

## Phase C — Daily Challenge

Status: local deterministic daily mode, one-time reward, calendar history, streak persistence, fixed cross-device generation settings, and bounded failure handling committed; Unity Editor verification pending.

- [x] Generate one deterministic daily puzzle from a UTC date key using a stable FNV-1a seed hash and the existing solver-validated generator.
- [x] Keep daily runs separate from endless level/seed/placement persistence; returning to Play restores the saved endless puzzle.
- [x] Persist completed UTC date keys and the latest completion date in the versioned local profile.
- [x] Award 25 coins once per UTC date; repeat completion attempts do not grant another reward.
- [x] Calculate streaks from consecutive saved UTC completion dates; a missed day resets the active streak.
- [x] Render the current UTC month from actual saved completion records and disable Play Today after completion.
- [x] Make the screen controller the sole UTC rollover authority; apply date, month history, streak, and completed-today state as one calendar snapshot, including month/year tile rebuilds (Unity execution pending).
- [x] Add Daily calendar presentation tests for persisted completion markers, Play Today states, streak copy, and month-length transitions (Unity execution pending).
- [x] Route Home's Daily date badge and progress through the same controller-owned UTC snapshot as the Daily calendar; test month rollover and completion progress together (Unity execution pending).
- [x] Make month/year and streak timezone labelling explicit; distinguish a streak maintained today from one that still needs today's completion.
- [x] Extract Sunday-first calendar cell calculations and add EditMode coverage for leap dates, six-row months, and date normalization.
- [x] Extract the UTC date rollover predicate used by ScreenFlowController and cover once-per-date refresh behavior, including year-boundary midnight.
- [x] Gate Daily calendar refresh notifications on durable completion saves; test failed-save rollback, successful retry notification ordering, and duplicate-notification prevention.
- [x] Require durable completion again when opening the result and when invoking its action; Daily completion routes through `Back to Daily`, refreshes persisted calendar state, and displays +25 without a second wallet mutation (Unity execution pending).
- [x] Test Daily active-run and completed-run profile reloads, including date/seed/placement restoration, durable reward/history, and clearing the completed active snapshot (Unity execution pending).
- [x] Verify Daily save/completion preserves normal and Hard catch-up progression snapshots, including suspended normal placements (Unity execution pending).
- Local-only date handling is not server-grade anti-cheat. A user can manipulate the device clock; a trusted backend would be required to prevent that.

Acceptance:
- [ ] Same UTC date produces identical daily level data across launches and time zones.
- [ ] Daily completion does not increment endless level progression, XP, or overwrite its saved placements.
- [ ] A daily reward can be claimed once per date, including after app relaunch.
- [ ] Streak increments only for consecutive UTC dates and resets after a missed date.
- [ ] Calendar and streak UI reflect persisted records, never fabricated history.
- [x] Completing today's challenge returns to the Daily screen through the Daily-specific result action; replay is disabled for that UTC date (Unity scene navigation verification pending).
- [x] Daily generation uses a fixed settings contract independent of per-device Inspector tuning; algorithm/settings changes require a versioned Daily seed namespace update.
- [x] Generation failures remain bounded, return no partial level, and never substitute a different Daily seed or overwrite the active snapshot.
- [ ] Run the 20-date generation reliability sweep, deterministic-generation checks, and full EditMode suite in Unity.

## Phase D — Power-up inventory and Shop

Status: Hint inventory, overflow-safe soft-currency transactions, Hint activation, and Shop purchase UI/confirmation are implemented. Bomb and Swap have been removed from product scope and runtime. The legacy official Shop mockup remains unchanged; runtime presents Hints ×5 only. Remove Ads is excluded from the ad-free launch UI. Unity verification is still required. See `ai/phase-d-power-up-rules.md`.

- [x] Add backward-compatible saved Hint inventory; legacy version-1 saves remain readable and obsolete Bomb/Swap fields are ignored.
- [x] Add save-aware purchase and consume operations for Hint inventory.
- [x] Wire Hints ×5 (150 coins) to inventory counts, confirmation, insufficient-funds feedback, and saved purchases.
- [x] Remove Ads is excluded from the ad-free launch; no Remove Ads modal, billing route, or ad-removal entitlement is implemented.
- [x] Expose controller-level activation entry points for Hint; keep the official HUD layout unchanged.
- [x] Validate Hint eligibility before presentation; persist the free-hint/coin transaction before showing the valid move.
- [x] Guard Shop inventory grants against integer overflow; invalid and unaffordable purchases do not mutate the profile.
- [x] Add twelve EditMode regression tests for exact Hint-pack purchase/persistence, insufficient funds, inventory overflow, purchase/consumption save-failure rollback, free-hint priority, legacy version-1 saves, and HUD activation failure paths.
- [x] Require a live progression service for Hint activation; transient inspector-only Hint counts cannot bypass durable inventory.
- [x] Preflight the witness move and matching presenter piece before committing the saved Hint charge; presentation reports success/failure.

Acceptance:
- [x] Hint inventory counts persist and cannot become negative (source-level transaction coverage; Unity execution pending).
- [x] Hint is consumed only after a valid presenter action is preflighted and its durable transaction succeeds; failed profile saves roll back the inventory/currency mutation (Unity execution pending).
- [x] Insufficient coins do not alter inventory or balance (source-level regression coverage; Unity execution pending).
- [x] Purchases are committed as one saved profile mutation; failed saves roll back in-memory balance and inventory.
- [ ] Verify purchase persistence and no duplicate grants across relaunch in Unity.
- [x] No Bomb or Swap runtime feature, Shop item, inventory, purchase path, or gameplay action remains.
- [x] All actions preserve exact-completion rules; Hint only previews a solver witness placement.


## Phase 5 — Launch, live operations, and post-release optimization

Status: **All repository-side, offline operational preparation currently possible has been completed. Live activation remains gated on Phase 4 release acceptance and explicit owner decisions.** See `Docs/Operations/Phase-5-Live-Operations.md`.

- [x] Define stability-first incident severity, response, pause criteria, forward-fix, and post-incident review.
- [x] Define privacy-minimized analytics event allowlist and metric dictionary as specifications only; no SDK or transmission approved.
- [x] Define progression/economy review dimensions and a reusable evidence worksheet without changing game rules.
- [x] Define Android performance/compatibility matrix and measurement protocol.
- [x] Define player feedback intake, privacy boundaries, and triage template.
- [x] Define deterministic content-batch acceptance and regression checklist.
- [x] Define release record, artifact custody, staged rollout, release notes, and rollback workflow.
- [x] Add weekly quality review template and operational runbooks.
- [ ] Complete Phase 4 release candidate and required Unity/device verification.
- [ ] Approve public support destination and operational owner.
- [ ] Establish target-device performance baselines using actual Android hardware.
- [ ] Resolve final package/SDK/privacy declarations and confirm telemetry remains disabled unless explicitly approved.
- [ ] Activate production monitoring/analytics only after explicit approval, privacy review, and tested disable behavior.
- [ ] Conduct internal/staged rollout and post-release reviews after release authorization.

Phase 5 preparation is complete for work that can safely be performed without a verified release or external service. No ads, billing, tracking, cloud save, accounts, push notifications, or live-service SDKs are introduced. Phase 2 remains skipped.


## Phase E — Monetization

Status: **skipped by product decision.** No ad SDK, ad placements, billing SDK, purchase flow, or monetization integration will be implemented in this phase. Reopen only if the product decision changes.

## Phase F — Ranks / leaderboard

Status: **GPGS provider approved; provider bridge, durable completion signal, and Today/All Time UI actions implemented on `main`. Play Console setup, Unity plugin import, GameRoot configuration, and Android verification remain.** See `ai/phase-f-leaderboard-contract.md`.

- [x] Approve Google Play Games Services for the Android-first release.
- [x] Approve highest normal progression level completed as the ranking metric; exclude Daily Challenge and Hard mode.
- [x] Select GPGS native Daily and All Time timeframes. Daily resets at UTC−7 year-round; All Time is lifetime with no season reset.
- [x] Use one Play Console leaderboard resource; one score report feeds the provider's timeframes.
- [x] Add a progression event emitted only after a normal completion is durably saved; isolate provider exceptions from the saved game state.
- [x] Add the GPGS bridge for authentication, normal-completion score submission, and native Daily/All Time leaderboard UI. Reflection avoids a compile-time dependency before plugin import.
- [x] Wire the Ranks Today and All Time buttons through `ScreenFlowController`.
- [x] Add EditMode regression coverage for durable completion event timing/failure and Ranks tab actions (Unity execution pending).
- [ ] Import the official Google Play Games Unity plugin and verify it in the target Unity Editor.
- [ ] Create/publish the leaderboard, link the Android app, verify package ID/signing SHA-1, and add test accounts.
- [ ] Add/configure `GooglePlayGamesLeaderboardService` on GameRoot and assign its generated leaderboard ID and controller reference.
- [ ] Verify authentication, score submission, native Daily/All Time UI, and Daily/Hard exclusion on Android.
- [ ] Review public profile visibility, privacy, and age-related requirements.

Operational limits:
- Client-submitted scores are not cheat-proof; option 1 has no trusted backend.
- Scores are submitted only while authenticated. There is no offline queue; offline completions remain locally saved but are not backfilled into the original Daily period.
- GPGS native UI owns loading, empty, error, visibility, and pagination behavior. Provider-native tie behavior is accepted; no custom first-achieved timestamp tie-break is promised.

Acceptance:
- [x] Source integration submits only after a durable normal completion and does not submit Daily/Hard completions.
- [x] Ranks exposes native Today and All Time actions without fabricated entries.
- [ ] Play Console/Unity configuration and Android end-to-end verification pass.
- [ ] Authentication, score submission, privacy, and offline limitations are verified on device.

## Phase G — Hard mode and remaining mockup states

Status: approved rules, isolated domain/generator, runtime drag/board/HUD/flow integration, and reward presentation implemented on `main`; Unity verification remains.

- [x] Extract the official Hard mockup and dialog requirements.
- [x] Approve exact hit-count semantics: each block unit is one hit; stacking is allowed only on numbered cells up to the displayed total.
- [x] Approve three random coin cells per Hard level, +5 coins each, collected automatically on target coverage and awarded at completion.
- [x] Approve completion on exact target hit counts and unlimited retries with no timer/move cap/Game Over.
- [x] Add isolated `HardModeLevel`, `HardModeSession`, `HardGenerationResult`, and deterministic `HardPuzzleGenerator` in `Assets/JT/Scripts/Domain/HardModeRules.cs`; current configuration is 8x8 with 6-12 ordinary polyomino pieces, six numbered cells, and three coin cells.
- [x] Add Hard completion reward API: +25 base coins, +5 per collected coin cell, +10 XP, guarded once per Hard level.
- [x] Add EditMode tests for stacking limits, ordinary overlap rejection, coin collection, completion/reset, witness validation, deterministic generation, and the 6-12 ordinary-piece range.
- [x] Add reward tests for one-time Hard completion payout, persistence rollback, and bonus cap validation.
- [x] Connect the Hard dialog to a dedicated Hard gameplay flow.
- [x] Extend board/piece presentation for numbered cells, coin markers, and stacked pieces without changing normal-mode validation.
- [x] Wire completion to the one-time Hard reward API and display the base/bonus reward.
- [ ] Run EditMode/PlayMode tests and verify the Hard experience in Unity Editor.
- [x] Wire Hard Mode into normal progression every tenth level (10, 20, 30, ...); the Level Complete Next level action opens the Hard intro dialog at each milestone. No standalone mode selector is used.
- [x] Add a persisted one-time Hard 30 catch-up for existing profiles already at Chapter 31; preserve and restore their exact normal-level seed, completion state, and active placements.

## Phase H — Art, audio, animation, and final polish

Status: runtime polish, localization-ready labels, accessibility diagnostics, font provenance, and independent audio-channel routing committed; Unity verification and production asset import remain pending. See `ai/phase-h-polish.md`.

- [x] Add `UiButtonFeedback` for restrained pointer and keyboard/gamepad press/focus animation on generated uGUI buttons.
- [x] Install button feedback after runtime screen layouts are built; preserve existing button listeners and interaction state.
- [x] Add a short placement-pop response after valid piece drops; invalid drops do not receive success feedback.
- [x] Animate the three Level Complete reward stars in sequence when a level is completed.
- [x] Add a shared `UiMotionPreferences.ReduceMotion` runtime switch to suppress decorative button, placement, and completion-star scale animations; a user-facing Settings control and persistence remain outstanding.
- [ ] Verify press/focus feedback, scale restoration, and no duplicate components in Unity.
- [x] Verify Fredoka's Google Fonts source, OFL 1.1 license, copyright metadata, and variable-axis range; record the Unity import gate in `ai/phase-h-font-provenance.md`.
- [x] Commit Fredoka static faces 500/600/700 and the OFL notice under `Assets/JT/Resources/Fonts/Fredoka/`; route generated uGUI labels through the shared `UiFont` resolver while preserving explicit inspector overrides.
- [ ] Open Unity to generate font `.meta` files, verify Resources loading/legacy uGUI rendering, assign the 600 face according to the approved hierarchy, and compare against the official mockups.
- [x] Confirm the existing Railey blank-face source image is integrated and character/board ornaments are generated by original runtime sprite helpers.
- [ ] Import any further approved mascot/block/board production asset pack when supplied; do not substitute unapproved artwork.
- [x] Add initial piece placement and completion-star feedback with a shared reduced-motion suppression switch.
- [x] Add primary-screen and modal CanvasGroup fades with immediate input ownership changes.
- [x] Add EditMode tests for immediate CanvasGroup state when reduced motion is enabled.
- [ ] Run transition tests and verify rapid navigation/nested modal behavior in Unity.
- [ ] Add a user-facing reduced-motion preference only after its Settings UX is approved; the current official mockup does not define this control.
- [x] Correct independent SoundEffect/Music preference routing and add `AudioChannelSourceTests` (Unity execution pending).
- [x] Implement procedural SFX/music playback through `ProceduralSynth` and `SoundDirector`, with runtime-created AudioSources and independent channel routing. Listening and device QA remain open.
- [x] Add localization-ready source fallback/catalog bindings and culture-aware formatted templates for generated screens and dynamic currency, level, progress, Hint, Shop, Daily, and gameplay status values, with EditMode coverage.
- [x] Add development-only accessibility diagnostics for touch-target dimensions, target graphics, keyboard/gamepad navigation, text overflow, and estimated text contrast; no visual changes are applied automatically.
- [ ] Review audit findings and actual text scaling/contrast/date formatting in Unity, approve any visual changes, then select supported locales and locale-selection/persistence UX.
- [ ] Compare each screen against the official 390 × 844 mockups.

## Phase I — Release gate (deferred until feature-complete)

Status: release acceptance sequence documented in `ai/phase-i-release-gate.md`; execution remains deferred until feature completion and required provider configuration. The gate now reflects Phase E being skipped and Phase F's client-submitted GPGS native timeframes (no backend anti-cheat or offline backfill).

- [ ] Unity Editor compile and full EditMode/PlayMode regression suite.
- [ ] Android build using the final package/settings configuration.
- [ ] Physical-device touch, safe-area, lifecycle, production audio/vibration, and persistence checks; verify GPGS only after its Play Console/plugin setup is complete. Ads and purchases remain out of scope while Phase E is skipped.
- [ ] Store listing, privacy policy, Data safety, consent, and release configuration.
- No APK iteration is required for routine feature implementation; Android validation is performed as a consolidated release gate.
