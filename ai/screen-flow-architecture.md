# Screen Flow Architecture

Status: implementation direction; no Unity scenes or prefabs are authored by this document.

## Reference implementation

Use the existing Tetra Blocks project as the primary architectural reference:
- Repository: https://github.com/blueprinttradingfx-cpu/tetra-blocks
- `unity-starter-pack/Assets/_Main/Scripts/ScenesManager.cs`
- `unity-starter-pack/Assets/_Main/Scripts/UI/Menu.cs`
- `unity-starter-pack/Assets/_Main/Scripts/UI/PauseScreen.cs`
- `unity-starter-pack/Assets/_Main/Scripts/UI/HomeScreenLayout.cs`
- `unity-starter-pack/Assets/_Main/Scripts/UI/GameplayChrome.cs`
- `unity-starter-pack/Assets/_Main/Scripts/UI/GameOverScreenLayout.cs`

Adopt the proven structural pattern, not a wholesale code copy:
1. One central `ScreenFlowController` (the central navigation owner) owns primary screen navigation, visibility, transition locking, and Android Back handling.
2. Screens are root UI panels managed through `CanvasGroup` visibility/interactivity/raycast state. Use a persistent Canvas and panel hierarchy; do not create one Unity scene per screen.
3. Screen-specific layout/presenter components build or bind their own UI and expose intent events/callbacks. They do not own puzzle rules.
4. Modal overlays (Pause, Complete, HardDialog, RemoveAds) are layered over their owning screen and block input beneath them. Confirming HardDialog must enter the dedicated Hard gameplay flow; it must not simply dismiss the dialog into normal gameplay.
5. Gameplay/domain ownership remains separate. Hiding Gameplay must not destroy or regenerate the active `PuzzleSession`.
6. Runtime-generated layouts are acceptable where they avoid fragile hand-authored scene YAML, but use the current `ai/design/level-mode-screens/` package for visual decisions.

Tetra Blocks' existing implementation is a reference for the navigation lifecycle and UI ownership boundaries. Do not import its Block Blast mechanics, power-up rules, monetization logic, assets, or unrelated systems into JigaBlox.

## JigaBlox design source of truth

Use `ai/design/level-mode-screens/` as the canonical visual reference. It contains Home, Main gameplay, Complete, GameOver, Daily, Ranks, Shop, Settings, RemoveAds, Hard, HardDialog, and Progress screens plus shared Mascot and Board components. Design canvas: 390 × 844. Product decisions may explicitly remove individual mockup items; Swap and Bomb are excluded from the runtime Shop, and illustrative leaderboard identities/scores are never shown as live data.

### Design-to-runtime screen mapping

| Design | Runtime implementation | Notes |
|---|---|---|
| Home | `HomeScreenLayout` | Play, Daily, Ranks, Shop, Settings navigation; UTC Daily card |
| Main / Progress | `GameplayHudLayout`, `BoardView`, `PuzzleLevelPresenter` | Same normal-mode screen with level/progress data; Progress is a state variant, not a separate scene |
| Hard | `GameplayHudLayout`, `BoardView`, `PuzzleLevelPresenter` | Reuses gameplay chrome with Hard badge, numbered targets, coin markers, and Hard session rules |
| Complete | `LevelCompleteLayout` | Normal, Daily, and Hard result labels/rewards |
| HardDialog | `HardDialogLayout` | Opens from the Level Complete Next level action when the upcoming progression level is divisible by 10 |
| GameOver | `GameOverLayout` | Prepared for a future mode with a real failure condition; not triggered by current untimed modes |
| Daily / Ranks / Shop | `SecondaryScreenLayout` | Daily calendar/streak, native GPGS Daily/All Time leaderboard actions, Hint-only and Remove Ads offers |
| Settings | `SecondaryScreenLayout` (modal kind) | Modal over the current screen; persisted Sound/Music/Vibration; English is display-only until locale UX is approved |
| RemoveAds | `RemoveAdsLayout` | Store purchase/restore remain unavailable until billing and entitlement verification exist |
| Mascot / Board | `RaileyAvatarView`, `BlockFaceView`, `BoardView` | Shared original runtime presentation components |
| Pause | `PauseScreenLayout` | Deliberate inferred extension; no official Pause mockup exists |

Do not treat the HTML mockup viewer runtime (`support.js`, `vendor/`) as Unity runtime dependencies. Rebuild the approved visual design with native Unity uGUI and original project assets.

## Runtime ownership

- `ScreenFlowController`: current primary screen, modal stack/ownership, transition lock, back navigation, CanvasGroup visibility, screen routing.
- `PuzzleGameFlow`: owns normal-mode generated `PuzzleSession`, seed, level number, restart, next-level, pause state, and completion signal.
- `PuzzleGameFlow` also owns a separate Hard-mode lifecycle: `HardModeSession`, deterministic Hard seed/level, unlimited restart/retry, pending coin-cell bonus, witness hints, and one-shot completion/reward signal. It calls `GameProgression.RecordHardLevelCompletion` only after `HardModeSession.IsComplete`.
- `PuzzleLevelPresenter`: renders the active session and forwards validated completion.
- Screen-specific presenters (Home, Gameplay HUD, Complete, Settings, etc.): build/bind visuals and emit user intent.

