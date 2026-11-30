# Phase G — Hard mode rule extraction

Status: visual/rule evidence extracted from the official mockups; gameplay implementation is not authorized until the open rule questions below are resolved.

## Confirmed by the official design

Sources:
- `ai/design/level-mode-screens/Hard.dc.html`
- `ai/design/level-mode-screens/HardDialog.dc.html`
- `ai/design/level-mode-screens/README.md`

1. Hard mode is a distinct gameplay mode, not a visual skin for the normal untimed level.
2. The Hard gameplay mockup marks the active level with a red `HARD` badge.
3. The board includes numbered target cells. The Hard dialog explicitly says: "Numbered tiles need more than one hit."
4. The design README identifies the Hard mockup as containing "numbered tiles, coin cells."
5. The Hard dialog is an explanatory pre-game modal with a `Let's go!` action.
6. The existing normal mode remains exact target coverage with no overlaps. Hard mode must not change normal-mode behavior.
7. The existing architecture explicitly forbids inventing a timer, move limit, or Game Over condition for the current untimed packing mode.

## Not defined by the current design evidence

These mechanics must be decided before implementation:

- What constitutes one "hit" on a numbered target cell (one piece-cell placement, one piece placement, or another action).
- Whether a piece can overlap a partially damaged target cell, and how exact coverage is evaluated while a cell has remaining hit points.
- Whether a numbered cell displays remaining hits or its initial hit count.
- What the coin cells are, how they are collected, and whether they are optional or required for completion.
- Whether coin cells are target cells, overlays on target cells, or separate board objects.
- Whether Hard mode has a move/time failure condition. No such condition is established by the mockup copy.
- Whether a failed/abandoned Hard run persists damage, collected coins, or placements.

## Implementation constraints

- Keep Hard mode isolated from the normal target-coverage session rules.
- Do not permit overlapping committed pieces merely to satisfy a multi-hit interpretation unless the user explicitly approves that rule.
- Do not award coins for touching a coin cell until collection and reward semantics are specified.
- Do not open Game Over without a real, approved failure condition.
- Preserve the approved Hard HUD and dialog visual hierarchy.

## Next implementation gate

Define the hit model, coin-cell semantics, completion predicate, and failure/retry behavior. Then implement domain rules and solver validation before wiring the Hard HUD.
