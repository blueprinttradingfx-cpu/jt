# Phase G — Hard Mode rules and implementation

Status: **rules approved; isolated domain/generator and reward foundation implemented on `main`; runtime presentation and Unity verification remain pending.**

## Official design references

- `ai/design/level-mode-screens/Hard.dc.html`
- `ai/design/level-mode-screens/HardDialog.dc.html`
- `ai/design/level-mode-screens/README.md`

The Hard gameplay mockup has a red HARD badge, numbered target cells, three coin markers in the sample board, the standard tray/Hint/pause HUD, and a separate pre-game dialog. The dialog copy says: "This one is tricky! Numbered tiles need more than one hit."

## Approved gameplay rules

1. Hard is a distinct mode. Normal mode's exact-once coverage and no-overlap behavior are unchanged.
2. A numbered target cell requires exactly the displayed number of block units at that coordinate. The displayed value is the total required hit count, not a remaining-hit counter.
3. A piece-cell unit is one hit. Multiple pieces may occupy the same numbered cell until its required count is reached.
4. Stacking is legal only on numbered cells and only up to that cell's required count. Any overlap on an ordinary cell, or any additional hit beyond the requirement, is invalid.
5. A Hard level is complete only when every target cell has exactly its required hit count. Coin markers are placed on ordinary target cells. Covering each marker collects it automatically; the markers do not add a separate completion condition.
6. Hard levels contain three coin cells, randomly selected from valid target cells. Coin cells are separate from numbered cells. Because every target cell must be covered to complete the puzzle, all three coin cells are necessarily collected on a valid completion.
7. A coin is collected automatically when a placed block unit covers its cell. Each collected coin cell is worth +5 coins; maximum optional bonus is +15 per Hard level.
8. Collected coin value remains pending during play and is awarded only when the level is completed. It is added separately to the standard +25 level-completion reward. With all three coin cells inside the required target silhouette, a completed level earns the full +15 coin-cell bonus.
9. Hard mode has unlimited retries. No timer, move limit, retry cap, or Game Over condition is introduced.
10. The Hard dialog remains the explanatory pre-game modal with the approved "Let's go!" action.

## Domain implementation

- `Assets/JT/Scripts/Domain/HardModeRules.cs` adds `HardModeLevel`, `HardModeSession`, `HardGenerationResult`, and `HardPuzzleGenerator`.
- The Hard model tracks hit counts per target coordinate. Its placement validation permits stacking only while a numbered cell is below its required count.
- The Hard generator starts from the existing normal generator's constructive witness, selects a connected cluster of six numbered cells (values 1–3), adds connected overlay polyominoes for second/third hits, and selects three disjoint coin cells. Connected overlay layers keep the piece tray compact. A generated witness is replayed through `HardModeSession` and must satisfy all target counts.
- Normal `PuzzleLevel`, `PuzzleSession`, `PlacementValidator`, and `PuzzleSolver` behavior is not changed.
- `GameProgression.RecordHardLevelCompletion` adds the standard +25 coins and the pending coin-cell bonus, +10 XP, and a separate per-Hard-level reward guard. Existing version-1 saves remain compatible because the new save field is additive.

## Remaining runtime integration

- Connect the Hard dialog's Let's go action to a dedicated Hard-mode flow instead of merely closing the modal.
- Add Hard-mode board presentation for numbered cells and coin markers, including clear remaining/complete hit feedback consistent with the mockup.
- Extend the drag/presenter path to use `HardModeSession` and visually stack overlay pieces at numbered coordinates without changing normal mode.
- Connect successful Hard completion to `RecordHardLevelCompletion` exactly once and show the base +25 and optional bonus in the completion presentation.
- Ensure restart/retry resets placements and unclaimed coin pickups without a retry cap.
- Add runtime-level tests for presentation/flow integration after the Unity scene wiring exists.

## Verification status

- Source-level Hard domain tests added in `Assets/JT/Tests/EditMode/HardModeTests.cs` for stacking limits, ordinary-cell overlap rejection, optional coin collection, completion, reset, witness validation, and deterministic generation.
- Tests have **not** been run in Unity. No Unity compilation, PlayMode, scene, or device verification is claimed.
- Unity must generate `.meta` files for the new C# files on import; do not hand-author them.
- Android build/device QA remains deferred until all planned features are implemented.

## Acceptance criteria

- Normal mode regression tests and behavior remain unchanged.
- Numbered cells accept exactly the required number of block units and reject the next.
- Ordinary cells reject all overlap.
- Three randomly generated coin cells are distinct from numbered cells; covering one marks it collected.
- The three coin markers are all inside the target silhouette, so all three are collected on every valid completion.
- Completion awards +25 plus +5 per collected coin exactly once per Hard level.
- Restart/retry clears all placements and pending coin collection; retries remain unlimited.
- No timer, move limit, or Game Over condition appears.
- Hard HUD/dialog match the official mockup hierarchy and remain legible at supported portrait aspect ratios.
