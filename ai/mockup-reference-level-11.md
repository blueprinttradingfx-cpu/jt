# Gameplay Mockup Reference — Level 11

## Source and intent

This document records the user's supplied 780 × 1688 portrait gameplay mockup as a visual and layout reference for the JigaBlox-inspired project. Treat it as a product-design reference during implementation, not as a requirement to copy every pixel. The game's visual direction remains original.

The mockup is a portrait, single-screen puzzle level with a dark navy/indigo background, bright rounded UI, a centered silhouette target, character-like colored polyomino pieces, and a bottom utility/ad area.

## Visible screen regions

1. **Top status/header**
   - Player/avatar button at upper left.
   - Pause control beside it.
   - Centered level label (example: LEVEL 11).
   - Coin/currency counter at upper right.

2. **Progress strip**
   - Horizontal level progression with current level highlighted.
   - Upcoming levels shown as circular nodes.
   - A reward/chest marker at the end.

3. **Optional side action**
   - Floating no-ads/purchase affordance on the right edge.
   - Must respect safe areas and not obstruct the board or drag path.

4. **Puzzle board**
   - Large centered target silhouette with rounded square cells.
   - Darker inset/shadow treatment differentiates target cells from the background.
   - Board is the primary focal point and has generous surrounding space.
   - Current mockup silhouette is a vertically symmetric, connected 13-cell cross/diamond-like shape; treat its exact cell layout as one example level, not a fixed board shape.

5. **Piece tray**
   - Four colored polyomino pieces arranged horizontally in the lower-middle region.
   - Pieces use rounded, dimensional square cells and expressive character faces on selected anchor cells.
   - Each piece remains a fixed-orientation shape; no rotation or flipping.
   - Tray layout must adapt to screen width and piece count, with sufficient separation for touch selection.

6. **Hint action**
   - Large circular hint button centered below the tray.
   - Small red badge indicates remaining hint count.

7. **Ad reservation**
   - Bottom banner slot shown as a dashed rounded rectangle.
   - Reserve layout space without allowing the ad region to overlap gameplay.
   - No-ads entitlement should collapse or replace the ad slot cleanly.

## Visual language to preserve as a direction

- Portrait-first composition and clear vertical hierarchy.
- Deep navy/indigo background with subtle blue tonal variation.
- High-contrast warm yellow for active/progression/currency accents.
- Saturated orange, blue, green, and pink piece colors.
- Softly rounded square cells, circular controls, subtle highlights and drop shadows.
- Friendly character expressions as a distinctive art motif.
- Large, readable level and control labels.

## Interaction and layout requirements to derive from the mockup

- Board cells must remain visually legible at common Android portrait sizes.
- Dragging a piece must not be blocked by the header, progress strip, side action, hint button, or ad reservation.
- The tray must support one-finger drag, clear selection/drag feedback, valid/invalid placement previews, and return-to-tray behavior on rejected drops.
- Provide safe-area handling for status/navigation bars and device cutouts.
- Scale spacing and cell size responsively; do not scale the entire screenshot as one fixed bitmap.
- Keep gameplay state and geometry independent of decorative character-face rendering.
- Keep monetization controls outside the core board interaction area.

## Relationship to reference repositories

Continue consulting the previously reviewed references for their specific engineering strengths:
- `amywhying/tiling-polyominoes-game`: polyomino packing mechanics and target-silhouette gameplay reference.
- `kavita-gamedev/Tangram-Unity-Game`: Unity drag, snap, highlighting, and return interaction reference.
- `iriswuyuhan/tangram`: supplementary Unity 2D interaction reference.
- `kocyunus/puzzleforge`: procedural generation and solvability-validation reference.
- `blueprinttradingfx-cpu/unity-ai-kit`: workflow, project rules, and documentation foundation only.
- `blueprinttradingfx-cpu/jt`: canonical game project repository.

These are references, not permission to copy unlicensed code or assets. Keep the game's implementation, branding, artwork, UI, audio, and content original.

## Confirmed design decisions

- Piece rotation: none.
- Level strategy: procedural generation.
- Visual direction: original.
- Core mechanic: fixed-orientation square-grid polyominoes placed by translation to exactly cover a target silhouette.