Keep domain logic independent of UI. Screens request actions from flow/services; they do not instantiate sessions, mutate placements, or generate levels themselves.

## Primary screens and routes

| Screen | Entry | Primary actions | Exit |
|---|---|---|---|
| Home | App launch / return home | Play, Daily, Ranks, Shop, Settings | Gameplay or selected destination |
| Gameplay | Play / next level / restart | Drag pieces, Hint, Pause, Remove Ads | Complete or Pause |
| Hard Gameplay | Hard dialog confirmation | Drag/stack pieces under Hard hit-count rules, collect coin cells, Hint, Pause | Hard Complete or Pause |
| Daily | Home Daily action | Persisted calendar history, streak, Play Today, Back | Home or Daily gameplay |
| Ranks | Home Ranks action | Back | Home |
| Shop | Home Shop action | Back | Home |


## Modal overlays

| Overlay | Owner | Actions | Exit |
|---|---|---|---|
| Pause | Gameplay | Resume, Restart, Home | Gameplay or Home |
| Level Complete | Gameplay | Next level, Home | Gameplay or Home |
| Game Over | Mode-specific gameplay | Retry, Home | Gameplay or Home |
| Hard dialog | Level Complete → Next level at progression milestones 10, 20, 30… | Let's go / Back | Scheduled Hard gameplay or prior completion result |
| Settings | Home Settings action / settings action | Persisted Sound, Music, Vibration controls, Back | Previous screen |
| Remove Ads | Shop or current screen | Purchase/restore placeholders, Close | Previous screen |

## Navigation and lifecycle rules

1. Exactly one primary screen is active at a time. A modal overlay may be layered over its owning screen.
2. Use CanvasGroup state consistently: visible screens have alpha 1, interactable true, blocksRaycasts true; hidden screens have alpha 0, interactable false, blocksRaycasts false. If a panel must stop expensive updates, separately manage its active state without destroying persistent session owners.
3. Centralize transitions and guard against overlapping transitions. Do not let individual buttons directly manipulate multiple screen CanvasGroups.
4. Android Back closes the topmost dismissible modal first. If no modal is open, Gameplay opens Pause; secondary screens return Home; Home remains the navigation root and does not quit implicitly.
5. Blocking modals opened over Gameplay (Pause, Complete, GameOver, HardDialog, Settings, and RemoveAds) pause piece interaction and hint use. Closing a nested modal must not resume gameplay while another modal remains on the stack; resume only after the final blocking modal closes and the session is not complete.
6. Pausing disables piece drag and hint actions. Resuming restores them only if the active session is not complete.
6. Navigating away from Gameplay preserves the current session unless the player explicitly chooses Restart, Home/new run, or another documented action.
7. Normal completion is triggered only by `PuzzleSession.IsComplete`, which means exact target coverage with no overlaps. Hard completion is triggered only by `HardModeSession.IsComplete`, which means every target coordinate has exactly its required hit count. Neither may be inferred from a piece count or visual animation.
8. The completion overlay is shown once per session completion. Repeated completion notifications must not stack overlays or award duplicate rewards.
9. Next Level generates a new deterministic seed and increments the displayed level only after successful generation/presentation. Restart resets the current session/seed and does not increment the level.
10. Current generator guarantees a constructive solution and independently verifies solvability. Do not show Game Over merely because a generated puzzle has no legal move; generation failure is a technical error with retry/logging, not a player loss.
11. Game Over remains available for a future mode that has a genuine failure condition (for example, a timer or limited-move mode). Do not invent a failure rule for the current untimed packing mode.
12. Daily uses the deterministic UTC challenge, persisted completion dates, and streak; Shop supports the local Hints ×5 coin purchase; Settings persists Sound/Music/Vibration preferences. Ranks opens Google Play Games native Daily/All Time timeframes after its service is configured; leaderboard submissions are client-side and only follow durable normal completions. Remove Ads purchase/restore remain unavailable until billing and entitlement verification exist. Hard mode is a scheduled progression level at every tenth level (10, 20, 30, …). The normal Level Complete → Next level action opens the Hard introduction dialog before entering that milestone; Hard completion advances to the next normal level.

## First implementation slice

