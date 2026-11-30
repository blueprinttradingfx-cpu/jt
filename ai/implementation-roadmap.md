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

Status: local deterministic daily mode, one-time reward, calendar history, and streak persistence committed; Unity Editor verification pending.

- [x] Generate one deterministic daily puzzle from a UTC date key using a stable FNV-1a seed hash and the existing solver-validated generator.
- [x] Keep daily runs separate from endless level/seed/placement persistence; returning to Play restores the saved endless puzzle.
- [x] Persist completed UTC date keys and the latest completion date in the versioned local profile.
- [x] Award 25 coins once per UTC date; repeat completion attempts do not grant another reward.
- [x] Calculate streaks from consecutive saved UTC completion dates; a missed day resets the active streak.
- [x] Render the current UTC month from actual saved completion records and disable Play Today after completion.
- Local-only date handling is not server-grade anti-cheat. A user can manipulate the device clock; a trusted backend would be required to prevent that.

Acceptance:
- [ ] Same UTC date produces identical daily level data across launches and time zones.
- [ ] Daily completion does not increment endless level progression, XP, or overwrite its saved placements.
- [ ] A daily reward can be claimed once per date, including after app relaunch.
- [ ] Streak increments only for consecutive UTC dates and resets after a missed date.
- [ ] Calendar and streak UI reflect persisted records, never fabricated history.
- [ ] Completing today's challenge returns to the Daily screen; replay is disabled for that UTC date.

## Phase D — Power-up inventory and Shop

Status: persistent inventory, overflow-safe Swap/Hint soft-currency transactions, tray-only Swap action, Shop purchase UI/confirmation, and controller-level Swap/Hint activation entry points are implemented. Bomb's official Shop copy confirms a 3×3 clear effect, but targeting and piece-removal semantics remain undefined; its card remains visible but cannot be purchased. The approved gameplay HUD only includes Hint, so Swap activation exposure remains a product decision. Unity verification is still required. See `ai/phase-d-power-up-rules.md`.

- [x] Add backward-compatible saved inventory for Swap, Bomb, and Hints (legacy saves initialize new counts to zero).
- [x] Add save-aware purchase and consume operations for supported Swap and Hint inventory; reject Bomb purchase/consumption until its gameplay action exists.
- [x] Wire Shop cards to official prices (Swap 120, Bomb 200, Hints ×5 150 coins), inventory counts, confirmation, insufficient-funds feedback, and saved purchases.
- [x] Implement Swap as a tray-only shuffle of unplaced pieces; placed board pieces remain untouched and orientation is unchanged.
- [x] Implement atomic soft-currency purchases with confirmation, insufficient-funds feedback, and updated balances.
- [x] Hints ×5 grants five hint charges.
- [x] Keep Remove Ads separate from coin purchases; its existing modal remains a future store integration point.
- [x] Expose controller-level activation entry points for Swap and Hint; keep the official HUD layout unchanged.
- [x] Implement Swap and Hint eligibility checks and consume inventory only after their gameplay actions succeed.
- [x] Guard Shop inventory grants against integer overflow; invalid and unaffordable purchases do not mutate the profile.
- [x] Keep the official Bomb card copy/price visible but disable purchase until its gameplay action is implemented.
- [ ] Decide where/how Swap activation is exposed in-game without changing the approved HUD layout. The official Main mockup currently contains only the Hint control.
- [ ] Define Bomb targeting, 3×3 boundary behavior, and whole-piece versus partial-cell removal; then implement and validate it against exact target coverage.

Acceptance:
- [ ] Inventory counts persist and cannot become negative.
- [x] Hint and Swap are consumed only after their gameplay actions succeed; failed profile saves roll back the inventory/currency mutation.
- [ ] Bomb consumption remains disabled until its complete gameplay action exists.
- [ ] Insufficient coins do not alter inventory or balance.
- [x] Purchases are committed as one saved profile mutation; failed saves roll back in-memory balance and inventory.
- [ ] Verify purchase persistence and no duplicate grants across relaunch in Unity.
- [ ] All actions preserve fixed piece orientation and exact-completion rules.
- [ ] Bomb cannot be purchased or consumed until its complete gameplay behavior is implemented.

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

Status: official Hard mockup evidence extracted to `ai/phase-g-hard-mode-rules.md`; implementation remains blocked on unresolved hit and coin-cell semantics.

- [x] Extract confirmed rules from `Hard.dc.html`, `HardDialog.dc.html`, and the design README.
- [x] Record unresolved mechanics and implementation constraints before coding.
- [ ] Define what counts as a hit and how multi-hit target cells interact with placement and exact coverage.
- [ ] Define coin-cell placement, collection, and reward semantics.
- [ ] Define Hard completion and any genuine failure/retry condition.
- [ ] Keep Hard mode isolated from the existing untimed target-coverage mode; do not show Game Over without an approved failure condition.
- [ ] Implement domain rules and solver validation before wiring the Hard HUD.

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
