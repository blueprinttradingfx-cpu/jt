# Copy and Localization Audit

**Project:** Railey's Jiga Cats Puzzle  
**Repository:** `blueprinttradingfx-cpu/jt`  
**Branch:** `main`  
**Audit type:** Source inspection; no Unity execution or visual QA performed

## 1. Executive result

The active Home title uses the approved **Railey's / Jiga Cats / Puzzle** identity. Runtime gameplay and modal copy generally follows the current cat-themed presentation, and generated labels are routed through the English source-copy localization layer.

One customer-facing product inconsistency remains release-blocking: the current runtime still advertises **Remove Ads** in the gameplay HUD and Shop, labels it a **one-time purchase**, and describes removal of banners/pop-ups. The approved launch direction is an ad-free build with the Remove Ads IAP deferred/removed and Monetization Phase E skipped. Since the shipped build is not intended to contain ads or this purchase, these controls and claims must be removed from the release UI rather than presented as a disconnected store feature.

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

### P0 — Remove Ads offer conflicts with the approved launch product

Source locations:
- `Assets/JT/Scripts/Runtime/Flow/GameplayHudLayout.cs`: builds the No Ads/ADS tab in the gameplay HUD.
- `Assets/JT/Scripts/Runtime/Flow/MockupHudController.cs`: wires that tab to `OpenRemoveAds`.
- `Assets/JT/Scripts/Runtime/Flow/SecondaryScreenLayout.cs`: Shop creates a `Remove ads` card with `One-time purchase` and `VIEW`.
- `Assets/JT/Scripts/Runtime/Flow/RemoveAdsLayout.cs`: modal says `Play without banners and pop-ups. One-time purchase.`, followed by `STORE NOT CONNECTED` and `Restore purchase (unavailable)`.
- `Assets/JT/Scripts/Runtime/Flow/ScreenFlowController.cs`: retains a Remove Ads modal route.

The disabled store controls avoid granting a fake purchase, but the surrounding copy still implies that ads exist and that a paid ad-removal product is planned for this release. That is inconsistent with the approved ad-free launch and Phase E exclusion.

**Required resolution before release:** remove the No Ads tab, Shop card, and customer-facing Remove Ads modal entry point from the active runtime UI. Keep ad and billing SDKs absent. Any dead code/serialized scene references can be cleaned up separately, without introducing ads or billing.

### P1 — Leaderboard reset explanation is overly technical and provider-dependent

`SecondaryScreenLayout.BuildRanks` currently tells players: `Today resets at midnight UTC−7 year-round`. This is implementation detail, not useful player-facing copy, and its exact reset semantics should be confirmed against the configured Google Play Games leaderboard resource and selected plugin. The native Today/All Time controls can remain; avoid promising a reset timezone in the UI unless it has been verified end to end.

The Ranks screen also says players must sign in with Google Play Games. This is acceptable only after the plugin and leaderboard resource are configured; until then, the status must remain an honest unavailable/setup message and must not imply that the service is live.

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
- [ ] Verify Google Play Games Today reset semantics against the actual configured resource; simplify or remove the timezone claim.
- [ ] Verify all leaderboard authentication/error statuses are understandable and accurately describe setup state.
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
