# Phase 3.1 — Contrast Triage

Date: 2026-12-04

## Latest Play Mode audit

The user-reported audit inspected 48 buttons and 137 text labels and reported 12 estimated contrast findings. Touch-target warnings and text truncation warnings remained at zero.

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

## Findings that are not reliable visual failures

- `GameplayScreen/ProgressStrip/ProgressNode_0/LevelNumber`, `GameplayScreen/HintButton/Label`, and `GameplayScreen/HintButton/HintCount` are in the legacy serialized HUD hierarchy. `MockupHudController.AdoptRaileyHud()` hides the legacy controls and replaces them with the runtime Railey HUD. The audit intentionally includes inactive descendants, so these hidden legacy labels are still reported.
- `GameplayScreen/RaileyHud/Bottom/AutoPlayButton/Label` is white text over a dark procedural sprite. The sprite texture carries the dark plank appearance while the Image tint remains white; comparing tint values alone is not meaningful.
- `HomeScreen/.../DailyCard/Date/MonthText` is reported against a white-tinted ancestor Image. The actual sprite/background pixels need visual inspection before changing its text color.

## Verification still required

1. Run Unity TestRunner after pulling the contrast changes.
2. Re-run the Play Mode accessibility audit.
3. Visually inspect the Home month label and any remaining visible text on device/Game view. Do not recolor sprite-backed UI based only on Image tint values.
4. Confirm no regression to the approved visual design.

This source review and test coverage do not constitute Unity runtime, screenshot, device, or release certification.
