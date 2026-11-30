# Phase D — Power-up and Shop rules

## Product scope

The puzzle is a jigsaw-style placement game: every supplied piece is required to complete the level. Power-ups must not destroy, remove, or invalidate required puzzle pieces.

The Bomb feature has been removed from the product scope. Do not implement Bomb gameplay, targeting, inventory, purchases, Shop presentation, or HUD controls. The legacy Shop mockup may still contain a Bomb card; the current product decision overrides that card and the runtime Shop intentionally omits it.

The supported Shop items are:

- Swap — “Shuffle the tray” — 120 coins.
- Hints ×5 — “Show a good move” — 150 coins.
- Remove Ads — separate future store integration; not a coin purchase.

The official gameplay mockup shows Hint only. The approved gameplay HUD remains unchanged unless a separate design decision approves another control.

## Implemented behavior

### Swap

- Shuffle only active pieces that have not been placed.
- Never move or modify pieces already placed on the board.
- Preserve each piece's fixed orientation; rotation and flipping are not supported.
- Consume one Swap only after the shuffle action succeeds.
- Purchases are confirmed and saved atomically; insufficient funds, invalid quantities, overflow, and save failures do not grant inventory or retain a coin deduction.

### Hint

- Use the existing solver witness to show a valid move.
- Consume a free hint first; otherwise charge 10 coins.
- Do not consume a hint when no valid hint action can be shown.
- Hints ×5 grants five hint charges for 150 coins after confirmation.

### Save compatibility

- Existing version-1 profile JSON remains readable.
- The obsolete `bombs` property in older profile files is ignored; it is not loaded into runtime inventory and is not written back.
- No save schema reset or player-profile wipe is required.

## Remaining Phase D work

- Decide whether and where Swap activation should be exposed without changing the approved Main HUD implicitly.
- Complete Unity Editor compile and PlayMode verification.
- Verify Shop purchase persistence and inventory behavior across relaunch.

## Acceptance checks

- Swap and Hint counts survive relaunch and never become negative.
- Purchases deduct the exact coin cost once and grant the exact quantity once.
- Insufficient funds, invalid requests, overflow, and failed profile saves leave balance and inventory unchanged.
- Swap changes only unplaced tray order; placed cells and piece orientation remain unchanged.
- A Swap is not consumed when the tray cannot be shuffled.
- Hint is not consumed when no valid hint action can be shown.
- Hint consumes free charges before coins.
- No Bomb item, price, inventory, purchase path, targeting behavior, or gameplay action exists in the runtime product.
- All supported power-up actions preserve fixed orientation and exact-completion rules.
- Unity Editor compile and PlayMode verification are completed before Phase D is marked fully verified.