1. Inspect the Tetra Blocks `ScenesManager` lifecycle in full before coding, then implement a smaller JigaBlox-specific `ScreenFlowController`; do not port unrelated dependencies.
2. Define the primary-screen enum and serialized CanvasGroup references. Add a single method for switching primary screens and a separate modal open/close API.
3. Add transition locking and deterministic visibility/interactivity/raycast updates.
4. Implement Android Back priority: close modal, pause Gameplay, otherwise return secondary screen to Home; Home stays open.
5. Add Home and Gameplay navigation plus Pause and Complete overlays.
6. Connect `PuzzleGameFlow` completion to the Complete overlay; make the transition idempotent.
7. Connect Home Play, Pause Resume/Restart/Home, Complete Next/Home.
8. Add placeholder navigation for Daily, Ranks, and Shop; present Settings and Remove Ads as modal overlays without claiming unavailable functionality.
9. Add tests for legal/illegal transitions, modal back priority, transition lock, session preservation, and duplicate completion handling where possible.
10. Wire actual scene objects only after Unity Editor creates the project, scene, and prefab assets.

## Acceptance checks

- Home is the first visible screen on launch; gameplay is entered only by Play.
- Gameplay visual layout matches `Main.dc.html` at 390 × 844 and scales without overlap.
- Pause blocks board and hint interaction; Resume restores them.
- Exact completion opens one Complete overlay and blocks further board interaction.
- Android Back closes a modal before navigating away from its owning screen.
- Returning from a secondary screen does not create duplicate flow controllers or regenerate the active puzzle.
- Next Level increments only after successful generation; Restart does not.
- Game Over cannot be reached from the current untimed procedural mode.
- All secondary screens can be opened and closed without altering the active puzzle session.


## Source implementation status

The first source-only implementation slice is now committed:
- `Assets/JT/Scripts/Runtime/Flow/ScreenFlowController.cs` implements the primary screen enum, CanvasGroup visibility, modal overlay ownership, Home/Gameplay/secondary navigation, Back priority, and pause/restart/next-level routing.
- `PuzzleGameFlow` now publishes one `LevelCompleted` event per completed session. Restart and successful generation reset the one-shot completion guard.
- `MockupHudController` can delegate pause/resume/restart/next-level actions to the central screen controller. Its previous direct wiring remains as a compatibility fallback until the Unity scene is wired.
- Level Complete and Game Over overlays are intentionally non-dismissible through Back or the generic close method. The player must use their explicit result-screen actions.

The public `HandleBackNavigation()` entry point is wired through `AndroidBackNavigationRelay` for an optional Input System PlayerInput Back action. The current scene has the Input System UI module and relay but no PlayerInput Back action; `activeInputHandler: 2` enables the legacy Input Manager fallback, which polls Escape. The scene validator warns about the missing PlayerInput action in Both mode. Physical Android Back mapping remains unverified and must be checked when Phase 2 resumes.

The repository now contains `JT_FirstPlayable.unity` and `PieceView.prefab` generated through the Unity Editor builder. The owner confirmed Phase 1 compilation and gameplay regression, and later reported passing TestRunner runs after accessibility updates. The two latest transition-lock/modal regression tests still require Unity execution. Do not claim current source head Editor verification until those tests are run in Unity 6000.6.5f1.


## Home screen implementation slice

- `Assets/JT/Scripts/Runtime/Flow/HomeScreenLayout.cs` builds the first runtime Home screen composition from the official `Home.dc.html` reference using uGUI primitives at a 390 × 844 design coordinate space.
- The layout includes the title treatment, currency chip, character stage, daily challenge card, single Play CTA, and Ranks/Shop/Settings navigation.
- `ScreenFlowController` attaches the layout to the configured Home CanvasGroup if one is not already present, and binds the layout events to the central navigation methods.
- Layout fitting responds to host size and screen-size changes. Button child graphics are configured not to intercept the parent button's pointer target.

Visual fidelity remains pending Unity review. The Railey blank-face source image is integrated and its expressions are drawn at runtime; block-character faces, board cells, and many HUD ornaments are generated by original runtime sprite helpers. Fredoka static faces 500/600/700 and the OFL notice are committed under `Assets/JT/Resources/Fonts/Fredoka/`; `UiFont` resolves Medium 500 and Bold 700, with Semibold 600 available. Unity-generated font `.meta` files, import checks, and screen-by-screen visual comparison remain outstanding. Do not substitute unapproved character/board art. The scene must provide the configured screen CanvasGroups under the persistent Canvas and assign them to ScreenFlowController. This source does not create or modify scene/prefab YAML.


## Level Complete overlay implementation slice

- `Assets/JT/Scripts/Runtime/Flow/LevelCompleteLayout.cs` builds the modal dimmer and result panel from the official `Complete.dc.html` composition.
- The dimmer intercepts pointer raycasts so the completed board cannot receive input underneath the modal.
- The Next Level button emits an event to `ScreenFlowController.NextLevel()`; generation success remains the gate for dismissing the result state.
- The +25 reward and three-star treatment follow the official result design. Normal completion grants +25 coins; Hard completion displays +25 plus its collected coin-cell bonus.
- `ScreenFlowController` attaches the layout to the configured Complete CanvasGroup when needed.

