# First Playable Scene Builder

The first-playable scene is generated inside Unity so Unity owns scene, prefab, and metadata serialization.

## Requirements

- Unity Editor **6000.5.1f1**
- Initialize the repository as a Unity project first using [Unity Project Initialization](../../../ai/unity-project-initialization.md). The repository intentionally does not contain hand-authored ProjectSettings or a package manifest.
- Runtime scripts and assembly definitions must compile before the menu command is available.
- The Input System package is required for the intended input baseline. If `InputSystemUIInputModule` is not installed, the builder adds a temporary legacy StandaloneInputModule fallback and logs a warning; do not treat input setup as complete until the Input System module is installed.

## Generate

1. Complete [Unity Project Initialization](../../../ai/unity-project-initialization.md) if this repository has not yet been opened as a Unity project.
2. Open the project in Unity and wait for script compilation to finish.
3. Select **Tools → JigaBlox → Create First Playable Scene**.
4. Confirm the replacement prompt.
5. The builder creates:
   - `Assets/JT/Scenes/JT_FirstPlayable.unity`
   - `Assets/JT/Prefabs/PieceView.prefab`
6. Open the generated scene and inspect the hierarchy and serialized references.
7. Run **Tools → JigaBlox → Validate First Playable Scene**; resolve errors and review input-module warnings.
8. If the builder reported the fallback input module, install/enable the Input System package and replace the StandaloneInputModule with InputSystemUIInputModule.
9. Add/configure the PlayerInput Back action and connect its performed event to `GameRoot/AndroidBackNavigationRelay.OnBackPerformed()`, following [Unity Scene Integration](../../../ai/unity-scene-integration.md).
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
