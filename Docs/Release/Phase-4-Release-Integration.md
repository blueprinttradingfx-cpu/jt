# Phase 4 — Release Integration

**Status:** Source preflight complete; external integration and verification gates remain open.  
**Repository:** `blueprinttradingfx-cpu/jt`  
**Branch:** `main`  
**Unity Editor:** `6000.6.5f1`

Phase 4 integrates the already-approved product and platform decisions into a release candidate. This phase does not reopen Phase 2. Android build hardening, signing, device installation, and device certification remain deferred until the owner explicitly resumes those checks and Phase 3 Editor verification is complete.

## 1. Product identity — source configuration confirmed

| Setting | Approved value | Source status |
|---|---|---|
| Company | `RaileyGames` | Present in PlayerSettings |
| Product | `Railey's Jiga Cats Puzzle` | Present in PlayerSettings |
| Android package | `com.raileygames.jigacatspuzzle` | Present in PlayerSettings |
| Version name | `1.0` | Present in PlayerSettings |
| Initial Android version code | `1` | Present in PlayerSettings |
| Orientation | Portrait | Present in PlayerSettings |
| Minimum Android API | 26 | Present in PlayerSettings |
| Target Android API | Unity default / unresolved | Must be set and verified in Unity before release |

Do not increment the version code or alter the application ID without an explicit release decision. The serialized target API value is not a resolved target SDK; verify it in the agreed Unity Editor and final Gradle/build output.


## 1A. Android permission and build-configuration preflight

The source snapshot adds these findings to the identity table above:

- `AndroidTargetSdkVersion: 0`: target API is unresolved. Verify the actual target API selection in Unity Player Settings and the generated Gradle output; do not treat serialized zero as a release-ready target.
- `ForceInternetPermission: 0` and `ForceSDCardPermission: 0`: Unity is not explicitly forced to add those permissions by these toggles. The final SDK/plugin manifests may add permissions.
- No project-owned `Assets/Plugins/Android/AndroidManifest.xml`, main/launcher/base Gradle template, or Gradle properties template is present.
- Custom keystore is disabled and keystore name/alias are empty. Signing remains deferred.
- Source searches found no app-owned Android runtime permission request or Android Java permission API use. This is not a merged-manifest audit.

After GPGS plugin installation, inspect the generated and merged Android manifests, attribute every permission to its source, review exported components and network security settings, and remove only permissions proven unnecessary. Do not add permissions speculatively. The detailed baseline and checklist are in [Privacy and Data Inventory](Privacy-and-Data-Inventory.md).

## 2. Google Play Games Services — approved, not yet activated

**Provider contract:** Google Play Games Services native leaderboards only. One integer leaderboard; larger score is better; score is highest normal level completed. The game exposes native Today/Daily and All Time views. Daily Challenge and Hard completions are excluded. Scores are client-submitted after durable normal completion; there is no trusted backend, anti-cheat guarantee, offline queue, or backfill.

### Current repository state

- `GooglePlayGamesLeaderboardService.cs` exists and uses reflection to keep the core runtime assembly independent of the optional plugin.
- The Ranks UI is wired to the service through `ScreenFlowController`.
- The first playable scene contains `GameRoot` and `ScreenFlowController`, but no `GooglePlayGamesLeaderboardService` component reference was found in the serialized scene.
- `Packages/manifest.json` contains no Google Play Games plugin dependency.
- The leaderboard ID is not configured.
- No Play Console leaderboard resource, Android resources XML, signing fingerprints, or tester configuration is present in the repository.

### Integration tasks

