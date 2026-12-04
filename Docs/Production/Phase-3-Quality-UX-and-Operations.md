# Phase 3 — Quality, UX, and Operations

**Status:** In progress — Phase 1 passed; Phase 2 explicitly skipped; Phase 3 source quality review underway. Owner-confirmed Unity Play Mode accessibility audit is clean (48 buttons, 137 labels, 0 findings); visual layout and device checks remain open.
**Unity Editor:** `6000.6.5f1`
**Branch:** `main`

## Purpose

Improve production quality after the initial gameplay foundation and Android build preparation. This phase is not an Android release test phase. Phase 1 has passed by project-owner confirmation. Phase 2 was explicitly skipped and is not being executed here.

Phase 2 Android APK/AAB builds, installation, logcat review, and physical-device QA are explicitly deferred. Continue source and documentation work that can be reviewed without claiming runtime verification.

See [Phase 3 Source Audit](Phase-3-Source-Audit.md) for the current source-review evidence, limitations, and next actions.

## Phase 3.1 — Accessibility audit findings

### Finding A11Y-001 — Audit inspected the wrong hierarchy

**Classification:** Confirmed source defect  
**Status:** Fixed in source — owner-reported Play Mode audit inspected 48 buttons / 137 labels and reported 0 findings  
**Cause:** `ScreenFlowController` is attached to the separate `GameRoot` scene object, while interactive UI is under the root Canvas hierarchy. Calling `UiAccessibilityAudit.LogReport(transform.root)` therefore inspected GameRoot rather than the UI and could report zero buttons and labels despite the visible UI.

**Change:** The development audit now enumerates root Canvases and audits each Canvas hierarchy. It falls back to the controller root only when no root Canvas exists. The audit also traverses inactive descendants, so initially hidden screens and modal groups are included in touch-target, target-graphic, navigation, text-overflow, and estimated-contrast checks.

**Regression coverage:** `LogReport_FindsUndersizedButtonWithinCanvasHierarchy` verifies an active Canvas control; `LogReport_IncludesUndersizedButtonsOnInactiveScreens` verifies hidden-screen controls are also inspected. The owner reports the full TestRunner passed after the accessibility audit precision changes.

**Commits:**
- `ff00ad9` — audit root Canvas hierarchies.
- `ec964ff`, `5ccc01b`, `362482d` — add and correct the Canvas hierarchy regression test.
- `9164533`, `91d99c0`, `8570c2a` — include inactive UI and add the regression test.

### Runtime findings and source corrections

**Historical baseline Editor report:** 48 buttons, 137 text labels, 57 findings (before hit-area and contrast-audit corrections):
- 44 undersized touch targets.
- 12 estimated text-contrast findings.
- 1 possible text-truncation finding.

The report includes inactive screens and modal descendants. The 12 contrast results are estimates against the nearest opaque Image and remain pending visual verification against the actual composited backgrounds.

**A11Y-002 — Minimum interactive hit areas**

**Status:** Implemented in source — owner-reported Play Mode audit reports zero touch-target findings. Physical touch verification remains open.

`UiButtonFeedback` now installs a transparent `AccessibilityHitArea` child on each generated Button. The hit area expands to at least 44 × 44 reference units, accounting for the parent transform scale, without scaling or recoloring the visible button artwork. The audit measures this explicit raycast target when present and retains the original visible-rect check for buttons without the helper.

Regression coverage verifies the transparent hit area's effective size, raycast behavior, invisibility, and audit acceptance. Initialization is explicit for inactive descendants because Unity defers `Awake` on inactive GameObjects; the all-buttons installer now creates their hit areas before the inactive-screen audit runs.

**A11Y-003 — Daily streak message clipping**

**Status:** Implemented in source — owner-reported Play Mode audit reports zero text-overflow findings. Visual spacing verification remains open.

