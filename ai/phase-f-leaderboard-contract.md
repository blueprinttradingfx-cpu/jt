# Phase F — Ranks / Google Play Games leaderboard contract

Status: **GPGS provider approved; source integration and Ranks UI wiring are committed. Live service activation remains gated on Play Console resources, Unity plugin import, scene configuration, and Android verification.** Do not show fabricated ranks or local scores as global results.

## Approved ranking rules

1. **Primary metric:** highest normal progression level completed.
2. **Scope:** public global leaderboard, using the player's Google Play Games identity and provider-controlled profile visibility.
3. **Today:** Google Play Games native Daily timeframe. It resets at midnight UTC−7 year-round (midnight Pacific Daylight Time), not UTC midnight.
4. **All Time:** Google Play Games native All Time timeframe; lifetime score with no seasonal reset.
5. **Tie behavior:** use Google Play Games' native score/rank behavior. The provider integration does not promise the previously proposed first-achievement timestamp tie-break.
6. **Eligible runs:** only successfully persisted normal progression completions. Daily Challenge and separate Hard-mode completions are excluded.
7. **Score:** completed normal level number; larger scores are better. Google Play Games retains the player's best score for each timeframe.
8. **Leaderboard resource:** create one Play Console leaderboard. Google automatically provides Daily, Weekly, and All Time timeframes for that resource. The game exposes Today and All Time buttons and opens the selected native timeframe.
9. **Identity:** use the authenticated Google Play Games player identity and native leaderboard UI. No custom free-text names or in-game player directory.
10. **No seasons:** All Time is permanent. Today rolls over according to Google's native UTC−7 reset.

## Provider decision

**Approved provider: Google Play Games Services (GPGS), Android only.** Option 1 was selected: use native GPGS Daily and All Time timeframes without a custom leaderboard backend.

Official references:
- Google Unity setup and authentication: https://developer.android.com/games/pgs/unity/unity-start
- GPGS Unity plugin: https://github.com/playgameservices/play-games-plugin-for-unity
- Leaderboard timeframe behavior: https://developer.android.com/games/pgs/leaderboards

Google documents that each leaderboard resource has Daily, Weekly, and All Time timeframes; Daily resets at UTC−7 year-round. One score report updates the relevant timeframe records. The Unity adapter therefore uses one leaderboard ID and chooses the Daily or AllTime UI timeframe.

## Source integration

- `GameProgression.NormalLevelCompleted` is raised only after a normal completion is durably saved. Event handlers are isolated so an external platform exception cannot undo or interrupt the saved completion.
- Hard and Daily completion paths do not raise the normal leaderboard event.
- `GooglePlayGamesLeaderboardService` activates the imported GPGS plugin by reflection, authenticates through Unity's Social interface, submits the normal level score to the single configured leaderboard, and opens the native Daily or All Time UI timeframe.
- Reflection keeps the core `JT.Runtime` assembly independent of a compile-time GPGS assembly reference before the optional Unity package is imported.
- The Ranks screen's Today and All Time controls are active and call the service through `ScreenFlowController`.
- No custom leaderboard rows, fabricated player names, or local-only scores are displayed.

## Configuration required in Unity / Play Console

1. Create or select the Play Games Services project in Play Console and link the Android app using the exact Unity application/package ID and signing certificate SHA-1 fingerprints used for testing and release.
2. Create one public leaderboard named **Highest Level Completed** (or an equivalent approved label), use an integer score, and set **Larger is better**.
3. Publish the Play Games Services configuration/leaderboard so tester accounts can access it.
4. Download the official Google Play Games plugin for Unity package from its release page and import the `.unitypackage` through **Assets → Import Package → Custom Package**. Use the current supported plugin release and verify import in the project's Unity version before building.
5. In **Window → Google Play Games → Setup → Android Setup**, paste the Android resources XML from Play Console. Generate the constants class. A web OAuth client ID is not required for this client-only leaderboard path.
6. Add `GooglePlayGamesLeaderboardService` to the GameRoot object, assign the active `GameProgression` component, and set its `leaderboardId` to the generated Play Console leaderboard ID. Assign that component to the `ScreenFlowController.leaderboardService` field.
7. Add test Google accounts to the Play Games Services tester list and test using an Android build installed through the intended Google Play testing track.

Do not commit OAuth secrets, signing credentials, or private account data.

## Operational limits

- This is a **client-submitted** score integration. A modified client can submit an inflated level; it is not cheat-proof and no trusted backend validation is included in option 1. Google documents leaderboard tamper protection as enabled by default for newly created Android leaderboards; verify that it remains enabled in Play Console. Tamper protection can hide suspected scores but is not equivalent to server-authoritative gameplay validation.
- Scores are submitted only when the player is authenticated at the time a normal completion is durably saved. There is no offline submission queue. An offline completion remains saved locally but is not backfilled later; in particular, it cannot be guaranteed to appear in the original Daily timeframe if connectivity returns after Google's daily reset.
- Google controls leaderboard profile visibility and the native UI. Players who do not make their profile/score visible as required by Google may not appear in the public leaderboard.
- Native UI handles provider loading, empty, offline, and error presentation, and its own pagination. The game does not scrape or mirror player rows.
- Provider-native tie behavior is accepted. No custom timestamp tie-break, moderation system, or client-side anti-cheat is promised.
- If authentication or score submission fails, local puzzle completion and rewards remain saved; leaderboard failure must not block gameplay.
- For players in the Philippines (UTC+8), Google's UTC−7 reset occurs at 3:00 PM local time. This intentionally differs from the game's UTC-midnight Daily Challenge rollover (8:00 AM Philippines time).

## Acceptance status

- [x] Provider decision approved: Google Play Games Services.
- [x] Native Daily and All Time periods selected; UTC−7 year-round Daily reset accepted.
- [x] One leaderboard resource / one score submission / native timeframe UI contract documented.
- [x] Normal completion event is emitted only after durable save; failure and Hard/Daily paths are excluded.
- [x] Ranks Today and All Time buttons are wired to the provider service.
- [x] EditMode regression coverage added for durable completion event timing and Ranks tab actions (Unity execution pending).
- [ ] Import and verify the official GPGS Unity plugin in the target Unity Editor.
- [ ] Create/publish the Play Console leaderboard and configure app linkage, package ID, signing SHA-1, and tester accounts.
- [ ] Add/configure `GooglePlayGamesLeaderboardService` on GameRoot and assign the generated leaderboard ID.
- [ ] Verify authentication, score submission, Daily and All Time native UI, offline behavior, and score exclusion for Daily/Hard on Android.
- [ ] Review public leaderboard visibility, privacy, and age-related requirements for the release audience.

Phase F source integration is ready for Unity/Play Console configuration. It is **not live or release-verified** until the remaining external configuration and Android tests are complete.
