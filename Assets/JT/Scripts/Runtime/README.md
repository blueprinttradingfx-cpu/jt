# Runtime

Unity-facing presentation and input adapters live here. Keep `JT.Domain` free of Unity dependencies.

## Assembly

- `JT.Runtime.asmdef` references `JT.Domain` and uGUI runtime assembly (`UnityEngine.UI`, provided by package `com.unity.ugui`).
- Do not add an Input System assembly reference until the actual package manifest is generated and its version confirmed.
- `PieceDragController` uses uGUI EventSystem drag interfaces so the configured Input System UI module can route mouse and touch through one pointer path. Confirm the installed Input System UI module in the generated project manifest.

## Initial implementation

- `Board/BoardView`: renders generated target cells from `PuzzleLevel` or `HardModeLevel`; Hard mode adds numbered target labels and coin-cell markers above the placed pieces; collected coin markers hide, and stacked pieces receive a subtle depth offset.
- `Board/BoardCoordinateAdapter`: converts screen positions to board-local coordinates and delegates cell snapping to `BoardGridLayout`.
- `Board/BoardViewportFitter`: scales the generated board to fit the available viewport without changing domain coordinates.
- `Pieces/PieceView`: renders immutable piece-cell offsets and optional decorative face sprites.
- `Pieces/PieceTrayLayout`: centers piece views in a responsive horizontal tray and scales them to available width.
- `Pieces/PieceDragController`: preserves the pointer-to-anchor offset, matches board cell scale during drag, previews placements without mutation, commits valid drops through the active `PuzzleSession` or `HardModeSession`, and returns invalid drops to their tray origin.
- `Flow/PuzzleLevelPresenter`: builds target cells and tray piece views for either an already-generated normal or Hard session, configures the corresponding drag validation path, and reports exact completion.
- `Flow/PuzzleGameFlow`: runs bounded normal or Hard procedural generation, owns the active session for the selected mode, exposes restart/next-level/retry, publishes level changes and one idempotent completion event per completed session, and reveals witness-based hints. Hard progression and rewards are separate from normal/Daily progression.
- `Flow/HomeScreenLayout`: builds the official Home screen's 390 × 844 composition at runtime (brand, currency chip, character stage, daily challenge, Play, Ranks, Shop, Settings) and emits navigation events.
- `Flow/LevelCompleteLayout`: builds the official Level Complete dimmer/modal composition and routes Next Level to the central flow controller. Normal completion displays +25; Hard completion displays +25 plus the coin-cell bonus. Character artwork is currently procedural placeholder art; replace it with the approved mascot/block sprites when imported.
- `Flow/PauseScreenLayout`: builds an inferred Pause overlay in the same 390 × 844 visual system, with Resume, Restart Level, and Home actions. The dimmer blocks input beneath the modal; Home preserves the active puzzle session and leaves it paused.
- `Flow/SecondaryScreenLayout`: builds Daily, Ranks, and Shop screens plus the Settings overlay. Daily challenge history/streak and local coin/Hint inventory are connected; online leaderboard data and real-money purchases remain provider-gated. Sound, Music, and Vibration preferences are persisted through `GameProgression`. `GameAudioService` applies Sound only to `SoundEffect` channels and Music only to `Music` channels.
- `Flow/RemoveAdsLayout`: builds a blocking Remove Ads modal. Purchase and restore controls are intentionally unavailable until a platform billing integration and verified product configuration exist.
- `Flow/AndroidBackNavigationRelay`: receives the Input System PlayerInput Back action through an Inspector UnityEvent and forwards it to `ScreenFlowController.HandleBackNavigation()` without adding a compile-time Input System dependency.
- `Flow/CanvasGroupTransition`: adds a short unscaled-time fade for CanvasGroup visibility. Input ownership changes immediately; reduced-motion mode makes transitions immediate.
- `Flow/UiButtonFeedback`: installs after all `Start()`-built layouts in the first `LateUpdate`, includes inactive buttons, and is applied immediately to dynamically created Shop confirmation controls.
- `Flow/GameAudioService` and `Flow/AudioChannelSource`: route independently persisted Sound and Music preferences to opted-in scene AudioSources. Production clips and AudioSource scene assignments are not included yet. The current production audio plan and saved generation drafts are tracked in `ai/phase-h-audio-asset-spec.md`.
- `Flow/ScreenFlowController`: centralizes primary-screen navigation and a nested modal stack using CanvasGroups in one persistent Canvas; screen and modal visibility changes use `CanvasGroupTransition`. It attaches the Hard dialog and routes its Let's go action into `PuzzleGameFlow.StartHardMode()`. `OpenHardDialog()` is the public entry point; the official mockup does not define a mode-selector control. It also handles Back priority, preserves the active puzzle session when changing screens, and routes pause/restart/next-level actions through `PuzzleGameFlow`. Its public `HandleBackNavigation()` method is called by `AndroidBackNavigationRelay` when the Input System Back action is wired; legacy Escape polling is conditionally compiled only when the legacy Input Manager is enabled.
- `Flow/MockupHudController`: resolves the central `ScreenFlowController` singleton when no reference is assigned and delegates pause, resume, restart, and next-level actions to it; its legacy direct wiring remains a compatibility fallback when no controller exists.
- `Flow/MockupHudController`: wires header, progress, pause, hint, no-ads, reward chest, restart/next-level, and banner-reservation controls. Purchase/profile/reward actions are events only.
- `Presentation/SafeAreaFitter`: constrains the full-screen HUD root to the current device safe area.
- `Presentation/RoundedCellSpriteFactory`: creates a cached, original rounded-square sprite with a soft highlight/shadow gradient when no custom cell art is assigned.
- Normal committed placements use `PuzzleSession.PreviewPlacement()` and `PuzzleSession.TryPlace()`; Hard placements use `HardModeSession.PreviewPlacement()` and `HardModeSession.TryPlace()`. Do not duplicate domain validation in the runtime layer.

