# Unity Scene Integration — Phase 1

Status: Editor bootstrap source, `JT_FirstPlayable.unity`, and `PieceView.prefab` are committed. Regenerate them only through the Unity Editor menu in `Assets/JT/Editor/README.md`; Unity must own scene/prefab serialization and `.meta` generation. The manual hierarchy below remains the expected result and fallback reference.

## 1. Scene and persistent ownership

Use one scene for the first playable. Keep state-owning components on stable GameObjects; do not put them on UI children that are rebuilt or hidden.

```text
GameRoot
├── PuzzleGameFlow
├── PuzzleLevelPresenter
├── MockupHudController
├── ScreenFlowController
└── AndroidBackNavigationRelay

Canvas (Screen Space - Overlay, GraphicRaycaster)
├── HomeScreen [CanvasGroup] → HomeScreenLayout
├── GameplayScreen [CanvasGroup]
│   ├── GameplayBackground
│   └── SafeAreaRoot [SafeAreaFitter] → GameplayHudLayout
├── DailyScreen [CanvasGroup] → SecondaryScreenLayout (Daily)
├── RanksScreen [CanvasGroup] → SecondaryScreenLayout (Ranks)
├── ShopScreen [CanvasGroup] → SecondaryScreenLayout (Shop)
├── PauseModal [CanvasGroup] → PauseScreenLayout
├── CompleteModal [CanvasGroup] → LevelCompleteLayout
├── GameOverModal [CanvasGroup] → GameOverLayout
├── HardDialogModal [CanvasGroup] → HardDialogLayout
├── SettingsModal [CanvasGroup] → SecondaryScreenLayout (Settings)
├── RemoveAdsModal [CanvasGroup] → RemoveAdsLayout
└── EventSystem [InputSystemUIInputModule]

PieceViewPrefab (separate prefab asset)
```

`HomeScreenLayout` and `SecondaryScreenLayout` create a nested `SafeAreaRoot` with `SafeAreaFitter` at runtime. Full-screen backgrounds/dimmers remain outside that root; the 390 × 844 content is fitted inside the device safe area. Gameplay's `SafeAreaRoot` is created by the scene builder. Settings and Shop-purchase dialogs use safe-area content roots. Other centered modal panels retain the 390 × 844 composition and must be checked against device safe areas during visual QA; their dimmers cover the full screen.

The runtime layout components for Home, Pause, Complete, Daily, Ranks, Shop, Settings, and Remove Ads are attached automatically by `ScreenFlowController` when the corresponding configured CanvasGroup has a RectTransform. Do not add a second copy unless intentionally configuring a component before play.

The EventSystem must use the Input System UI module matching the package version Unity installs. The drag controller uses uGUI EventSystem pointer interfaces; do not add a second competing input path.

## 2. Canvas and screen groups

- Canvas: Screen Space - Overlay, with a `GraphicRaycaster` component.
- EventSystem: one active EventSystem with `InputSystemUIInputModule`; remove any duplicate legacy StandaloneInputModule.
- Canvas Scaler: Scale With Screen Size; reference resolution **390 × 844**; Match Width Or Height initially 0.5. Validate on narrow and short portrait devices.
- Each listed screen/modal group is a full-screen RectTransform with a CanvasGroup. Stretch anchors on all four sides and zero offsets.
- Keep screen groups as siblings under the Canvas so modal groups can be brought to the front.
- GameplayScreen owns the safe-area-constrained gameplay UI. Apply `SafeAreaFitter` to SafeAreaRoot, not to the full Canvas or individual controls.
- Do not nest Pause/Complete/Settings/Remove Ads inside GameplayScreen; they are sibling modal groups.
- The `ScreenFlowController` GameObject must remain active even while Home is shown.

## 3. GameRoot component assignments

### PuzzleLevelPresenter

Assign these references:

| Field | Scene object / asset |
|---|---|
| Board View | GameplayScreen / SafeAreaRoot / BoardViewport / BoardRoot |
| Coordinate Adapter | BoardCoordinateAdapter component on a stable GameRoot child or BoardViewport |
| Board Viewport Fitter | BoardViewportFitter component on BoardViewport; assign Viewport = BoardViewport RectTransform and Board View = BoardRoot |
| Tray Layout | PieceTrayLayout on PieceTray |
| Tray Root | PieceTray RectTransform |
| Piece Prefab | PieceView prefab asset |
| Canvas | Root Canvas |

BoardRoot must have a RectTransform and BoardView. Its target-cell container is created automatically if absent. Add `BoardCoordinateAdapter` to a stable GameRoot child (or another always-active object) and assign it to the presenter; the presenter supplies the generated BoardView at runtime. `BoardViewportFitter` belongs on BoardViewport and must reference BoardViewport plus BoardRoot. The cell prefab is optional; the procedural rounded-cell fallback is used when none is assigned.

PieceTray must have a RectTransform and PieceTrayLayout. The PieceView prefab must contain a RectTransform and the required visual component(s) expected by PieceView; its generated PieceDragController is attached at runtime. Do not manually add a second drag controller to instantiated pieces.

### PuzzleGameFlow

- Presenter: the PuzzleLevelPresenter above.
- Level Label: GameplayScreen's level Text, if using the authored HUD label.
- Status Label: optional status Text.
- Keep generation defaults unless deliberately tuning the domain generator.
- Starting level and seed are deterministic. The first level number is a display progression value; the seed drives procedural generation.

### ScreenFlowController

Assign:

