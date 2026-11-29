# First Playable Scene Builder

The first-playable scene is generated inside Unity so Unity owns scene, prefab, and metadata serialization.

## Requirements

- Unity Editor **6000.5.1f1**
- Initialize the repository as a Unity project first using [Unity Project Initialization](../../../ai/unity-project-initialization.md). The repository intentionally does not contain hand-authored ProjectSettings or a package manifest.
- Runtime scripts and assembly definitions must compile before the menu command is available.
- The Input System package (`com.unity.inputsystem`) is required. The builder refuses to generate a scene when `InputSystemUIInputModule` is unavailable; it does not add a legacy `StandaloneInputModule` fallback.

## Generate

1. Complete [Unity Project Initialization](../../../ai/unity-project-initialization.md) if this repository has not yet been opened as a Unity project.
2. Open the project in Unity and wait for script compilation to finish.
3. Select **Tools → JigaBlox → Create First Playable Scene**.
4. Confirm the replacement prompt.
5. The builder creates:
   - `Assets/JT/Scenes/JT_FirstPlayable.unity`
   - `Assets/JT/Prefabs/PieceView.prefab`
6. Open the generated scene and inspect the hierarchy and serialized references.
7. Add a `PlayerInput` component to `GameRoot`, assign an Input Action Asset containing an action named `Back`, and set Behavior to **Invoke Unity Events**.
8. Connect the Back action's **Performed** event to `GameRoot/AndroidBackNavigationRelay.OnBackPerformed()`, following [Unity Scene Integration](../../../ai/unity-scene-integration.md).
9. Run **Tools → JigaBlox → Validate First Playable Scene**. The validator checks for the Input System UI module, rejects the legacy StandaloneInputModule, and checks that PlayerInput exposes a Back action. It reminds you to confirm the UnityEvent connection manually.
10. Add the generated scene to Build Profiles / Scenes In Build when preparing an Android build.

## What the builder wires

- Persistent GameRoot with PuzzleLevelPresenter, PuzzleGameFlow, ScreenFlowController, MockupHudController, BoardCoordinateAdapter, and AndroidBackNavigationRelay.
- Canvas, CanvasScaler (390 × 844), GraphicRaycaster, screen CanvasGroups, modal CanvasGroups, and EventSystem.
- Gameplay background, safe area, board viewport, BoardView, BoardViewportFitter, piece tray, PieceTrayLayout, four progress markers, basic HUD controls, and a PieceView prefab.
- Serialized references between presenter, game flow, screen flow, and HUD. The gameplay Remove Ads button opens the Remove Ads modal; restart remains available from Pause rather than an artificial debug button.
- Runtime layouts for Home, Pause, Complete, Daily, Ranks, Shop, Settings, and Remove Ads attach themselves to the configured CanvasGroups.

## Deliberate limitations

- This is a functional wiring scaffold, not a pixel-perfect recreation of the official mockups.
- Fredoka, mascot art, block character sprites, final board treatment, and polished HUD spacing still require approved art/font assets and visual QA.
- PlayerInput and physical Android Back binding are not generated because Input System package versions and UnityEvent serialization should be verified in the installed Editor.
- No billing, ads SDK, profile service, daily challenge service, leaderboard service, audio settings persistence, or power-up inventory is connected.
- Do not treat source creation as proof of Unity compilation or PlayMode success.

## Verification after generation

Follow [Phase 1 Scene Integration Checklist](../../../ai/phase-1-scene-integration-checklist.md). Record compile results, PlayMode smoke test, screenshots at 390 × 844 and narrow portrait, and physical Android Back behavior.
