# Phase 1 — Pause Overlay Verification

Status: source-authored; Unity Editor verification pending.

## Scope

Verify the Pause overlay and its three actions. The supplied design package has no dedicated Pause screen, so the runtime layout is an inferred extension of the current light aqua Jigsaw screen language.

## Scene setup

1. Create a full-screen Pause panel under the persistent Canvas.
2. Add a `CanvasGroup` to the panel and assign it to `ScreenFlowController.pauseModal`.
3. Keep the panel's RectTransform full-stretch to the Canvas. The controller attaches `PauseScreenLayout` automatically when the group has no layout component.
4. Do not add separate listeners to the generated Resume, Restart Level, or Home buttons; the layout emits events that are already bound by `ScreenFlowController`.

## Acceptance checks

- [ ] Pause button opens the overlay and pauses piece interaction.
- [ ] Android Back opens Pause from active Gameplay.
- [ ] Android Back while Pause is open resumes Gameplay.
- [ ] The dimmer blocks board and HUD pointer interaction.
- [ ] Resume restores the exact existing puzzle state.
- [ ] Restart Level clears placements and closes Pause without incrementing the level number.
- [ ] Home returns to Home while preserving the incomplete session in a paused state.
- [ ] Play after returning Home resumes that same incomplete session.
- [ ] A completed session cannot be paused or restarted through the Pause overlay.
- [ ] No duplicate Pause layout or duplicate button listeners appear after scene re-enable.
- [ ] Layout remains usable at the 390 × 844 reference size and narrower/shorter portrait sizes.

## Limitations

- Fredoka static faces 500/600/700 and the OFL notice are committed and wired through `UiFont`; Unity-generated `.meta` files, import checks, and visual verification remain pending.
- Mascot and decorative art are not part of this inferred Pause layout.
- No Unity import, compilation, EditMode/PlayMode test, Android build, or device verification has been performed.
