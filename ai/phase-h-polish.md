# Phase H — Art, audio, animation, and final polish

## Current implementation slice

Status: **runtime polish, localization-ready dynamic labels, accessibility diagnostics, font provenance, and independent audio-channel routing committed to `main`; Unity verification and production asset import remain pending.**

- `Assets/JT/Scripts/Runtime/Flow/UiButtonFeedback.cs` adds a small, unscaled-time press response to generated uGUI buttons.
- `ScreenFlowController.LateUpdate()` installs button feedback once, after all `Start()`-built layouts (including Remove Ads) have completed; dynamically created Shop confirmation buttons receive feedback immediately. `UiButtonFeedbackTests` covers inactive-button discovery, duplicate-install protection, interactable-only press feedback, and reduced-motion suppression.
- `CanvasGroupTransition` fades primary screens and modal groups over 0.16 seconds using unscaled time. Interactable/raycast ownership changes immediately so outgoing groups cannot intercept input.
- `UiTextCatalog` provides an English source-copy fallback and accepts a locale dictionary at runtime. `LocalizedUiText` binds generated uGUI labels to the catalog and refreshes them when the active translations change. Home, Gameplay HUD, Pause, Level Complete, Game Over, Hard dialog, Daily, Ranks, Shop, Settings, and Remove Ads generated label helpers now use this binding; no approved English copy or layout was changed.
- `UiTextCatalog.Format` and `LocalizedUiText.BindFormat` support culture-aware formatted templates with runtime arguments; malformed translated templates safely fall back to the English source template. Dynamic currency, level, progress, Hint count, Shop inventory/confirmation, Daily date/streak/action labels, and gameplay status/level labels now refresh through the catalog. Numeric board-cell labels remain numeric values, not translation keys. `UiTextCatalogTests` covers source fallback, missing/empty entries, live refresh, dynamic source replacement, reset notification, formatted arguments, and malformed-template fallback. `LevelCompleteLocalizationTests` covers Daily and Hard completion title/action/reward updates through the catalog. Dynamic Game Over and Hard-dialog message setters now rebind through `LocalizedUiText`; `DynamicModalMessageLocalizationTests` covers both. Unity test execution remains pending.
- `UiAccessibilityAudit` runs in Editor/development builds after screen initialization. It reports undersized buttons against a 44 × 44 reference-unit target (including effective transform scale), missing target graphics, interactive buttons excluded from keyboard/gamepad navigation, text that may be vertically truncated or extend horizontally beyond its container, and estimated text contrast against the nearest opaque parent Image. It is diagnostic-only and does not resize, recolor, or reconfigure controls. Contrast findings require visual confirmation because layered/composited backgrounds can differ from the nearest Image.
- `PieceDragController` plays a short 6% scale pop after a valid placement, using unscaled time and restoring the exact resting scale. Invalid drops do not animate as successful placements.
- `LevelCompleteLayout` animates the three reward stars in sequence with a restrained overshoot; `ScreenFlowController` triggers the celebration on a newly completed level.
- Pointer presses scale the button to 96%; keyboard/gamepad selection has a restrained 102.5% focus scale; submit feedback returns automatically.
- The component preserves each button's authored/runtime-built base scale, respects Button.interactable, and restores scale when disabled.
- `UiMotionPreferences.ReduceMotion` is a shared runtime switch. When enabled, button scaling, successful-placement pop, completion-star animation, and CanvasGroup fades are suppressed while the underlying UI and gameplay remain unchanged. The switch is not yet exposed in Settings or persisted; a user-facing accessibility control remains future work.
- This is presentation-only: it does not change click listeners, navigation, purchases, or gameplay state.

## Production asset inventory and import gates

- The Railey blank-face source image is already present at `Assets/JT/Resources/Branding/railey_blank.png` and is loaded by `RaileyAvatarView`. The facial expressions, stars, block-character faces, board cells, and many HUD ornaments are generated from original runtime sprite helpers (`FaceSprites`, `BlockFaceView`, `RoundedCellSpriteFactory`). These are implemented source graphics, not missing image files. No additional approved mascot/block character sprite pack or final board-skin asset is currently available in the repository; do not replace these with unrelated or unapproved artwork.
- No authored production sound/music clips or scene AudioSource assignments are present. `GameAudioService` and `AudioChannelSource` provide preference routing only. A regression fix now makes SoundEffect follow Sound and Music follow Music independently; `AudioChannelSourceTests` covers that behavior. Production clips, AudioSource assignments, listening QA, and final mix remain outstanding.
- Fredoka Medium 500, SemiBold 600, and Bold 700 plus the complete OFL notice are committed under `Assets/JT/Resources/Fonts/Fredoka/`. Generated uGUI labels now use `UiFont.Apply`: Normal selects Medium 500 and Bold selects Bold 700; `GetSemibold()` exposes 600 for mockup-specific hierarchy assignments. Serialized `displayFont` overrides remain supported. Unity-generated `.meta` files, import/runtime verification, explicit semibold assignments, and visual QA remain pending.

