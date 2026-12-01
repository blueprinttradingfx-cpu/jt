# Phase 1 — Runtime integration contract

## Purpose

Define the Unity-facing implementation boundary for the first playable. Source files can be authored against stable UnityEngine/uGUI APIs before the project opens, but they are not considered verified until the actual Unity project baseline is generated, imported, and compiled. Do not hand-author scene or prefab YAML.

The complete updated 390 × 844 screen package in `ai/design/level-mode-screens/` is the authoritative UI/UX specification and visual acceptance reference. `Main.dc.html` is the gameplay baseline; `Progress.dc.html` and `Hard.dc.html` define its state variants. The earlier Level 11 reference document is retained as historical context and points back to the current package.

## Runtime assembly boundary

Keep `JT.Domain` free of UnityEngine references. The separate `JT.Runtime` assembly under `Assets/JT/Scripts/Runtime` references `JT.Domain` and the uGUI runtime assembly `UnityEngine.UI` (package `com.unity.ugui`). Add an Input System assembly reference only after the actual package manifest is generated and the installed package version is confirmed.

Initial source components:
- `Board/BoardView`: renders target cells from `PuzzleLevel` and refreshes occupied-cell tint from session snapshots.
- `Board/BoardViewportFitter`: scales the generated board to fit its responsive viewport without changing domain coordinates.
- `Board/BoardCoordinateAdapter`: converts screen points to board-local positions and delegates snapping to `BoardGridLayout`.
- `Pieces/PieceView`: renders immutable piece offsets and optional character-face sprite overlays.
- `Pieces/PieceTrayLayout`: arranges tray views horizontally within available width.
- `Pieces/PieceDragController`: shared uGUI EventSystem mouse/touch drag adapter.
- `Flow/PuzzleLevelPresenter`: constructs board and piece views for a generated `PuzzleSession`, then reports completion.
- `Flow/PuzzleGameFlow`: owns bounded generation, active session, restart, retry, next-level seed progression, and witness-based hints.
- `Flow/MockupHudController`: binds the official mockup's HUD buttons, labels, progress strip, and reserved banner region.
- `Presentation/SafeAreaFitter` and `Presentation/RoundedCellSpriteFactory`: safe-area adaptation and procedural rounded-cell fallback visuals.

These components are presentation/adaptation only. They do not duplicate placement rules. Every committed placement must pass through the domain `PuzzleSession`, which delegates validation to `PlacementValidator` and owns occupancy/completion state.

## Scene composition

Use a single first-playable scene with a small, explicit hierarchy:

- `GameRoot`: owns the level session and coordinates generation/restart.
- `Canvas`: portrait UI root using the project’s configured Canvas Scaler.
  - `Header`: avatar, pause, level label, and currency counter.
  - `ProgressStrip`: current/upcoming level nodes and reward chest.
  - `BoardViewport`: centered board frame and cell presentation.
  - `PieceTray`: available character pieces.
  - `HintControl`: hint action and count badge.
  - `NoAdsControl`: right-side purchase affordance.
  - `BannerReservation`: bottom reserved ad area.
  - `FeedbackLayer`: invalid-placement and completion feedback.
- `EventSystem`: configured for the project's selected Input System UI module.

Preserve the official mockup's screen hierarchy and proportions. Create scene objects and serialized references through the Unity Editor.

## Coordinate contract

- Domain coordinates are integer `CellCoord(X, Y)`; X increases rightward and Y increases upward.
- Screen coordinates are converted to board-local coordinates by `BoardCoordinateAdapter`.
- `JT.Domain.BoardGridLayout` owns platform-neutral local-coordinate-to-cell mapping. Its origin is the center of cell `(0, 0)`, positive axes follow domain coordinates, and half-cell ties round toward positive infinity (`floor(value + 0.5)`).
- The Unity adapter only converts screen/world positions into board-local space before calling `BoardGridLayout`.
- A piece view has one logical anchor corresponding to the normalized shape origin. Piece visuals are centered in their RectTransform; drag code must account for the origin-to-visual-center offset.
- For a drag, preserve the pointer-to-anchor offset so the piece does not jump when grabbed away from its origin.
- Drag previews may be shown before commit, but preview state must never mutate domain occupancy.
- On release, convert the candidate anchor to an integer translation and validate the complete shape atomically.

