# Phase G — Hard Mode rules and implementation

Status: **approved domain, generator, drag/presentation, screen-flow, and reward integration implemented on `main`; Unity verification remains pending.**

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
7. A coin is collected automatically when a placed block unit covers its cell. Each collected coin cell is worth +5 coins; maximum coin-cell bonus is +15 per Hard level.
8. Collected coin value remains pending during play and is awarded only when the level is completed. It is added separately to the standard +25 level-completion reward. With all three coin cells inside the required target silhouette, a completed level earns the full +15 coin-cell bonus.
9. Hard mode has unlimited retries. No timer, move limit, retry cap, or Game Over condition is introduced.
10. The Hard dialog remains the explanatory pre-game modal with the approved "Let's go!" action.

## Stage-generation configuration (updated 2026-12-04)

- Normal progression: 6x6 generation bounds, 4-12 ordinary polyomino pieces.
- Hard progression: 8x8 generation bounds, 6-12 ordinary polyomino pieces. The Hard generator builds 4-10 base pieces and adds two connected ordinary polyominoes to supply the extra numbered-cell hits; these are not a separate piece type or special-piece mechanic.
- Keep six numbered cells with exact 1-3 hit requirements and three separate coin cells (+5 each). Multiple ordinary pieces may overlap only on numbered cells until the displayed hit count is met.
- Daily Challenge remains on its existing fixed 8x8, 3-5-piece settings; it is not changed by the normal/Hard profile tuning.

## Domain implementation

- `Assets/JT/Scripts/Domain/HardModeRules.cs` adds `HardModeLevel`, `HardModeSession`, `HardGenerationResult`, and `HardPuzzleGenerator`.
- The Hard model tracks hit counts per target coordinate. Its placement validation permits stacking only while a numbered cell is below its required count.
- The Hard generator creates 4-10 base polyominoes on an 8x8 grid, selects a connected cluster of six numbered cells (values 1-3), and adds two connected ordinary polyominoes to supply the second/third hits. The complete tray contains 6-12 standard pieces; no special-piece type is used. Three disjoint coin cells are selected. A generated witness is replayed through `HardModeSession` and must satisfy all target counts.
- Normal `PuzzleLevel`, `PuzzleSession`, `PlacementValidator`, and `PuzzleSolver` behavior is not changed.
- `GameProgression.RecordHardLevelCompletion` adds the standard +25 coins and the pending coin-cell bonus, +10 XP, and a separate per-Hard-level reward guard. Existing version-1 saves remain compatible because the new save field is additive.

## Runtime integration implemented

- `HardDialogLayout.ConfirmPressed` now routes through `ScreenFlowController.StartHardModeFromDialog()` into `PuzzleGameFlow.StartHardMode()`; it no longer merely dismisses the dialog.
- `PuzzleGameFlow` owns a distinct `HardModeSession`, Hard level sequence, deterministic Hard seeds, restart/retry, witness hints, and one-shot completion handling. Normal and Daily session paths remain separate.
- `PuzzleLevelPresenter` and `PieceDragController` accept either normal or Hard sessions. Hard drops use `HardModeSession.PreviewPlacement/TryPlace`; normal drops continue using `PuzzleSession`.
- `BoardView` renders the six numbered values and three coin markers. Marker overlays are brought above placed/stacked pieces; stacked pieces receive a small depth offset so the underlying layer remains visible; coin markers disappear when collected.
- `GameplayHudLayout` adds the red HARD badge, and `MockupHudController` shows it only during Hard play.
- Hard completion calls `GameProgression.RecordHardLevelCompletion` once and changes the result modal to HARD COMPLETE with the base +25 and collected coin bonus. Next Hard level uses a separate persisted reward sequence.
- Restart and retry reset placements and coin collection; no retry limit, timer, move cap, or Game Over state was added.
- Leaving Hard/Daily for endless progression now restores the prior mode flags and active session if normal-level generation fails, avoiding a mode/session mismatch.
- Progression rule: Hard Mode replaces every tenth normal progression level (10, 20, 30, ...). After completing level 9/19/29, the Level Complete `Next level` action opens the Hard introduction dialog; `Let's go!` starts that scheduled Hard level. Completing it advances to the following normal level. There is no standalone Home mode button. `ScreenFlowController.OpenHardDialog()` remains available through the Inspector context menu for Editor QA.

## Session persistence verification

- [ ] Enter a scheduled Hard level, place pieces across numbered cells, and collect at least one coin cell; return Home and resume; confirm hit counts, stack depth, and collected coin markers are restored.
- [ ] Close/relaunch during an unfinished Hard level; confirm the same Hard level and placements are restored.
- [ ] Restart Hard; confirm all placements and collected coin markers reset and remain reset after relaunch.
- [ ] Confirm completing Hard clears its active placement snapshot while preserving the one-time reward guard.
- [ ] For a Chapter 31 catch-up profile, confirm Hard 30 placements survive relaunch and the suspended normal seed/placements restore after Hard 30 completes.

## Remaining work

- Run Unity compilation, EditMode and PlayMode tests, then inspect the actual portrait layout and stacking behavior in the Editor.
- Add runtime-level tests for screen-flow and drag integration after Unity scene wiring exists.

## Verification status

- Source-level Hard domain tests added in `Assets/JT/Tests/EditMode/HardModeTests.cs` for stacking limits, ordinary-cell overlap rejection, coin collection, completion, reset, witness validation, deterministic generation, 6-12 piece composition, and standard piece identifiers.
- Three additional `GameProgressionTests` cover Hard reward idempotency, save-failure rollback, and rejection of bonuses above the approved +15 maximum.
- Tests have **not** been run in Unity. No Unity compilation, PlayMode, scene, or device verification is claimed.
- Unity must generate `.meta` files for the new C# files on import; do not hand-author them.
- Android build/device QA remains deferred until all planned features are implemented.

## Acceptance criteria

- Normal mode regression tests and behavior remain unchanged.
- Numbered cells accept exactly the required number of block units and reject the next.
- Ordinary cells reject all overlap.
- Three randomly generated coin cells are distinct from numbered cells; covering one marks it collected.
- The three coin markers are all inside the target silhouette, so all three are collected on every valid completion.
- Completion awards +25 plus +5 per collected coin (+15 total for all three) exactly once per Hard level.
- Restart/retry clears all placements and pending coin collection; retries remain unlimited.
- No timer, move limit, or Game Over condition appears.
- Hard HUD/dialog match the official mockup hierarchy and remain legible at supported portrait aspect ratios.


## Scheduled progression integration — 2026-12-01
- Hard Mode is no longer a standalone Home destination. It occupies progression levels divisible by 10 (10, 20, 30, ...).
- `PuzzleGameFlow.IsNextLevelHard` identifies the upcoming milestone. `ScreenFlowController.NextLevel()` opens the Hard intro over the completed normal-level result; Back returns to that result, while Let's go starts the scheduled Hard session.
- Hard completion's Next level action advances to the next normal level. The active Hard level number/mode, completion state, and a separate Hard placement snapshot are persisted. Relaunch restores unfinished placements and reconstructs hit counts/collected coin cells; Hard restart clears the durable snapshot, and completion clears it transactionally with the reward.
- EditMode coverage includes the tenth-level schedule, saved Hard-mode state, separate Hard placement persistence, save-failure rollback, and transactional Hard catch-up rollback. Unity execution remains pending.
- Existing profiles already beyond level 30 receive a one-time Hard 30 catch-up when normal level 30 has been rewarded but Hard 30 has not. The active normal level, seed, completion flag, and placements are suspended and restored after Hard 30; the catch-up is persisted so it survives relaunch and cannot repeat.
