# Phase 1 — Unity Scene Integration Checklist

Status: documented; Unity Editor work pending.

Use the exact hierarchy and Inspector assignment table in [Unity Scene Integration](unity-scene-integration.md).

## Repository-side preparation

- [x] Central CanvasGroup navigation and modal stack.
- [x] Runtime Home, Pause, Complete, Daily, Ranks, Shop, Settings, and Remove Ads compositions.
- [x] Session-preserving pause/Home navigation.
- [x] Input-System-independent Android Back relay.
- [x] Scene hierarchy and Inspector wiring specification.

## Unity Editor tasks

- [ ] Open the project in Unity 6000.5.1f1 and wait for script compilation.
- [ ] Run **Tools → JigaBlox → Create First Playable Scene**; inspect the generated `JT_FirstPlayable.unity` and `PieceView.prefab`.
- [ ] Confirm the Input System package is installed; replace the logged StandaloneInputModule fallback with InputSystemUIInputModule if necessary.
- [ ] Create/assign PlayerInput Back action and connect the relay as documented.
- [ ] Create the first playable scene in Unity 6000.5.1f1 only if the builder cannot run, following the manual hierarchy.
- [ ] Create persistent GameRoot and add PuzzleGameFlow, PuzzleLevelPresenter, ScreenFlowController, MockupHudController, and AndroidBackNavigationRelay.
- [ ] Create root Canvas and full-screen CanvasGroup siblings for all primary screens and modal screens.
- [ ] Set Canvas Scaler reference to 390 × 844; add SafeAreaFitter to GameplayScreen/SafeAreaRoot.
- [ ] Create BoardRoot, BoardViewportFitter, BoardCoordinateAdapter, PieceTrayLayout, and PieceView prefab.
- [ ] Assign every required reference in PuzzleLevelPresenter.
- [ ] Assign all CanvasGroups and Game Flow in ScreenFlowController.
- [ ] Assign Game Flow and Screen Flow in MockupHudController.
- [ ] Configure EventSystem with InputSystemUIInputModule.
- [ ] Configure PlayerInput Back action and connect performed event to AndroidBackNavigationRelay.OnBackPerformed.
- [ ] Confirm Editor import and compilation.
- [ ] Confirm valid/invalid drag, snapping, no rotation, exact completion, and deterministic regeneration.
- [ ] Confirm pause/resume/restart/Home-preserve/resume behavior.
- [ ] Confirm secondary screen and nested modal restoration.
- [ ] Confirm Back on physical Android device.
- [ ] Capture reference-size and narrow/short portrait screenshots.
- [ ] Produce Android build and record result.

## Exit criteria

Do not mark the scene integration complete until all required references are assigned, Unity compiles, the first playable passes the Play Mode smoke tests, and physical Android Back behavior is verified on-device. The repository currently contains source and setup documentation, not a committed Unity scene or prefab.
