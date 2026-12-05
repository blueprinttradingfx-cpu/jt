# Privacy and Data Inventory — Source Preflight

**Status:** Source inventory only; not a completed Google Play Data safety assessment or legal privacy-policy review.  
**Reviewed against:** `main` through release configuration preflight commit `6affb3647927373c150451083fa34eb1a476b721`  
**Unity Editor:** `6000.6.5f1`

## 1. Executive finding

The current source stores game progression and preferences locally. The inspected package manifest contains no declared third-party advertising, billing, analytics, crash-reporting, Firebase, or Google Play Games plugin dependency. Unity Connect and its Analytics, Ads, Purchasing, Insights, and Cloud Diagnostics service toggles are disabled in `ProjectSettings/UnityConnectSettings.asset`.

This does **not** establish that the final Android package has no platform permissions, SDK-transitive data collection, or Unity platform-level diagnostics. The generated merged Android manifest and exact imported SDK set must be reviewed after the GPGS plugin is installed and before store declarations are completed.

A separate legacy PlayerSettings field, `submitAnalytics: 1`, is present in `ProjectSettings/ProjectSettings.asset`. Its effective meaning in Unity `6000.6.5f1` has not been verified in the Editor UI. Do not infer that it enables Unity Analytics, and do not change the serialized YAML until the Editor label/help is inspected.

## 2. Data inventory by source

| Data element | Current storage / processing | Current transmission status |
|---|---|---|
| Current level number and seed | Local versioned JSON profile under `Application.persistentDataPath` | No app-owned network upload found in the source search |
| Completed-level count and experience | Local profile | No app-owned network upload found in the source search |
| Coins, hints, reward watermarks | Local profile | No app-owned network upload found in the source search |
| Normal, Hard, suspended, and Daily puzzle placements/seeds | Local profile | No app-owned network upload found in the source search |
| Daily completion dates and streak source history | Local profile | No app-owned network upload found in the source search |
| Sound, Music, and Vibration preferences | Local profile | No app-owned network upload found in the source search |
| Google Play Games gamer identity/profile | Not active in current package state; conditional on approved GPGS plugin/configuration | Expected to be processed by Google Play Games when the integration is enabled |
| Highest normal level completed | Local progression now; conditional score submitted to one GPGS leaderboard after durable completion and successful authentication | Not transmitted by current unconfigured scene; conditional GPGS score submission once service is configured |
| Unity Analytics / Ads / Purchasing / Insights / Cloud Diagnostics | Corresponding Unity Connect service toggles are disabled | No enabled Unity service transmission established by current configuration |

The source search did not find app code using `UnityWebRequest`, `HttpClient`, `SystemInfo.deviceUniqueIdentifier`, or custom web endpoints. The built-in UnityWebRequest engine modules in the manifest are engine modules, not evidence that the app makes requests. This search result is not a substitute for reviewing the final built package and all transitive SDKs.

## 3. Local profile fields

The `GameProgression.SaveData` profile currently contains:
- schema version;
- current level number and deterministic seed;
- coin, hint, completed-level, and experience counters;
- normal/Hard completion and reward state;
- active and suspended puzzle placements (piece ID and grid coordinates);
- Daily active date/seed/placements and completed Daily date keys;
- Sound, Music, and Vibration boolean preferences.

The profile is written as JSON to app-private persistent storage with a backup/temporary-file recovery strategy. The inspected profile schema contains no name, email address, phone number, precise location, contacts, photos, microphone recording, or payment credentials. This is a source-level statement about the inspected schema, not a claim about platform SDK data.

## 4. Google Play Games conditional data flow

The approved integration contract is a client-only Google Play Games leaderboard:
- one integer score: highest normal progression level completed;
- a score is submitted after a normal completion has been durably saved and only when authenticated;
- Daily Challenge and Hard completions are excluded;
- native Google Play Games UI supplies player identity and leaderboard presentation;
- no custom account, backend, cloud save, offline score queue, or server-authoritative validation is implemented.

Once enabled, the exact GPGS plugin release and configuration govern applicable Data safety declarations. Re-check Google's current SDK data-disclosure documentation and inspect the plugin package, transitive dependencies, generated Android resources, merged manifest, and actual network/data behavior. Do not assume a generic SDK declaration exactly matches the shipped configuration.

## 5. Store declaration work still open

- [ ] Inspect the `submitAnalytics` PlayerSettings field in Unity `6000.6.5f1` UI and record its meaning; decide whether it should remain enabled.
- [ ] Import the approved GPGS plugin and re-run package/source dependency inventory.
- [ ] Inspect Android merged manifest, declared permissions, and transitive SDKs from the actual build.
- [ ] Confirm the exact data collection, sharing, processing purposes, and retention for every enabled SDK/service.
- [ ] Complete Google Play Data safety, ads, app access, target audience, content rating, and permissions declarations from the actual shipped configuration.
- [ ] Provide and verify the public privacy policy URL and developer support contact.
- [ ] Confirm the store listing and privacy policy describe the actual no-ads/no-purchases build while Phase E remains skipped.


## 6. Android permission and package baseline (source-only)

The current PlayerSettings snapshot records:

