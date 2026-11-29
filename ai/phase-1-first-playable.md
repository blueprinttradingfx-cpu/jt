# Phase 1 — First playable

## Objective
Deliver one complete, deterministic, procedurally generated square-grid packing puzzle that can be played from start to exact completion on Android and in the Unity Editor.

## Scope
- One board and one piece tray.
- 3–5 fixed-orientation polyomino pieces per level.
- Pointer and touch drag, translation-only movement, grid snapping, and clear valid/invalid feedback.
- Procedural level generation with a retained construction witness.
- Independent solver validation of every generated level before presentation.
- Restart and regenerate using an explicit seed.
- Basic completion state and a replayable level result.

Out of scope: monetization, ads, accounts, cloud saves, progression economy, cosmetics, analytics, leaderboards, hints, rotation, flipping, gravity, falling pieces, and line clearing.

## Domain model
Keep these types in a plain C# domain assembly where practical:
- `CellCoord`: integer X/Y coordinate with value equality and stable hashing.
- `PolyominoShape`: immutable, normalized, duplicate-free cell offsets. Normalization translates minimum X and Y to zero; it does not rotate or reflect.
- `PieceDefinition`: stable piece ID plus a shape.
- `PuzzleLevel`: seed, generator version, target cell set, and piece definitions.
- `PiecePlacement`: piece ID and integer translation offset.
- `GenerationResult`: explicit success/failure, level data, witness placements, and diagnostic reason.
- `SolverResult`: solvable status, explored-node count, and budget-exhaustion status.

Avoid Unity types in the domain model. Runtime MonoBehaviours should adapt input, rendering, and lifecycle to the domain.

## Rules and invariants
1. Every shape contains at least one cell and no duplicate offsets.
2. Piece orientation is immutable. All placement operations apply translation only.
3. A placement is valid only when every translated piece cell belongs to the target and is not already occupied.
4. A completed board is exact set equality: occupied cells equal target cells.
5. Piece IDs are unique within a level. Shape equality and piece identity are separate concepts.
6. Generator output includes a witness placement for every piece.
7. The independent solver validates the final level data; the witness alone is not accepted as proof.
8. Search and generation have explicit budgets. Budget exhaustion is a failure result, never an infinite retry.
9. Seed plus generator version must reproduce the same level data.
10. No random state may be read from Unity global random APIs inside the domain layer.

## Generation pipeline
1. Initialize a project-owned deterministic PRNG from the supplied seed and generator version.
2. Select a bounded board region and 3–5 piece shapes within configured cell-count limits.
3. Construct non-overlapping witness placements using translation only.
4. Form the target as the union of witness-occupied cells; reject candidates that violate target constraints, including connectivity if enabled for the selected difficulty profile.
5. Normalize piece shapes without changing orientation and store witness translations relative to normalized shapes.
6. Build the candidate `PuzzleLevel` representation.
7. Run the independent solver against that representation with a strict node budget.
8. Return the level only if the solver confirms at least one solution. Otherwise retry within a fixed generation-attempt budget and then return an explicit failure.

The solver must not consume or trust witness placements. It should search the target and piece definitions independently, using only legal translations. Use deterministic piece/cell ordering and symmetry breaking for identical shapes where appropriate.

## Placement and completion
- Convert pointer/touch position to a proposed integer board translation.
- Validate the entire translated shape before committing it.
- Invalid placement leaves the piece in its tray/original position and communicates why through visual feedback.
- A committed placement occupies all its cells atomically.
- Completion is checked after every successful placement using exact set equality, not cell counts alone.
- Restart clears all placements while preserving the same level seed.
- Regenerate uses a new caller-supplied seed; seed generation belongs outside the domain layer.

## Test requirements

### EditMode/domain tests
- Coordinate equality and hashing.
- Shape normalization, duplicate rejection, and immutability.
- Translation preserves shape orientation.
- Valid placement inside target.
- Reject overlap, out-of-target cells, and out-of-bounds board positions.
- Exact completion succeeds only when occupied and target sets are equal.
- Deterministic generation for the same seed and generator version.
- Different seeds are allowed, but not required, to produce different levels.
- Every successful generation result has a witness covering the target exactly.
- Solver finds a solution for generated candidates without reading the witness.
- Solver reports budget exhaustion distinctly from unsolvable.
- Bounded generation returns explicit failure when its attempt budget is exhausted.

### PlayMode tests
Add only where Unity runtime integration needs coverage:
- Dragging snaps to the intended integer translation.
- Invalid placement restores the piece.
- Touch and mouse/pointer paths use the same placement rules.
- Successful placement updates board occupancy once.
- Exact completion transitions to the completion state.
- Restart restores the initial playable state.

## First playable acceptance criteria
- [ ] A fresh launch can generate and display a valid level.
- [ ] Each generated level has 3–5 pieces and a non-empty target.
- [ ] All pieces are fixed-orientation; no rotate or flip control exists.
- [ ] Pieces can be dragged by mouse in Editor and touch on Android.
- [ ] Legal placements snap to integer grid coordinates.
- [ ] Overlap and placements outside the target are rejected without corrupting state.
- [ ] All target cells must be covered exactly once to complete the level.
- [ ] A level is not shown to the player unless independent solver validation succeeds.
- [ ] Restart reproduces the same level from the same seed.
- [ ] Regenerate accepts a new seed and remains bounded.
- [ ] EditMode tests pass; PlayMode tests cover only implemented runtime integration.
- [ ] Android build and physical-device smoke test are recorded separately from Editor verification.

## Exit criteria
The first playable acceptance criteria are met, test evidence is recorded, and no deferred feature has been pulled into scope without an explicit decision.