The Daily screen's `StreakMessage` container increased from 26 to 40 reference units high. The three decorative streak cats moved down 14 units to preserve spacing and remain within the 150-unit streak card. `DailyCalendarPresentationTests` now asserts the message height.

### Latest owner verification

The owner reports a Unity Play Mode audit of **48 buttons, 137 text labels, 0 findings**, and a passing full TestRunner after the accessibility-audit precision changes. This verifies the checks implemented by the current audit, not rendered pixels, focus order, or physical touch behavior.

### Remaining 3.1 checks

- [x] Owner-reported Play Mode audit: 48 buttons, 137 labels, 0 findings.
- [x] Owner-reported full TestRunner pass after accessibility-audit precision changes.
- [ ] Visually inspect all screens and modals at 390 × 844 and narrow/short portrait dimensions.
- [ ] Confirm the Daily streak message and cats retain intended spacing in the rendered UI.
- [ ] Review focus/navigation order and physical touch usability when device QA resumes.

## Workstreams

### 3.1 Accessibility and UI quality
- Review the existing `UiAccessibilityAudit` findings and classify each as actionable, expected, or false positive.
- Fix only confirmed issues without changing approved mockup hierarchy or gameplay behavior.
- Check generated screens and modal layouts for clipping, truncation, contrast, focus/navigation, and minimum interactive target sizes.
- Preserve reduced-motion behavior and ensure decorative animation never owns input.
- Compare layouts against the approved 390 × 844 mockups and narrow/short portrait reference dimensions when Unity Editor verification resumes.

### 3.2 Localization and text resilience
- [x] Source audit of generated dynamic labels, format bindings, fallback behavior, and change notifications.
- [x] Confirm English remains the approved source language and Settings remains display-only English.
- [ ] When additional languages are approved, define a culture-selection policy and verify month/date/number formatting against each translation.

### 3.3 Audio and sensory feedback
- [x] Source inventory confirms the active procedural synth, 11 SFX cue slots, looping music, runtime AudioSource creation, and independent persisted Sound/Music routing.
- [x] Reconcile the older external-audio draft specification with the active procedural runtime; optional generated assets are not treated as production assets.
- [ ] Listen to and approve the actual Unity mix, loop seam, loudness, and cue balance.
- [ ] Verify playback, interruptions, background/foreground behavior, and vibration on representative devices when device QA resumes.

### 3.4 Runtime performance and stability
- [x] Source-review hot paths, per-frame layout checks, animation updates, scene searches, and event subscription lifecycles.
- [x] Fix primary-screen transition lock being cleared before CanvasGroup fades settle; preserve the completion modal during coordinated Gameplay navigation and add two focused EditMode regression tests (Unity execution pending).
- [x] Source-review process-death recovery and persistence boundaries; add focused regression coverage for save rollback, schema downgrade protection, stale Normal/Hard/Daily writes, Daily UTC rollover, drag cancellation, and durable restoration.
- [ ] Execute the persistence/lifecycle regression suite in Unity and verify process-death recovery in Play Mode.
- [ ] Defer frame pacing, memory, thermal, and startup measurements to representative Android devices.

### 3.5 Diagnostics, privacy, and release operations
- [x] Source inventory confirms no third-party ad, billing, analytics, or crash-reporting SDK is declared; Unity Connect, Analytics, Ads, Purchasing, Insights, and Cloud Diagnostics are disabled in `UnityConnectSettings.asset`.
- [x] Record that the GPGS bridge exists in source but the plugin/Play Console integration is not live; Phase E monetization remains skipped.
- [ ] Inspect the legacy PlayerSettings `submitAnalytics: 1` option in Unity 6000.6.5f1, read its UI description, and decide whether to disable it; do not change serialized YAML blindly.
- [ ] Audit the generated Android merged manifest and all transitive SDKs after any approved integration; reconcile store privacy declarations with the actual shipped build.
- [ ] Prepare release evidence covering test reports, source SHA, build settings, artifact checksum, store declarations, and rollback notes.
- [x] Keep secrets, signing credentials, and private account data out of the repository.

