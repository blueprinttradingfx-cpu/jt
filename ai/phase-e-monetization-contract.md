# Phase E — Monetization integration contract

Status: **not integrated; provider/account and store configuration are prerequisites.** The current Remove Ads modal is presentation-only. The banner reservation is layout-only. Do not show an ad, grant a rewarded-ad reward, or claim an entitlement until a real provider callback has been verified.

## Decisions required before SDK integration

1. Ad provider and supported Unity package/version.
2. Publisher account and app approval status.
3. Google Play billing product ID for Remove Ads, localized price, and subscription-vs-one-time confirmation (the current design assumes a one-time purchase).
4. Rewarded-ad reward definition and amount; do not infer this from the banner reservation.
5. Consent/age/privacy approach and required disclosures.
6. Test-device IDs, test placement IDs, and production placement IDs.
7. Server-side receipt/entitlement verification approach, or an explicitly documented store-supported verification strategy.

## Required runtime contract

Implement provider-specific adapters behind game-owned interfaces; keep provider SDK types out of JT.Domain.

- Banner adapter: load/show only in the approved reserved placement; report loading, visible, unavailable, and error states; never cover the board, tray, Hint action, or safe-area controls.
- Rewarded adapter: expose availability and a single show operation; emit a reward event only after the SDK's verified reward callback. Closing early, load failure, cancellation, or an unverified callback grants nothing.
- Billing adapter: purchase and restore are asynchronous; expose pending/success/cancel/failure/unavailable states. A client button press is never proof of purchase.
- Entitlement service: persist the verified Remove Ads entitlement, re-check it after restore/reinstall where supported, and suppress every ad format when active.
- Offline behavior: retain a previously verified entitlement locally, but do not manufacture new purchase success while offline.
- Diagnostics: use test placements in development; never log receipt payloads, tokens, or personal data.

## Acceptance gate

- [ ] Provider/package versions and licensing reviewed.
- [ ] App/publisher account approved and production placement IDs configured outside source control.
- [ ] Banner placement tested against the official 390 × 844 mockups and safe areas.
- [ ] Rewarded-ad completion, early close, failure, and duplicate-callback cases tested.
- [ ] Remove Ads purchase, pending, cancel, failure, restore, reinstall, and offline cases tested with store sandbox accounts.
- [ ] Verified entitlement suppresses banner and rewarded placements consistently.
- [ ] Consent, privacy policy, Data safety, and store listing declarations reviewed.
- [ ] No placeholder control can grant currency, rewards, or ad removal.

Until these prerequisites are supplied, keep ad and purchase actions disabled and retain the current truthful placeholder behavior.