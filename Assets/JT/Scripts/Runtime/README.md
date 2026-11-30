# Runtime

Unity-facing presentation and input adapters live here. Keep `JT.Domain` free of Unity dependencies.

## Assembly

- `JT.Runtime.asmdef` references `JT.Domain` and uGUI runtime assembly (`UnityEngine.UI`, provided by package `com.unity.ugui`).
- Do not add an Input System assembly reference until the actual package manifest is generated and its version confirmed.
- `PieceDragController` uses uGUI EventSystem drag interfaces so the configured Input System UI module can route mouse and touch through one pointer path. Confirm the installed Input System UI module in the generated project manifest.

## Initial implementation

- `Board/BoardView`: renders the generated target cells from `PuzzleLevel`; owns no placement rules.
- `Board/BoardCoordinateAdapter`: converts screen positions to board-local coordinates and delegates cell snapping to `BoardGridLayout`.
- `Board/BoardViewportFitter`: scales the generated board to fit the available viewport without changing domain coordinates.
- `Pieces/PieceView`: renders immutable piece-cell offsets and optional decorative face sprites.
- `Pieces/PieceTrayLayout`: centers piece views in a responsive horizontal tray and scales them to available width.
- `Pieces/PieceDragController`: preserves the pointer-to-anchor offset, matches board cell scale during drag, previews placements without mutation, commits valid drops through `PuzzleSession`, and returns invalid drops to their tray origin.
- `Flow/PuzzleLevelPresenter`: builds target cells and tray piece views for an already-generated session, then configures drag controllers and reports exact completion.
- `Flow/PuzzleGameFlow`: runs bounded procedural generation, creates the active `PuzzleSession`, exposes restart/next-level/retry, publishes level changes and one idempotent completion event per completed session, and reveals witness-based hints.
- `Flow/HomeScreenLayout`: builds the official Home screen's 390 × 844 composition at runtime (brand, currency chip, character stage, daily challenge, Play, Ranks, Shop, Settings) and emits navigation events.
- `Flow/LevelCompleteLayout`: builds the official Level Complete dimmer/modal composition and routes Next Level to the central flow controller. Its displayed +25 reward is visual-only; it does not credit currency. Character artwork is currently procedural placeholder art; replace it with the approved mascot/block sprites when imported.
- `Flow/PauseScreenLayout`: builds an inferred Pause overlay in the same 390 × 844 visual system, with Resume, Restart Level, and Home actions. The dimmer blocks input beneath the modal; Home preserves the active puzzle session and leaves it paused.
- `Flow/SecondaryScreenLayout`: builds Daily, Ranks, and Shop destination scaffolds plus the Settings overlay composition. Daily mode, online leaderboard data, shop inventory/purchases, and preference services are explicitly not connected. The Shop Remove Ads action opens the Remove Ads modal.
- `Flow/RemoveAdsLayout`: builds a blocking Remove Ads modal. Purchase and restore controls are intentionally unavailable until a platform billing integration and verified product configuration exist.
- `Flow/AndroidBackNavigationRelay`: receives the Input System PlayerInput Back action through an Inspector UnityEvent and forwards it to `ScreenFlowController.HandleBackNavigation()` without adding a compile-time Input System dependency.
- `Flow/ScreenFlowController`: centralizes primary-screen navigation and a nested modal stack using CanvasGroups in one persistent Canvas. Settings is presented as a modal over its current owner screen, matching the supplied Settings design. It attaches `HomeScreenLayout`, `PauseScreenLayout`, `LevelCompleteLayout`, `SecondaryScreenLayout`, and `RemoveAdsLayout` automatically to their configured CanvasGroups when they are not already present, then binds their navigation events. It handles Back priority, preserves the active puzzle session when changing screens, and routes pause/restart/next-level actions through `PuzzleGameFlow`. Its public `HandleBackNavigation()` method is called by `AndroidBackNavigationRelay` when the Input System Back action is wired; legacy Escape polling is conditionally compiled only when the legacy Input Manager is enabled.
- `Flow/MockupHudController`: resolves the central `ScreenFlowController` singleton when no reference is assigned and delegates pause, resume, restart, and next-level actions to it; its legacy direct wiring remains a compatibility fallback when no controller exists.
- `Flow/MockupHudController`: wires header, progress, pause, hint, no-ads, reward chest, restart/next-level, and banner-reservation controls. Purchase/profile/reward actions are events only.
- `Presentation/SafeAreaFitter`: constrains the full-screen HUD root to the current device safe area.
- `Presentation/RoundedCellSpriteFactory`: creates a cached, original rounded-square sprite with a soft highlight/shadow gradient when no custom cell art is assigned.
- All committed placements must use `PuzzleSession.PreviewPlacement()` and `PuzzleSession.TryPlace()` rather than duplicating domain validation.

The first runtime slice uses standard UnityEngine and uGUI APIs only. It is source-authored but remains unverified until imported and compiled in the user's Unity 6000.5.1f1 Editor.


See [`ai/unity-scene-integration.md`](../../../../ai/unity-scene-integration.md) for the full scene hierarchy, component assignment map, Input System Back action hookup, and Editor acceptance checklist.
