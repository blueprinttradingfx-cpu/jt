# Production audit, 2026-12-07

**Scope:** `main` at `a47a447`, Unity `6000.6.5f1`, Android only.
**Method:** source and configuration inspection plus the committed test report. **Nothing was compiled, run, built or installed for this audit.** Unity was not opened. This extends `Production-Readiness-Audit.md` (2026-12-04); it does not replace it.

## 1. Verdict

Feature-complete for a v1 in source, but **not yet verified as software.** The game logic is in good shape. What is missing is everything that proves it works on a phone and lets it ship: a green test run on current code, a real Android build, device QA, performance measurements, icon and store assets, and the Play Console setup.

Roughly: **source and features about 85% done, release readiness about 25%.** These are judgement numbers, not measurements. The first number counts planned features present in source. The second counts release-gate items (`ai/phase-i-release-gate.md`) that have any evidence behind them.

## 2. Readiness by area

| Area | State | Evidence |
|---|---|---|
| Core puzzle domain (generator, solver, validator, sessions) | **Strong** | Separate `JT.Domain` assembly (about 1,500 lines), deterministic seeds, solver validates every level, translation-only rules enforced |
| Progression, economy, daily, hard mode | **Strong in source** | Versioned JSON save, atomic temp-file write, backup recovery, reward rollback on failed writes, saves on pause and quit |
| Screens and flow | **Complete, unverified** | Home, gameplay, Complete, Game Over, Hard, Pause, Shop, Ranks, Daily, Settings all built; restyled this week |
| Audio | **Works in code, unheard** | 20 procedural cues plus a music loop; no voice; never listened to on device |
| Visual quality | **Improved, unverified** | Crisp-text and 4x-bake work not yet seen on device by me; you confirmed Home looked right |
| Automated tests | **Stale** | 262 tests in the latest report (7 failed, 2026-12-05). About 18 commits landed since, none run |
| Android build | **Not started** | No APK ever built. Player settings left to defaults |
| Device QA and performance | **Not started** | No profiling, no low-end device, no thermal or memory data |
| Leaderboard (Ranks) | **Blocked** | Google Play Games plugin not imported; Play Console resources not created; copy and disclosure unresolved |
| Store and privacy | **Not started** | No privacy-policy URL, no listing, no screenshots, no Data safety form |
| CI and release process | **Missing** | No `.github`, no automated test or build job |

## 3. Blockers (must fix before any release)

1. **Tests are not green on current code.** Latest report: 255 of 262 passed. The failures were `GameAudioService_SubsystemRegistrationClearsSingletonReference`, two Daily-restart tests that build a level whose piece area does not match its target (`PuzzleLevel` rejects it, so the fixtures look stale), `PlacementRemovedPersistsCurrentSessionSnapshot` (null reference), a Ranks test expecting the "UTC−7 year-round" disclosure, and two accessibility tests that used a removed built-in font. The two font failures look fixed in current test source; the rest are unconfirmed. Do not weaken them to pass: decide per test whether it or the code is wrong.
2. **No Android build exists.** Scripting backend, stripping, target API and graphics APIs are default or empty in `ProjectSettings.asset`. The earlier hardening doc already says to choose them explicitly in the Editor. Release requires IL2CPP and 64-bit; set and confirm these.
3. **No signing set up.** `androidUseCustomKeystore: 0`. Keystore must live outside the repo (`.gitignore` already excludes `*.keystore`, `*.jks`, `*.aab`, `*.apk`; none are tracked, and I found no secrets in tracked files).
4. **No real app icon or splash.** `m_ShowUnitySplashScreen: 1`, no splash image, icon list essentially default. Play needs a 512 px icon plus a feature graphic and screenshots.
5. **Store compliance is empty.** Privacy-policy URL, Data safety, content rating, target audience, and the ads declaration (none) all unfinished. `Privacy-and-Data-Inventory.md` is a source inventory only.
6. **Leaderboard cannot go live as is.** The plugin is not imported, the integration is untested end to end, and the release gate says not to enable live entry points until verified. The Ranks screen also no longer carries the "UTC−7" disclosure the gate and a test require. Either finish it or hide Ranks for v1.

## 4. High-risk items (likely to cause real problems)