The first runtime slice uses standard UnityEngine and uGUI APIs only. It is source-authored but remains unverified until imported and compiled in the user's Unity 6000.5.1f1 Editor.


See [`ai/unity-scene-integration.md`](../../../../ai/unity-scene-integration.md) for the full scene hierarchy, component assignment map, Input System Back action hookup, and Editor acceptance checklist.


## UI localization

- `Flow/UiTextCatalog` resolves exact source-language strings through an optional runtime translation dictionary and falls back to the original approved copy when a key is absent or empty. `UiTextCatalog.Format` supports culture-aware format templates and safely falls back when a translated template is malformed.
- `Flow/LocalizedUiText` binds a uGUI `Text` component to a source string or formatted template and refreshes it when `UiTextCatalog.SetTranslations` changes the active dictionary.
- Generated screens and dynamic currency, level, progress, Hint count, Shop inventory/confirmation, Daily date/streak/action, and gameplay status values use the catalog. Numeric board-cell labels remain numeric values.
- Locale choice, selected culture, persistence, and bundled translations are intentionally not selected until the supported language set and UX are approved.

## UI accessibility diagnostics

- `Flow/UiAccessibilityAudit` runs after screen initialization in the Editor and development builds. It reports buttons smaller than 44 × 44 reference-canvas units (including effective transform scale), missing target graphics, interactive buttons excluded from keyboard/gamepad navigation, potential vertical text truncation/horizontal overflow, and estimated text contrast against the nearest opaque parent Image.
- The audit is diagnostic-only: it does not change control size, colour, navigation, or approved mockup layout. Contrast is an estimate and must be checked against the actual composited background in Unity.
- `UiAccessibilityAuditTests` covers minimum touch-target calculations, scaled controls, text-overflow thresholds, and WCAG contrast calculations. `AudioChannelSourceTests` verifies independent SoundEffect/Music preference routing. Unity execution remains pending.


## Typography

- `Presentation/UiFont` resolves Fredoka Medium 500 and Bold 700 from `Resources/Fonts/Fredoka/` for generated legacy uGUI labels; `GetSemibold()` exposes the 600 face for mockup-specific hierarchy assignments.
- Explicit serialized `displayFont` overrides remain supported by runtime layouts.
- Font files and the OFL notice are committed; Unity-generated `.meta` files, Editor import checks, and visual QA remain pending.
