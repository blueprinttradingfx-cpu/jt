# Phase 5 — Launch, Live Operations & Post-Release Optimization

**Status:** Foundation and operating plan established; activation is gated on Phase 4 release acceptance.  
**Product:** Railey's Jiga Cats Puzzle  
**Repository:** `blueprinttradingfx-cpu/jt`  
**Scope:** Operational readiness, observability planning, player feedback, product-quality review, and safe update practices.

Phase 5 does not authorize a public launch, SDK installation, remote service, analytics collection, ads, billing, or Play Console changes. It defines how the game will be operated once a verified release exists. Phase 2 remains skipped. Phase 3 Unity verification and Phase 4 release gates remain prerequisites.

## 1. Operating principles

1. **Stability before growth.** Prioritize data integrity, crashes, progression blockers, and device compatibility over engagement optimization.
2. **Local-first by default.** The current game profile remains local. Do not add telemetry or remote transmission merely because this phase exists.
3. **Data minimization.** Collect only data needed for a documented operational question, with an approved purpose, retention period, disclosure, and owner.
4. **No dark patterns.** Do not introduce artificial urgency, manipulative notifications, forced sign-in, or monetization pressure.
5. **Reversible releases.** Every update must have a source SHA, version, regression evidence, staged rollout plan, and disable/rollback procedure.
6. **Evidence-led changes.** Player reports, reproducible defects, test results, and aggregate metrics must support prioritization.

## 2. Workstreams and deliverables

### 5.1 Launch monitoring and incident response

**Deliverables**
- Release record: version name/code, package ID, source commit SHA, build environment, artifact checksum, signing identity reference (never the private key), test report, and rollout state.
- Incident log template with severity, affected version/device, reproduction steps, impact, workaround, owner, fix commit, and closure evidence.
- Triage categories:
  - **P0 — Critical:** data loss/corruption, broad startup failure, security/privacy incident, or widespread progression blocker.
  - **P1 — High:** repeatable crash or major feature unavailable to a substantial affected group.
  - **P2 — Normal:** isolated functional defect with a workaround.
  - **P3 — Low:** cosmetic, copy, or minor usability issue.
- Response checklist: confirm scope, preserve evidence, stop or halt staged rollout when possible, identify regression, prepare a fix, run regression suite, publish a clear update, and monitor after rollout.

**Constraints**
- No crash-reporting SDK is currently approved or active by this plan.
- Use platform-provided diagnostics only after reviewing their data handling and disclosure requirements.
- Never place player identifiers, secrets, raw save files, or personal information in public issue reports.

### 5.2 Product analytics — specification only

No analytics SDK or event transmission is authorized by this document. First use internal test observations and voluntary player feedback.

If analytics is later approved, begin with a small event allowlist:
- `session_started` — app version and coarse session start context only.
- `level_started` — mode and level band; avoid deterministic seed and board-state payload.
- `level_completed` — mode, level band, and elapsed-time bucket.
- `level_abandoned` — mode and level band, with a clearly defined abandonment rule.
- `hint_used` — mode and level band; never include a player-entered payload.
- `daily_challenge_completed` — completion flag and coarse date cohort only.

**Explicit exclusions:** name/email, advertising ID, device fingerprint, precise location, contacts, photos, microphone, raw save JSON, puzzle placements, deterministic seeds, free-text content, and cross-app tracking.

Before any event collection is implemented, approve:
- the specific product question each event answers;
- provider, SDK version, event schema, transmission timing, and failure behavior;
- lawful basis/consent requirements and age/audience implications;
- privacy-policy and Play Data safety updates;
- retention/deletion controls, access roles, and export restrictions;
- a kill switch and a test proving gameplay remains fully functional with collection disabled.

Do not infer a user identity or attempt to re-identify anonymous events. Prefer aggregate counts and short retention.

### 5.3 Progression, economy, and retention review

Review the existing product without changing game rules based on guesswork:
- Normal progression completion and abandonment by level band.
- Hard-mode milestone completion, retries, and perceived difficulty.
- Daily Challenge participation and completion consistency.
- Hint inventory, earned/spent balance, and points where players become blocked.
- Coin sources/sinks and whether the Hints ×5 shop offer remains understandable and fair.
- Save recovery frequency and any mismatch between displayed and persisted progression.

Do not add monetization, ads, purchases, streak penalties, energy systems, or time-limited pressure as part of this phase. Changes require a separate product decision and economy evidence.

### 5.4 Performance and compatibility

Maintain a repeatable test matrix across representative low-, mid-, and high-tier Android devices when hardware is available:
- cold start and warm start;
- level generation and transition latency;
- frame pacing during drag, placement, and UI transitions;
- memory growth across long sessions;
- audio startup, mute independence, interruptions, and resume;
- vibration support and preference behavior;
- background/foreground, process death, and save recovery;
- safe areas, display scaling, and touch accuracy.

Record device model, Android version, app version, test scenario, observed result, and evidence. Avoid inventing universal performance thresholds before baseline measurements; set thresholds from measured target-device behavior and approved product expectations.

### 5.5 Player feedback and support operations

- Publish a verified support destination before inviting player reports.
- Use a structured intake: app version, device/OS, mode/level, expected result, actual result, reproduction steps, frequency, and optional redacted screenshot.
- Ask players not to submit passwords, account credentials, payment information, or unredacted personal data.
- Classify duplicate reports and link them to one tracked issue.
- Communicate known issues and fixes in plain language.
- Do not promise response times until support capacity and ownership are established.

