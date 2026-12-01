# Secondary Screens — Current Verification Checklist

Status: source implementation updated to the current screen designs; Unity Editor verification is pending.

The canonical visual references are the 390 × 844 designs in `ai/design/level-mode-screens/`. The older Phase 1 scaffold checklist is superseded by this document and the current runtime behavior.

## Scene setup

Assign full-screen CanvasGroups under the persistent Canvas to Daily, Ranks, and Shop primary screens, plus Settings and Remove Ads modal groups in `ScreenFlowController`. The controller attaches the corresponding layout components automatically.

## Daily

- [ ] Daily opens from Home and the bottom navigation; Back returns to Home.
- [ ] Header title reads Daily and the calendar month uses UTC.
- [ ] The seven-column calendar has no weekday header and matches the mockup's 390 × 844 positions.
- [ ] Completed dates, today's state, and streak reflect persisted progression data.
- [ ] The calendar and Home Daily card refresh across UTC day/month boundaries.
- [ ] Play Today starts the deterministic daily challenge; it is disabled after today's completion.
- [ ] Completing a Daily challenge records the UTC date once and the result action returns to Daily.

## Ranks

- [ ] Ranks opens from Home and the bottom navigation; Back returns to Home.
- [ ] Today and All Time controls open the matching native GPGS leaderboard timeframe for the configured single leaderboard resource.
- [ ] Today follows Google's UTC−7 year-round reset; All Time is lifetime.
- [ ] A successful normal completion submits its level only after the profile write succeeds.
- [ ] Failed saves, Daily Challenge completions, and Hard-mode completions do not submit scores.
- [ ] Authentication failure and offline score submission failure do not block local gameplay or rewards.
- [ ] No illustrative mockup names, ranks, or scores are presented as live player data.
- [ ] Verify native GPGS visibility/privacy behavior and tester-account access on an Android device.

## Shop

- [ ] Shop opens from Home and the bottom navigation; Back returns to Home.
- [ ] Only Hints ×5 and Remove Ads are shown. Swap and Bomb are absent.
- [ ] Hints ×5 costs 150 coins and grants five hints only after confirmation and a successful persisted purchase.
- [ ] Insufficient balance and save failures do not grant hints or mutate the balance.
- [ ] Hint inventory displays the current persisted count.
- [ ] Remove Ads opens the Remove Ads modal.
- [ ] Remove Ads purchase and Restore remain unavailable until billing/product configuration and entitlement verification exist.

## Settings

- [ ] Settings opens as a modal over its current owner screen, with no secondary-page header or bottom navigation.
- [ ] The centered card contains Sound, Music, Vibration, display-only English, and Close.
- [ ] Sound, Music, and Vibration changes persist on device.
- [ ] Sound and Music route independently to their respective opted-in AudioSource channels.
- [ ] Vibration is invoked only on supported mobile platforms when enabled.
- [ ] Close and Android Back dismiss Settings and restore the previous screen/modal.

## Shared behavior and responsive layout

- [ ] Opening any secondary screen preserves the active puzzle session.
- [ ] Modal dimmers block input beneath the modal and use the approved 45% teal treatment.
- [ ] Remove Ads opened over another modal restores the underlying modal when closed.
- [ ] All screens remain legible at 390 × 844 and narrow/short portrait sizes.
- [ ] Accessibility audit reports are reviewed in Unity; no critical touch-target, clipping, or contrast issues remain.

## Verification rule

Do not mark a check complete based only on source inspection. Run the relevant Unity compile, EditMode/PlayMode tests, and visual comparison. Current design regression tests include `SecondaryScreenLayoutDesignTests`, `HomeScreenLayoutDesignTests`, `GameplayHudLayoutDesignTests`, and `ModalScreenLayoutDesignTests` (Level Complete, Hard Dialog, Game Over, Remove Ads, and inferred Pause); execution remains pending.
