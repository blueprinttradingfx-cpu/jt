# Phase 1 — Runtime integration contract

## Purpose

Define the Unity-facing implementation boundary for the first playable. This document is deliberately independent of generated scene/prefab YAML and package-specific APIs. Implement only after the Unity project baseline is present and imported.

## Runtime assembly boundary

Keep `JT.Domain` free of UnityEngine references. Add a separate runtime assembly under `Assets/JT/Scripts/Runtime` that references `JT.Domain` and the Unity UI/Input packages selected by the actual project manifest.

Suggested runtime folders:

- `Board/`: board coordinate mapping, cell views, target rendering, occupied-cell rendering.
- `Pieces/`: piece view, piece-cell visuals, tray layout, drag state.
- `Input/`: pointer/touch adapter and screen-to-board conversion.
- `Flow/`: level lifecycle, generation orchestration, restart/regenerate, completion state.
- `Presentation/`: feedback, animation, UI labels and buttons.

Do not introduce a second copy of placement rules in MonoBehaviours. Every committed placement must pass through the domain `PuzzleSession`; it delegates validation to `PlacementValidator` and owns occupancy/completion state.

## Scene composition

Use a single first-playable scene with a small, explicit hierarchy:

- `GameRoot`: owns the level session and coordinates generation/restart.
- `Canvas`: portrait UI root using the project’s configured Canvas Scaler.
  - `Header`: title/seed/status and restart/regenerate controls.
  - `BoardViewport`: board frame and cell presentation.
  - `PieceTray`: available piece views.
  - `FeedbackLayer`: invalid-placement and completion feedback.
- `EventSystem`: configured for the project's selected Input System UI module.

Create scene objects and serialized references through the Unity Editor. Do not hand-author scene or prefab YAML.

## Coordinate contract

- Domain coordinates are integer `CellCoord(X, Y)`; X increases rightward and Y increases upward.
- Screen coordinates are converted to board-local coordinates by one Unity-facing board coordinate adapter.
- `JT.Domain.BoardGridLayout` owns the platform-neutral local-coordinate-to-cell mapping. Its origin is the center of cell `(0, 0)`, positive axes follow domain coordinates, and half-cell ties round toward positive infinity (`floor(value + 0.5)`).
- The Unity-facing adapter is responsible only for converting screen/world positions into the board-local coordinate space before calling `BoardGridLayout`.
- A piece view has one logical anchor corresponding to the normalized shape origin.
- For a drag, preserve the pointer-to-anchor offset so the piece does not jump when grabbed away from its origin.
- Drag previews may be shown before commit, but preview state must never mutate domain occupancy.
- On release, convert the candidate anchor to an integer translation and validate the complete shape atomically.

## Placement state flow

1. Pointer down on an available piece: begin drag and record its tray origin and grab offset.
2. Pointer move: update only the visual preview; compute the candidate integer translation.
3. Candidate update: call `PuzzleSession.PreviewPlacement(pieceId, translation)`; render valid/invalid preview state. This API is non-mutating and returns the same placement validity categories used by commit.
4. Pointer up:
   - If valid, commit the placement once, mark the piece unavailable in the tray, and refresh occupied cells.
   - If invalid, animate/return the piece to its exact tray origin and leave domain state unchanged.
5. After a valid commit, read `PuzzleSession.IsComplete`; the session uses exact set equality.
6. On completion, disable further placement and show the completion state. Do not allow additional commits after completion in the runtime flow.
7. Restart reconstructs the same level state from the same seed.
8. Regenerate requests a new seed from a runtime seed source, then runs the bounded generator and independent solver validation before displaying the new level.

## Input requirements

- Use the installed Input System package and UI module actually recorded in `Packages/manifest.json`; do not assume package API versions.
- Mouse and touch must feed the same pointer interaction abstraction.
- Ensure UI controls and draggable pieces do not both consume the same pointer gesture.
- Support pointer cancellation/focus loss by restoring the active piece and clearing transient preview state.
- No rotate, flip, gravity, drag-to-rotate, or multi-touch transform behavior.

## Rendering requirements

- Target cells and occupied cells must be visually distinguishable.
- Empty non-target board space should not be confused with playable target cells.
- Piece shape visuals must be generated from the immutable domain cell offsets.
- Keep visual cell size consistent between board and piece views.
- Use original project artwork and visual styling; placeholder geometry is acceptable during interaction validation.
- Keep rendering independent of domain cell collection iteration order; sort coordinates before producing deterministic visual children.

## Failure handling

- If generation returns failure, do not display a partial level. Show a retry state with a bounded retry action.
- If a generated candidate cannot be represented by the view layer, log the seed and generator version and fail visibly rather than silently changing the level.
- Invalid placement must not mutate occupancy, tray availability, or completion state.
- Restart/regenerate must cancel any active drag before replacing state.

## Runtime test plan

Add tests after the Unity baseline is available:

- Board coordinate mapping at cell centers, edges, and negative coordinates.
- Drag preserves pointer-to-piece grab offset.
- Valid drop commits exactly once.
- Invalid drop leaves domain and tray state unchanged.
- Pointer cancellation restores the piece.
- Mouse and touch use identical placement semantics.
- Restart restores the same seed and initial placements.
- Regenerate does not expose a level before solver validation succeeds.
- Completion is triggered only by exact target coverage.

## Implementation order

1. Confirm Unity project version, package manifest, Input System UI module, Canvas setup, and Android player settings.
2. Import the domain assembly and run EditMode tests; resolve compiler/import issues first.
3. Add runtime assembly and board coordinate adapter with focused tests.
4. Render target cells and piece views from domain data.
5. Add tray layout and shared pointer drag adapter.
6. Integrate domain placement validation and atomic commit.
7. Add restart/regenerate/completion flow.
8. Run EditMode and PlayMode tests, then Android build and physical-device smoke test.

## Explicit non-goals

No ads, IAP, analytics, accounts, cloud saves, progression, levels-as-campaign, hints, rotation, flipping, line clearing, gravity, or bespoke animation system in this milestone.