## Execution order

1. Review the Phase 3 source audit and capture the full runtime accessibility report after layouts initialize.
2. Complete source-only fixes that have clear acceptance criteria; add regression tests where appropriate. The two newly added primary-screen transition tests still require Unity execution.
3. Localization source audit and procedural audio inventory are documented; retain English-only and current procedural audio decisions.
4. Review persistence recovery and lifecycle edge cases; add targeted regression coverage only where a concrete gap is found.
5. Update the production-readiness audit with each change and its evidence level.
6. When the owner resumes Unity testing, run Editor verification first, then later complete Android/device profiling and lifecycle QA under Phase 2 / release gate.

## Explicitly deferred

- Android APK/AAB generation and installation.
- Physical-device touch, lifecycle, audio, vibration, memory, thermal, and performance QA.
- Play Console, signing, and Google Play Games end-to-end verification.
- Store submission and release approval.

## Phase 3 acceptance gate

- [ ] All confirmed source-level accessibility and UI defects are fixed or documented with rationale.
- [ ] Localization-ready dynamic labels use the shared catalog and have regression coverage.
- [ ] Audio asset inventory, licensing/provenance, and import status are documented; no placeholder is represented as final.
- [ ] Runtime initialization and interaction paths have no known duplicate subscription/component defects.
- [ ] Relevant EditMode/PlayMode regression tests are added and later executed in Unity.
- [ ] Unity visual/runtime verification is recorded when available.
- [ ] Device-only performance, lifecycle, audio, and vibration checks remain explicitly open until Android testing resumes.

**Completion rule:** Phase 3 source work can be completed independently of Android testing, but the overall production release remains blocked by the outstanding Phase 1, Phase 2, Google Play Games, and Phase I release gates.

## 2026-12-05 source-audit follow-ups

The latest Phase 3 source pass closed additional mode-boundary and lifecycle gaps:

- Daily placement writes, resets, and completion rewards now all reject expired UTC date keys. An expired run is paused and cannot clear its durable snapshot through Restart.
- The presentation feedback event hub, audio singleton references, and reduced-motion session state reset at Unity subsystem registration to avoid stale static state across Play Mode sessions.
- `SoundDirector` now stops playback and destroys its generated SFX/music clips on teardown.
- Regression tests cover expired Daily writes, expired Daily reset, expired-run placement rollback/pause, and expired-run restart preservation.

Relevant runtime/test commits are recorded in `Phase-3-Source-Audit.md` and `Production-Readiness-Audit.md`. These changes have not yet been compiled or executed in Unity.

## Current Phase 3 source status

Source-level audit and implementation work is substantially complete. The phase is **not verified complete** until the remaining Unity checks are run:

- Compile in Unity `6000.6.5f1` and run the complete EditMode TestRunner.
- Run Play Mode checks for Daily UTC rollover/restart, persistence recovery, navigation/back behavior, drag lifecycle, audio startup/teardown, and UI accessibility.
- Visually inspect portrait layouts and listen to/approve the procedural audio mix.
- Review the `submitAnalytics: 1` PlayerSettings option in the Unity Editor UI; do not change the serialized value without confirming its meaning in this Editor version.

Android builds, device profiling, signing, and Play Console work remain deferred under the skipped Phase 2 gate.

Additional lifecycle hardening from the continuing source audit:

- Daily reset/restart is now guarded by the current UTC date, preserving expired snapshots and pausing expired runs.
- Static presentation/audio state is reset at subsystem registration; generated procedural clips are stopped and destroyed on teardown.
- `RaileyAvatarView` restores its pose/base mood if disabled during its hop coroutine.
- `CanvasGroupTransition` settles the requested alpha if disabled mid-fade.
- Regression tests were added for these reset, teardown, and interrupted-animation paths. All newly added tests still require Unity compilation and TestRunner execution.