The Level Complete overlay uses the integrated Railey blank-face source image with runtime-drawn expressions. The Fredoka font binary and any further approved art/surface assets remain unimported. Game Over remains intentionally unimplemented for the current untimed target-coverage mode.


## Pause overlay implementation slice

- `Assets/JT/Scripts/Runtime/Flow/PauseScreenLayout.cs` builds an original Pause overlay using the project's 390 × 844 layout coordinate system, raised indigo panel treatment, gold primary action, and blue secondary action.
- The canonical design package does not contain a dedicated Pause screen. This layout is an inferred extension of the approved visual language, not a claim that a Pause mockup was supplied.
- The full-screen dimmer receives raycasts, preventing board or HUD interaction underneath the modal.
- Resume delegates to `ScreenFlowController.ResumeGameplay()`; Restart Level delegates to `RestartLevel()`; Home delegates to `ShowHome()`.
- Home navigation preserves the current `PuzzleSession` and leaves gameplay paused. Returning through Play resumes the existing incomplete session; a completed session reopens its completion overlay.
- The Pause layout is attached automatically to the configured Pause CanvasGroup. No scene or prefab YAML is generated.

### Pause overlay verification checklist (Unity Editor required)

- Assign a full-screen Pause CanvasGroup under the persistent Canvas to `ScreenFlowController.pauseModal`.
- Confirm the Pause panel is initially hidden; the controller owns its CanvasGroup visibility.
- Open Pause from the gameplay HUD and Android Back. Confirm the dimmer blocks board dragging and HUD controls.
- Resume returns to the same board state and restores piece dragging and hint interaction.
- Restart Level clears placements and regenerates the current level according to the existing restart contract; the pause modal closes.
- Home returns to Home without destroying or regenerating the active session. Selecting Play resumes the same incomplete session.
- Press Android Back while Pause is open; it resumes gameplay rather than navigating Home.
- Check the overlay at 390 × 844 and at narrow/short portrait aspect ratios. Confirm no action buttons are clipped.
- This source-only checklist is not evidence of a Unity compile, PlayMode test, or device test.


## Secondary screen source implementation

- `SecondaryScreenLayout.cs` attaches to the configured Daily, Ranks, and Shop primary-screen CanvasGroups, plus the Settings modal CanvasGroup, and builds responsive 390 × 844 presentation scaffolds.
- Daily shows the current calendar month, but does not claim that daily puzzle generation, shared daily seeds, or streak persistence are implemented. Its Play action is deliberately shown as unavailable.
- Ranks does not display fabricated sample users or scores. Today and All Time buttons open the native GPGS timeframe UI once the service and Play Console resource are configured.
- Shop presents Hints ×5 only; Bomb and Swap are intentionally omitted by the current product decision. Remove Ads opens its own modal.
- Settings identifies Sound, Music, and Vibration as unavailable until their runtime services exist.
- `RemoveAdsLayout.cs` provides a blocking modal and close action. Purchase and restore are deliberately disabled; no price, transaction, entitlement, or ad-removal effect is claimed.
- All layouts attach to configured CanvasGroups; they do not create scene/prefab YAML. Secondary layout content refits when the screen or host dimensions change.

### Secondary screen verification

- Assign full-screen CanvasGroups for Daily, Ranks, Shop, Settings, and Remove Ads under the persistent Canvas; Settings and Remove Ads are modal overlays.
- Open Daily, Ranks, and Shop from Home; verify Back returns Home without regenerating or clearing the current puzzle session. Open Settings from Home and verify Close/Back returns to the previous owner screen.
- From Shop, open Remove Ads and verify the modal blocks Shop input; Close returns to Shop.
- Confirm Ranks opens native GPGS Daily/All Time UI after configuration; no fabricated leaderboard names/scores are rendered by the game. Separately verify inventory, purchase, Daily streak, and audio-preference persistence.
- Verify layout at 390 × 844 and narrow/short portrait dimensions.
- These are source-level acceptance checks only; Unity import, compilation, and runtime tests remain pending.


## Android Back action adapter

`AndroidBackNavigationRelay` is a small Unity-facing receiver with no compile-time dependency on the Input System package. Place it on the persistent GameRoot, assign the ScreenFlowController (or allow singleton resolution), and connect the Input System PlayerInput Back action's performed UnityEvent to `OnBackPerformed()`. The exact physical Android Back binding must be validated against the Input System package version and on-device behavior; the source does not hardcode an unverified control path.

### Home screen visual pass (Railey avatar and pals)

