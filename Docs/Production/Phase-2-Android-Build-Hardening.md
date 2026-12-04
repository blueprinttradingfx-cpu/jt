# Phase 2 — Android Build Hardening

**Status:** In progress — repository-side build configuration started; Unity Editor and device verification pending.  
**Unity Editor:** `6000.6.5f1`  
**Branch:** `main`

## Scope

Prepare JT for a reproducible Android development/release build. This phase covers build-scene registration, Player Settings, Android architecture/backend/API configuration, signing, build validation, and device smoke testing. It does not authorize a store release.

## Confirmed project configuration

- Company: `RaileyGames`
- Product: `Railey's Jiga Cats Puzzle`
- Version: `1.0`
- Android version code: `1`
- Android application ID: `com.raileygames.jigacatspuzzle` (explicitly confirmed by project owner)
- Orientation: portrait only
- Minimum Android API: `26`
- Target Android API: Unity automatic/default (`0` in serialized Player Settings); verify the resolved target API in the Editor before release.

## Repository changes

| Change | Status | Commit |
|---|---|---|
| Add `JT_FirstPlayable.unity` to Build Settings | Committed | `7407a22` |
| Confirm Android application ID in Player Settings | Already present in current `main` snapshot | — |
| Confirm publisher/product/version/orientation | Present in current `ProjectSettings.asset` | — |

## Remaining work

### A. Unity Editor validation
- [ ] Open using Unity `6000.6.5f1` and allow import/compilation to finish.
- [ ] Confirm Build Settings contains only the intended startup scene, enabled.
- [ ] Confirm Android Build Support, SDK, NDK, and OpenJDK are installed and selected.
- [ ] Inspect Android Player Settings in the Editor; explicitly decide IL2CPP vs Mono, ARM64 architecture, API compatibility, managed stripping, target API, and graphics APIs. Do not infer these from empty/default serialized platform maps.
- [ ] Confirm no custom manifest/Gradle templates or permissions are unintentionally enabled.
- [ ] Verify package identifier and version values in the Android Player Settings UI.
- [ ] Re-run the full EditMode suite and attach the XML report. Phase 1 is still awaiting a verified green result.
- [ ] Run PlayMode smoke tests before attempting a device build.

### B. Android build validation
- [ ] Produce a development APK first; do not configure or commit signing credentials in the repository.
- [ ] Install on a physical Android device and verify launch, safe areas, touch/drag interactions, Android Back, pause/resume, process restart, and save restoration.
- [ ] Inspect logcat for crashes, permission issues, missing assets, and lifecycle errors.
- [ ] Record device model, Android version, build settings, build artifact checksum, and source commit.
- [ ] Only after the development build passes, configure a private release keystore outside source control and create a signed AAB.

### C. Release-only checks
- [ ] Resolve target API to the current Google Play requirement at release time.
- [ ] Verify signing fingerprints and Play Console package registration.
- [ ] Complete Google Play Games Services only when its plugin/resource/tester configuration is ready.
- [ ] Complete privacy, Data safety, content rating, and store listing declarations based on the actual shipped SDKs and features.

## Gate conditions

Phase 2 can be considered technically complete only when a clean Android build is produced from the recorded source commit and passes physical-device smoke testing. Store release remains blocked until the full release gate, including Play Games Services and store declarations, is verified.

**Important:** Phase 1 is not yet verified green. Phase 2 repository preparation can proceed, but do not treat Android build or release validation as passed until the latest Unity EditMode report is clean and PlayMode verification is complete.
