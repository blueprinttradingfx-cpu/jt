# Phase 1 — Unity Scene Integration Checklist

Status: documented; Unity Editor work pending.

Use the exact hierarchy and Inspector assignment table in [Unity Scene Integration](unity-scene-integration.md).

## Repository-side preparation

- [x] Central CanvasGroup navigation and modal stack.
- [x] Runtime Home, Pause, Complete, Daily, Ranks, Shop, and Settings compositions. Remove Ads composition was later deleted.
- [x] Session-preserving pause/Home navigation.
- [x] Input-System-independent Android Back relay.
- [x] Scene hierarchy and Inspector wiring specification.

## Unity Editor tasks

- [ ] Open the project in Unity 6000.6.5f1 and wait for script compilation.
- [ ] Run **Tools → Railey's Jiga Cats → Create First Playable Scene**; inspect the generated `JT_FirstPlayable.unity` and `PieceView.prefab`.
- [ ] Run **Tools → Railey's Jiga Cats → Validate First Playable Scene**; resolve all errors and review warnings.
- [ ] If the menu command is unavailable or fails, use [Unity Scene Integration](unity-scene-integration.md) as the manual fallback and record the Console error.
- [ ] Confirm the Input System package is installed; replace the logged StandaloneInputModule fallback with InputSystemUIInputModule if necessary.
- [ ] Create/assign PlayerInput Back action and connect the relay as documented.
- [ ] Confirm Editor import and compilation.
- [ ] Confirm valid/invalid drag, snapping, no rotation, exact completion, and deterministic regeneration.
- [ ] Confirm pause/resume/restart/Home-preserve/resume behavior.
- [ ] Confirm secondary screen and nested modal restoration.
- [x] Confirm active blocking modals (Pause, Hard Dialog, Settings, and result overlays) preserve modal-stack pause ownership. Remove Ads is retired.
- [ ] Confirm Back on physical Android device.
- [ ] Capture reference-size and narrow/short portrait screenshots.
- [ ] Produce Android build and record result.

## Exit criteria

Do not mark the scene integration complete until all required references are assigned, Unity compiles, the first playable passes the Play Mode smoke tests, and physical Android Back behavior is verified on-device. The repository contains the Editor scene-builder source, not a generated Unity scene or prefab; those assets must be created by running the menu command in Unity.