- [ ] Select and record the supported official plugin release compatible with Unity 6000.6.5f1.
- [ ] Review the current plugin authentication API against the reflection-based adapter. The source currently calls `Social.localUser.Authenticate`; do not assume compatibility with a newly imported plugin until verified.
- [ ] Import the official plugin through Unity Editor and retain its license/notices and generated files.
- [ ] Create/link the Android app in Play Console using package `com.raileygames.jigacatspuzzle`.
- [ ] Create one public integer leaderboard for Highest Level Completed; larger is better.
- [ ] Generate Android resources from Play Console and configure the plugin in Unity.
- [ ] Configure the GameRoot service component and assign the real leaderboard ID.
- [ ] Configure signing certificate fingerprints and tester accounts in Play Console.
- [ ] Verify authentication, native Today/All Time UI, durable normal score submission, and failure behavior on Android.
- [ ] Confirm gameplay and local rewards remain functional when sign-in/network is unavailable.

Never commit keystores, passwords, OAuth secrets, private account information, or production credentials.

## 3. Privacy and Play Console data inventory

### Current app-owned behavior observed in source/configuration

- Player progression, puzzle snapshots, coins, hints, and audio/vibration preferences are stored locally in the app's versioned profile.
- Unity Analytics, Unity Ads, Unity Purchasing, Insights, and Cloud Diagnostics are disabled in `UnityConnectSettings.asset`.
- No ad SDK, billing SDK, Firebase SDK, or Google Play Games plugin dependency is present in the current package manifest.
- Monetization Phase E remains skipped: no ads, no ad placements, no billing SDK, and no purchase flow are to be introduced for this release.
- Approved target audience is adults (18+); Play Console declarations must reflect the actual shipped app and applicable policy requirements.


### Source inventory follow-up

A detailed source-based inventory is maintained in [Privacy and Data Inventory](Privacy-and-Data-Inventory.md). It records the local profile fields, current service toggles, conditional GPGS data flow, and evidence limits.

One additional unresolved item is recorded: `ProjectSettings/ProjectSettings.asset` contains `submitAnalytics: 1`. This legacy PlayerSettings flag is distinct from the disabled Unity Connect Analytics service toggle. Its effective meaning must be checked in the Unity `6000.6.5f1` Player Settings UI before any change; serialized YAML must not be edited by assumption.

The repository source search did not find app-owned `UnityWebRequest`, `HttpClient`, device-unique-identifier, or custom endpoint usage. Built-in UnityWebRequest modules in the manifest are not evidence of app network activity. Final verification still requires the imported SDK inventory, merged Android manifest, and actual package/network review.

### Conditional Google Play Games disclosures

These disclosures become relevant only when the GPGS plugin is imported and its services are enabled. Google's current SDK data-disclosure guidance states that Play Games Services automatically collects gamer identity (gamertag/avatar), and collects analytics and diagnostics data. Depending on feature usage, game scores and progression/service data may also be processed. The developer remains responsible for completing the app's Data safety form based on the exact SDK version, configuration, and actual data flows.

- [ ] Re-audit the exact imported plugin and its transitive dependencies.
- [ ] Complete Data safety answers from the actual SDK/version and enabled features; do not copy generic declarations without checking.
- [ ] Disclose leaderboard score and gamer identity behavior accurately.
- [ ] Verify ads declaration says no ads for the shipped build.
- [ ] Verify app access, age/target-audience, content-rating, and permission declarations.
- [ ] Supply a public privacy policy URL and valid developer contact details.
- [ ] Review the final store listing, icon, screenshots, feature graphic, and support contact.

**Open owner inputs:** public privacy-policy URL, developer support contact, final store listing text, and final store art. Do not invent any of these.

## 4. Audio and visual release QA

- [ ] Unity Editor listening pass for all 11 procedural SFX cue slots and looping music.
- [ ] Check music loop seam, cue balance, rapid repeated events, overlap/ducking, and Sound/Music independent mute behavior.
- [ ] Check audio interruption, app pause/resume, focus loss, and scene/service teardown.
- [ ] Compare all production screens and modals against approved mockups at 390 × 844 and narrow/short portrait dimensions.
- [ ] Verify touch targets, text clipping, contrast, safe areas, and modal layering visually.
- [ ] Inspect startup performance, allocations, frame pacing, and memory in Editor before device QA.

These checks require Unity execution and/or listening; source inspection is not a substitute.

## 5. Release candidate gate