7. **Performance is unmeasured, and recent work added cost.** UI is built and drawn at runtime: sprites are baked at 4x with mipmaps (startup CPU and texture memory), every text label has a mirrored TextMeshPro copy updated each frame, and about 19 `Update`/`LateUpdate` methods run across screens. I cannot say what this costs on a low-end phone. Profile on one before deciding anything.
8. **Frame rate is not set.** No `Application.targetFrameRate`. On Android that commonly means 30 fps for a drag-based game unless vsync is used; the Quality settings have mixed vsync values. Verify on device and set 60 deliberately.
9. **Everything from this week is uncompiled.** Restyle, TMP mirroring, icons, tintable panels, VFX, new SFX, event wiring. Expect some compile errors and test fixture drift (several tests read `Image.color` and hierarchy names on screens I changed).
10. **`submitAnalytics: 1` is unresolved.** Open question since 12-04. Check its meaning in the Editor before filling in the Data safety form.
11. **Layout is authored for 390 x 844.** Safe-area handling exists, but tall, short, narrow, tablet and foldable screens are unchecked.
12. **No PlayMode tests.** The release gate requires them (drag and drop, navigation, pause and restart). Only EditMode exists (247 test methods).

## 5. Medium and low

- **Audio and voice:** SFX table in `ai/sfx-mapping.md`. Voice lines and real meows need generated clips; not a ship blocker (the game works without them).
- **Accessibility:** a contrast audit exists and reduced motion is respected. No screen-reader (TalkBack) support was verified; decide whether v1 needs it.
- **Localization:** English only. The text catalog supports swapping a dictionary, but nothing ships in another language. Fine for v1 if the store listing is English.
- **Large classes:** `GameProgression` 1,395 lines, `PuzzleGameFlow` 1,087, `ScreenFlowController` 908. Maintainability risk, not a defect. Do not refactor before release.
- **Crash reporting:** none by design. Play Console vitals will be the only signal; acceptable if you accept it.
- **Docs drift:** `AGENTS.md` still says Unity `6000.5.f1`; the project is `6000.6.5f1`.
- **Unused engine modules:** the package manifest lists about 30 default modules (XR, terrain, vehicles and so on). Harmless to correctness, but trimming helps build size once a baseline build exists.

## 6. Strengths worth keeping

- Domain logic is isolated from Unity and well tested, which is the hardest part to retrofit.
- Save safety is better than most indie games: atomic write, backup, rollback, pause and quit saves, tests for failure paths.
- Decisions, rules and a release gate are written down (`ai/decisions/`, `ai/rules/`, `Docs/`).
- Privacy posture is simple: no ads, billing, analytics or crash SDKs in the manifest; no app-owned network calls found.
- No secrets in tracked files.

## 7. Path to production

Effort ranges are rough guesses for one developer, assuming nothing big breaks. They are not commitments.

| Step | What | Rough effort |
|---|---|---|
| 1 | Open in Unity, fix compile errors from this week, run all EditMode tests, triage the failures | 1 to 3 days |
| 2 | Set Android player settings explicitly (IL2CPP, ARM64, API, graphics), build a development APK, install on one phone | 1 to 2 days |
| 3 | Device pass: touch and drag, Back, safe areas, pause and resume, process kill, save restore, audio, vibration | 2 to 3 days |
| 4 | Profile on a low or mid phone; fix the worst of startup time, frame rate and memory; set frame rate deliberately | 2 to 4 days |
| 5 | Decide Ranks: finish Google Play Games (plugin, Play Console, testers, UTC−7 copy) or hide it for v1 | 1 to 2 days plus Play Console lead time, or about half a day to hide |
| 6 | Icon, splash, screenshots, feature graphic, store copy, privacy-policy page | 2 to 3 days |
| 7 | Play Console: app entry, Data safety, content rating, target audience, signing, internal test track | 1 to 2 days |
| 8 | Add PlayMode smoke tests and a simple CI job that runs EditMode tests | 1 to 2 days (can overlap) |
| 9 | Closed testing and fixes. **Check Google's current rule for new personal developer accounts**; if it still requires a minimum number of testers for a minimum number of days before production, that is the longest item on the calendar (I believe it has been 12 testers for 14 days, unverified) | about 2 weeks of calendar time, little work |

Realistic total: about **2 to 3 weeks of focused work, plus the closed-test waiting period** if it applies. The calendar risk is the testing requirement and Play review, not code. If Ranks is hidden for v1 and added later, the path shortens by a few days and removes the riskiest external dependency.

## 8. Recommended order of work

1. Open the project and get a clean compile and green tests (items 1 and 9).
2. Get a development APK on your phone and send screenshots and a short screen recording. Most remaining unknowns resolve here.
3. Profile and fix performance and frame rate.
4. Decide on Ranks.
5. Store assets and compliance, in parallel with testing.
6. Start closed testing as early as an internal build is stable.

## 9. What this audit did not do

Did not open Unity, compile, run tests, build, profile or install anything; did not review every file line by line; did not review art or sound quality; did not verify Play Store policy (check current Google requirements yourself before relying on step 9).