## Placement state flow

1. Pointer down on an available piece: begin drag and record its tray origin and grab offset.
2. Pointer move: update only the visual preview; compute the candidate integer translation.
3. Candidate update: call `PuzzleSession.PreviewPlacement(pieceId, translation)`; render valid/invalid preview state.
4. Pointer up:
   - If valid, commit once through `PuzzleSession.TryPlace`, mark the piece unavailable, and refresh occupied cells.
   - If invalid, return the piece to its exact tray origin and leave domain state unchanged.
5. After a valid commit, read `PuzzleSession.IsComplete`; the session uses exact set equality.
6. On completion, disable further placement and show completion feedback.
7. Restart resets the same level session.
8. Regenerate requests a new seed, then runs the bounded generator and independent solver validation before displaying the new level.

## Input requirements

- Use the installed Input System package and UI module actually recorded in `Packages/manifest.json`; do not assume package API versions.
- Mouse and touch must feed the same pointer interaction abstraction.
- Ensure UI controls and draggable pieces do not both consume the same pointer gesture.
- Support pointer cancellation/focus loss by restoring the active piece and clearing transient preview state.
- No rotate, flip, gravity, drag-to-rotate, or multi-touch transform behavior.

## Rendering requirements

- Target cells and occupied cells must be visually distinguishable.
- Empty non-target board space must not be confused with playable target cells.
- Piece shape visuals are generated from immutable domain cell offsets.
- Keep visual cell size consistent between board and piece views.
- Final cells must use original rounded dimensional artwork matching the official mockup. Temporary fallback geometry is allowed only during interaction prototyping.
- Character faces, highlights, and shadows must remain decorative and separate from gameplay geometry.
- Sort coordinates before producing deterministic visual children.

## Failure handling

- If generation returns failure, do not display a partial level. Show a bounded retry state.
- If a generated candidate cannot be represented by the view layer, log seed and generator version and fail visibly rather than silently changing the level.
- Invalid placement must not mutate occupancy, tray availability, or completion state.
- Restart/regenerate must cancel any active drag before replacing state.

## Runtime test plan

- Board coordinate mapping at cell centers, edges, and negative coordinates.
- Drag preserves pointer-to-piece grab offset.
- Valid drop commits exactly once.
- Invalid drop leaves domain and tray state unchanged.
- Pointer cancellation restores the piece.
- Mouse and touch use identical placement semantics.
- Restart restores the same seed and initial state.
- Regenerate does not expose a level before solver validation succeeds.
- Completion is triggered only by exact target coverage.
- Screenshot comparisons against the official mockup at supported portrait aspect ratios.

## Implementation order

1. Generate/open the project with Unity `6000.5.f1`, confirm package manifest, Input System UI module, Canvas setup, and Android player settings.
2. Import the domain and runtime assemblies; run EditMode tests and resolve compiler/import issues.
3. Add tray layout and shared pointer drag adapter.
4. Integrate placement previews and atomic commits through `PuzzleSession`.
5. Add level lifecycle, restart/regenerate, and completion flow.
6. Build the official mockup's HUD and screen regions in the Unity Editor.
7. Apply final original cell sprites, character faces, shadows, and effects.
8. Run EditMode and PlayMode tests, then Android build and physical-device screenshot/interaction checks.

## Explicit non-goals for the first playable

No ads SDK, IAP implementation, analytics, accounts, cloud saves, or full campaign progression in the first playable. The official mockup's ad slot and no-ads control are layout reservations only at this stage. No rotation, flipping, line clearing, or gravity.
