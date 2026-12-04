# Phase 3.1 — Contrast Triage

Date: 2026-12-04

## Latest Play Mode audit

The latest user-reported follow-up audit inspected 48 buttons and 137 text labels and reported **0 findings**. This follows the audit-precision changes that skip inactive labels for contrast estimates and skip sprite-backed ancestor Images whose tint does not reveal texture luminance. The owner also confirmed the full TestRunner passed after those changes.

The contrast checker compares `Text.color` against the nearest opaque ancestor `Image.color`. It does not sample sprite texture pixels or account for overlapping sibling graphics. Treat its ratio as a diagnostic estimate, not a rendered-pixel measurement.

## Source-backed findings and fixes

The following source-backed color issues were corrected:

| UI | Issue | Change |
| --- | --- | --- |
| Daily / Ranks / Shop bottom navigation | Active gold text on brown selected pill measured 3.88:1 | Active label now uses `PanelSurface` cream, giving sufficient contrast against the brown pill. |
| Ranks / All Time tab | Initial near-white label on pale cream face measured 1.09:1 | Unselected label now uses `Muted` brown. Selected state remains light text on brown. |
| Level Complete title and reward | Orange text on cream panel measured 2.82:1 | Text changed to darker `#A84A10`. |
| Hard dialog confirmation | White text on green button measured 1.52:1 | Text changed to dark green `#14532D`. |

EditMode assertions were added for the navigation, All Time tab, Level Complete title/reward, and Hard dialog confirmation contrast states.

## Audit precision follow-up

The contrast pass now evaluates only active-in-hierarchy labels. Inactive screens and hidden legacy HUD labels remain included in touch-target and layout-overflow checks, but do not produce contrast findings while they are not rendered. The contrast pass also skips ancestor Images with a Sprite assigned because `Image.color` is a tint and does not describe the sprite texture's actual pixel luminance. Dedicated EditMode tests cover both behaviors.

## Findings that are not reliable visual failures

- `GameplayScreen/ProgressStrip/ProgressNode_0/LevelNumber`, `GameplayScreen/HintButton/Label`, and `GameplayScreen/HintButton/HintCount` were reported in the legacy serialized HUD hierarchy. `MockupHudController.AdoptRaileyHud()` hides these controls and replaces them with the runtime Railey HUD. They are now excluded from contrast estimates while inactive.
- `GameplayScreen/RaileyHud/Bottom/AutoPlayButton/Label` is white text over a dark procedural sprite. Sprite-backed ancestors are now excluded from tint-only contrast estimates.
- `HomeScreen/.../DailyCard/Date/MonthText` was reported against a white-tinted ancestor Image. If that Image has a Sprite assigned, the updated audit skips it; otherwise the remaining solid-color estimate still requires visual confirmation.

## Latest verification — 2026-12-04

Owner-reported Play Mode output:

    [UI Accessibility] Audit complete: 48 buttons, 137 text labels, 0 findings.

Owner also reports the full Unity TestRunner passed after the audit precision changes. This is recorded as user-confirmed Unity verification.

## Remaining visual checks

- Inspect all generated screens and modals at the approved 390 × 844 reference size.
- Check narrow and short portrait layouts, especially Daily streak content and modal fit.
- Review rendered contrast where sprite textures, shadows, overlays, or layered graphics are involved; the automated tint-based checker intentionally does not claim to measure these pixels.
- Verify touch feel and focus/navigation on actual target devices when device QA resumes.

The zero-finding automated report and passing TestRunner do not constitute screenshot, device, Android build, or release certification.
