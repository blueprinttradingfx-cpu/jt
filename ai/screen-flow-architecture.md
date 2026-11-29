# Screen Flow Architecture

Status: approved implementation architecture; no Unity scenes or prefabs are authored by this document.

## Design source of truth

Use `ai/design/level-mode-screens/` as the canonical visual reference. The design package contains Home, Main gameplay, Complete, GameOver, Daily, Ranks, Shop, Settings, RemoveAds, Hard, HardDialog, and Progress screens plus shared Mascot and Board components. Design canvas: 390 × 844.

Do not treat the HTML mockup viewer runtime (`support.js`, `vendor/`) as Unity runtime dependencies. Rebuild the approved visual design with native Unity uGUI and original project assets.

## Runtime architecture

Use one persistent scene-level `GameRoot` containing:
- `PuzzleGameFlow`: owns generated `PuzzleSession`, seed, level number, restart, next-level, pause state, and completion signal.
- `PuzzleLevelPresenter`: renders the active session and forwards validated completion.
- A future `ScreenFlowController`: owns which screen/panel is visible and performs screen transitions.
- A future `MockupHudController` (or screen-specific presenters): binds gameplay HUD controls and values.

Keep domain logic independent of UI. Screens request actions from flow/services; they do not instantiate sessions, mutate placements, or generate levels themselves.

## Screen states and routes

| State | Entry | Primary actions | Exit |
|---|---|---|---|
| Home | App launch / return home | Play, Daily, Ranks, Shop, Settings | Gameplay or selected destination |
| Gameplay | Play / next level / restart | Drag pieces, Hint, Pause, Remove Ads | Complete or Pause |
| Pause overlay | Pause button | Resume, Restart, Home | Gameplay or Home |
| Level Complete overlay | Session exact-coverage completion | Next level, Home | Gameplay or Home |
| Game Over overlay | Explicit mode-specific terminal failure only | Retry, Home | Gameplay or Home |
| Daily | Home Daily action | Start daily challenge, Back | Daily gameplay or Home |
| Ranks | Home Ranks action | Back | Home |
| Shop | Home Shop action | Back | Home |
| Settings | Home Settings action | Settings controls, Back | Home |
| Hard dialog | Hard-mode selection | Confirm / Cancel | Hard gameplay or prior screen |
| Remove Ads dialog | Remove Ads action | Purchase flow placeholder / Close | Previous screen |

## Transition invariants

1. Exactly one primary screen is active at a time. Modal overlays (Pause, Complete, GameOver, HardDialog, RemoveAds) are layered over their owning screen and block underlying interaction.
2. Pausing disables piece drag and hint actions. Resuming restores them only if the active session is not complete.
3. Completion is triggered only by `PuzzleSession.IsComplete`, which means exact target coverage with no overlaps. It must not be inferred from a piece count or visual animation.
4. The completion overlay is shown once per session completion. Repeated completion notifications must not stack overlays or award duplicate rewards.
5. Next Level is available from the completion state. It generates a new deterministic seed and increments the displayed level only after successful generation/presentation.
6. Restart resets the current session/seed and does not increment the level.
7. Current generator guarantees a constructive solution and independently verifies solvability. Do not show Game Over merely because a generated puzzle has no legal move; generation failure is a technical error with retry/logging, not a player loss.
8. Game Over remains available for a future mode that has a genuine failure condition (for example, a timer or limited-move mode). Do not invent a failure rule for the current untimed packing mode.
9. Daily, Ranks, Shop, Settings, Remove Ads, and Hard mode may initially be navigation/UI placeholders. Do not simulate persistence, leaderboards, purchases, or daily fairness before their backing services exist.

## First implementation slice

Implement the flow in this order:
1. Add a screen-state enum and a single screen-flow controller with serialized references to root panels.
2. Add explicit entry/exit methods for Home and Gameplay, and modal methods for Pause and Complete.
3. Connect `PuzzleGameFlow` completion to the Complete overlay; make the transition idempotent.
4. Connect Home Play, Pause Resume/Restart/Home, Complete Next/Home.
5. Add placeholder navigation for Daily, Ranks, Shop, Settings, and Remove Ads without claiming unavailable functionality.
6. Add tests for legal/illegal transitions and duplicate completion handling where possible.
7. Wire actual scene objects only after Unity Editor creates the project, scene, and prefab assets.

## Acceptance checks

- Home is the first visible screen on launch; gameplay is entered only by Play.
- Gameplay visual layout matches `Main.dc.html` at 390 × 844 and scales without overlap.
- Pause blocks board and hint interaction; Resume restores them.
- Exact completion opens one Complete overlay and blocks further board interaction.
- Next Level increments only after successful generation; Restart does not.
- Home navigation resets visibility without creating duplicate GameRoot controllers or sessions.
- Game Over cannot be reached from the current untimed procedural mode.
- All secondary screens can be opened and closed without altering the active puzzle session.