- [ ] Phase 3 Editor compile and complete EditMode suite pass.
- [ ] Phase 3 PlayMode and visual/audio checks pass.
- [ ] GPGS plugin, Play Console resources, service component, and leaderboard ID are configured and verified.
- [ ] Privacy policy and all Play Console declarations match the actual build.
- [ ] Android build settings and resolved target API are reviewed in Unity.
- [ ] Signed AAB/APK is built only after verification gates pass.
- [ ] Install and test through an internal Play testing track on representative Android devices.
- [ ] Archive build artifact, symbols, logs, test report, Play Console configuration record, and exact source commit SHA.
- [ ] Document staged rollout, monitoring, and rollback/disable procedure.

## 6. Explicit exclusions and status

- Phase 2 remains skipped by owner decision; this document does not mark its Android build-hardening work complete.
- No Android build, signing, keystore creation, Play Console mutation, or device test is performed by this source-only pass.
- Phase 3 Editor verification is owner-confirmed passed: Unity compilation and the complete EditMode TestRunner pass; the owner also confirmed scene opening, navigation, core gameplay, Daily/Hard, Hint purchase, Settings persistence, and ad-free UI behavior. PlayMode/device-specific release QA remains separate.
- Phase 4 is in progress. A release candidate must not be called ready until every blocking gate above has evidence.

## 7. Official platform references

- Google Play Games Unity setup and authentication: https://developer.android.com/games/pgs/unity/unity-start
- Google Play Games Unity plugin overview: https://developer.android.com/games/pgs/unity/overview
- Google Play Games Services SDK data-disclosure guidance: https://developer.android.com/games/pgs/data-collection
- Google Play Games service data handling overview: https://support.google.com/android/answer/12461859

Recheck these official documents when selecting/importing the plugin release and completing Data safety. The exact SDK version and actual app configuration govern the final declarations.



## 8. Release configuration audit — source preflight

### Identity and build scene

- Confirmed serialized identity matches the approved project values: company RaileyGames, product Railey's Jiga Cats Puzzle, Android application ID com.raileygames.jigacatspuzzle, bundle version 1.0, and Android version code 1. These values were audited, not changed.
- ProjectSettings/EditorBuildSettings.asset contains exactly one enabled scene: Assets/JT/Scenes/JT_FirstPlayable.unity. The scene path exists in the repository. This is a serialized build-list check, not a Unity build verification.
- The scene contains GameRoot and ScreenFlowController; no GooglePlayGamesLeaderboardService component is serialized there. GPGS remains deferred until plugin installation.
- Serialized orientation settings permit portrait rotation and do not permit landscape rotation; confirm the effective orientation in the Editor on the target platform.

### Android architecture and scripting configuration

- AndroidTargetArchitectures: 2 is present. The serialized numeric enum/bitmask was not decoded or changed; confirm the selected ABI(s) in Android Player Settings and inspect the resulting package after the plugin is installed.
- scriptingBackend: {} and managedStrippingLevel: {} contain no explicit per-platform override in this snapshot. The effective Android backend and stripping level remain unresolved; inspect the Editor UI and generated build output rather than assuming defaults.
- AndroidTargetSdkVersion: 0 remains unresolved; minimum API is 26. See the Android preflight above.

### Logging and diagnostics

- Player log output is enabled by serialized usePlayerLog: 1.
- enableCrashReportAPI: 0; Unity Connect Cloud Diagnostics was separately found disabled. This does not establish the behavior of Android OS crash reporting or any future SDK.
- Runtime source contains deliberate warnings, errors, and exception logging for save recovery, rejected placements, generation failures, subscriber exceptions, and optional GPGS authentication. The accessibility and autoplay validators also log Editor diagnostics.
- No app-owned Application.logMessageReceived handler was found in the bounded repository search. The serialized stack-trace settings were not decoded from their compact representation.
- Do not strip diagnostics blindly. Before release, review whether verbose autoplay/debug logging is reachable in a non-development player, confirm exception messages do not expose sensitive data, and inspect the actual Player.log behavior. Keep actionable save and integration failures diagnosable.

