# Phase D — Power-up behavior and open decisions

This document records the behavior supported by the current runtime and the official screen mockups. It separates confirmed behavior from decisions that must not be guessed.

## Official mockup evidence

The official Shop mockup (`ai/design/level-mode-screens/Shop.dc.html`) lists:

- Swap — “Shuffle the tray” — 120 coins.
- Bomb — “Clear a 3×3 area” — 200 coins.
- Hints ×5 — “Show a good move” — 150 coins.

The official gameplay mockup (`ai/design/level-mode-screens/Main.dc.html`) shows a Hint control. It does not show a Swap or Bomb activation control. The approved gameplay HUD must not be changed without a design decision.

## Implemented behavior

### Swap

- Reorders only pieces that have not been placed.
- Leaves committed board placements untouched.
- Does not rotate or flip pieces.
- Refuses activation when paused, completed, missing required runtime references, or when no meaningful shuffle is possible.
- Consumes one saved Swap only after the tray shuffle succeeds.
- The flow and HUD controller expose an activation API, but no gameplay button is wired because the approved HUD has no Swap control.

### Hint

- Uses the existing solver witness to show the next valid placement for an unplaced piece.
- Refuses activation when paused, completed, or no valid witness placement is available.
- Consumes a free hint first; otherwise charges the configured 10-coin hint cost.
- The Shop Hints ×5 purchase grants five saved hint charges for 150 coins.
- The charge is consumed only after the hint action succeeds.

### Shop transactions

- Swap and Hint purchases use the official prices and are saved as one profile mutation with the coin deduction.
- Hint use, Swap/Hint inventory consumption, and coin spending restore the previous in-memory values if the profile save fails; failed saves do not emit the profile Changed event.
- Shop failure feedback is generic enough to cover insufficient funds, inventory limits, and persistence failures without falsely claiming every failure is an insufficient-balance condition.
- Purchase requests require a valid item, non-negative cost, positive quantity, sufficient balance, and enough integer capacity for the full inventory grant.
- Insufficient funds and invalid requests do not mutate the balance or inventory.
- Purchase confirmation and inventory counts are wired to the Shop screen.
- Bomb purchase is intentionally unavailable until its gameplay behavior is implemented. The official card copy and 200-coin price remain visible, but the card cannot be purchased. The legacy Bomb save field remains for compatibility and future use.

## Decisions still required

### Swap activation affordance

The gameplay mockup only contains Hint. Choose an approved way to activate an owned Swap without silently changing the HUD. The controller-level action is ready; no unapproved button, gesture, or alternate interaction has been invented.

### Bomb targeting and piece semantics

The Shop copy confirms a 3×3 clear effect, but does not define the mechanics needed to preserve puzzle validity:

1. How does the player choose the 3×3 area's anchor or center?
2. Does the effect remove committed pieces that intersect the area, clear only cells inside it, or do something else?
3. If a placed piece intersects the area only partially, is the entire piece returned to the tray or can it be split?
4. Are unplaced tray pieces affected?
5. How should the effect behave when the chosen area crosses the board edge or includes cells outside the target silhouette?

Until these are decided, Bomb remains visible but unavailable for purchase and cannot be consumed through a gameplay action.

## Phase D acceptance checks

- [ ] Swap and Hint counts survive relaunch and never become negative.
- [ ] Purchases deduct the exact official coin cost once and grant the exact quantity once.
- [ ] Insufficient funds and invalid inventory grants leave both balance and inventory unchanged.
- [ ] Swap changes only the order of unplaced tray pieces; placed cells and piece orientation remain unchanged.
- [ ] A Swap is not consumed when the tray cannot be shuffled.
- [ ] Hint is not consumed when no valid hint action can be shown.
- [ ] Hint consumes free charges before coins.
- [ ] Bomb cannot be purchased or consumed until its complete behavior and targeting interaction are implemented.
- [ ] All power-up actions preserve fixed orientation and the normal mode's exact-completion rules.
- [ ] Unity Editor compile and PlayMode verification are completed before Phase D is marked fully verified.