- `HomeScreenLayout` now uses the real Railey avatar (`Presentation/RaileyAvatarView.cs`): the blank-face figure picture `Assets/JT/Resources/Branding/railey_blank.png` plus a drawn face (eyes, brows, cheeks, mouth, sparkles). It breathes, blinks, and hops when tapped. If the picture is missing, a plain head is drawn and a warning is logged.
- `Presentation/FaceSprites.cs` bakes the small procedural sprites (eyes, arcs, mouths, stars, glow, rounded boxes) at runtime, so no extra art files are needed.
- The block-character pals have faces, arms and feet; the nav buttons and crown are drawn from sprites instead of font glyphs.
- Title reads "Railey's / Jigsaw Blocks / P U Z Z L E". Layout matches `ai/design/level-mode-screens/Home.dc.html` at 390 × 844.
- Source-authored only: not compiled, not run in Unity, not checked on device. Unity will create the `.meta` files for the new script and PNG on import; commit them afterwards. If the PNG imports with a non-default texture type, `Resources.Load<Texture2D>` still works.

### Secondary screens visual pass (Daily, Ranks, Shop)

- `SecondaryScreenLayout` now shows the design's HOME / DAILY / RANKS / SHOP bottom bar on Daily, Ranks and Shop (not on the Settings modal). The bar raises `HomePressed`, `DailyPressed`, `RanksPressed`, `ShopPressed`; `ScreenFlowController` routes them through the existing `ShowHome/ShowDaily/ShowRanks/ShowShop`.
- Shop uses a faced block icon (`Presentation/BlockFaceView.cs`) for Hints ×5, with Remove ads centered on the second row. Bomb and Swap are omitted from the runtime layout. Hints are connected to the local coin inventory and purchase flow.
- Daily no longer paints earlier days green, because no daily history exists; only today is highlighted. The streak card's block faces are decorative.
- The balance chip moved to the top right with a drawn coin and shows "—" until an economy exists.
- Source-authored only: not compiled, not run in Unity, not checked on device.

### Dialog visual pass (Level Complete, Pause, Remove Ads)