### Release asset completeness

- Android platform icon entries are present but their texture arrays are empty. No custom Android app icon is assigned in the serialized PlayerSettings snapshot.
- Unity splash screen is enabled, but m_SplashScreenLogos is empty and no custom Android splash image is assigned (androidSplashScreen is null). Unity's default splash behavior is not the same as a finished branded launch screen.
- Assets/JT/Resources/Branding/railey_blank.png is present as runtime mascot source art. Face details and many game/UI sprites are generated at runtime. This file is not an app icon or store listing asset.
- Mockups and design references exist in the repository, but no approved Play Store icon, feature graphic, or final screenshot set is assigned by this project-settings inventory. Store listing art remains an owner/release input.

### Required follow-up

- [ ] In Unity 6000.6.5f1, confirm Android ABI selection, scripting backend (IL2CPP/Mono), managed stripping, and target API.
- [ ] Assign approved Android app icon/adaptive icon assets and branded splash assets, then verify on device; do not substitute the mascot source image without design approval.
- [ ] Prepare final Play Store icon, feature graphic, and screenshots from approved production captures.
- [ ] Review runtime log volume and sensitive-data exposure in a release player; confirm Player.log and platform crash behavior.
- [ ] Recheck scene inclusion and first-scene startup in the actual Android build.

This audit is repository-source-only. No serialized PlayerSettings, scene, build target, signing, or asset assignments were changed. Phase 2 remains skipped; Android build/device work remains pending.



## 9. Branding and store asset audit

The detailed inventory and production checklist is maintained in `Docs/Release/Branding-and-Store-Asset-Checklist.md`.

- Runtime mascot source art exists at `Assets/JT/Resources/Branding/railey_blank.png`; it is not a launcher icon or store graphic.
- Fredoka Medium 500, SemiBold 600, Bold 700, and the OFL notice are present. Unity import/runtime verification remains pending.
- Existing `design/railey-cozy-cats/png` and `ai/design/level-mode-screens/screenshots` files are screen mockups/reference captures, not final Play Store screenshots. `ai/design/Screenshot_*.jpg` are third-party/reference app captures and must not be used as store assets.
- No production app icon, adaptive icon artwork, branded splash logo, Play Store feature graphic, or approved final store screenshot set was identified.
- Serialized Android platform icon texture assignments are empty. Unity splash is enabled, but custom splash logos are empty and the Android splash image is null.
- No artwork was generated, imported, modified, or assigned. No PlayerSettings were changed.

Release asset follow-up: approve and supply the launcher icon/adaptive layers, decide branded versus default splash, prepare the Play listing icon and feature graphic, and capture final screenshots from a verified Unity build. Follow the detailed checklist for Unity integration and acceptance gates. This remains a store-readiness blocker; it does not change the Phase 2 exclusion or Phase 3 verification status.



## 10. Active product branding consistency

- Confirmed PlayerSettings product identity and runtime Home title use the current Jiga Cats naming. The Home header is Railey's / Jiga Cats; Pause branding uses RAILEY'S JIGA CATS.
- Updated active Unity Editor menu paths from Tools/Railey's Jigsaw Blocks to Tools/Railey's Jiga Cats for scene create/validate and local progression reset commands. Updated the corresponding Editor README, scene integration guide, initialization guide, and Phase 1 Editor checklist.
- Updated the current cozy-cats design README to describe the Jiga Cats redesign as a restyle of the earlier Jigsaw Blocks screen package. Historical/legacy mockup documents and screenshots remain unchanged and are treated as reference material, not current brand authority.
- The change is limited to Editor menu labels, validation dialog/report wording, and setup documentation. Runtime progression keys, namespaces, asset paths, bundle ID, and gameplay behavior were not renamed or modified.
- Unity Editor compilation and menu visibility have not been verified. After pulling, Unity should refresh scripts; confirm the menu appears under Tools > Railey's Jiga Cats.


## 11. Copy and localization audit

