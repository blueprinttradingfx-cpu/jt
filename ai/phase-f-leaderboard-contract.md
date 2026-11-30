# Phase F — Ranks / leaderboard integration contract

Status: **not integrated; ranking rules and provider/identity decisions are prerequisites.** The Ranks screen must continue to show an honest unavailable/coming-soon state rather than fabricated names, scores, or rankings.

## Decisions required before provider integration

1. Ranking metric: highest level, total completed levels, score, or another explicitly approved value.
2. Tie-break order and whether the rank is global, regional, friends-only, or a combination.
3. Today/All Time definitions, timezone boundary, season reset policy, and retention.
4. Player identity: platform account, provider-generated anonymous identity, or explicit display name.
5. Display-name moderation, privacy controls, deletion/export expectations, and age-related restrictions.
6. Provider and Unity SDK/API version; determine whether server-side validation is available.
7. Offline submission queue and conflict/reconciliation behavior.

## Required game-owned contract

Keep provider SDK types out of JT.Domain and presentation code.

- Submission input must come from a completed, locally validated game session; never accept arbitrary UI-entered scores.
- Include a stable run/session identifier and idempotency key so retries cannot create duplicate records.
- Provider adapter reports loading, success, offline, empty, and error states distinctly.
- Results are sorted and paginated by the agreed ranking metric and period.
- Player identity and display names follow the approved privacy/moderation policy.
- Do not expose secrets or privileged provider credentials in the client.
- If the provider cannot validate gameplay records server-side, document the tampering limitations; do not describe client submissions as cheat-proof.

## Acceptance gate

- [ ] Ranking metric, tie-breaks, periods, season reset, and identity are approved.
- [ ] Provider account, app registration, package/version, and required configuration are available.
- [ ] Only validated completed sessions are submitted; duplicate retries are idempotent.
- [ ] Today and All Time queries return real provider data.
- [ ] Empty, offline, loading, and error states are distinct and recoverable.
- [ ] Names/scores are never fabricated; privacy and moderation behavior is tested.
- [ ] Submission validation and client-tampering limitations are documented.

Until those decisions are made, keep the Ranks screen informational and do not seed demo players or scores.