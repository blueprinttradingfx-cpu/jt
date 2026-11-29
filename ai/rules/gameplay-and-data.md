# Gameplay and data

## Domain boundaries
- Keep grid, piece, target, placement, generation, and solving rules independent of Unity APIs where practical.
- Separate generator, level representation, solver, placement validator, and runtime presentation.
- Use explicit immutable or defensively copied cell data at domain boundaries. Do not expose mutable internal collections.
- Use integer grid coordinates and a single documented coordinate convention.

## Fixed-orientation rule
- Pieces may translate only. No rotation, reflection, or flipping in any gameplay, generation, solver, or UI path.
- A piece definition has one canonical cell layout. Do not normalize it into alternate orientations.
- Placement validity checks board bounds, target membership, and overlap.

## Exact completion
Let T be the set of target cells and O the union of all occupied piece cells. Completion is true only when O = T. Matching counts alone is insufficient.

## Procedural generation
- Generate a valid witness arrangement first, then derive target cells and piece definitions from it.
- Preserve seed and generator version for reproducibility.
- Independently solve the final level representation; do not treat the witness alone as proof that serialization and runtime interpretation are correct.
- Require at least one solution. Uniqueness is not a first-playable requirement.
- Bound attempts and search nodes/time. Return an explicit structured failure instead of looping indefinitely.
- Keep difficulty parameters explicit and testable. Do not hide arbitrary tuning constants in algorithms.

## Data integrity
- Validate unique IDs, valid cell coordinates, non-empty pieces/targets, and piece-cell uniqueness.
- Reject malformed levels explicitly. Never silently repair puzzle data in a way that changes its meaning.
