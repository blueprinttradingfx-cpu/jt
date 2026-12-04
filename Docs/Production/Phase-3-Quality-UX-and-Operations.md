# Phase 3 — Quality, UX, and Operations

**Status:** Started — planning and source-side quality work may proceed; Unity Editor and physical-device verification remain deferred by project-owner decision.
**Unity Editor:** `6000.6.5f1`
**Branch:** `main`

## Purpose

Improve production quality after the initial gameplay foundation and Android build preparation. This phase is not an Android release test phase and does not imply that Phase 1 or Phase 2 gates have passed.

Phase 2 Android APK/AAB builds, installation, logcat review, and physical-device QA are explicitly deferred. Continue source and documentation work that can be reviewed without claiming runtime verification.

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

1. Review and classify the existing accessibility audit output and remaining Phase H verification gaps.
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
