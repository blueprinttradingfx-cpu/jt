# Phase 1 — Home verification checklist

## Purpose

Use this checklist during the first session with the installed Unity Editor. It is an execution record, not a claim that any check has passed. Record failures with the exact Console message, seed, and reproduction steps.

Project baseline: Unity Editor `6000.6.5f1`, Android, 2D Core, Built-in Render Pipeline, uGUI, Input System, portrait. The repository currently contains source and documentation placeholders; Unity must generate the actual project configuration and asset metadata.

## 1. Bootstrap and import

- [ ] Open the repository root in Unity Hub using Unity `6000.5.f1`.
- [ ] If Unity asks for a template, use 2D Core. Do not overwrite or remove the existing `Assets/JT` source tree.
- [ ] Allow Unity to generate `Packages/manifest.json`, the package lock file, and `ProjectSettings/`.
- [ ] Confirm the Input System package is installed and record its exact version.
- [ ] Confirm the TextMeshPro package only if the scene actually uses TMP; current runtime HUD fields use uGUI `Text`.
- [ ] Allow Unity to generate all `.meta` files. Do not create them manually.
- [ ] Wait for the initial import to finish and inspect the Console.
- [ ] Resolve assembly-definition or package-reference errors before proceeding.

Record:
- Unity Editor version:
- Input System package version:
- Unity UI package availability:
- Import errors:

## 2. Domain EditMode tests

Open Test Runner and run the EditMode suite.

- [ ] All domain tests pass.
- [ ] Board-grid tests cover cell centers, negative coordinates, half-cell ties, invalid dimensions, non-finite coordinates, and integer-range overflow.
- [ ] Placement tests confirm invalid previews do not mutate the session.
- [ ] Duplicate piece placement and overlap are rejected.
- [ ] Completion occurs only after exact target coverage.
- [ ] Reset clears occupancy and placements and allows replay.
- [ ] Solver distinguishes `Solved`, `Unsolvable`, and `BudgetExceeded`.
- [ ] Generation result rejects incomplete or invalid witnesses.

Record test totals and any failing test names:

## 3. Procedural generation checks

Use the configured `PuzzleGameFlow` in a temporary test scene or a small Editor test harness. Do not manually alter generated target cells or piece offsets to make a level pass.

- [ ] Generate the starting seed repeatedly; target cells, piece shapes, and witness placements are identical for the same seed and generator version.
- [ ] Generate several different seeds; verify the output is not accidentally fixed to one layout.
- [ ] Every generated piece is connected and has a fixed orientation.
- [ ] Every target cell is covered by the witness exactly once.
- [ ] Every witness placement is accepted by a fresh `PuzzleSession`.
- [ ] The independent solver returns `Solved` for every accepted generated level.
- [ ] A deliberately tiny solver budget reports `BudgetExceeded`, not `Unsolvable`.
- [ ] Deliberately restrictive generation settings fail within the configured attempt budget and display the retry state; they must not hang.
- [ ] Record seed and generator version for any failure.

Record:
- Seeds tested:
- Generation failures:
- Slowest observed generation:
- Solver node counts:
- Reproduction seed/version:

## 4. Scene and UI wiring

Build the scene from `ai/mockup-hud-wiring.md`. Use the updated 390 × 844 designs in `ai/design/level-mode-screens/` as the visual acceptance reference; the old navy-theme Level 11 description is superseded.

