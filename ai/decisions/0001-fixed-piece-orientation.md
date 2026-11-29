# ADR 0001 — Fixed piece orientation

- Status: Accepted
- Date: 2026-11-29

## Context
The game is a silhouette-filling polyomino placement puzzle. Allowing rotation or reflection changes the puzzle's search space and player interaction.

## Decision
Pieces have one fixed orientation. The game does not support rotation or flipping.

This constraint applies to piece data, generator, solver, placement validation, controls, and UI. No rotate/flip affordance should be exposed.

## Consequences
- Solver and generator operate only on translations.
- Piece definitions use a canonical fixed cell layout.
- Difficulty is controlled through silhouettes, piece sets, and constraints rather than orientation changes.
- Tests must assert that no orientation transform is applied.