- Level Complete: the real Railey (`RaileyAvatarView`, cheer mood) sits on the panel's top edge as in `Complete.dc.html`; the stars and coin are drawn sprites (`FaceSprites.Star5`, `Ellipse`), and Next level is the gold button with dark text and a shadow. Normal completion awards +25 coins; Hard completion displays +25 plus the collected coin-cell bonus.
- Pause: Railey (thinking) peeks over the panel. The design has no Pause screen, so this stays an inferred extension.
- Remove Ads: the no-ads icon is drawn (ring, slash, "ADS") instead of a font glyph. Purchase and restore remain disabled.
- Game Over: `Flow/GameOverLayout.cs` builds the modal from `GameOver.dc.html` (sad Railey on the panel edge, message, Play again, Home) and attaches to the configured Game Over CanvasGroup. Play again routes to `RetryAfterGameOver`, Home to `ShowHome`. The design's score and best lines are left out because no score system exists; `SetMessage` sets the text under the title. The current untimed mode never opens it (rules 10-11 above); it is ready for a future mode with a real failure condition.
- Hard dialog: `Flow/HardDialogLayout.cs` builds `HardDialog.dc.html` (cheering Railey, red HARD LEVEL title, hint line, green Let's go) and attaches to the Hard dialog CanvasGroup. Let's go starts the scheduled Hard session through `PuzzleGameFlow.StartHardMode()`. The dialog is opened by `ScreenFlowController.NextLevel()` when the upcoming progression level is a multiple of ten; the Inspector context menu remains available for QA.
- Source-authored only: not compiled, not run in Unity, not checked on device.

### Gameplay HUD pass

- `Flow/GameplayHudLayout.cs` builds the Block Pals HUD from `Main.dc.html` at runtime: blue header panel with Railey, LEVEL N and balance in an inset box, round pause button; progress strip with four nodes and a drawn reward chest; Remove ads tab; hint button with count badge; banner reservation. It also moves `BoardViewport` and `PieceTray` to the design's heights.
- `MockupHudController` (`useRaileyHud`, default on) builds it in `OnEnable`, hides the plain controls and takes over its fields, so the existing scene needs no regeneration and the scene builder is unchanged. The balance shows the existing currency text; no economy was added.
- Source-authored only: not compiled, not run in Unity, not checked on device.

### Home redesign (light theme, jigsaw identity)

- Approved design: `Home.dc.html` + `JigsawMascot.dc.html` (copied to `ai/design/level-mode-screens/`). Light aqua gradients, ink text, orange accents; Railey wears a teal puzzle cap; the hero is a freestyle cluster of faced blocks with a subtle 44 px background grid; Ranks/Shop/Settings are jigsaw-piece navigation tiles; the balance chip binds the live persisted currency.
- `HomeScreenLayout` rebuilt to match. New sprites in `FaceSprites`: `Fade` (vertical alpha gradient) and `Jigsaw` (piece with tabs). Block pieces fuse their cells with square connectors and a darker underside.
- Source-authored only: not compiled, not run in Unity, not checked on device.

### Light theme pass (all screens)

- Secondary screens (Daily, Ranks, Shop, Settings, shop confirmation), Level Complete, Pause, Remove Ads, Game Over, Hard dialog and the gameplay HUD now use the light theme from the design: aqua background, white cards, ink text `#12404F`, orange primary buttons, teal controls.
- Gameplay: `GameplayHudLayout` replaces the legacy scene background with the light aqua base plus top-glow/bottom-shade layers and styles the tray at runtime; `MockupHudController` node colours are orange / teal. `BoardView.silhouetteLook` (default on) draws the target as a fused flat silhouette with no grid. `PieceView` always draws a face (`BlockFaceView.AddFace`) on its first cell unless a face sprite is assigned; the face kind is stable per piece id.
- Because the scene asset stores serialized defaults, these overrides are applied at runtime; no scene regeneration is needed.
- Source-authored only: not compiled, not run in Unity, not checked on device.

- Fused blocks: `FaceSprites.CornerBox` gives a flat tile with per-corner rounding. `PieceView` and the target silhouette in `BoardView` cover their full pitch and round only outer convex corners, so each polyomino and the target read as single solid shapes (no per-cell rounding or gaps). Not compiled or run in Unity.

### Restart/retry failure handling

- Restart and Game Over retry close their modal and resume gameplay only when `PuzzleGameFlow` confirms the durable reset or level regeneration succeeded.
- If the save fails, the current modal remains visible and gameplay stays paused; the player cannot continue on a session that differs from the durable profile.
- The standalone HUD fallback applies the same success gate when no `ScreenFlowController` is present.
- Verification pending: force a save failure from Pause → Restart and Game Over → Retry; confirm each overlay remains visible and the board remains non-interactive. Then restore storage and retry successfully.


### Durable Level Complete presentation

- Result UI is gated by `PuzzleGameFlow.IsCompletionPersisted`, not merely `IsCurrentLevelComplete`. The latter describes the in-memory board and can be true when the completion save failed.
- Startup restoration, Home → Play, and the completion event handler all use the durable gate and share one completion-modal configuration path.
- A completion-save failure leaves the board paused and suppresses celebration/reward UI. Back/Pause remains available for recovery; closing Pause cannot resume the unsaved completed board.
- Verification pending: test normal, Hard, and Daily completion; force completion-save failure; navigate Home and back; relaunch from a completed durable snapshot; verify one overlay and one reward only.


### Next-level and Daily-exit transition guards

- `ScreenFlowController.NextLevel` closes Level Complete only when `PuzzleGameFlow.GenerateNextLevel` reports that the next session and its durable active-level state are ready.
- The standalone HUD fallback follows the same result check and keeps its current UI open on failure.
- Hard 30 catch-up now pre-generates the suspended normal level before the profile is switched back from Hard to normal progression. A failed generation leaves the Hard completion and suspended save intact.
- Daily → endless restoration returns success/failure. Home → Play does not change screens if the previous endless/Hard session could not be restored.
- Verification pending: force generation failure during Hard 30 return; force save failure during normal next-level activation; fail Daily exit restoration; confirm the completion/home UI remains coherent and retry succeeds after recovery.

- Hard-session restoration is staged before replacing the active in-memory mode. If a corrupted Hard snapshot cannot be reset durably, the previous Daily session remains intact and the failed Daily → endless navigation is aborted.

### Corrupt placement snapshot recovery

- Invalid normal, Hard, Daily, and suspended-normal snapshots are detected independently by their owning progression mode. Profile normalization retains malformed arrays until the corresponding mode can save a repair; it no longer silently clears them during load.
- A normal snapshot that cannot be replayed is cleared through `ResetInvalidNormalPlacements`; Daily recovery replaces only the Daily snapshot; Hard recovery clears only the Hard snapshot through `ResetInvalidHardPlacements`. Each repair is saved before the recovered session is presented and preserves the other modes' snapshots.
- Suspended-normal restoration stages an empty placement set when its saved array is malformed, then clears the suspended state only in the same successful save. If persistence fails, the completed Hard catch-up and original suspended snapshot remain available for retry.
- Verification pending: run the new `GameProgressionTests` cases for null/duplicate/blank/negative/oversized entries, cross-mode isolation, and failed repair writes; then verify normal, Hard, Daily, and Hard 30 catch-up recovery in Unity Editor.

### Unsupported or unreadable profile files

- Profile loading now applies version-1 JSON over initialized defaults so omitted legacy fields keep their declared defaults.
- If neither primary nor backup can be loaded under the supported schema, the runtime blocks writes and preserves both original files instead of replacing an unsupported profile with a new default profile.
- A supported backup remains recoverable when the primary uses a newer/unsupported schema; the next successful save replaces the primary without rotating it over the known-good backup.
- Verification pending: run the schema/missing-field `GameProgressionTests` cases and confirm the primary/backup files remain unchanged or recover as expected.


### Progression identity and metadata validation

- Hard 30 catch-up entry rejects contradictory catch-up/current-Hard/suspended-state metadata rather than silently replacing it.
- Suspended progression preflight and restore require a coherent Hard 30 session and a valid suspended normal identity (level above 30, nonzero seed). Rejection is read-only; persisted snapshots remain available for diagnosis/recovery.
- Normal/Hard level-switch APIs also refuse to clear orphaned catch-up or suspended metadata; only the dedicated successful suspended-progress restore can consume that snapshot.
- Startup checks progression metadata coherence before presenting a puzzle. An inconsistent profile is held with input disabled and a preservation status message instead of starting a potentially mismatched mode.
- Initialization does not synthesize default level/seed identity values when catch-up or suspended metadata is present; malformed identities remain visible to the startup guard rather than being silently converted into a different session.
- PuzzleGameFlow records normal and Hard completion through seed-aware progression methods. Both level number and seed must still identify the active session before rewards or completion flags are persisted.
- Normal completion no longer accepts a mismatched active level. Existing idempotent reward handling and save-failure rollback remain in place.
- Startup rejects a completed active session without its matching normal/Hard reward watermark, and rejects a Hard reward watermark that is not zero or a multiple of ten. Hard completion writes enforce the same invariant.
- Source-authored only; Unity compilation, EditMode/PlayMode execution, and device verification remain pending.

### Daily metadata integrity

- Daily entry now performs a durable metadata preflight before generating or presenting the challenge. If history or the active Daily snapshot is inconsistent, repair is isolated to Daily-owned fields; a failed save prevents entry and restores the original metadata.
- Completion history is canonicalized by retaining valid unique `yyyy-MM-dd` dates in ascending order and deriving `lastDailyCompletedDate` from the latest retained entry.
- Invalid active Daily metadata (bad date/seed pairing, completed date still marked active, or malformed placements) is cleared transactionally. Endless and Hard snapshots remain untouched.
- Daily completion reward writes reject incoherent history or active-run metadata.
- Unity compilation and EditMode/PlayMode execution remain pending.

### Daily lifecycle recovery

- Daily entry now repairs Daily metadata before the screen controller checks whether today's challenge is already complete. The flow-level entry point retains its own preflight for non-UI callers.
- A saved empty Daily board is treated as an existing snapshot, not as a missing snapshot. Restoring it does not trigger unnecessary rewrites.
- Daily completion persistence failure keeps the complete board and active snapshot. Re-entering the same Daily challenge restores that board and retries the atomic completion/reward write; duplicate completion attempts cannot award coins twice. A complete-but-unsaved board cannot be resumed through the Pause modal; Restart and Home remain available, and the Daily snapshot survives navigation.
- Daily snapshot reads/writes validate the date-derived seed and completion-history consistency. A malformed history cannot be overwritten by an ordinary placement save.

### Daily UTC rollover and live calendar refresh

- Daily identity, completion history, and streak calculations use UTC date keys. The date changes at UTC midnight, independently of the device's local timezone.
- If an unfinished Daily run remains active across midnight, it remains tied to its original date and seed until the player starts the new day's challenge. The new challenge does not replay the old placements; its snapshot replaces the old one only after the new snapshot is durably saved.
- A stale completion callback cannot reward the previous date after the active snapshot has moved to the new date.
- ScreenFlowController.LateUpdate compares the UTC date key and refreshes the Home/Daily calendar once when it changes. This also catches date rollover after the application resumes from background without per-frame calendar rebuilding.
- EditMode regression coverage includes UTC year rollover, leap-day seed stability, streak expiry, new-day snapshot replacement, and rejection of stale previous-day completion.


### Daily generation determinism and compatibility

- Daily seed derivation is culture-independent FNV-1a over the explicit `jt-daily-generator-v1-yyyyMMdd` namespace. It avoids `string.GetHashCode()`; the zero hash is mapped to seed 1 because zero denotes an unset save identity.
- The normal puzzle generator owns a local xorshift32 PRNG seeded from the supplied integer. Daily generation does not depend on Unity's global random stream, wall-clock time, locale, or device state.
- Daily mode deliberately supplies fixed generation settings (3–5 pieces, 2–4 cells per piece, 8×8 board, 40 attempts, 100,000 solver nodes) rather than using Inspector-tunable normal progression settings. Solver traversal uses sorted target coordinates and ordered piece/shape arrays.
- The generated level carries `PuzzleGenerator.CurrentGeneratorVersion` (currently 1). The Daily seed namespace is separately versioned. Any future Daily generation algorithm or settings change must bump the Daily namespace/version; this changes the date-derived seed, invalidating an old active Daily snapshot through the existing date/seed coherence check while leaving completed-date history intact.
- The determinism guarantee is scoped to the same date, namespace, fixed settings, and compatible generator/solver build. It does not promise identical output across deliberately different generation versions.
- Regression coverage now checks full target/piece/shape/witness equality across generator recreation and differing Unity random states, plus culture-invariant and golden Daily seed behavior. Unity test execution remains pending.


### Daily generation reliability

- A 20-date EditMode sweep now exercises date-derived seeds across 2024–2026, including leap day and UTC year boundaries. Every result must be solver-validated and have a complete witness matching the ordered pieces.
- A constrained solver-budget test verifies bounded failure returns no partial level or witness.
- Runtime failure handling distinguishes Daily from normal generation and logs the Daily date, deterministic seed, generator version, and failure reason. It leaves the current in-memory session/mode and Daily persistence untouched and does not fall back to another seed.
- Unity EditMode execution remains pending; the new coverage has not yet been run in the Editor.


### Daily calendar and UTC presentation audit

- The Daily calendar is a Sunday-first, seven-column month grid. Day placement is calculated by the pure `DailyCalendarDateUtility`; leap-month lengths continue to come from `DateTime.DaysInMonth`, and the 31 reusable day tiles are hidden or reactivated as month lengths change.
- The month heading includes month, year, and an explicit UTC marker. The streak card is labelled `Daily streak · UTC`; its message distinguishes a streak already maintained today from one that still needs today's puzzle.
- Incoming Daily screen dates are normalized as UTC calendar dates without converting an unspecified/local-kind value across a timezone boundary. The authoritative date supplied by progression remains the UTC date.
- ScreenFlowController checks the UTC date key in `LateUpdate` and refreshes the Daily state only when it changes. This avoids per-frame calendar reconstruction and catches up after a paused/backgrounded app resumes.
- EditMode coverage checks Sunday-first cell positions, leap-day placement, six-row bounds, invalid day rejection, UTC date-kind normalization, and the once-per-date-key rollover comparison used by ScreenFlowController. Unity Editor execution remains pending.

### Daily completion and calendar refresh ordering

- Daily completion is committed through `GameProgression.RecordDailyCompletion`; completion date, one-time reward, and active Daily snapshot clearing are saved together.
- The progression `Changed` event is raised only after the durable profile write succeeds. The screen controller's existing `Changed` subscription calls `RefreshCurrency`, which also refreshes the Home and Daily completion indicators from progression state.
- A failed save rolls the staged completion fields back and emits no `Changed` event, so the calendar and Play Today button cannot display an unsaved completion. A retry after storage recovers persists once and emits one refresh; duplicate retries are rejected without another notification.
- The failed-save gameplay status distinguishes Daily from endless progression: Daily instructs the player to return Home and reopen Daily to retry. Restart is still available as an explicit reset of the Daily board, not as a completion-save retry.
- EditMode coverage verifies notification ordering against the on-disk profile, no notification on failed save, and no duplicate notification. Unity Editor execution remains pending.

## Daily completion result and calendar return

- `PuzzleGameFlow.HandleLevelCompleted` commits the Daily completion transaction before raising `LevelCompleted`. A failed profile write leaves the completed board in gameplay, pauses interaction, and shows recovery guidance; the success modal is not raised.
- `ScreenFlowController.HandleLevelCompleted` independently requires `IsCompletionPersisted` before configuring or opening the result modal. The Daily variant displays `DAILY COMPLETE!`, `+25`, and `Back to Daily`.
- The result action is guarded again at navigation time: it only routes to the Daily calendar when the active mode is Daily and completion is still durably recorded. The calendar refresh reads saved completion history; it does not grant currency.
- Android Back intentionally cannot dismiss a terminal completion modal. The explicit Daily result action is the route to the calendar, preventing a completed board from being left hidden beneath an unrelated screen.
- EditMode coverage exercises the Daily return predicate and checks the Daily-specific result label, action, and +25 display. Unity execution remains pending.


### Daily calendar state ownership and rollover

- `ScreenFlowController` is the single UTC rollover authority. It supplies the Daily layout with one complete snapshot: normalized UTC date, streak, completed dates for that month, and today's completion flag.
- `SecondaryScreenLayout.SetDailyChallengeState` applies that snapshot atomically. If the supplied year/month changes while the layout is built, it repositions/reuses the day tiles and hides dates outside the new month before refreshing markers, streak copy, and Play Today state.
- The layout no longer advances its own date in `Update`. That removed a partial-refresh path which could change the highlighted day while retaining yesterday's completed-date list or streak until the controller's later callback.
- Play Today is disabled and relabelled COMPLETED only when the controller's persisted completion flag says today's UTC date is complete. Green calendar tiles come only from the persisted completed-date array; future dates remain unmarked.
- Added presentation-level EditMode coverage for completed markers, available/completed Play Today states, streak messaging, and a month transition. Unity execution remains pending.


### Home Daily card rollover ownership

- The Home card no longer polls UTC independently or resets its progress to `0/40` on its own. `ScreenFlowController.RefreshDailyChallenge` now passes the same UTC date and persisted completed-today state to the Home card that it sends to the Daily calendar.
- `HomeScreenLayout.SetDailyProgress` applies the date badge and progress together. This prevents a new-day badge from appearing with stale completion progress between independent UI update loops.
- EditMode coverage checks the Home card's date/progress snapshot across a month transition. Unity execution remains pending.
