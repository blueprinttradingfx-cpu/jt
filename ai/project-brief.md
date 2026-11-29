# Project brief — JT

## Product
An original Android puzzle game based on drag-and-drop square-grid polyomino packing. The player places a finite set of fixed-orientation pieces to exactly fill a target silhouette.

## Product decisions
- Piece orientation: fixed. No rotation and no flipping.
- Level strategy: procedural from the beginning.
- Visual direction: original. Do not reproduce JigaBlox branding, artwork, layouts, sound, or level content.
- Core interaction: drag, translate, snap to grid, accept or reject placement.
- Completion: the union of placed piece cells must equal the target cell set exactly.

## First playable scope
1. Generate a valid target and a set of pieces procedurally.
2. Display the target silhouette and a tray containing 3–5 pieces.
3. Drag pieces onto the board using translation only.
4. Snap valid placements; reject overlaps, out-of-bounds placements, and cells outside the target.
5. Detect exact completion.
6. Restart or generate another deterministic level from a seed.

Out of scope for first playable: monetization, accounts, live services, elaborate progression, cosmetics, and social features.

## Technical direction
- Unity 6.x, Android target; exact Editor patch and project configuration must be recorded before implementation.
- Keep the puzzle domain independent of Unity APIs where practical.
- Separate generator, level representation, solver, placement validator, and runtime presentation.
- Constructive generation must retain a solution witness. An independent solver must validate the final level representation.
- Require at least one solution. Do not require uniqueness initially.
- Make generation deterministic by seed and generator version, with bounded attempts and an explicit failure result.

## References
- Unity AI Kit: workflow and documentation foundation only; adapt, do not import unrelated game code.
- Polyomino packing reference: https://github.com/amywhying/tiling-polyominoes-game
- Unity drag/snap interaction reference: https://github.com/kavita-gamedev/Tangram-Unity-Game
- Generator/solvability engineering reference: https://github.com/kocyunus/puzzleforge

References are for study. Do not copy code or assets until their licenses and compatibility have been checked.