# Phase D — Power-up and Shop rules

## Product scope

The puzzle is a jigsaw-style placement game: every supplied piece is required to complete the level. Power-ups must not destroy, remove, reorder, or invalidate required puzzle pieces.

Bomb and Swap have been removed from the product scope and runtime implementation. Do not implement their gameplay, inventory, purchases, Shop presentation, controller actions, or HUD controls. The legacy official Shop mockup remains unchanged; these removed cards are intentionally excluded from runtime.

The supported Shop items are:

- Hints ×5 — “Show a good move” — 150 coins.
- Remove Ads — separate future store integration; not a coin purchase.

The official gameplay mockup shows Hint only. The approved gameplay HUD remains unchanged.

## Implemented behavior

### Hint

- Validate the next unplaced witness placement without presenting it first.
- Consume and persist a free hint first; otherwise deduct and persist 50 coins.
- Present the validated move only after the inventory/coin transaction succeeds.
- Do not consume a hint when no valid hint action can be shown.
- Hints ×5 grants five hint charges for 150 coins after confirmation.
- Purchases are confirmed and saved atomically; insufficient funds, invalid quantities, overflow, and save failures do not grant inventory or retain a coin deduction.

### Save compatibility

- Existing version-1 profile JSON remains readable.
- Obsolete `bombs` and `swaps` properties in older profile files are ignored because they are no longer represented in the runtime save model.
- No save schema reset or player-profile wipe is required.

## Remaining Phase D work

- Run the expanded EditMode regression suite covering Hint purchases, persistence, insufficient funds, inventory overflow, purchase/consumption save-failure rollback, free-hint priority, legacy version-1 compatibility, and HUD activation failure paths.
- Complete Unity Editor compilation and PlayMode verification.
- Verify Hint Shop purchase persistence, HUD Hint activation, and inventory behavior across relaunch.

## Acceptance checks

- Hint inventory survives relaunch and never becomes negative.
- EditMode regression tests cover the Hint purchase/consumption transaction, legacy save compatibility, and HUD activation failure paths; they must pass in Unity before Phase D is marked verified.
- Purchases deduct the exact coin cost once and grant the exact quantity once.
- Insufficient funds, invalid requests, overflow, and failed profile saves leave balance and inventory unchanged.
- Hint is not consumed when no valid hint action can be shown.
- Hint consumes free charges before coins.
- No Bomb or Swap item, price, inventory, purchase path, targeting behavior, shuffle behavior, or gameplay action exists in the runtime product.
- All supported power-up actions preserve exact-completion rules.
- Unity Editor compile and PlayMode verification are completed before Phase D is marked fully verified.