| Field | CanvasGroup |
|---|---|
| Game Flow | GameRoot / PuzzleGameFlow |
| Initial Screen | Home |
| Home Screen | HomeScreen |
| Gameplay Screen | GameplayScreen |
| Daily Screen | DailyScreen |
| Ranks Screen | RanksScreen |
| Shop Screen | ShopScreen |
| Pause Modal | PauseModal |
| Complete Modal | CompleteModal |
| Game Over Modal | GameOverModal |
| Hard Dialog Modal | HardDialogModal |
| Settings Modal | SettingsModal |
| Remove Ads Modal | RemoveAdsModal |

The runtime controller owns visibility, raycast/interactable state, modal stacking, Back priority, and session pause transitions. Do not separately toggle these CanvasGroups from button OnClick events.

### MockupHudController

Assign Game Flow and Screen Flow. Connect the gameplay HUD's profile, pause, no-ads, hint, reward chest, restart, next-level, and optional resume controls. Assign the optional currency/progress labels and images. Keep purchase/profile/reward events unbound until their real services exist.

Avoid assigning a second pause panel to this component when using the central modal flow. The central PauseModal is the authoritative pause surface.

### AndroidBackNavigationRelay

Add this component to GameRoot and assign ScreenFlowController (or leave blank for singleton resolution).

**Preferred Input System route (optional while the legacy fallback remains enabled):** create an Input System action named **Back** in the project's PlayerInput actions:
- Action Type: Button.
- Binding: use the Android Back/Escape control supported by the installed Input System package and verify the binding on an Android device.
- Add PlayerInput to GameRoot and set its Behavior to **Invoke Unity Events**.
- In PlayerInput's Events list, expand the Back action's **performed** event and bind `GameRoot / AndroidBackNavigationRelay.OnBackPerformed()`.

The current project has `activeInputHandler: 2` (Both), and `ScreenFlowController` compiles its legacy Escape fallback. The checked-in scene currently contains `InputSystemUIInputModule` and `AndroidBackNavigationRelay`, but no PlayerInput Back action. The scene validator therefore emits a warning rather than an error when the legacy input fallback is enabled. Do not treat that warning as proof that the physical Android Back button works; verify it on-device when Phase 2 is resumed.

Do not guess the exact Android device control path from an editor-only test. Confirm that pressing the physical Android Back button triggers the action on a device. The relay deliberately has no compile-time Input System dependency, so the runtime assembly does not need a speculative package reference.

If PlayerInput's generated UnityEvent signature in the installed package does not expose a compatible no-argument persistent listener, use a tiny Input System-specific adapter in an assembly that references the package actually installed by Unity; call `OnBackPerformed()` from its `InputAction.performed` callback.

## 4. Navigation and session contract

- Home → Play: show Gameplay; start a session only if none exists. If an incomplete session exists, resume that same session.
- Gameplay → Pause: disable piece interaction and hint use; retain all placements.
- Pause → Resume: restore interaction without rebuilding the board.
- Pause → Restart: reset the same level/session seed and clear placements.
- Pause → Home: hide gameplay, preserve the incomplete session, and leave it paused. Home → Play resumes it.
- Gameplay → Complete: exact coverage raises one completion event and opens the terminal completion modal.
- Complete → Next Level: generate the next deterministic seed and advance the displayed level only after successful generation.
- Secondary screen → Back: return Home without clearing the current session.
- Settings and Remove Ads: modal overlays; closing restores the previous screen/modal.
- Android Back: close the top dismissible modal first; if no modal and Gameplay is active, open Pause; secondary primary screens return Home; Home remains the root.
- GameOver is reserved for a future mode with a real failure condition; it must not be used for the current untimed puzzle.

## 5. First Editor verification pass

Run **Tools → Railey's Jigsaw Blocks → Create First Playable Scene** first. The builder creates the scene, PieceView prefab, CanvasGroups, EventSystem, gameplay viewport/tray, and serialized references. Inspect its output against the hierarchy above before entering Play Mode.

1. Create the scene and hierarchy above. Add CanvasGroup to each screen/modal root.
2. Create the PieceView prefab in the Editor; assign its required UI components.
3. Assign all PuzzleLevelPresenter references. Check that BoardViewportFitter references the intended viewport and board.
4. Assign PuzzleGameFlow and ScreenFlowController references.
5. Assign MockupHudController references; ensure its pause/resume/restart/next-level buttons are not also wired to duplicate Inspector methods.
6. Add EventSystem with InputSystemUIInputModule and verify UI clicks and drag events.
7. Enter Play Mode. Confirm Home appears, Play opens a generated board, and 3–5 pieces are rendered.
8. Drag a piece: valid placement commits; invalid placement returns to tray; no rotation/flip is available.
9. Verify pause, resume, restart, Home/resume preservation, exact completion, and Next Level.
10. Verify Daily/Ranks/Shop navigation, Settings modal restoration, and Remove Ads modal restoration.
11. Test narrow and short portrait layouts, safe area, and the physical Android Back button.
12. Inspect Console for missing references, duplicate EventSystems, or layout errors.

## 6. Acceptance evidence to record

Do not mark this phase complete until the user has run it in Unity 6000.6.5f1 and supplied/confirmed:
- Unity import and compile result.
- Play Mode smoke-test result.
- 390 × 844 screenshot compared with the official design.
- Narrow/short portrait screenshot.
- Android Back test result on device.
- Android build result (when build tooling is configured).

This document is a wiring specification, not proof of a working Unity scene.