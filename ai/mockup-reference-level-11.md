# Official Gameplay Mockup — Level 11

## Authority and current source

The current gameplay visual authority is `ai/design/level-mode-screens/Main.dc.html`, with `Progress.dc.html` and `Hard.dc.html` defining the normal progression and Hard variants. These updated 390 × 844 designs supersede the earlier 780 × 1688 navy-theme screenshot description in this document.

Use the complete `ai/design/level-mode-screens/` package for the matching Home, gameplay, modal, Daily, Ranks, Shop, and Settings compositions. The HTML files are the visual source of truth. Do not copy the HTML viewer runtime into Unity.

The mockups define presentation, not permission to change confirmed game rules: fixed piece orientation, procedural levels, original project-owned art/code, and exact target coverage remain authoritative.

## Gameplay composition

1. **Background and HUD**
   - Use the light aqua Jigsaw gradient family: `#F2FCFA`, `#C6EFEE`, and `#93D8DD`.
   - Use ink text (`#12404F`), teal raised HUD controls, orange/gold accents, white raised surfaces, and Fredoka typography.
   - Preserve the approved level/currency header, progress strip, pause control, and right-side Remove Ads affordance from the HTML design.
   - Keep all controls inside device safe areas.

2. **Progress strip**
   - Current level is the prominent warm orange/yellow node.
   - Upcoming levels use pale aqua/white raised circles with teal outlines and ink labels.
   - Preserve the clear horizontal track and spacing.

3. **Puzzle board**
   - Center the generated target in the upper-middle gameplay area.
   - Render the target as a connected, fused silhouette of rounded square cells with no visible cell grid.
   - Keep target contrast restrained against the aqua background; the board remains the primary focal point.
   - The Level 11 example shape is reference content only. Never hardcode it as the board geometry.

4. **Piece tray**
   - Render the generated polyominoes in the approved orange, blue, green, and pink palette.
   - Use rounded dimensional cells with lighter highlights and expressive character faces on selected anchor cells.
   - Face artwork is decorative and must not affect shape geometry.
   - Preserve each piece's fixed orientation. No rotation or flipping.
   - Adapt spacing and scale to screen width and piece count without losing touch separation.

5. **Hint action**
   - Keep the large circular hint control centered below the piece tray.
   - Use the yellow lightbulb treatment and red remaining-count badge.
   - A hint reveals a validated witness placement; it never auto-places a piece.

6. **Bottom banner reservation**
   - Preserve the reserved banner area shown in the mockup without allowing it to overlap the board, tray, Hint control, or safe-area controls.
   - The current reservation is layout-only. Do not show a fake ad or enable the slot before a compliant provider and placement configuration exist.

## Visual specification

- Portrait-first 390 × 844 reference composition.
- Light aqua gradients rather than the superseded navy/indigo palette.
- Ink typography, teal raised HUD surfaces, white cards, orange/gold emphasis.
- Fused low-contrast target silhouette without grid lines.
- Saturated orange, blue, green, and pink character-piece cells.
- Rounded controls with restrained depth, highlights, and shadows.
- Friendly character expressions as a distinctive piece-art motif.
- Strong contrast between the board, pieces, and interactive controls.

Do not substitute generic flat rectangles or revert to the old navy palette. Responsive adaptation must preserve the approved hierarchy rather than stretch the screenshot as one bitmap.

## Interaction and responsive requirements

- Board cells remain legible across common Android portrait aspect ratios.
- Apply safe-area handling for status/navigation bars and cutouts.
- Scale cell size, margins, and tray spacing responsively; do not stretch the screenshot as one bitmap.
- Preserve the relative hierarchy: header, progress, board, tray, Hint, banner reservation.
- Dragging must not be blocked by the header, progress strip, Remove Ads action, Hint button, or banner reservation.
- Support one-finger drag, visible selection/drag feedback, valid/invalid previews, and return-to-tray behavior after rejected drops.
- Keep gameplay geometry independent of character faces, highlights, shadows, and other decorative layers.
- Keep monetization controls outside the core board interaction area.

## Reference repositories and their roles

Continue consulting the previously reviewed repositories for their specific engineering strengths:

- `amywhying/tiling-polyominoes-game`: polyomino packing mechanics and target-silhouette gameplay reference.
- `kavita-gamedev/Tangram-Unity-Game`: Unity drag, snap, highlighting, and return interaction reference.
- `iriswuyuhan/tangram`: supplementary Unity 2D interaction reference.
- `kocyunus/puzzleforge`: procedural generation and solvability-validation reference.
- `blueprinttradingfx-cpu/unity-ai-kit`: workflow, project rules, and documentation foundation only.
- `blueprinttradingfx-cpu/jt`: canonical game project and implementation.

These repositories are technical references, not replacement project bases or permission to copy unlicensed code/assets. Keep this game's implementation, branding, artwork, UI, audio, and content original.

## Confirmed product decisions

- Piece rotation: none.
- Level strategy: procedural generation from the beginning.
- Visual direction: original, following the updated light aqua screen package.
- Core mechanic: fixed-orientation square-grid polyominoes placed by translation to exactly cover a target silhouette.
- Swap and Bomb are removed; Hint is the only gameplay assistance item.
- Leaderboard mockup names/scores are illustrative and must never be shown as live player data.