The source inventory and release copy findings are documented in [Copy and Localization Audit](Copy-and-Localization-Audit.md).

- Current runtime Home title uses Railey's / Jiga Cats / Puzzle; Pause branding uses RAILEY'S JIGA CATS.
- Active mode labels and completion copy use Daily Challenge, Hard, and cat-themed completion language. Swap and Bomb offers are absent from the runtime Shop.
- **Resolved in source:** removed the gameplay HUD No Ads tab, Shop Remove Ads card, Remove Ads modal route/layout, purchase/restore copy, and generated-scene creation/validation references. The Shop now presents only the centered Hints ×5 offer. The obsolete serialized HUD button and empty modal CanvasGroup were also removed from the current scene. No ad or billing SDK was added. Unity verification remains pending.
- **Resolved in source:** Ranks copy describes the highest-normal-level ranking metric and Today / All Time provider views without promising a reset timezone. Static helper copy identifies Google Play Games as the provider without implying that sign-in is already configured. Missing service/ID/plugin and authentication states continue to flow through the status callback. Confirm the actual native timeframe after plugin/resource setup and Android verification.
- English is the current supported source language. Localization bindings exist, but no additional approved language set, bundled translations, locale selector, or culture policy exists.
- Unity text clipping/wrapping, narrow portrait, and visual copy QA remain pending.

This is a source inspection and documentation pass. Runtime UI/flow source, regression tests, and active documentation were updated; no puzzle rules, progression, save schema, ad SDK, or billing SDK were changed. Unity compile/tests and visual verification were not performed. Phase 2 remains skipped, Phase 3 Editor verification remains pending, and GPGS plugin work remains deferred until installation.


## 10. Customer-facing privacy, legal, and support surfaces

A source audit of the active Settings screen found only Sound, Music, Vibration, display-only English language, and Close controls. No in-app privacy policy, terms, support/contact action, or legal-information route is currently implemented. A bounded source search also found no app-owned URL-opening action or verified privacy/support destination.

**Open owner decisions and inputs:**
- Supply the public privacy-policy URL and developer support contact.
- Confirm whether Terms of Service are applicable to this product; do not add a terms link without an approved document.
- Decide whether Settings should expose a Privacy Policy and/or Support link, or whether the Play Store listing links are the intended user-facing route.
- Review the published policy against the exact shipped local data handling, GPGS plugin/version and behavior once enabled, and all final transitive SDKs.
- Verify links resolve publicly and remain valid before store submission.

No placeholder URL, email address, legal text, or nonfunctional Settings control was added. This is a source audit only; it is not legal review or Play Console verification. Detailed evidence and limitations are in [Privacy and Data Inventory](Privacy-and-Data-Inventory.md).


## 11. Settings and leaderboard failure-state UX

- Settings toggles load the persisted Sound/Music/Vibration values and immediately attempt to save each updated preference snapshot. If the write fails, the model's previous values are restored and the visible toggles are reset to match. The current failure rollback is silent; this remains a UX improvement candidate, not a persistence correctness claim beyond the source path.
- Leaderboard player-facing failures no longer expose Unity Inspector or GameRoot setup instructions. Missing service/configuration, provider unavailability, sign-in failure, and native UI/API failure now use concise retry-oriented messages.
- Developer diagnostics remain in logs. Failed score submission does not block local progression or undo a durable level completion. Startup authentication failure is logged; the player-facing status is shown when they request the leaderboard.
- These are source-copy changes only. Verify actual plugin callback semantics and all status paths after GPGS installation. No plugin was installed and no Unity tests or device checks were run.


## 12. Audio, haptics, and application lifecycle audit — 2026-12-05

### Source paths confirmed

