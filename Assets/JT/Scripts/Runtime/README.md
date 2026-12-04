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
- `Pieces/PieceDragController`: preserves the pointer-to-anchor offset, matches board cell scale during drag, previews placements without mutation, commits valid drops through the active `PuzzleSession` or `HardModeSession`, returns invalid drops to their tray origin, and notifies the presenter when a previously committed piece is returned to the tray so the updated session is persisted.
- `Flow/PuzzleLevelPresenter`: builds target cells and tray piece views for either an already-generated normal or Hard session, configures the corresponding drag validation path, forwards committed-piece removals to the game flow for durable persistence, and reports exact completion.
- `Flow/PuzzleGameFlow`: runs bounded normal or Hard procedural generation, owns the active session for the selected mode, exposes restart/next-level/retry, publishes level changes and one idempotent completion event per completed session, and reveals witness-based hints. Hard progression and rewards are separate from normal/Daily progression.
- `Flow/GameplayHudLayout`: builds the Main/Progress/Hard gameplay header, progress strip, Hint and Remove Ads controls, and updates the legacy scene background to the light aqua Jigsaw base with top-glow/bottom-shade layers.
- `Flow/HomeScreenLayout`: builds the official Home screen's 390 × 844 composition at runtime (brand, currency chip, character stage, subtle 44 px grid, UTC Daily card, Play, Ranks, Shop, Settings) and emits navigation events. It keeps its background full-screen and fits content inside a runtime `SafeAreaRoot`; its Daily date/progress resets at the UTC day boundary.
- `Flow/LevelCompleteLayout`: builds the official Level Complete dimmer/modal composition and routes Next Level to the central flow controller. Normal completion displays +25; Hard completion displays +25 plus the coin-cell bonus. Railey's blank-face source image is integrated; expressions and block-character details are drawn with original runtime sprites.
- `Flow/PauseScreenLayout`: builds an inferred Pause overlay in the same 390 × 844 visual system, with Resume, Restart Level, and Home actions. The dimmer blocks input beneath the modal; Home preserves the active puzzle session and leaves it paused.
- `Flow/SecondaryScreenLayout`: builds Daily, Ranks, and Shop screens plus the Settings modal. Daily uses a UTC 7-column calendar/streak layout and refreshes across day/month boundaries. Ranks exposes native GPGS Daily (UTC−7 year-round) and All Time leaderboard actions for the highest normal progression level completed. `GooglePlayGamesLeaderboardService` submits only after a durable normal completion; Daily Challenge and Hard are excluded. The bridge uses one Play Console leaderboard ID and native timeframe UI. It must be added/configured on GameRoot after the GPGS Unity plugin and Play Console resource are set up; no mockup sample names or scores are shown. Shop contains only the Hints ×5 offer; Remove Ads, Swap, and Bomb are not part of the ad-free launch. A legacy serialized no-ads button reference is retained only to hide the obsolete control in older scenes. Settings is a modal over the current screen with persisted Sound/Music/Vibration and display-only English until locale selection is approved. Real-money purchases remain provider-gated. `GameAudioService` applies Sound only to `SoundEffect` channels and Music only to `Music` channels.
- `Flow/HardDialogLayout`: builds the Hard introduction modal and starts the separate Hard session through `ScreenFlowController`.
- `Flow/GameOverLayout`: builds the future-mode Game Over screen; it is not triggered by the current untimed puzzle rules, and score/best-score rows are omitted until a score system exists.
- `ModalScreenLayoutDesignTests` covers result, Hard introduction, Game Over, retired Remove Ads navigation, and inferred Pause modal structures and actions.
- `Flow/AndroidBackNavigationRelay`: receives the Input System PlayerInput Back action through an Inspector UnityEvent and forwards it to `ScreenFlowController.HandleBackNavigation()` without adding a compile-time Input System dependency.
- `Flow/CanvasGroupTransition`: adds a short unscaled-time fade for CanvasGroup visibility. Input ownership changes immediately; reduced-motion mode makes transitions immediate.
- `Flow/UiButtonFeedback`: installs after all `Start()`-built layouts in the first `LateUpdate`, includes inactive buttons, and is applied immediately to dynamically created Shop confirmation controls.
- `Flow/GameAudioService` and `Flow/AudioChannelSource`: route independently persisted Sound and Music preferences to opted-in scene AudioSources. `SoundDirector` creates its SoundEffect and Music AudioSources at runtime and plays the procedural synthesis generated by `ProceduralSynth`; no imported audio clips or scene AudioSource assignments are required. Optional replacement-asset drafts are tracked in `ai/phase-h-audio-asset-spec.md`.
- `Flow/ScreenFlowController`: centralizes primary-screen navigation and a nested modal stack using CanvasGroups in one persistent Canvas; screen and modal visibility changes use `CanvasGroupTransition`. It attaches the Hard dialog and routes its Let's go action into `PuzzleGameFlow.StartHardMode()`. `NextLevel()` opens the dialog when the next progression level is divisible by 10; Hard levels occupy 10, 20, 30, and so on. `OpenHardDialog()` remains available from the Inspector context menu for QA. It also handles Back priority, preserves the active puzzle session when changing screens, and routes pause/restart/next-level actions through `PuzzleGameFlow`. Its public `HandleBackNavigation()` method is called by `AndroidBackNavigationRelay` when the Input System Back action is wired; legacy Escape polling is conditionally compiled only when the legacy Input Manager is enabled.
- `Flow/MockupHudController`: resolves the central `ScreenFlowController` singleton when no reference is assigned and delegates pause, resume, restart, and next-level actions to it; its legacy direct wiring remains a compatibility fallback when no controller exists.
- `Flow/MockupHudController`: wires header, progress, pause, hint, reward chest, restart/next-level, and legacy scene compatibility controls. The obsolete serialized no-ads button is hidden for scenes created before its removal; no no-ads action is exposed.
- `Presentation/SafeAreaFitter`: constrains the full-screen HUD root to the current device safe area.
- `Presentation/RoundedCellSpriteFactory`: creates a cached, original rounded-square sprite with a soft highlight/shadow gradient when no custom cell art is assigned.
- Normal committed placements use `PuzzleSession.PreviewPlacement()` and `PuzzleSession.TryPlace()`; Hard placements use `HardModeSession.PreviewPlacement()` and `HardModeSession.TryPlace()`. Do not duplicate domain validation in the runtime layer.

