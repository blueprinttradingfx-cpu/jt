# Phase F — Ranks / leaderboard integration contract

Status: **ranking product rules are approved and documented; provider integration remains blocked on provider/account, identity, and server-validation configuration.** The Ranks screen must show an honest unavailable state until real provider data is connected. Never seed illustrative names, scores, or ranks.

## Approved ranking rules

1. **Primary metric:** highest normal progression level completed.
2. **Scope:** global leaderboard.
3. **Today:** highest normal progression level completed during the current UTC calendar day (00:00–23:59:59 UTC).
4. **All Time:** highest normal progression level completed across the player's lifetime; no seasonal reset.
5. **Tie-break:** the player who first achieved that level earlier ranks higher. If provider timestamps are equal or unavailable, players share the same rank; do not invent a secondary ordering.
6. **Eligible runs:** only successfully persisted normal progression completions. Daily Challenge and separate Hard-mode completions do not affect this metric.
7. **Submission identity:** one provider-authenticated player identity per account. Prefer the platform/provider identity and its display name; do not introduce custom free-text names unless a moderation and privacy workflow is separately approved.
8. **No seasons:** All Time is permanent. Today rolls over at 00:00 UTC.

## Provider decision and implementation gate

Recommended first provider for this Android-first Unity release: **Google Play Games Services (GPGS) leaderboards**. It offers platform player identity and leaderboard functionality without inventing a separate username system. This is a recommendation, not authorization to add a package or configure a production service.

Before integration:
- Approve GPGS and the exact Unity plugin/package version.
- Create/configure the Play Games Services project, Android app linkage, OAuth/client configuration, leaderboard IDs, and test accounts.
- Confirm the package/application ID and signing certificate configuration.
- Decide whether submissions are client-submitted or validated through a trusted backend. GPGS client submissions alone are not cheat-proof; a client can be modified to submit an inflated level.
- Confirm Google Play Games player identity/display-name behavior and privacy/deletion requirements for the target audience.

If GPGS cannot provide the exact UTC Today semantics required, retain the product rule and use a trusted backend or provider feature that can enforce it. Do not silently substitute a rolling 24-hour window or a provider-local timezone.

## Game-owned integration contract

Keep provider SDK types out of JT.Domain and presentation code.

- A submission can only be created from a successfully persisted normal progression completion; never accept arbitrary UI-entered scores.
- Submission metric is the completed normal level number. Reject values below 1.
- Include a stable run/session identifier and idempotency key so retries cannot create duplicate records.
- Capture the completion timestamp in UTC at the durable completion boundary. The provider/backend must enforce UTC Today membership; client timestamps alone are not authoritative.
- Provider adapter reports loading, success, offline, empty, and error states distinctly.
- Results are sorted by level descending, then first-achieved timestamp ascending; provider rank ties are preserved.
- Results are paginated; UI must not assume a fixed leaderboard size.
- Player identity and display names follow the approved provider policy. Do not expose secrets or privileged credentials in the client.
- Queue transient offline submissions durably and retry idempotently; never lose a completion because the network is unavailable.
- If the provider cannot validate gameplay records server-side, document the tampering limitation and do not describe client submissions as cheat-proof.

## Acceptance gate

- [x] Ranking metric, scope, tie-break, Today UTC boundary, All Time retention, season policy, and eligible modes are approved.
- [ ] Provider account, app registration, package/version, leaderboard IDs, and required configuration are available.
- [ ] Player identity, display-name behavior, privacy/deletion expectations, and age-related requirements are approved.
- [ ] Only persisted normal completions are submitted; duplicate retries are idempotent.
- [ ] Today and All Time queries return real provider data with the approved ordering.
- [ ] Empty, offline, loading, and error states are distinct and recoverable.
- [ ] Offline queue survives app restart and safely reconciles retries.
- [ ] Submission validation and client-tampering limitations are documented and tested.

Until the provider and identity gate is approved, keep Ranks informational. No fabricated entries, local-only scores presented as global ranks, or speculative SDKs.
