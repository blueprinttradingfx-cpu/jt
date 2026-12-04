# Phase 3 — Source Quality Audit

**Audit date:** 2026-12-04  
**Repository:** `blueprinttradingfx-cpu/jt`  
**Branch:** `main`  
**Audited source head:** `8570c2ad63ef8cddd10f8c19d39203bc8479b75c`  
**Unity Editor:** `6000.6.5f1`  
**Evidence level:** Source inspection only, plus project-owner confirmation that Phase 1 compilation, TestRunner, and gameplay regression passed.

This audit is not a Unity runtime, visual, performance, or device certification. Phase 2 Android build hardening was explicitly skipped by the project owner.

## 1. Current phase status

- Phase 1: **Passed**, confirmed by the project owner.
- Phase 2: **Skipped by decision**. Android APK/AAB, signing, installation, and device QA are not part of this phase.
- Phase 3: **In progress**. Source-side quality review and documentation may proceed; Editor visual verification remains a later evidence step.

## 2. Accessibility and UI diagnostics

### A11Y-001 — Wrong hierarchy passed to the audit

**Status:** Fixed in source; owner reports Phase 1 green, but no dedicated current audit log was supplied in this review.

The scene places `ScreenFlowController` on a separate GameRoot object while interactive controls are descendants of the root Canvas. The previous diagnostic inspected the controller's root and could therefore report zero buttons and labels despite visible UI.

The current implementation enumerates root Canvases and audits each Canvas hierarchy, falling back to the controller root only if no root Canvas is found. Regression test `LogReport_FindsUndersizedButtonWithinCanvasHierarchy` constructs an undersized button beneath a Canvas and expects the warning.

Related commits: `ff00ad9`, `ec964ff`, `5ccc01b`, `362482d`, `9164533`, `91d99c0`, `8570c2a`.

### Diagnostic limitations

- Touch targets are measured using the RectTransform dimensions and lossy scale. Validate actual touch usability on narrow portrait devices; the code audit cannot substitute for physical touch testing.
- Contrast is estimated against the nearest opaque ancestor Image. Layered backgrounds, sprites, gradients, transparency, and text effects can make the estimate differ from the final composited pixels.
- Overflow checks cover legacy uGUI `Text`; they do not automatically certify sprite-based text, custom glyphs, or third-party text renderers.
- The audit runs after runtime layouts have been constructed. Because it traverses inactive descendants, hidden screens and modals do not need to be opened first.

### Remaining UI verification

- Capture the full accessibility report after generated layouts initialize.
- Inspect Home, Gameplay, Daily, Ranks, Shop, Settings, Pause, Level Complete, Game Over, Hard dialog, and Remove Ads.
- Compare approved 390 × 844 layouts with narrow and short portrait reference sizes.
- Review focus/navigation order and touch target sizes, not just the count of warnings.

## 3. Localization and dynamic text

**Source assessment:** A localization-ready foundation exists.

- `UiTextCatalog.Resolve` provides exact-key translations with English source text as fallback.
- `UiTextCatalog.Format` uses the current culture and falls back to the source format if a translation has an incompatible format string.
- `LocalizedUiText` subscribes to language changes while enabled and unsubscribes on disable.
- Runtime layouts bind dynamic labels through `LocalizedUiText.Bind` / `BindFormat` in the inspected paths.

**Open:** No approved additional languages or locale-selection UX is currently established. Keep English as the fallback and do not expose a language selector until a supported translation set and UX are approved. Audit all newly introduced dynamic strings as they are added.

## 4. Audio and sensory feedback

**Source assessment:** Audio is generated procedurally; the inspected runtime does not depend on imported music/SFX files.

- `ProceduralSynth` is pure C# and renders mono PCM at 32 kHz.
- `SoundDirector` renders eleven cue slots and a looping music track on a worker task, then creates Unity AudioClips on the main thread in `Update`.
- Sound effects and music use separate `AudioChannelSource` routing.
- `GameAudioService` applies independent persisted Sound and Music preferences to registered sources, including late registrations.
- `HapticFeedback` checks the user's preference, mobile platform, and vibration capability before calling `Handheld.Vibrate()`.
- Gameplay feedback events are presentation-only; the sound listener does not own puzzle state.

**Open / device-only:** perceived loudness, mix quality, music loop audibility, interruptions, background/foreground behavior, Android audio focus, and vibration behavior have not been certified on physical devices. The procedural implementation is source-complete, not an approved final audio mix until listening QA is performed.

No external audio license is currently required for the inspected generated waveforms; if external assets are added later, record provenance and license before import.

## 5. Runtime lifecycle and persistence

### Positive source findings

- `GameProgression` stores versioned JSON under `Application.persistentDataPath`.
- The service keeps a backup profile and uses temporary-file/replace logic in the save path.
- Unsupported or unreadable profile data is preserved rather than blindly overwritten with defaults.
- The service attempts a save when the application is paused.
- Piece dragging cancels an active drag on focus loss and application pause.
- Audio and feedback listeners subscribe on enable and unsubscribe on disable.
- Daily completion and normal/Hard rewards use durable state checks to prevent duplicate grants.

### Still requires explicit regression evidence

- Terminate the process during a save and verify primary/backup recovery.
- Relaunch with a valid backup beside a corrupt or unsupported primary.
- Verify active normal, Hard, and Daily placements after process death.
- Verify audio settings survive relaunch and still route independently.
- Verify Android Back and nested modal behavior on a device (deferred with Phase 2).

## 6. Performance review

The source inspection found several large orchestration classes, including `GameProgression`, `PuzzleGameFlow`, `ScreenFlowController`, and `PieceDragController`. Their size is a maintainability concern, not proof of a runtime performance problem.

No evidence from this source pass justifies a broad refactor. Keep changes targeted. Defer startup timing, frame pacing, GC allocation, memory, thermal, and audio-thread profiling to a future measured device pass; do not infer performance from source line counts.

## 7. Findings and next actions

| ID | Finding | Status | Next action |
|---|---|---|---|
| A11Y-001 | Accessibility audit inspected GameRoot instead of Canvas UI | Fixed in source | Capture current full report after layout initialization |
| A11Y-003 | Initially inactive screens were omitted from the one-time audit | Fixed in source; new EditMode test added | Run the updated test suite and review the full Editor report |
| A11Y-002 | Contrast estimate can be inaccurate for layered backgrounds | Known diagnostic limitation | Visually inspect actual composited screens |
| LOC-001 | Localization foundation exists; English only is approved | Accepted | Keep source strings catalog-bound; no unapproved locale UI |
| AUD-001 | Procedural audio and independent channel routing exist | Source reviewed | Listening/interruption QA later |
| LIFE-001 | Save-on-pause and drag cancellation exist | Source reviewed | Process-death and relaunch tests later |
| PERF-001 | Large orchestration classes | Monitor | Refactor only with a specific defect or measured need |

## 8. Phase 3 completion boundary

Phase 3 source work can close only when confirmed source defects are fixed, the relevant regression suite is green, the accessibility report is reviewed, and the audio/text/lifecycle inventory is complete.

This does not certify Android release readiness. Android build/signing/device QA, Google Play Games end-to-end verification, and Play Console release checks remain outside this phase because Phase 2 was skipped.