The runtime uses UnityEngine, uGUI, and the installed Input System package for the EventSystem UI module. It is source-authored; the project owner has confirmed Phase 1 compilation/gameplay and later TestRunner passes, while the latest transition and event-isolation regression tests require Unity execution in Editor 6000.6.5f1.


See [`ai/unity-scene-integration.md`](../../../../ai/unity-scene-integration.md) for the full scene hierarchy, component assignment map, Input System Back action hookup, and Editor acceptance checklist.


The owner reports the full TestRunner passed after the accessibility-audit updates. Subsequent transition-lock, progression-event-isolation, and gameplay-feedback event-isolation regression tests have been added since that run; execute a fresh full TestRunner before treating the current source head as verified.

## UI localization

- `Flow/UiTextCatalog` resolves exact source-language strings through an optional runtime translation dictionary and falls back to the original approved copy when a key is absent or empty. `UiTextCatalog.Format` supports culture-aware format templates and safely falls back when a translated template is malformed.
- `Flow/LocalizedUiText` binds a uGUI `Text` component to a source string or formatted template and refreshes it when `UiTextCatalog.SetTranslations` changes the active dictionary.
- Generated screens and dynamic currency, level, progress, Hint count, Shop inventory/confirmation, Daily date/streak/action, and gameplay status values use the catalog. Numeric board-cell labels remain numeric values.
- Locale choice, selected culture, persistence, and bundled translations are intentionally not selected until the supported language set and UX are approved.

## UI accessibility diagnostics

- `Flow/UiAccessibilityAudit` runs after screen initialization in the Editor and development builds. It reports buttons smaller than 44 × 44 reference-canvas units (including effective transform scale), missing target graphics, interactive buttons excluded from keyboard/gamepad navigation, potential vertical text truncation/horizontal overflow, and estimated text contrast against the nearest opaque parent Image.
- The audit is diagnostic-only: it does not change control size, colour, navigation, or approved mockup layout. It skips inactive labels for contrast estimation and skips sprite-backed ancestor Images because tint alone cannot describe texture luminance. Contrast is still an estimate and must be checked against the actual composited background in Unity.
- `UiAccessibilityAuditTests` covers minimum touch-target calculations, scaled controls, text-overflow thresholds, and WCAG contrast calculations. `AudioChannelSourceTests` verifies independent SoundEffect/Music preference routing. Unity execution remains pending.


## Typography

- `Presentation/UiFont` resolves Fredoka Medium 500 and Bold 700 from `Resources/Fonts/Fredoka/` for generated legacy uGUI labels; `GetSemibold()` exposes the 600 face for mockup-specific hierarchy assignments.
- Explicit serialized `displayFont` overrides remain supported by runtime layouts.
- Font files and the OFL notice are committed; Unity-generated `.meta` files, Editor import checks, and visual QA remain pending.


- `Presentation/UiEventDispatcher`: invokes UI event subscribers independently, logging observer exceptions so one presentation callback cannot block later listeners or unwind the originating click/tap action. Used by the Pause, Game Over, Hard dialog, Home, Remove Ads, Level Complete, and Railey avatar views.

- `Flow/GameProgression`: persists the profile through a temporary JSON file and a last-known-good backup. A corrupt primary can recover from a valid backup; a parseable unsupported primary schema blocks writes, even when an older backup exists, to prevent silent profile downgrade.
- Daily snapshot writes are accepted only for the current UTC date. The progression service rejects stale/expired date keys before mutating the active Daily snapshot, independently of the flow's completion guard.- If a Daily placement save is rejected after UTC rollover, `PuzzleGameFlow` restores the last durable board when available, pauses the expired run, and reports that today's challenge must be started.- Daily snapshot reset is accepted only for the current UTC date. An expired Daily run cannot clear its old snapshot by invoking Restart; the flow pauses and directs the player to today's challenge.- Runtime static presentation/audio state is reset at Unity subsystem registration. Procedurally generated audio clips are stopped and destroyed when `SoundDirector` is torn down.
