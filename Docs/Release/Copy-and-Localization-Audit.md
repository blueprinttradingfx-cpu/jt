# Copy and Localization Audit

**Project:** Railey's Jiga Cats Puzzle  
**Repository:** `blueprinttradingfx-cpu/jt`  
**Branch:** `main`  
**Audit type:** Source inspection; no Unity execution or visual QA performed

## 1. Executive result

The active Home title uses the approved **Railey's / Jiga Cats / Puzzle** identity. Runtime gameplay and modal copy generally follows the current cat-themed presentation, and generated labels are routed through the English source-copy localization layer.

The initial audit found a customer-facing mismatch: the runtime advertised **Remove Ads** in the gameplay HUD and Shop, described a **one-time purchase**, and promised banner/pop-up removal. This was subsequently resolved in source: the HUD control, Shop card, modal route/layout, purchase/restore copy, Editor scene-builder references, and stale scene objects were removed. The ad-free launch now exposes only the Hints ×5 Shop offer.

## 2. Brand and terminology

| Area | Source observation | Assessment |
|---|---|---|
| Home title | `Railey's`, `Jiga Cats`, `P U Z Z L E` | Matches approved product identity |
| Pause branding | `RAILEY'S JIGA CATS` | Matches approved product identity |
| Level completion | `ALL CATS PURRING!`, `DAILY COMPLETE!`, `HARD COMPLETE!` | Consistent cat-themed voice and mode naming |
| Gameplay modes | Normal progression, Hard milestone levels, Daily Challenge | Use these names consistently; do not introduce an unapproved mode selector |
| Removed mechanics | Runtime Shop source contains no Swap or Bomb offers | Correct; retain removal |
| Legacy design references | Earlier Jigsaw Blocks / Block Pals terms remain in historical mockups and design notes | Reference/history only; not active customer-facing copy |

Historical mockups and decision records should not be bulk-renamed merely to remove old terminology. Active runtime UI and current setup instructions are the authority for the shipped brand.

## 3. Customer-facing copy findings

### P0 — Resolved: obsolete Remove Ads offer removed

Source locations:
- Former source: `GameplayHudLayout.cs` built the No Ads/ADS tab; that builder was removed.
- Former source: `MockupHudController.cs` wired the tab to `OpenRemoveAds`; that event/action was removed.
- Former source: `SecondaryScreenLayout.cs` created a Remove Ads Shop card; the current Shop contains only Hints ×5.
- Former source: `RemoveAdsLayout.cs` displayed purchase/restore placeholders; the class and its `.meta` file were deleted.
- Former source: `ScreenFlowController.cs` exposed a Remove Ads modal route; the enum, field, route, stack wiring, and transition handling were removed.

The disabled store controls avoid granting a fake purchase, but the surrounding copy still implies that ads exist and that a paid ad-removal product is planned for this release. That is inconsistent with the approved ad-free launch and Phase E exclusion.

**Implementation result:** removed the No Ads HUD tab, Shop card, modal route/layout, purchase/restore copy, Editor scene-builder references, and obsolete scene GameObjects/CanvasGroup. The Hint purchase flow is preserved. No ad or billing SDK was added.

### P1 — Leaderboard copy and provider readiness

**Resolved in source:** `SecondaryScreenLayout.BuildRanks` now describes the ranking metric and the Today / All Time views without asserting a player-facing reset timezone. The static helper copy says rankings are provided by Google Play Games; it no longer tells players to sign in before the provider is configured. The existing status callback remains responsible for reporting missing component, missing leaderboard ID, unavailable plugin, and authentication failures.

The internal Phase F contract still selects the provider's native Daily timeframe; the app does not calculate or promise a local reset boundary. Confirm the configured resource and actual native timeframe behavior after plugin installation and Android verification.

### P2 — English source copy and localization readiness

- `UiTextCatalog` provides an English source-copy fallback and accepts a runtime translation dictionary.
- Generated screen labels and dynamic formatted values use `LocalizedUiText.Bind` / `BindFormat` in the inspected runtime paths.
- Settings displays `Language: English`; it is intentionally display-only.
- No additional approved language set, bundled translation catalog, locale selector, locale persistence, or culture-selection policy was found in the inspected source.

**Assessment:** English-only is the current supported product state. The translation infrastructure is localization-ready, but it is not evidence that the app is translated. Do not expose a functional language selector or claim multilingual support until translations, culture policy, and QA are approved.

## 4. Copy quality and consistency checklist

