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
**Status:** Fixed in source — Unity verification pending  
**Cause:** `ScreenFlowController` is attached to the separate `GameRoot` scene object, while interactive UI is under the root Canvas hierarchy. Calling `UiAccessibilityAudit.LogReport(transform.root)` therefore inspected GameRoot rather than the UI and could report zero buttons and labels despite the visible UI.

**Change:** The development audit now enumerates root Canvases and audits each Canvas hierarchy. It falls back to the controller root only when no root Canvas exists. The audit also traverses inactive descendants, so initially hidden screens and modal groups are included in touch-target, target-graphic, navigation, text-overflow, and estimated-contrast checks.

**Regression coverage:** `LogReport_FindsUndersizedButtonWithinCanvasHierarchy` verifies an active Canvas control; `LogReport_IncludesUndersizedButtonsOnInactiveScreens` verifies hidden-screen controls are also inspected. The new test is committed and requires a fresh Unity TestRunner execution.

**Commits:**
- `ff00ad9` — audit root Canvas hierarchies.
- `ec964ff`, `5ccc01b`, `362482d` — add and correct the Canvas hierarchy regression test.
- `9164533`, `91d99c0`, `8570c2a` — include inactive UI and add the regression test.

### Runtime findings and source corrections

**Owner-provided Editor report:** 48 buttons, 137 text labels, 57 findings:
- 44 undersized touch targets.
- 12 estimated text-contrast findings.
- 1 possible text-truncation finding.

The report includes inactive screens and modal descendants. The 12 contrast results are estimates against the nearest opaque Image and remain pending visual verification against the actual composited backgrounds.

**A11Y-002 — Minimum interactive hit areas**

**Status:** Implemented in source — Unity verification pending.

`UiButtonFeedback` now installs a transparent `AccessibilityHitArea` child on each generated Button. The hit area expands to at least 44 × 44 reference units, accounting for the parent transform scale, without scaling or recoloring the visible button artwork. The audit measures this explicit raycast target when present and retains the original visible-rect check for buttons without the helper.

Regression coverage verifies the transparent hit area's effective size, raycast behavior, invisibility, and audit acceptance. Initialization is explicit for inactive descendants because Unity defers `Awake` on inactive GameObjects; the all-buttons installer now creates their hit areas before the inactive-screen audit runs.

**A11Y-003 — Daily streak message clipping**

**Status:** Implemented in source — Unity verification pending.

The Daily screen's `StreakMessage` container increased from 26 to 40 reference units high. The three decorative streak cats moved down 14 units to preserve spacing and remain within the 150-unit streak card. `DailyCalendarPresentationTests` now asserts the message height.

### Remaining 3.1 checks

- [ ] Pull the latest `main` and run Unity compilation plus the full EditMode TestRunner.
- [ ] Run the game in Editor and capture the new complete accessibility report.
- [ ] Confirm the 44 touch-target findings are resolved by the transparent hit areas; investigate any remaining findings.
- [ ] Visually inspect the 12 contrast candidates against their actual composited backgrounds and change only confirmed readability defects.
- [ ] Confirm the Daily streak message displays fully without overlapping the streak cats at 390 × 844 and narrow/short portrait dimensions.
- [ ] Add follow-up regression coverage for any additional confirmed fixes.

## Workstreams

### 3.1 Accessibility and UI quality
- Review the existing `UiAccessibilityAudit` findings and classify each as actionable, expected, or false positive.
- Fix only confirmed issues without changing approved mockup hierarchy or gameplay behavior.
- Check generated screens and modal layouts for clipping, truncation, contrast, focus/navigation, and minimum interactive target sizes.
- Preserve reduced-motion behavior and ensure decorative animation never owns input.
- Compare layouts against the approved 390 × 844 mockups and narrow/short portrait reference dimensions when Unity Editor verification resumes.

### 3.2 Localization and text resilience
- Audit all generated UI copy for hard-coded dynamic strings that bypass `UiTextCatalog`.
- Verify formatted values, dates, numbers, plural-like copy, and fallback behavior.
- Do not add a language selector or claim localization support until supported languages and UX are approved.
- Keep English as the source-copy fallback.

### 3.3 Audio and sensory feedback
- Keep Sound and Music routing independent.
- Inventory required production SFX/music and identify missing approved assets.
- Import or generate assets only after the owner approves the source, license, and final direction.
- Verify AudioSource routing, interruption, background/foreground behavior, and vibration on device during the later QA pass.
- Do not treat missing clips or unassigned AudioSources as completed audio integration.

### 3.4 Runtime performance and stability
- Review allocations and avoid unnecessary per-frame work in gameplay, drag handling, generated UI, and transitions.
- Inspect startup and screen initialization paths for duplicate subscriptions/components and avoidable repeated construction.
- Add targeted regression tests for any source-level changes.
- Defer frame pacing, memory, thermal, and startup measurements to representative Android devices.

### 3.5 Diagnostics, privacy, and release operations
- Decide whether crash reporting/analytics are needed; do not add an SDK without explicit provider, privacy, and licensing review.
- Keep permissions minimized and document the actual runtime SDK inventory.
- Prepare a release evidence checklist covering test reports, source SHA, build settings, artifact checksum, store declarations, and rollback notes.
- Do not add secrets, signing credentials, or private account data to the repository.

## Execution order

1. Review the Phase 3 source audit and capture the full runtime accessibility report after layouts initialize.
2. Complete source-only fixes that have clear acceptance criteria; add regression tests where appropriate.
3. Review localization/text resilience and runtime initialization for correctness and maintainability.
4. Finalize the production audio asset list and import only approved assets.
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
