# Official Gameplay Mockup — Level 11

## Authority and acceptance status

The user's supplied 780 × 1688 portrait Level 11 mockup is the **official product UI/UX specification** for this project. It is not optional inspiration. Implementations and screenshot reviews must use it as the authoritative reference unless the user supplies a revised official mockup.

Preserve its composition, hierarchy, palette, proportions, component placement, rounded dimensional treatment, character-piece presentation, and reserved monetization areas. Responsive adaptation is required, but must preserve the approved visual structure rather than redesign it.

The mockup defines the presentation. It does not override the game's confirmed technical decisions: fixed piece orientation, procedural levels, and original project-owned art/code.

## Screen composition

1. **Top status/header**
   - Player/avatar button at upper left.
   - Pause control beside it.
   - Centered level label (example: LEVEL 11).
   - Coin/currency counter at upper right.
   - Keep all controls inside device safe areas.

2. **Progress strip**
   - Horizontal progression below the header.
   - Current level is a prominent warm-yellow circular node.
   - Upcoming levels use smaller outlined circular nodes.
   - Reward chest marker at the right end.
   - Preserve the clear horizontal track and spacing.

3. **Right-side no-ads action**
   - Floating circular/rounded purchase affordance attached to the right side.
   - Keep it clear of the puzzle board and active drag path.
   - Respect safe areas and avoid clipping on narrow devices.

4. **Puzzle board**
   - Centered in the upper-middle gameplay area.
   - Target is displayed as a connected silhouette of rounded square cells.
   - Empty target cells use a dark inset/shadow treatment against the navy background.
   - The supplied Level 11 example has 13 cells arranged in five rows: 1, 3, 5, 3, 1.
   - The exact silhouette is level content, not a fixed board shape.
   - Keep the board as the primary focal point with generous surrounding negative space.

5. **Piece tray**
   - Four colored polyominoes arranged across the lower-middle area in the supplied example.
   - Orange, blue, green, and pink pieces have rounded dimensional square cells.
   - Character faces appear on selected anchor cells; face artwork is decorative and must not affect shape geometry.
   - Preserve each piece's fixed orientation. No rotation or flipping.
   - Adapt spacing and scale to screen width and piece count without losing touch separation.

6. **Hint action**
   - Large circular hint button centered below the piece tray.
   - Yellow lightbulb treatment.
   - Red remaining-count badge overlaps its upper-right edge.

7. **Bottom banner reservation**
   - Dashed rounded rectangle near the bottom edge labelled as the ad banner slot.
   - Reserve its space so it never overlaps the board, tray, or hint control.
   - When the no-ads entitlement applies, collapse or replace the slot cleanly without disturbing the rest of the layout.

## Visual specification

- Portrait-first composition.
- Deep navy/indigo background with subtle tonal variation.
- Bright warm yellow for current progress, currency, and key accents.
- Saturated orange, blue, green, and pink piece colors.
- Rounded square cells with dimensional highlights and dark lower shadows.
- Circular controls with layered depth and soft shadows.
- Friendly character expressions as a distinctive piece-art motif.
- Large, legible level and control labels.
- Strong contrast between the background, target silhouette, pieces, and controls.

Do not substitute generic flat rectangles or a materially different palette in the finished presentation. Temporary geometry is acceptable only during early interaction prototyping.

## Interaction and responsive requirements

- Board cells remain legible across common Android portrait aspect ratios.
- Apply safe-area handling for status/navigation bars and cutouts.
- Scale cell size, margins, and tray spacing responsively; do not stretch the screenshot as one bitmap.
- Preserve the relative screen hierarchy: header, progress, board, tray, hint, banner reservation.
- Dragging must not be blocked by the header, progress strip, no-ads action, hint button, or banner reservation.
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
- Visual direction: original, following this official mockup.
- Core mechanic: fixed-orientation square-grid polyominoes placed by translation to exactly cover a target silhouette.
