# Phase I — Release gate

Status: **deferred until Phases A–H are feature-complete and all external integrations are configured.** Do not create routine APK iterations during feature implementation. This checklist is the final release acceptance sequence.

## 1. Source and project integrity

- [ ] Confirm the release candidate is on `main` and record the exact commit SHA.
- [ ] Open the project with the agreed Unity Editor version (`6000.5.1f1`, unless deliberately upgraded).
- [ ] Resolve package manifest and lockfile changes deliberately; confirm uGUI and Input System versions.
- [ ] Confirm every new C# script has Unity-generated metadata and no hand-authored scene/prefab YAML or `.meta` files were introduced.
- [ ] Review console errors and warnings; classify any accepted third-party warnings.
- [ ] Confirm no credentials, signing keys, private service tokens, or production secrets are committed.

## 2. Automated and Editor verification

- [ ] Run all EditMode tests, including domain/generator, progression persistence, daily challenge, Hint economy, Hard mode, UI transition, button-feedback behavior, completion-modal and dynamic modal-message localization, localization/accessibility, independent audio-channel routing, `SecondaryScreenLayoutDesignTests` for Settings, Daily, Ranks, Shop offers, and Shop confirmation/Back behavior, `HomeScreenLayoutDesignTests` for the UTC Daily card, and `GameplayHudLayoutDesignTests` for the light aqua gameplay backdrop, and `ModalScreenLayoutDesignTests` for Level Complete, Hard Dialog, Game Over, Remove Ads, and Pause composition/actions.
- [ ] Run all PlayMode tests and smoke-test generated UI, drag/drop, screen/modal navigation, pause/resume, restart, and completion.
- [ ] Verify normal, Daily, and Hard sessions remain isolated and deterministic under their documented rules.
- [ ] Verify local-save migration, backup recovery, interrupted writes, duplicate reward protection, and relaunch restoration.
- [ ] Verify reduced-motion mode suppresses decorative scale/fade animation without changing input or gameplay.
- [ ] Compare each production screen at 390 × 844 and at narrow/short portrait dimensions against the official mockups.

## 3. Android build and device QA

- [ ] Confirm application ID, version name/code, minimum/target API levels, orientation, scripting backend, architecture, and stripping settings.
- [ ] Build a signed release candidate only after Editor verification is green.
- [ ] Test physical touch, drag/drop edge cases, multi-touch cancellation, Android Back, safe areas, rotation policy, app pause/resume, and process death.
- [ ] Test low-memory relaunch and save recovery.
- [ ] Test sound/music preference behavior, interruption, background/foreground lifecycle, and vibration capability.
- [ ] Check frame pacing, memory use, startup time, UI scaling, and thermal behavior on representative low/mid/high-tier devices.

## 4. Monetization and online service QA (only if enabled)

- [ ] Complete Phase E provider, consent, billing, entitlement, and store-sandbox acceptance before enabling ads or purchases.
- [ ] Complete Phase F ranking/identity/privacy and server-validation acceptance before showing live ranks.
- [ ] Test offline, timeout, retry, duplicate callbacks/submissions, account changes, restore, and provider outage behavior.
- [ ] Ensure test placements/test products are removed from production configuration and production IDs are not exposed in public docs.

## 5. Store and privacy readiness

- [ ] Finalize store title, description, screenshots, icon, feature graphic, and content rating.
- [ ] Publish and verify the privacy policy URL and contact details.
- [ ] Complete Google Play Data safety, ads declaration, target audience/age, content rating, and app access declarations accurately.
- [ ] Verify permission minimization and disclose any collected/shared data from enabled SDKs.
- [ ] Confirm purchase descriptions, pricing, restore behavior, and ad disclosures match actual app behavior.
- [ ] Review crash reporting/analytics disclosures and retention if those SDKs are added.

## 6. Release decision

- [ ] All critical acceptance items pass; remaining known issues are documented and approved.
- [ ] Archive the tested APK/AAB, symbols, build logs, test report, and source commit SHA.
- [ ] Rollout plan and rollback/disable procedure are documented.
- [ ] No feature is described as live if it remains a placeholder or local-only implementation.

**Release is blocked** if Unity compile/tests fail, puzzle completion/reward state is inconsistent, save migration is unsafe, store declarations do not match SDK behavior, or an enabled purchase/ad/leaderboard path cannot be verified end to end.