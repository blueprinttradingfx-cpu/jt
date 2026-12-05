# Release and Incident Runbook

**Use only after Phase 4 release acceptance and an approved production release.** This is an operating procedure; it does not perform Play Console actions or activate monitoring.

## 1. Before rollout
1. Confirm the candidate has a completed [Release Record](Templates/Release-Record.md).
2. Confirm the source SHA, app version, version code, artifact checksum, Editor version, and signing certificate fingerprint.
3. Confirm complete EditMode and PlayMode results, Android device matrix, save migration/relaunch evidence, and plugin-specific verification where applicable.
4. Confirm privacy policy, Data safety declarations, store listing, support destination, and asset approvals match the actual package.
5. Confirm a previous known-good artifact is securely retained.
6. Assign an incident owner and a person authorized to pause rollout.
7. Record rollout percentage, monitoring window, and pause criteria before publishing.

## 2. Rollout observation
Review the available evidence at each planned checkpoint:
- crash/ANR and startup failures, if approved platform diagnostics are enabled;
- save recovery/corruption and progression mismatch reports;
- GPGS authentication/leaderboard failure reports;
- support intake volume and repeated issue categories;
- device-specific performance regressions;
- unexpected permission or privacy reports.

Do not claim rates when the denominator is unknown. Separate confirmed defects from isolated reports and provider outages.

## 3. Pause criteria
Pause or stop increasing rollout when any of the following is credible:
- P0 incident or privacy/security incident;
- reproducible save corruption, lost progression, or duplicate rewards;
- broad startup failure or repeated crash on a supported device class;
- generation failure or progression blocker affecting a meaningful set of players;
- unexpected permission, data collection, or disclosure mismatch.

When uncertain about a potential P0, preserve evidence and pause expansion while assessing scope.

## 4. Incident response
1. Open an [Incident Record](Templates/Incident-Record.md); assign severity and owner.
2. Preserve app version, source SHA, device/OS class, timestamps, and redacted reproduction evidence.
3. Do not request raw save files or personal information in public issue trackers.
4. Determine whether the issue is app code, device/OS, plugin/provider, store configuration, or external service.
5. Identify affected versions and whether saved data is at risk.
6. Choose mitigation: pause rollout, disable a nonessential integration if a tested kill switch exists, or prepare a forward fix.
7. Add a regression test and run the required test suite.
8. Verify the fix on affected device classes.
9. Publish accurate player-facing communication using the approved support channel.
10. Close only after the resolution and follow-up evidence are recorded.

## 5. Rollback and forward-fix
- Do not assume an older binary can safely read data written by a newer version.
- Prefer a forward-fix when save schema or progression compatibility is uncertain.
- If an integration has a kill switch, test that disabling it does not block local gameplay.
- Keep the previous known-good artifact, symbols, release record, and source SHA.
- Record the decision, approver, affected rollout, and player communication.
- Never revert a database/profile migration without a reviewed recovery plan.

## 6. Post-incident review
Within the team's chosen review window, document:
- timeline and impact;
- root cause and detection gap;
- what worked and what failed;
- missing test/monitoring coverage;
- corrective actions with owners and due dates;
- whether player communication or privacy disclosure needs correction.