- `GameProgression.Awake` creates the `GameAudioService` and `SoundDirector` at runtime when they are not already attached to the progression host. This avoids relying on a manually serialized audio-service component in the first-playable scene.
- The progression service loads the persisted Sound/Music/Vibration values before applying Sound and Music preferences to `GameAudioService`. `SetAudioSettings` updates the audio service only after the profile write succeeds; on failure, the previous preference values are restored and reapplied.
- `SoundDirector` creates separate runtime AudioSources for SoundEffect and Music, registers each through `AudioChannelSource`, and routes generated SFX and the looping music clip through those channels. The Sound and Music toggles therefore have independent source-level mute paths.
- Procedural synthesis is performed on a worker task using pure sample-generation code. Unity AudioClip creation and AudioSource playback occur later on the main-thread `Update` path. A render exception is logged once and does not alter puzzle/progression state.
- Successful placement haptics are requested by `PuzzleGameFlow` only after the progression snapshot has been persisted. `HapticFeedback.TryVibrate` additionally checks the saved Vibration preference, `Application.isMobilePlatform`, and `SystemInfo.supportsVibration`. Unsupported platforms/devices skip haptics; placement remains independent of the hardware.
- `GameProgression.OnApplicationPause(true)` persists the current profile. `PieceDragController` cancels an active drag on application pause and focus loss, restoring the previously committed placement rather than leaving a transient drag state.

### Release limitations / verification

- No explicit app-owned `OnApplicationPause` / `OnApplicationFocus` handler was found in `SoundDirector`; interruption and background/foreground playback behavior is left to Unity/platform audio lifecycle behavior. Verify music stops/resumes correctly and no duplicate playback occurs on target Android devices.
- No explicit vibration pattern/intensity API is used; the current implementation calls Unity's basic `Handheld.Vibrate()`. Validate actual behavior and user expectations on supported devices.
- No final listening approval can be inferred from source or sample-generation tests. Listen to all 11 SFX cues and the music loop; assess loop seam, mix balance, overlap, rapid events, and mute independence.
- The audio renderer's asynchronous startup and runtime AudioClip creation still require Unity Play Mode validation, including render failure behavior and teardown.
- Settings persistence-failure feedback is now implemented in source: a failed preference write restores the durable toggle state and shows a concise retry message in the Settings card; a subsequent successful write clears the message. A focused EditMode regression test was added. Unity verification of this latest change is pending.

**Result:** source wiring is present and internally connected. No audio/haptics code change was justified by this audit. Unity compilation, EditMode/PlayMode execution, listening QA, interruption testing, and Android haptics verification remain pending.


## 13. Owner-reported Unity Editor verification — 2026-12-05

The owner reports the following checks passed in Unity Editor `6000.6.5f1`:

- [x] Unity compilation succeeds.
- [x] Complete EditMode TestRunner passes.
- [x] First playable scene opens without missing references.
- [x] Home screen and navigation work.
- [x] Normal gameplay works.
- [x] Pause, level completion, and Game Over flows work.
- [x] Daily and Hard flows work.
- [x] Shop Hint purchase works.
- [x] Settings toggles persist.
- [x] Ad-free UI cleanup is correct.

**Phase 3 Editor verification is owner-confirmed passed.** This report does not establish Android build, signing, physical-device, GPGS, store listing, privacy/legal, or Play Console verification. Phase 2 remains explicitly skipped. GPGS plugin work remains deferred until the owner installs the plugin.

A subsequent source-only improvement added visible Settings preference-save failure feedback and a focused EditMode test. That new change still requires a fresh Unity compile and EditMode TestRunner run before it can be marked verified.


## 14. Latest Settings feedback verification — owner-confirmed, 2026-12-05

- Owner confirms that Unity compilation and the complete EditMode TestRunner pass after the Settings preference-save feedback changes.
- This verifies the added Settings_ShowsAndClearsPreferenceSaveFailureStatus regression test alongside the current EditMode suite.
- Phase 3 Editor verification remains passed. The earlier note that the Settings feedback change awaited compilation/TestRunner is superseded by this confirmation.
- This does not constitute Android build/signing, physical-device, GPGS, Play Console, privacy/legal, audio-listening, or final visual release acceptance.
- Phase 2 remains explicitly skipped. GPGS plugin installation and plugin-specific configuration remain deferred until the owner installs the plugin.
