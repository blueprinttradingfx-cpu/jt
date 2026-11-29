# Session state

## Current milestone
Phase 1 — domain foundation, board/piece interaction source, procedural session flow, and official mockup HUD scaffolding committed; Unity project bootstrap placeholders remain until Editor-generated configuration is available.

## Completed
- [x] Created canonical repository `blueprinttradingfx-cpu/jt`.
- [x] Added project-specific AI instructions, brief, decisions, rules, and definition of done.
- [x] Adapted the provider-neutral Unity AI Kit guidance.
- [x] Recorded fixed piece orientation, procedural generation, and original visual direction.
- [x] Added Unity-oriented `.gitignore`.
- [x] Recorded user-reported Unity Editor version `6000.5.f1`.
- [x] Approved baseline: 2D Core, Built-in Render Pipeline, uGUI, Input System, portrait, 60 FPS.
- [x] Added plain-C# domain types, placement validation, bounded solver, deterministic PRNG, and constructive procedural generator.
- [x] Added initial EditMode test assembly and domain tests.
- [x] Added first playable scope, invariants, generation pipeline, tests, and acceptance criteria.
- [x] Added runtime integration contract for scene composition, coordinates, drag/drop state flow, input, rendering, and failure handling.
- [x] Added `PuzzleSession` as the authoritative play-session state owner for placements, occupancy, and exact completion.
- [x] Added EditMode coverage for valid/invalid placement, duplicate placement rejection, overlap rejection, and completion.
- [x] Added `PuzzleSession.Reset()` to clear placements and occupancy for same-level replay; added reset/idempotency/replay coverage.
- [x] Hardened `GenerationResult` factories: success requires solver-confirmed status and a complete, non-overlapping witness with one known placement per piece; failure requires a reason and cannot carry solved validation.
- [x] Added EditMode coverage for invalid and valid generation witnesses.
- [x] Created `Packages/`, `ProjectSettings/`, and `Assets/JT/Scripts/Runtime/` placeholders with README files so the intended folder structure exists in Git.
- [x] Added Unity-independent `BoardGridLayout` coordinate math: cell-center mapping, nearest-cell snapping, explicit half-cell tie-breaking, finite/range checks, and configurable origin/cell size/spacing.
- [x] Added `PuzzleSession.PreviewPlacement()` so drag previews use authoritative placement rules without mutating occupancy or committed placements; commit revalidates through the same API.
- [x] Added EditMode test cases for board-coordinate round trips, negative coordinates, tie-breaking, invalid dimensions, non-finite inputs, and integer-range overflow.
- [x] Confirmed the supplied Level 11 mockup is the official UI/UX specification; updated the reference document and runtime contract accordingly.
- [x] Added `JT.Runtime.asmdef` referencing `JT.Domain` and `Unity.ugui`.
- [x] Added `BoardView` to render generated target cells and refresh occupied-cell presentation.
- [x] Added `BoardCoordinateAdapter` to convert screen positions into domain cells through `BoardGridLayout`.
- [x] Added `PieceView` to render immutable polyomino offsets with optional decorative character-face overlays.
- [x] Added `PieceTrayLayout` to arrange piece views in a centered responsive row.
- [x] Added `PieceDragController` using uGUI EventSystem drag interfaces for shared mouse/touch routing, pointer-to-anchor offset preservation, board-matched cell scaling during drag, non-mutating preview, domain-validated commit, and invalid-drop return.
- [x] Added valid/invalid target-cell preview colors and preserved occupied-cell styling when previews clear.
- [x] Separated board target-cell visuals into a dedicated `TargetCells` container so placed piece views are not destroyed when target cells rebuild.
- [x] Added `PuzzleLevelPresenter` to construct a board and draggable tray views for an already-generated session.
- [x] Added placement-commit and level-completion events from drag controller through presenter.
- [x] Added `PuzzleGameFlow` for bounded procedural generation, active `PuzzleSession` creation, same-seed restart, generation retry, and deterministic next-seed progression.
- [x] Added focus-loss, app-pause, and component-disable cancellation paths that return an uncommitted dragged piece to its tray origin.
- [x] Added witness-based hint flow: the next unplaced witness piece and its target cells are highlighted without mutating the session; hint count is consumed only when the witness placement remains valid for the current board state.
- [x] Added `MockupHudController` for header, currency placeholder, progress nodes, pause/resume, hint, no-ads/reward/profile events, restart/next-level, and banner reservation visibility.
- [x] Added `SafeAreaFitter` for device cutouts and safe-area insets.
- [x] Added `RoundedCellSpriteFactory` as an original procedural rounded-square visual fallback with upper highlight and lower shadow; BoardView and PieceView use it when no custom cell sprite is assigned.
- [x] Added `BoardViewportFitter` and integrated it into level presentation so the generated board scales into its portrait viewport without changing domain coordinates.
- [x] Wired pause/resume to a gameplay interaction gate: active drag controllers are disabled while paused, and hints are blocked until resume.
- [x] Removed minimum-scale clamps from board/tray fitting that could force overflow on narrow portrait screens.
- [x] Board fitting now refreshes after Canvas layout resolution and refits when viewport or screen dimensions change.
- [x] Added `ai/mockup-hud-wiring.md` with scene hierarchy, portrait layout bands, visual mapping, runtime hookups, and acceptance checks.
- [x] Added `ai/phase-1-home-verification.md` with ordered bootstrap, EditMode, procedural generation, scene wiring, PlayMode, responsive layout, and Android smoke-test checks.

## Pending
- [ ] Replace `Packages/README.md` with Unity-generated `manifest.json` and package lock file.
- [ ] Replace `ProjectSettings/README.md` with Unity Editor-generated settings.
- [ ] Verify actual Input System package version, Android API levels, orientation, and frame target in Project Settings.
- [ ] Open the repository in Unity and resolve import/compiler issues.
- [ ] Run EditMode tests in the installed Unity Editor.
- [ ] Create the Unity scene hierarchy, Canvas Scaler, safe-area root, HUD controls, prefabs, and serialized references from `ai/mockup-hud-wiring.md`.
- [ ] Run PlayMode tests, Android build, and physical-device smoke test.

## Current blockers / unknowns
- `Packages/` and `ProjectSettings/` currently contain documentation placeholders, not Unity-generated configuration; the repository is not yet a valid Unity project.
- Domain source and initial Unity-facing runtime source are committed, but Unity import, compilation, and tests have not been run. The drag controller is source-authored but has not been verified in an EventSystem scene or on a device.
- Android minimum/target API levels remain TBD.
- No scenes or prefabs exist yet. The runtime components are source-authored but not wired into a Unity scene; the HUD, hint flow, and drag/drop have not been tested in a real EventSystem scene.

## Next actions
1. Open the repository in Unity `6000.5.f1` using the approved baseline and let Unity generate the real `Packages/` and `ProjectSettings/` contents plus all `.meta` files.
2. Follow `ai/phase-1-home-verification.md` in order: import, EditMode tests, deterministic generation checks, scene wiring, PlayMode interaction, responsive layout, and Android smoke test.
3. Fix any compiler/test failures before building the scene; do not mark source-only checks as runtime-verified.
4. Create the scene and prefabs from `ai/mockup-hud-wiring.md`, then wire the flow/HUD/presenter and compare screenshots against the official mockup.

## Verification status
Repository documentation, plain-C# domain implementation, and initial Unity-facing runtime source are committed. The new folder placeholders are not a Unity project configuration. No Unity Editor import, compilation, EditMode/PlayMode test run, Android build, or device verification has been performed. Do not describe these as passing until actual Editor/build evidence is available.
