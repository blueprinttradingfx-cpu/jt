# Phase 1 — Secondary Screens Verification

Status: source-authored; Unity Editor verification pending.

## Scene setup

Assign full-screen CanvasGroups under the persistent Canvas to the Daily, Ranks, and Shop primary screen fields, plus Settings and Remove Ads modal fields in `ScreenFlowController`. The controller attaches the matching layout components automatically.

## Acceptance checks

- [ ] Daily, Ranks, and Shop open from their intended navigation actions.\n- [ ] Settings opens as a modal over its current owner screen.
- [ ] Daily, Ranks, and Shop Back buttons return to Home.\n- [ ] Settings Back closes the modal and restores its previous owner screen.
- [ ] Navigating to a secondary screen preserves the active puzzle session and pauses gameplay.
- [ ] Returning Home and selecting Play resumes the same incomplete session.
- [ ] Daily calendar uses the device's current month/day but does not imply a completed challenge or persistent streak.
- [ ] Daily Play Today is visibly unavailable until daily-run services exist.
- [ ] Ranks displays no fabricated player identities or scores.
- [ ] Shop power-up cards do not grant inventory or trigger purchases.
- [ ] Shop Remove Ads opens the Remove Ads modal.
- [ ] Remove Ads blocks the underlying screen; Close restores the previous screen.
- [ ] Purchase and Restore are unavailable until billing/product configuration is implemented.
- [ ] Settings clearly indicates that Sound, Music, and Vibration services are not connected.
- [ ] All screens remain legible at the 390 × 844 reference size and narrow/short portrait sizes.

## Known limitations

- These screens are UI scaffolds, not completed feature implementations.
- Fredoka font and final mascot/art assets remain pending.
- No Unity import, compilation, EditMode/PlayMode tests, Android build, or device verification has been performed.