## Font provenance

The official mockups' Fredoka requirement now has verified static TTF instances for weights 500/600/700, committed under `Assets/JT/Resources/Fonts/Fredoka/` with the complete OFL 1.1 notice. `UiFont.Apply` routes generated labels to Medium 500 or Bold 700 and retains explicit serialized overrides; Semibold 600 is available for explicit hierarchy assignments. Unity import metadata, runtime loading, font metrics, and visual comparison remain unverified. See `ai/phase-h-font-provenance.md`.

## Remaining Phase H work

1. Open Unity 6000.6.5f1 and allow the committed Fredoka faces to import; commit Unity-generated `.meta` files. Verify Resources loading in Editor and Android, inspect serialized `displayFont` overrides, assign Semibold 600 only where the approved hierarchy calls for it, then compare typography against the official 390 × 844 mockups.
2. Import further mascot/block/board artwork only if the approved production asset pack is supplied. The current Railey base image is already integrated; other character/board details are procedurally drawn. Do not invent a final mascot redesign or substitute unrelated art.
3. Verify screen/modal transitions in Unity, including rapid navigation and nested-modal Back behavior. Navigation input now remains locked until all active CanvasGroup fades settle; the initial fades respect the shared reduced-motion switch.
4. Add approved/authored sound effects/music, create the production AudioSources, and attach `AudioChannelSource` with the correct channel. The routing logic is implemented and independently tested at source level. Audio generation was estimated but not started because the connected generation account currently has no credits; five SFX prompts and one 30-second instrumental music prompt are saved as MegaScenes drafts. The initial asset set is estimated at 9 credits (re-estimate before generation). See `ai/phase-h-audio-asset-spec.md` for draft links, prompts, and Unity import/QA requirements. Do not present placeholder sound as final audio.
5. Review remaining static copy and locale-specific date/number formatting in Unity. Dynamic runtime labels use formatted templates and the current system culture; locale selection, an explicit CultureInfo, and persisted locale remain deferred until the supported language set and UX are approved.
6. Review accessibility audit findings in Unity, verify actual text wrapping/scaling and contrast, then adjust only where the official mockups permit. Keep the 44 × 44 target as an audit threshold; do not silently resize controls.

## Verification

- [ ] Unity 6000.6.5f1 compile after importing the new scripts/assets.
- [ ] Verify button feedback on touch/mouse and keyboard/gamepad navigation, including `UiMotionPreferences.ReduceMotion = true`.
- [ ] Verify the placement pop occurs only after a valid drop and returns to the exact resting scale.
- [ ] Verify completion stars animate in sequence and reset correctly on repeated completions.
- [ ] Verify button scale restores after pointer exit, screen changes, and disable.
- [ ] Verify generated layout and existing button click routing are unchanged.
- [x] Add EditMode tests for immediate visible/hidden CanvasGroup state when reduced motion is enabled.
- [ ] Verify screen/modal fades do not leave hidden groups intercepting input, including rapid navigation, nested modals, and reduced-motion mode.
- [ ] Run `UiTransitionTests`, `UiButtonFeedbackTests`, `UiTextCatalogTests`, `LevelCompleteLocalizationTests`, `DynamicModalMessageLocalizationTests`, `UiAccessibilityAuditTests`, `AudioChannelSourceTests`, and the existing EditMode/PlayMode regression suites in Unity.
- [ ] Review `UiAccessibilityAudit` findings in the Editor, especially translated-label truncation/overflow; confirm contrast against actual composited backgrounds and approve any visual changes before applying them.
- [ ] Verify no feedback component is duplicated on repeated scene initialization.
- [ ] Run EditMode/PlayMode regression tests after the Phase H slice is complete.
- [ ] Compare all screens against the official 390 × 844 mockups.

No Unity compilation, runtime, accessibility, or device verification is claimed by the source commit alone.


## Fredoka static font integration

- Committed Fredoka Medium 500, SemiBold 600, and Bold 700 with the OFL notice under `Assets/JT/Resources/Fonts/Fredoka/`.
- `UiFont.Apply` routes generated uGUI labels to Medium 500 or Bold 700 while preserving explicit serialized font overrides; `GetSemibold()` exposes the 600 face for mockup-specific assignments.
- Unity-generated `.meta` files, font import/runtime verification, semibold hierarchy assignment, and 390 × 844 visual comparison remain pending.