### 5.6 Content and feature expansion

Content additions must preserve the core puzzle loop and pass deterministic-generation/solvability checks before visual integration. Each content batch requires:
- stable content/version identifier;
- deterministic seed and generation metadata for internal QA only;
- solver/validation evidence and negative-case coverage;
- difficulty review across early, middle, and late progression;
- regression checks for Normal, Hard, and Daily;
- save compatibility and migration review if persisted structures change.

No new mode, seasonal event, cloud save, social feature, or account system is implied by this phase.

### 5.7 Update and rollout pipeline

For every candidate update:
1. Branch from a known `main` SHA and record the intended change.
2. Run static/source checks and the full Unity EditMode/PlayMode suites in the agreed Editor version.
3. Verify save compatibility, deterministic generation, mode isolation, audio, accessibility, and scene startup.
4. Build with reviewed Android settings and increment version code only for an actual release candidate.
5. Archive AAB, symbols where applicable, checksums, logs, test report, and source SHA securely.
6. Use an internal test track before a staged production rollout.
7. Monitor crash/ANR and support signals; pause rollout when severity warrants.
8. Document rollout completion or rollback/disable action.

Do not overwrite or discard the last known-good release artifact. A rollback may require a forward-fix rather than downgrading an app whose persisted data has changed.

## 3. Operational scorecard

Use these dimensions for each release review. Establish numeric targets only after collecting a valid baseline and agreeing the target-device set.

| Dimension | Evidence | Priority |
|---|---|---|
| Stability | Crash/ANR reports, startup failures, incident count | Critical |
| Data integrity | Save recovery, corruption, progression mismatch | Critical |
| Gameplay | Completion, abandonment, generation/solver defects | High |
| Performance | Startup, frame pacing, memory, responsiveness | High |
| Player experience | Support themes, usability reports, review themes | Medium |
| Content quality | Solvability, difficulty consistency, regression results | High |
| Release quality | Test evidence, rollout health, rollback readiness | Critical |

## 4. Phase 5 acceptance gates

- [ ] Phase 4 release candidate has passed all required Unity, plugin, privacy, store, signing, and device checks.
- [ ] Support destination and incident owner are approved and published.
- [ ] Release record and incident templates are ready.
- [ ] Monitoring source and data handling are reviewed; no unapproved SDK is bundled.
- [ ] Any analytics proposal has explicit owner approval, minimal schema, retention, privacy disclosure, and kill switch before implementation.
- [ ] Baseline device matrix is run and documented.
- [ ] Progression/economy review uses reproducible evidence and does not alter approved mechanics without a decision.
- [ ] Update pipeline has a known-good artifact, regression evidence, staged rollout and rollback plan.
- [ ] Content batches include solvability and regression evidence.

## 5. Current activation boundary

**Safe to prepare now:** documentation, internal test templates, release records, manual QA matrices, issue triage conventions, and local-only diagnostic workflows.

**Deferred until Phase 4 passes:** production monitoring integration, analytics SDK, remote data collection, Play Console operations, public rollout, support promises, and live content delivery.

**Not approved by this phase:** ads, billing, purchases, tracking, cloud save, user accounts, push notifications, or new monetization mechanics.

## 6. Relationship to previous phases

- Phase 1: source stabilization — owner-reported passed.
- Phase 2: Android build hardening — explicitly skipped; not silently reopened here.
- Phase 3: production polish — Unity verification remains pending.
- Phase 4: release integration — source preflight complete; external and Unity verification gates remain open.
- Phase 5: operational foundation — plan and templates can be prepared now; live activation remains gated.


## 7. Ready-to-use operating templates

The following repository templates are now available:

- [Release record](Templates/Release-Record.md) — source/build identity, artifact checksum, test evidence, rollout, and sign-off.
- [Incident record](Templates/Incident-Record.md) — severity, impact, reproduction, response timeline, mitigation, and closure.
- [Player feedback intake](Templates/Player-Feedback-Intake.md) — privacy-minimized report intake and triage.
- [Android device test matrix](Templates/Android-Device-Test-Matrix.md) — repeatable device/scenario measurements, lifecycle, audio, haptics, and save checks.
- [Economy and progression review](Templates/Economy-and-Progression-Review.md) — Normal, Hard, Daily, Hint, and coin observations without unauthorized balancing changes.
- [Content batch acceptance](Templates/Content-Batch-Checklist.md) — deterministic reproduction, witness validation, independent solver checks, and regression gates.
- [Release notes](Templates/Release-Notes.md) — public-facing update communication with internal-only evidence fields clearly marked.
- [Telemetry approval record](Templates/Telemetry-Approval-Record.md) — mandatory decision record before any analytics/crash SDK or endpoint.
- [Operational metrics dictionary](Operational-Metrics-Dictionary.md) — metric definitions, denominators, caveats, and guardrails.
- [Release and incident runbook](Release-and-Incident-Runbook.md) — pre-rollout, pause, response, forward-fix, and post-incident procedure.
- [Weekly quality review](Weekly-Quality-Review.md) — repeatable operational review and decision log.

## 8. Phase 5 preparation completed in repository

The documentation foundation is complete. These deliverables are usable immediately for internal development and QA records. They do not constitute live monitoring, player support, telemetry, or a production rollout.

**Not performed:** no Unity source/runtime changes, package or SDK additions, network endpoints, analytics collection, crash-reporting activation, Play Console changes, public support destination, Android build, signing, or device test. Those actions require Phase 4 acceptance and the relevant owner approvals.
