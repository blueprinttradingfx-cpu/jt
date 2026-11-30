# Implementation roadmap — Railey's Jigsaw Blocks Puzzle

This roadmap turns the approved screen package into working game systems. The official mockups remain the visual acceptance source; gameplay behavior must remain consistent with the fixed-orientation, translation-only polyomino rules.

## Delivery policy

- Implement in vertical slices: domain/service logic, runtime wiring, UI state, then Editor acceptance checks.
- Keep the Unity Editor and physical-device build out of the frequent development loop. Use Editor compile/runtime checks as features land; perform Android build/device QA once the planned feature set is integrated.
- Do not represent a placeholder as a live service, inventory item, purchase, leaderboard, or daily streak.
- Do not add SDKs/packages or commit credentials without an explicit provider decision and license/configuration review.
- Keep all changes on `main` unless the user explicitly requests another branch.
- Do not hand-author Unity scene/prefab YAML or `.meta` files. Let Unity generate metadata for new scripts/assets.

## Phase A — Player progression and local persistence

Status: first source implementation committed; Editor verification pending.

- Versioned local profile JSON with a recoverable backup.
- Persist current level and deterministic seed.
- Persist incomplete piece placements and restore them on relaunch.
- Persist completed-level state and avoid duplicate completion rewards.
- Track completed levels and experience.
- Award 25 coins per newly completed level.
- Give one starting hint; consume free hints first, then charge 10 coins per hint.
- Persist audio/haptic preference values for the Settings phase.
- Expose live coin and hint values to the HUD and navigation screens.

Acceptance:
- [ ] Fresh profile starts with the configured default level/seed, 655 coins, and one hint.
- [ ] Completing a level awards 25 coins and 10 XP exactly once.
- [ ] Next Level advances the saved level and seed only after generation succeeds.
- [ ] Restart clears placements but keeps the same level/seed.
- [ ] Relaunch restores a partially completed board exactly.
- [ ] Relaunch after completion returns to the completed result without a second reward.
- [ ] Free hints are consumed before coins; later hints cost 10 coins.
- [ ] An unreadable primary save recovers from the backup where possible.

## Phase B — Settings and accessibility

Status: source implementation committed; Unity Editor verification and production audio-source wiring pending.

- [x] Replace the Settings placeholder with real Sound, Music, and Vibration controls.
- [x] Persist preferences through the profile service.
- [x] Route opted-in AudioSources through a lightweight sound/music channel service.
- [x] Trigger placement haptics through the platform adapter when enabled.
- [ ] Add production sound/music clips and attach AudioChannelSource to the authored AudioSources.
- [ ] Verify settings behavior in Unity Editor; verify vibration during final device QA.
- Add safe defaults and handle platforms without vibration support.
- Add a reset-preferences action only if the official design supports it.
- See `ai/phase-b-settings-verification.md`.

Acceptance:
- [ ] Each control changes its preference immediately and survives relaunch.
- [ ] Sound and music can be controlled independently.
- [ ] Vibration requests are gated by the saved setting and platform capability.
- [ ] No setting claims to work until its runtime adapter is connected.

## Phase C — Daily Challenge

- Generate one deterministic daily puzzle from a date key in UTC so all players receive the same daily seed.
- Keep daily puzzle state separate from endless level progression.
- Persist daily completion, claim state, last completed date, and streak.
- Award a daily completion reward once per UTC date.
- Make missed days reset the streak; same-day repeat launches must not award twice.
- Show calendar history only from actual saved completion records.
- Define behavior when the system clock changes; local-only mode cannot provide server-grade anti-cheat.

Acceptance:
- [ ] Same UTC date produces identical daily level data.
- [ ] Daily completion does not increment endless level progression.
- [ ] A daily reward can be claimed once per date.
- [ ] Streak increments only for consecutive UTC dates.
- [ ] Calendar and streak UI reflect persisted records, never fabricated history.

## Phase D — Power-up inventory and Shop

- Add saved inventory for Swap, Bomb, and Hints.
- Implement each item as an atomic gameplay action with explicit eligibility and failure feedback.
- Swap must not rotate or flip pieces; it can only change the ordering/positions of unplaced tray pieces.
- Bomb behavior must be finalized against the approved gameplay design before implementation; it must never silently violate exact target coverage or corrupt committed placements.
- Hints ×5 grants five hint charges.
- Soft-currency purchases deduct coins and grant inventory atomically.
- Add purchase confirmation, insufficient-funds state, and updated balances.
- Keep Remove Ads as a separate real-money entitlement, not a coin purchase.

Acceptance:
- [ ] Inventory counts persist and cannot become negative.
- [ ] A power-up is consumed only after its action succeeds.
- [ ] Insufficient coins do not alter inventory or balance.
- [ ] Restart/relaunch cannot duplicate a purchase or power-up grant.
- [ ] All actions preserve fixed piece orientation and exact-completion rules.

## Phase E — Monetization

Requires provider and account configuration before SDK integration.

- Integrate a banner ad in the reserved placement.
- Add optional rewarded ads for a clearly disclosed reward.
- Add Remove Ads purchase and Restore Purchases.
- Verify purchase receipts/entitlements through the selected store/provider; never unlock from a client-only button press.
- Persist entitlement state and handle offline/pending/failed transactions.
- Respect consent, age, privacy, and store policy requirements.

Acceptance:
- [ ] Ads appear only in approved placements and are suppressed by a verified Remove Ads entitlement.
- [ ] Rewarded ads grant a reward only after a verified reward callback.
- [ ] Purchase and restore work with store test accounts.
- [ ] No real-money purchase can be triggered by a placeholder control.

## Phase F — Ranks / leaderboard

Requires selection of an online leaderboard provider and account/authentication approach.

- Submit only validated completed-level records.
- Define the ranking metric, tie-breaking, season/reset policy, and player display name.
- Support offline/error/empty states.
- Never ship fabricated player identities or scores.
- Protect score submission against trivial client-side tampering to the extent supported by the chosen service.

Acceptance:
- [ ] Real provider data populates Today and All Time views.
- [ ] Empty, offline, loading, and error states are distinct.
- [ ] Player identity/privacy settings are respected.
- [ ] No local mock score is presented as a global ranking.

## Phase G — Hard mode and remaining mockup states

- Extract exact rules from `Hard.dc.html`, `Progress.dc.html`, and `HardDialog.dc.html` before implementation.
- Keep Hard mode isolated from the existing untimed target-coverage mode.
- Define its scoring/failure/completion conditions before showing Game Over.
- Do not invent timers, move limits, coin-cell rules, or other mechanics without recording the decision.

## Phase H — Art, audio, animation, and final polish

- Import final licensed/original Fredoka font assets and approved art.
- Replace remaining procedural placeholders with production assets.
- Add authored UI transitions, piece feedback, completion celebration, and restrained haptics/audio.
- Add localization-ready string handling and accessibility checks.
- Compare each screen against the official 390 × 844 mockups.

## Phase I — Release gate (deferred until feature-complete)

- Unity Editor compile and full EditMode/PlayMode regression suite.
- Android build using the final package/settings configuration.
- Physical-device touch, safe-area, lifecycle, audio, ad, purchase, and persistence checks.
- Store listing, privacy policy, data safety, consent, and release configuration.
- No APK iteration is required for routine feature implementation; Android validation is performed as a consolidated release gate.