- [ ] Canvas uses Screen Space - Overlay unless a concrete scene requirement dictates otherwise.
- [ ] Canvas Scaler uses Scale With Screen Size and the approved portrait reference resolution.
- [ ] SafeAreaRoot is fitted by `SafeAreaFitter`.
- [ ] Home and Daily/Ranks/Shop/Settings create runtime safe-area content roots while keeping full-screen backgrounds and modal dimmers outside the safe area.
- [ ] EventSystem uses the Input System UI input module.
- [ ] PausePanel is authored inactive.
- [ ] GameRoot references `PuzzleGameFlow`, `PuzzleLevelPresenter`, `ScreenFlowController`, and the HUD controller.
- [ ] ScreenFlowController references the Home, Gameplay, Daily, Ranks, Shop, and Settings CanvasGroups.
- [ ] Home CanvasGroup has a full-screen RectTransform and the runtime HomeScreenLayout builds once without duplicate child hierarchies.
- [ ] Home layout fits 390 × 844 reference proportions at narrow and tall portrait ratios.
- [ ] Currency chip, Daily card, Play button, Ranks, Shop, and Settings controls receive taps without child graphics blocking their button targets.
- [ ] Play opens Gameplay; Daily/Ranks/Shop/Settings open their corresponding primary screens; Back returns Home.
- [x] Current ScreenFlowController references Pause, Complete, GameOver, and HardDialog modal CanvasGroups; there is no Remove Ads modal route.
- [ ] MockupHudController references the same ScreenFlowController so pause/resume/restart/next-level actions use one navigation owner.
- [ ] Home, Gameplay, and modal panels start with the correct initial CanvasGroup visibility and input state.
- [ ] Wire Android Back to `ScreenFlowController.HandleBackNavigation()` through the configured Input System; record the Input System package version and binding used.
- [ ] Presenter references BoardView, coordinate adapter, viewport fitter, tray layout/root, piece prefab, and Canvas.
- [ ] BoardView has a valid RectTransform and target-cell container.
- [ ] Piece prefab has a RectTransform and PieceView; PieceDragController may be added by the presenter.
- [ ] HUD buttons and labels are assigned.
- [x] Remove Ads UI and purchase/restore entry points are absent from the active launch UI. Reward chest/profile actions remain unbound until their real services exist.
- [ ] BannerReservation is layout-only; no ad SDK is expected.

## 5. PlayMode interaction checks

Run in the Editor Game view before building Android.

- [ ] Initial level generates and the HUD shows the configured starting level.
- [ ] Board target cells and tray pieces are visible.
- [ ] Piece visual cell pitch matches board cell pitch during drag and after commit.
- [ ] Dragging from the center and from an outer cell preserves the pointer-to-piece grab offset.
- [ ] A valid placement previews as valid and commits once.
- [ ] An invalid or overlapping placement previews as invalid and returns to the exact tray position.
- [ ] A piece cannot be placed twice.
- [ ] Placed pieces no longer receive drag raycasts.
- [ ] Hint highlights an unplaced witness piece and its target cells without committing it.
- [ ] Hint count decreases only when a hint is successfully shown.
- [ ] Pause disables piece interaction and hints; resume restores them.
- [ ] Home → Gameplay → Home navigation preserves the active session and does not create a second GameRoot or controller.
- [ ] Navigating Home → Daily/Ranks/Shop/Settings and Back returns Home without mutating the current puzzle session.
- [x] Back closes the topmost dismissible active modal first; the retired Remove Ads modal is not part of the modal stack.
- [ ] Back cannot dismiss Level Complete or Game Over result overlays.
- [ ] Back from Gameplay with no modal opens Pause; Back from a secondary screen returns Home; Back on Home does not quit implicitly.
- [ ] Completion opens one Level Complete modal matching the official composition; its dimmer blocks all gameplay input.
- [ ] Completing a level awards +25 coins and +10 XP exactly once. Next Level advances only after successful generation.
- [ ] Repeated completion notifications do not stack overlays.
- [ ] Next Level from Complete advances only after successful generation; Restart returns to Gameplay without incrementing the level.
- [ ] Restart clears placements and restores the same seed.
- [ ] Next Level advances the seed and level number only after successful generation.
- [ ] Completing the target triggers completion once.
- [ ] Focus loss, application pause, or disabling a drag controller cancels an uncommitted drag and restores the piece.
- [ ] Regenerating or restarting does not leave stale pieces or previews on screen.

## 6. Responsive layout and Android smoke test

- [ ] Compare a screenshot against the official mockup at the reference portrait aspect ratio.
- [ ] Check a taller portrait aspect ratio and a 16:9 portrait layout.
- [ ] Check devices with a top cutout and bottom gesture area.
- [ ] Verify board and tray fit without clipping or horizontal overflow.
- [ ] Verify the hint control and reserved banner region do not overlap.
- [ ] Build and install an Android development build.
- [ ] Test touch drag/drop, pause/resume, hint, restart, next level, and app background/foreground on device.
- [ ] Record device model, Android version, resolution, and any performance or input issues.

## Verification rule

Do not mark a check complete based only on source inspection. Record actual Editor, Test Runner, build, or device evidence. A source-authored component is not considered verified until the relevant check above has been executed.
### Tray fit regression check

- Test a generated set containing a tall, narrow polyomino (for example, a four-cell vertical piece) alongside wider pieces.
- Confirm every piece remains fully inside the tray viewport vertically and horizontally on narrow portrait screens.
- Begin dragging each piece and confirm its on-board cell pitch matches the target grid without changing its orientation.