- [x] Current Home product title matches Railey's Jiga Cats Puzzle.
- [x] Pause branding uses Jiga Cats naming.
- [x] Active gameplay labels distinguish Daily Challenge and Hard mode.
- [x] Removed Swap/Bomb offers are absent from the runtime Shop builder.
- [x] Dynamic generated UI text uses the localization binding layer in the inspected screens.
- [x] Settings identifies English as the current display language without implying a working selector.
- [x] Removed the active Remove Ads HUD tab, Shop card, modal route, purchase/restore copy, and layout class. The ad-free launch does not advertise banners or a paid ad-removal product.
- [x] Removed the unverified reset-timezone promise from player-facing Ranks copy; the native provider timeframe remains the source of truth.
- [ ] Verify all leaderboard authentication/error statuses are understandable and accurately describe setup state after the plugin and leaderboard resource are configured.
- [ ] Run text clipping, wrapping, and contrast checks in Unity at 390 × 844 and narrow/short portrait sizes.
- [ ] Review final store title, short description, full description, and screenshots after store assets and owner-provided listing inputs exist.

## 5. Localization QA requirements

When additional languages are approved:
1. Define supported locales and fallback order.
2. Define the culture used for dates, month names, numbers, and currency formatting.
3. Supply reviewed translations for all source-copy keys, including dynamic status/error messages.
4. Test text expansion, truncation, line wrapping, button fit, and accessibility contrast on narrow portrait layouts.
5. Verify translation dictionary replacement refreshes already-visible labels and formatted values.
6. Do not translate product identifiers, save keys, enum values, leaderboard IDs, or other stable machine identifiers.

## 6. Verification boundary

This audit began as a source inspection. The follow-up implementation removed the obsolete Remove Ads UI and route, retained the Hint purchase flow, and updated regression tests and active documentation. Unity compilation, EditMode/PlayMode execution, runtime screenshots, and device rendering remain unverified after these changes. The existing test suite includes Shop, leaderboard, modal, and localization coverage, but its latest execution must be performed in the agreed Unity Editor.

Phase 2 remains skipped. Phase 3 Editor verification remains pending. GPGS plugin installation/configuration remains deferred until the owner installs the plugin. Android build/signing/device QA remains deferred.


## 7. Settings persistence and leaderboard failure messaging — 2026-12-05

### Settings behavior

The Settings modal loads Sound, Music, and Vibration from the persisted GameProgression profile. Each toggle immediately attempts to save the complete preference snapshot. If persistence fails, the progression model retains/restores its prior values and ScreenFlowController resets the visible toggles to those values.

**Known UX limitation:** the rollback is currently silent. The player sees the toggle return to its prior state but receives no explicit explanation that the preference could not be saved. This is truthful state behavior, but the failure feedback could be clearer. Do not claim a preference was saved unless the write succeeds. A future UI change may add a concise, accessible status message; no new Settings control was introduced in this audit.

### Leaderboard failure states

The player-facing status messages were revised to avoid exposing Inspector/component setup instructions:
- Missing service component: “Leaderboards are unavailable right now. Please try again later.”
- Missing leaderboard ID: “Leaderboards are not available yet. Please try again later.”
- Provider unavailable: “Google Play Games is unavailable right now. Please try again later.”
- Sign-in failure: asks the player to check their Google Play Games account and retry.
- Native leaderboard UI/API unavailable: gives a neutral retry message.
- Open failure: gives a neutral retry message.

The provider still logs diagnostic detail for developers. Score submission failure remains a developer warning only; it does not block or reverse locally persisted completion. Automatic authentication failure at startup is also logged, while a player receives a status message when they request the leaderboard. No provider API behavior or plugin dependency was changed.

### Verification boundary

These are source-level copy changes. Verify the messages against actual plugin failure callbacks and device behavior after GPGS installation. Settings persistence failure feedback remains a documented UX limitation. Unity compile, EditMode/PlayMode execution, and visual QA remain pending.


## 8. Audio and haptics behavior — 2026-12-05

The source path was traced from persisted preferences to runtime playback and successful placement feedback:

- `GameProgression.Awake` ensures a `GameAudioService` and `SoundDirector` exist at runtime, then applies the loaded Sound/Music preferences.
- Separate SoundEffect and Music AudioSources are registered through `AudioChannelSource`; the two persisted toggles independently mute their respective channels.
- Procedural SFX/music sample generation runs on a worker task; Unity AudioClip creation and playback occur on the main thread. Render failure is logged and does not own or mutate gameplay state.
- Haptics are requested only after a successful placement save and are gated by the persisted Vibration preference, mobile platform status, and `SystemInfo.supportsVibration`. Unsupported devices skip the request.
- Application pause persists progression and cancels an active drag; focus loss also cancels an active drag and restores its last committed placement.

**Remaining QA:** listen to every cue and the loop, test loop seam/levels/overlap/repeated cues, independently toggle Sound and Music, and verify interruption/background/foreground behavior and haptics on physical Android devices. The audio director does not implement an explicit app-focus/pause audio policy; confirm Unity/platform behavior on-device. The haptic implementation uses basic `Handheld.Vibrate()`, not custom intensity/pattern controls.

This is a source-path audit only. It does not establish audible quality, Android device support, or successful Unity execution. The Settings save-failure rollback remains silent and is documented as a known UX limitation.