| Setting | Serialized value | Interpretation / action |
|---|---:|---|
| Minimum Android API | `26` | Configured minimum; reconfirm after final SDK selection |
| Target Android API | `0` | Unresolved; not a concrete target API. Inspect Android Player Settings and generated Gradle output in the agreed Editor |
| Force Internet permission | `0` | Unity is not explicitly forced to add INTERNET by this toggle; SDK manifests may still contribute it |
| Force external-storage permission | `0` | Unity is not explicitly forced to add legacy external-storage permission by this toggle |
| Custom main/launcher manifest | disabled | No project-owned custom Android manifest was found |
| Custom Gradle templates | disabled | No project-owned main, launcher, or base Gradle template was found |
| Custom keystore | disabled; keystore name/alias empty | Signing is not configured in source |

Repository inspection found no `Assets/Plugins/Android/AndroidManifest.xml`, main/launcher/base Gradle template, or Gradle properties template. The package manifest has no GPGS dependency yet. Source searches did not find app-owned Android runtime permission requests, Android Java permission calls, or explicit permission strings. This is a bounded source search, not proof of the permissions in the final package.

### Expected permission review after plugin installation

- Inspect the Unity-generated manifest and the merged manifest from the actual Android build.
- Attribute every permission to Unity, the GPGS plugin, its transitive dependencies, or app code.
- Confirm whether `android.permission.INTERNET` is present and required for GPGS; do not add broad permissions pre-emptively.
- Reject unnecessary location, contacts, camera, microphone, SMS, phone, storage/media, notification, or advertising permissions unless an approved feature and its actual dependency require them.
- Check exported activities/services/receivers, intent filters, backup policy, cleartext traffic, and network security configuration as part of the eventual package review.
- Recheck the merged manifest whenever the plugin version or dependency graph changes.

No permission declaration should be added merely to silence a build warning. The final permission list must be derived from the built package and approved feature set.

## 7. Evidence limits

This inventory is based on repository source and serialized project settings. It does not establish:
- the contents of an Android merged manifest or APK/AAB;
- the behavior of a plugin that has not been imported;
- runtime network traffic;
- the effective Unity Editor interpretation of `submitAnalytics: 1`;
- Play Console configuration or Data safety answers;
- legal sufficiency of a privacy policy.

**Release status:** Privacy and Data safety declarations remain blocked pending exact SDK/plugin selection, Editor review, and Android package inspection.

## 8. Release configuration and diagnostic inventory

The source-side release configuration audit found:

- The approved company, product name, Android application ID, bundle version, and Android version code match the serialized PlayerSettings values.
- The build scene list contains one enabled scene, Assets/JT/Scenes/JT_FirstPlayable.unity. This is not a successful Unity build or startup test.
- AndroidTargetArchitectures is serialized as 2; the enum/bitmask meaning was not inferred. The effective ABI selection must be checked in Android Player Settings.
- scriptingBackend and managedStrippingLevel contain empty per-platform maps in the inspected snapshot. The effective Android backend and stripping level remain unresolved and must be confirmed in the Editor.
- Player log output is enabled (usePlayerLog: 1). The serialized crash-report API flag is disabled (enableCrashReportAPI: 0); Unity Connect Cloud Diagnostics is also disabled. These settings do not establish Android OS or future SDK crash-reporting behavior.
- Runtime code intentionally logs save failures/recovery, invalid placement attempts, generation failures, subscriber exceptions, and optional GPGS authentication failures. No app-owned Application.logMessageReceived handler was found in the bounded source search. Actual release-player log volume and content have not been tested.
- Android icon texture assignments are empty. The Unity splash screen is enabled, but no custom splash logo or Android splash image is assigned. The runtime mascot source image is not a substitute for approved app/store artwork.
- No approved Play Store icon, feature graphic, or final store screenshot set was established by this repository settings audit.

Before release, confirm ABI/backend/stripping/target API in Unity, review runtime logs in a non-development player, assign approved app/adaptive icon and splash artwork, and prepare store listing art. No PlayerSettings or asset assignment was changed during this source-only audit.



## 9. Customer-facing privacy, legal, and support surface audit — 2026-12-05

Source inspection of the active Settings composition in Assets/JT/Scripts/Runtime/Flow/SecondaryScreenLayout.cs found only Sound, Music, Vibration, display-only Language: English, and Close controls. No privacy policy, terms of service, support/contact action, or legal-information route is built by this Settings screen.

A bounded repository code search for Application.OpenURL, mailto, privacy-policy/support URL strings, and related link patterns returned no active app-owned URL-opening implementation or verified public legal/support destination. The active runtime copy audit likewise contains no approved policy URL or support contact.

**Assessment:** the current source does not provide an in-app privacy/legal/support destination. This is a release-readiness gap, not a reason to invent a URL or email address. Keep the public privacy-policy URL and developer support contact as owner-supplied inputs. Before release, verify that the policy is publicly reachable, identifies the correct app/developer, matches the actual shipped data flows and enabled SDKs, and is linked in the Play listing as required. Decide explicitly whether an in-app Settings link is part of the product requirement; do not add a nonfunctional placeholder.

This source-only check does not constitute legal advice, policy sufficiency review, Play Console validation, or a final package inspection.
