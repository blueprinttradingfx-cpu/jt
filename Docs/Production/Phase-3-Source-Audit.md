# Phase 3 — Source Quality Audit

> **Historical snapshot:** This audit predates the 2026-12-05 ad-free launch cleanup. Its Remove Ads layout and route references describe the earlier source state; the class, route, and scene objects have since been deleted.

**Audit date:** 2026-12-05  
**Repository:** `blueprinttradingfx-cpu/jt`  
**Branch:** `main`  
**Audited source head:** `7caa4b7fac384b5440ea612d4e1927d6b2cb89b7` (latest runtime implementation reviewed; regression tests follow in `9ede0c9`)
**Unity Editor:** `6000.6.5f1`  
**Evidence level:** Source inspection plus owner-reported Unity Play Mode accessibility audit (48 buttons, 137 labels, 0 findings) and owner-reported passing full TestRunner after the latest audit changes. No Android/device certification.

This audit is not a Unity runtime, visual, performance, or device certification. Phase 2 Android build hardening was explicitly skipped by the project owner.

## 1. Current phase status

- Phase 1: **Passed**, confirmed by the project owner.
- Phase 2: **Skipped by decision**. Android APK/AAB, signing, installation, and device QA are not part of this phase.
- Phase 3: **In progress**. Source-side quality review and documentation may proceed; Editor visual verification remains a later evidence step.

## 2. Accessibility and UI diagnostics

### A11Y-001 — Wrong hierarchy passed to the audit

**Status:** Fixed in source; owner-reported Play Mode audit inspected 48 buttons / 137 labels and reported 0 findings.

The scene places `ScreenFlowController` on a separate GameRoot object while interactive controls are descendants of the root Canvas. The previous diagnostic inspected the controller's root and could therefore report zero buttons and labels despite visible UI.

The current implementation enumerates root Canvases and audits each Canvas hierarchy, falling back to the controller root only if no root Canvas is found. Regression test `LogReport_FindsUndersizedButtonWithinCanvasHierarchy` constructs an undersized button beneath a Canvas and expects the warning.

Related commits: `ff00ad9`, `ec964ff`, `5ccc01b`, `362482d`, `9164533`, `91d99c0`, `8570c2a`.

### Diagnostic limitations

- Touch targets are measured using the RectTransform dimensions and lossy scale. Validate actual touch usability on narrow portrait devices; the code audit cannot substitute for physical touch testing.
- Contrast is estimated against the nearest opaque ancestor Image. Layered backgrounds, sprites, gradients, transparency, and text effects can make the estimate differ from the final composited pixels.
- Overflow checks cover legacy uGUI `Text`; they do not automatically certify sprite-based text, custom glyphs, or third-party text renderers.
- The audit runs after runtime layouts have been constructed. Because it traverses inactive descendants, hidden screens and modals do not need to be opened first.

### Remaining UI verification

The owner-reported Play Mode audit now inspects 48 buttons and 137 text labels and reports 0 findings. The owner also reports the full TestRunner passed after the latest audit changes. This clears the automated checks currently implemented in `UiAccessibilityAudit`; it does not certify rendered contrast, sprite-based text, visual layout fidelity, focus order, or physical touch usability.

- Inspect Home, Gameplay, Daily, Ranks, Shop, Settings, Pause, Level Complete, Game Over, Hard dialog, and Remove Ads visually.
- Compare approved 390 × 844 layouts with narrow and short portrait reference sizes.
- Review focus/navigation order and touch usability when Unity/device verification resumes.

## 3. Localization and dynamic text

**Source assessment:** A localization-ready foundation exists.

- `UiTextCatalog.Resolve` provides exact-key translations with English source text as fallback.
- `UiTextCatalog.Format` uses the current culture and falls back to the source format if a translation has an incompatible format string.
- `LocalizedUiText` subscribes to language changes while enabled and unsubscribes on disable.
- Runtime layouts bind dynamic labels through `LocalizedUiText.Bind` / `BindFormat` in the inspected paths.

**Audit result:** The inspected generated screen layouts bind their dynamic UI labels through `LocalizedUiText.Bind` / `BindFormat`; `UiTextCatalog` uses exact source-copy keys, empty/missing-entry fallback, culture-aware numeric formatting, and source-template fallback for malformed translated formats. `LocalizedUiText` refreshes on catalog changes and unsubscribes when disabled. Home's month abbreviation is formatted with the active .NET current culture and uppercased invariantly; a future locale provider must set the culture consistently with its translation dictionary.

**Accepted boundary:** No approved additional languages or locale-selection UX is currently established. Settings therefore remains display-only English. Do not add a language selector or claim translated-language support until a language set, culture policy, and UX are approved. Continue routing all new dynamic labels through the catalog.

## 4. Audio and sensory feedback

**Source assessment:** Current runtime audio is procedurally generated; no imported production audio clips are required by the current `SoundDirector` implementation.

- `ProceduralSynth` is pure C# and renders mono PCM at 32 kHz.
- `SoundDirector` renders eleven cue slots and a looping ~23-second music track on a worker task, then creates Unity AudioClips on the main thread in `Update`. Playback is presentation-only and listens to `GameplayFeedback`.
- Sound effects and music use separate `AudioChannelSource` routing.
- `GameAudioService` applies independent persisted Sound and Music preferences to registered sources, including late registrations.
- `HapticFeedback` checks the user's preference, mobile platform, and vibration capability before calling `Handheld.Vibrate()`.
- Gameplay feedback events are presentation-only; the sound listener does not own puzzle state.

**Open / device-only:** perceived loudness, mix quality, music loop audibility, interruptions, background/foreground behavior, Android audio focus, and vibration behavior have not been certified on physical devices. EditMode synthesis tests verify finite, audible-range samples, but do not establish that the mix sounds good or that Unity playback works correctly on target devices. The older MegaScenes audio prompts are optional replacement-asset drafts, not the current runtime audio implementation.

No external audio license is currently required for the inspected generated waveforms; if external assets are added later, record provenance and license before import.

## 5. Runtime lifecycle and persistence

### Positive source findings

- `GameProgression` stores versioned JSON under `Application.persistentDataPath`.
- The service keeps a backup profile and uses temporary-file/replace logic in the save path.
- Unsupported or unreadable profile data is preserved rather than blindly overwritten with defaults.
- The service attempts a save when the application is paused.
- Piece dragging cancels an active drag on focus loss and application pause.
- Audio and feedback listeners subscribe on enable and unsubscribe on disable.
- Daily completion and normal/Hard rewards use durable state checks to prevent duplicate grants.

### Existing regression coverage and remaining lifecycle QA

`GameProgressionTests` already contains EditMode coverage for recovery from a valid backup, preservation of unsupported/corrupt profile files, recovery-save behavior without replacing a known-good backup, save-failure rollback for rewards and active snapshots, and reload of normal, Hard, and Daily progression state. It also verifies independent audio preference persistence and failure rollback. The owner reports the full TestRunner passed before the newly added primary-screen transition test; that new test remains pending.

Still deferred to runtime/device verification:
- Terminate the process during an actual save and verify primary/backup recovery on the target filesystem.
- Exercise app pause/resume and quit callbacks in Unity Play Mode and on Android.
- Verify active normal, Hard, and Daily placements after a real process death/relaunch.
- Verify audio playback and settings survive relaunch and still route independently.
- Verify Android Back and nested modal behavior on a device (deferred with Phase 2).

## 6. Runtime stability and performance review

### Event and initialization lifecycle

The reviewed long-lived listeners use paired subscription cleanup:

- `ScreenFlowController` removes its `PuzzleGameFlow`, progression, layout, and secondary-screen event handlers in `OnDestroy`.
- `SoundDirector` and `MascotCatView` subscribe to `GameplayFeedback` while enabled and unsubscribe on disable.
- `LocalizedUiText` subscribes to catalog changes while enabled and unsubscribes on disable.
- `AudioChannelSource` registers/unregisters with `GameAudioService`; the service also discovers already-present active and inactive channel components during initialization.

Scene-wide searches are used during setup or the development-only accessibility audit, not in the reviewed per-frame gameplay/drag paths. The runtime has several small per-frame layout/animation checks (`SafeAreaFitter`, `BoardViewportFitter`, cat views, floating text); these are bounded by screen changes or active animated UI objects. No source-only evidence currently justifies removing them or undertaking a broad refactor.

### LIFE-002 — Primary screen transition lock released too early

**Status:** Fixed in source; Unity verification pending.

`ScreenFlowController.SetPrimaryScreen` set `_transitioning = true` while starting CanvasGroup fades, but then immediately reset it to false. That bypassed the existing `LateUpdate` transition-settlement check and allowed subsequent navigation calls while a primary-screen fade was still active. The immediate reset was removed; `LateUpdate` now owns releasing the lock after `HasActiveTransitions()` reports no active fades. With reduced motion, transitions settle immediately and the next `LateUpdate` releases the lock.

A focused regression test was added to `UiTransitionTests` to assert the lock remains set after navigation, rejects a second primary-screen request, and clears after the next transition check. Review then identified that returning to Gameplay with a persisted completion must still open its Level Complete modal while the coordinated screen transition is locked. `ShowGameplay` now uses a narrowly scoped `allowDuringPrimaryTransition` path for that result modal, and a second regression test covers it. Commits: `abcb5a3` (runtime lock fix), `de96f9b` / `86474f9` (test and isolated setup), `62c3715` (preserve completion modal during coordinated navigation), `4871e18` (modal regression test), `019c8ea` (assert rapid navigation is rejected during the lock). Both new transition tests require Unity execution. A follow-up source review found that `ResumeGameplay`, `RestartLevel`, `NextLevel`, and `RetryAfterGameOver` did not independently reject calls while `_transitioning` was true. These modal action entry points now share the same transition guard; `ResumeGameplay_DoesNotDismissPauseWhileTransitionIsActive` covers the observable modal-stack regression. Commits: `78b8403` (runtime guards), `8ee09c7` (regression test). The new test and full TestRunner still require Unity execution.

### LIFE-003 — Progression change-listener isolation

**Status:** Fixed in source; Unity verification pending.

`GameProgression.SaveAndNotify()` persisted the profile and then invoked `Changed` as one multicast delegate. If any UI/presentation subscriber threw, the exception could escape after the save had already succeeded and prevent later subscribers from refreshing. The mutation was durable, but the caller could observe an exception and listeners later in the invocation list would not run.

The service now invokes each `Changed` subscriber independently, logs an exception from a failing listener, and continues notifying the remaining listeners. This follows the existing isolation policy used for `NormalLevelCompleted`, whose platform callbacks must not interrupt a durable completion.

Regression test: `Changed_ListenerExceptionDoesNotInterruptDurableMutationOrOtherListeners` verifies the profile is saved, the mutation remains applied, and a later listener still runs after an earlier listener throws.

Commits: `238b056` (runtime), `3463ea3` (test). Unity execution is pending.

### LIFE-004 — Gameplay presentation event isolation

**Status:** Fixed in source; Unity verification pending.

`GameplayFeedback` is explicitly presentation-only, but its event raisers previously invoked multicast delegates directly. A throwing sound, mascot, or effects subscriber could therefore abort the caller's input/gameplay sequence and prevent later presentation listeners from receiving the event. All event raisers now dispatch each subscriber independently, log listener exceptions, and continue. This does not suppress the exception log or hide listener defects; it prevents presentation code from taking down the gameplay call path.

Regression test: `PlacementHover_ListenerExceptionDoesNotBlockOtherPresentationListeners` verifies that a throwing listener is logged, the raise call returns normally, and the next listener still receives the event.

Commits: `430b110` (runtime), `9a98013` (test). Unity execution is pending.

### LIFE-006 — Cancelled drag must restore a previously committed placement

**Status:** Lifecycle cancellation exists in source; regression coverage added; Unity execution pending.

`PieceDragController` already cancels an active drag on application focus loss, application pause, and component disable. Review confirmed that cancellation must restore both the visual board position and the authoritative normal/Hard session placement when the player was dragging a piece that had already been committed. Added focused EditMode regression tests for the focus-loss and application-pause callbacks. Each test starts from a committed placement, emulates the temporary session removal performed by `OnBeginDrag`, invokes the lifecycle callback, and asserts that the drag settles, the original placement returns to the session, and the view returns to the board.

These tests exercise the lifecycle callback and restoration path with a real `PuzzleSession` and generated uGUI board/piece objects. They do not simulate OS-level focus transitions, multitouch interruption, or Android process suspension; those remain runtime/device checks.

### LIFE-005 — Returning a placed piece to the tray did not persist the removal

**Status:** Fixed in source; Unity verification pending.

`PieceDragController.OnBeginDrag` removes a previously committed piece from the authoritative normal/Hard session. When the player dropped that piece back into the tray, the tray-return branch restored its visual tray position and refreshed the board, but returned without notifying `PuzzleGameFlow`. Unlike a successful board placement and the dedicated Undo action, the changed placement snapshot was therefore not saved. A relaunch could restore the piece to its previous board position.

The drag controller now raises `PlacementRemoved` only when a piece that was already committed is returned to the tray. `PuzzleLevelPresenter` forwards that event, and `PuzzleGameFlow` persists the current mode's active session through the existing `PersistProgress()` path. If the save fails, the existing last-durable-session recovery path rebuilds the board. The drag state is settled before dispatch so a recovery rebuild can safely replace the view hierarchy.

Regression test: `PuzzleGameFlow_PlacementRemovedPersistsCurrentSessionSnapshot` verifies that the flow's removal handler writes the current session placement list instead of retaining a stale saved placement.

Commits: `8b0e38b` (drag event), `7b95e80` (presenter forwarding), `9e0cd8b` (durable save handler), `2607fa7` (regression test). Unity execution is pending.

### Performance boundary

The source inspection found several large orchestration classes, including `GameProgression`, `PuzzleGameFlow`, `ScreenFlowController`, and `PieceDragController`. Their size is a maintainability concern, not proof of a runtime performance problem.

No evidence from this source pass justifies a broad refactor. Keep changes targeted. Defer startup timing, frame pacing, GC allocation, memory, thermal, and audio-thread profiling to a future measured device pass; do not infer performance from source line counts.

## 7. Diagnostics, SDK, and privacy inventory

### Repository package inventory

The inspected `Packages/manifest.json` contains the Unity Input System, uGUI, IDE integrations, and built-in Unity modules. It does not declare third-party ad, billing, analytics, or crash-reporting SDKs. The Unity Analytics module is a built-in engine module and should not be confused with an enabled analytics service.

`ProjectSettings/UnityConnectSettings.asset` currently has Unity Connect disabled, Unity Analytics disabled, Unity Ads disabled, Unity Purchasing disabled, Insights disabled, and Cloud Diagnostics reporting disabled. However, `ProjectSettings/ProjectSettings.asset` also contains `submitAnalytics: 1`. This legacy PlayerSettings flag is distinct from the Unity Connect service toggles; its effective meaning and default should be checked in the Unity 6000.6.5f1 Player Settings UI before changing it. Do not equate it with an enabled third-party analytics SDK, and do not hand-edit the serialized value blindly.

### External integrations

- Google Play Games Services has a reflection-based bridge in source, but the GPGS Unity plugin is not declared in the package manifest and is not yet configured in the scene/Play Console. Treat leaderboards as unconfigured and not live.
- Monetization Phase E was explicitly skipped. No ads or billing SDK is declared in the manifest; Remove Ads is a UI reservation, not an active purchase flow.
- No third-party crash-reporting provider or analytics vendor is declared in the inspected package manifest.

### Input backend and Android Back route

The project serializes `activeInputHandler: 2`, enabling both the legacy Input Manager and the Input System. The first-playable scene contains `InputSystemUIInputModule` and `AndroidBackNavigationRelay`, but no `PlayerInput` component or Back action asset reference. `ScreenFlowController` includes a legacy `Input.GetKeyDown(KeyCode.Escape)` fallback under `ENABLE_LEGACY_INPUT_MANAGER`.

The scene validator previously treated the missing PlayerInput Back action as a hard error even though the legacy fallback is compiled in the current Both configuration. It now emits a warning when the legacy input backend is enabled and retains the hard error for Input System-only projects. The warning explicitly requires physical Android Back verification; the source audit cannot establish that the device maps Back to Escape. Commit: `868bf82`.

### Android Player Settings snapshot (source-only; Phase 2 remains skipped)

The current serialized Android configuration includes:

- Minimum SDK: API 26.
- Target SDK: `0` (Unity default/automatic resolution); the resolved target must be checked in the eventual build and meet the then-current Play requirement.
- `AndroidTargetArchitectures: 2`; confirm the architecture label in Unity Player Settings rather than relying on the serialized enum when preparing the release build.
- `ForceInternetPermission: 0` and `ForceSDCardPermission: 0`.
- `AndroidMinifyRelease: 0` and `AndroidMinifyDebug: 0`; no minification decision has been validated against a built artifact.
- `AndroidKeystoreName` and `AndroidKeyaliasName` are empty; `androidUseCustomKeystore: 0`. No signing configuration or credentials are committed, as expected for a source repository.
- `EditorBuildSettings.asset` contains one enabled scene: `Assets/JT/Scenes/JT_FirstPlayable.unity`.

These values are an inventory, not approval to change release settings. Before a future Android build, confirm the target API, ABI selection, scene inclusion, signing mode, minification/stripping, and merged permissions in Unity and inspect the generated artifact. No APK/AAB or signing check was performed in this phase.

### Permissions and disclosure

`ProjectSettings/ProjectSettings.asset` has `ForceInternetPermission: 0` and `ForceSDCardPermission: 0`; `Assets/Plugins/Android/AndroidManifest.xml` is absent in the current repository. This is not a final merged-manifest audit. The eventual GPGS plugin may contribute required permissions such as network access, so inspect the generated/merged manifest after plugin integration and before store declarations.

**Required before release:** inspect the actual Android merged manifest and all transitive SDKs in the signed candidate; reconcile Google Play Data safety, ads, target-audience, content-rating, and app-access declarations with the exact shipped build. No privacy declaration should be inferred solely from the current source manifest.

## 8. Findings and next actions

| ID | Finding | Status | Next action |
|---|---|---|---|
| A11Y-001 | Accessibility audit inspected GameRoot instead of Canvas UI | Fixed; owner reports 48 buttons / 137 labels / 0 findings | Visual layout, focus-order, and device touch review remain open |
| A11Y-003 | Initially inactive screens were omitted from the one-time audit | Fixed; owner reports full TestRunner passed | Keep inactive descendants in sizing/overflow checks; contrast only evaluates active labels |
| A11Y-002 | Contrast estimate can be inaccurate for layered backgrounds | Known diagnostic limitation | Visually inspect actual composited screens |
| LOC-001 | Localization foundation exists; English only is approved | Accepted | Keep source strings catalog-bound; no unapproved locale UI |
| AUD-001 | Procedural audio and independent channel routing exist | Source reviewed | Listening/interruption QA later |
| LIFE-001 | Save-on-pause and drag cancellation exist | Source reviewed | Process-death and relaunch tests later |
| LIFE-002 | Primary-screen transition lock cleared before fades settled | Fixed in source; regression test added, Unity verification pending | Pull latest main and run full EditMode TestRunner; smoke-test rapid screen navigation |
| PERF-001 | Large orchestration classes and bounded per-frame view updates | Monitor | Refactor only with a specific defect or measured need; profile on device later |
| PRIV-001 | Unity Connect/Analytics/Ads/Purchasing/Cloud Diagnostics services disabled; legacy PlayerSettings `submitAnalytics: 1` remains | Unity UI meaning requires confirmation | Inspect the Player Settings label/help in Unity 6000.6.5f1; decide whether to disable the legacy hardware/statistics submission option; do not hand-edit YAML |
| PRIV-002 | GPGS bridge exists but plugin/Play Console setup is absent; monetization skipped | Not live / deferred | Audit merged manifest and SDK disclosures only after approved GPGS integration |
| INP-001 | Scene has Input System UI module and Back relay but no PlayerInput Back action; legacy Escape fallback is enabled | Validator now warns rather than errors in Both mode; physical Android behavior unverified | Verify physical Back on device when Phase 2 resumes; add PlayerInput Back action before Input System-only migration |

### LIFE-006 — Gameplay flow event subscriber isolation

**Status:** Fixed in source; Unity verification pending.

`PuzzleGameFlow` publishes `LevelChanged` after a generated session is presented and `LevelCompleted` only after the completion record is durable. Both events previously used direct multicast invocation: one faulty screen/presentation subscriber could throw through the flow call stack and prevent later subscribers from receiving the notification. The flow now snapshots each invocation list and invokes subscribers independently, logging an exception while continuing dispatch.

Regression test: `PuzzleGameFlow_PublicEventListenerExceptionsDoNotInterruptOtherSubscribers` covers both public events and verifies later listeners still run after an earlier listener throws.

- Runtime: `fc49acfcef16293283c6e07a45023a721184367e`
- Test: `1de4da036a5a46c58e5ab3e39927b1e968feeacb`

Unity verification is pending. This change does not certify event ordering under real scene transitions; retain the existing Play Mode navigation smoke test.

### LIFE-007 — Presenter event subscriber isolation

**Status:** Fixed in source; Unity verification pending.

`PuzzleLevelPresenter` previously invoked `PlacementCommitted`, `PlacementRemoved`, and `LevelCompleted` as direct multicast events. A throwing observer could interrupt the drag callback and, on a completing placement, prevent the completion event from being published. Each presenter event now dispatches subscribers independently and logs failures while continuing. The committed-event dispatch completes before the presenter evaluates and publishes level completion.

Regression test: `PuzzleLevelPresenter_EventListenerExceptionsDoNotBlockOtherSubscribers` exercises all three event dispatch paths and verifies later listeners still run.

- Runtime: `2c62a80287d900b5def1a9ef07fe4fb5d41784c5`
- Test: `2bcf394ca3cfbc2800959d1c457330bb87d0c5f4`

Unity verification is pending.

### LIFE-008 — Piece drag event subscriber isolation

**Status:** Fixed in source; Unity verification pending.

`PieceDragController` commits or removes a placement in the authoritative session before publishing its presentation/undo events. Those events previously used direct multicast invocation. A throwing subscriber could therefore interrupt the drag callback after the session had already changed, skip subsequent notifications, and leave observers out of sync. `Committed`, `PlacementCommitted`, and `PlacementRemoved` now invoke subscribers independently and log failures while continuing dispatch. This applies to both pointer-driven placement and `TryAutoPlace`.

Regression test: `PieceDragController_EventListenerExceptionsDoNotBlockOtherSubscribers` covers all three event types.

- Runtime: `451d15607633ae10b73822570276af8008938b05`
- Test: `de2c95b536f39baf5a88cc070990ac802fe1b0f9`

Unity verification is pending; retain normal, Hard, undo, tray-return, and autoplay Play Mode checks.


**Follow-up correction:** A final pointer-path scan found two remaining direct event invocations in `OnEndDrag`; the earlier replacement had covered the auto-placement path but not the pointer placement branch. Both pointer-path invocations now use the isolated dispatchers. The existing regression test covers the dispatcher behavior; end-to-end drag integration still requires Play Mode verification.

- Pointer-path correction: `ecd5e77611d42f28ae6aff5e569154f158ba6242`

### LIFE-009 — HUD action event subscriber isolation

**Status:** Fixed in source; Unity verification pending.

`MockupHudController` exposes action events for profile, remove-ads, reward chest, hint requests, and power-up activation results. A subscriber exception could escape a button callback or `TryActivateHint` after an inventory operation had already succeeded, interrupting subsequent observers. Action and `PowerUpKind` event dispatch now invoke subscribers independently and log failures.

Regression test: `MockupHudController_ActionEventListenerExceptionsDoNotBlockOtherSubscribers` covers both event signatures.

- Runtime: `c86d81aba2e9728c40a063590d6af9c3e8ee5cf5`
- Test: `138bf4b4cc86d94c3ced92bb20a036ac268dfdd7`

Unity verification is pending.

### LIFE-010 — Localization event subscriber isolation

**Status:** Fixed in source; Unity verification pending.

`UiTextCatalog.SetTranslations` replaces the active translation dictionary before notifying `LanguageChanged`. A failing observer previously escaped after the new dictionary was already active and prevented later UI observers from refreshing. The catalog now dispatches each listener independently and logs exceptions without aborting the notification pass.

Regression test: `UiTextCatalog_LanguageChangedListenerExceptionDoesNotBlockOtherSubscribers` verifies that later observers still run.

- Runtime: `3da5dad855929c2ff32872bc405d1ede1afd2f48`
- Test: `f74b52ea5baa15b8e625475e59860d53b761e878`

Unity verification is pending.

### LIFE-012 — Application-pause persistence callback coverage

**Status:** Regression coverage added; Unity execution pending.

`GameProgression.OnApplicationPause(true)` calls the same durable save routine used by profile mutations, while resume (`false`) intentionally performs no write. Added focused EditMode tests that invoke the Unity lifecycle callback directly and verify the current coin/hint snapshot is written on pause and that resume does not create or rewrite a save file.

These tests cover callback wiring and the serialized profile values. They do not simulate an operating-system process kill, filesystem interruption, or Android lifecycle behavior; those remain device/runtime verification.

### LIFE-011 — Secondary screen event subscriber isolation

**Status:** Fixed in source; Unity verification pending.

`SecondaryScreenLayout` publishes navigation, leaderboard, shop, purchase-confirmation, and audio-preference events. Its settings toggles mutate their local state before publishing audio changes, and confirmation closes before the purchase callback. Direct multicast invocation allowed a failing observer to interrupt the callback chain. All four event signatures (`Action`, `Action<LeaderboardPeriod>`, `Action<PowerUpKind>`, and `Action<bool,bool,bool>`) now dispatch listeners independently and log exceptions.

Regression test: `SecondaryScreenLayout_EventListenerExceptionsDoNotBlockOtherSubscribers` covers the zero-argument, power-up, and audio-settings signatures.

- Runtime: `66b7b2b75e6dbf272d50a643367af86a1bef3cd2`
- Test: `8f9144b1ea09894e5bf5a760dcfb5f9e4f031bf1`

Unity verification is pending.

## 9. Phase 3 completion boundary

Phase 3 source work can close only when confirmed source defects are fixed, the relevant regression suite is green, the accessibility report is reviewed, and the audio/text/lifecycle inventory is complete.

This does not certify Android release readiness. Android build/signing/device QA, Google Play Games end-to-end verification, and Play Console release checks remain outside this phase because Phase 2 was skipped.


## 2026-12-05 follow-up — guard normal saves during Hard progression

Source review found that `SaveActivePuzzle` serialized the normal snapshot without checking whether the profile's endless progression slot was currently owned by Hard Mode. Normal gameplay currently routes to the Hard-specific save method, but the persistence API itself allowed a stale or misrouted normal write to replace the current level/seed and normal placement snapshot while leaving the Hard mode flag set.

The method now rejects normal-session writes while `currentLevelIsHard`, `isHardCatchUp`, or suspended-normal catch-up metadata is active. This keeps the API boundary consistent with the dedicated `SaveActiveHardPuzzle` path and preserves both normal and Hard snapshots.

- Runtime guard: `7db6b0152f4f6c5366ae97f991b580513a195b9a`
- Regression test: `7ef9db978ce7263288234231686105b6691d1440`

**Verification:** source and EditMode regression test are committed to `main`. Unity compilation and TestRunner execution are pending. The test asserts that a normal save is rejected and that the active Hard level identity plus both placement snapshots remain unchanged.


## 2026-12-05 follow-up — guard normal level transitions during Hard progression

A second normal-progression entry point had the same ownership gap: `SetActiveLevel` could switch the active level identity to Normal and clear the dedicated Hard placement snapshot while a Hard level was active. This could occur through a stale callback or a future caller even though the current flow routes expected transitions correctly.

`SetActiveLevel` now rejects calls whenever `currentLevelIsHard` is true, in addition to the existing catch-up/suspended-state guards. The dedicated Hard transition path remains `SetActiveHardLevel`; the dedicated catch-up restoration path remains `TryRestoreSuspendedNormalProgression`.

- Runtime guard: `7e5a3750097a3cd99b5e7828c9955347d2ef204a`
- Regression test: `0c176f377b201db682cc278468a35ae83ff85165`

**Verification:** committed to `main`; Unity compilation and TestRunner execution pending. The test verifies that the normal transition is rejected and both placement snapshots plus active Hard identity remain unchanged.


### Follow-up correction — preserve the completed-Hard transition

The initial `SetActiveLevel` guard was narrowed after tracing the normal post-Hard transition. A completed Hard level must be allowed to advance into the next Normal level; only an **incomplete active Hard session** blocks a normal transition. The guard now rejects when `currentLevelIsHard && !currentLevelCompleted`, while retaining the catch-up/suspended metadata protections.

Added `SetActiveLevel_AllowsNextNormalLevelAfterHardCompletion` to verify that a completed Hard level can transition to the next Normal level and its dedicated Hard snapshot is cleared as part of that successful transition.

- Corrected runtime guard: `bb8e9ea257833df05215073b98028a78f8efa69c`
- Regression test: `8da7968e7f4b3e0b216ecdd7c51e03816959d8f3`

Unity compilation and TestRunner execution pending.

## 2026-12-05 follow-up — retry after durable Hard catch-up restoration

A failure window remained after the existing pre-generation check: `TryRestoreSuspendedNormalProgression` commits the profile back to Normal before `GenerateAndPresent` finishes restoring the in-memory session. If the latter fails while repairing an invalid Normal placement snapshot, the profile is Normal but the live flow remains on the completed Hard board. A naïve retry would derive a seed from the old Hard seed and risk replacing the suspended Normal identity.

Added `_hardCatchUpNormalRestorePending`. It is set only after the durable catch-up restore succeeds, remains set if presentation or snapshot repair fails, and makes the next-level retry rebuild from the profile's exact current Normal level and seed. It clears only when a new Hard or Normal session successfully commits to the presenter.

Added EditMode cases for the retry gate: retry only when a catch-up restore is pending and the durable profile has already transitioned out of Hard.

- Runtime retry handling: `06a43b446201aa930e28fe30823f1f8cc21cbfc1`
- Internal retry gate: `4fea938a9cc48b34b9c60efa5ccb802c8930fe64`
- EditMode regression cases: `74de82aac59b1754f16317ea1efc71379c2069f8`
- Test reflection adjustment: `2426b1e724e1c289f93189b6ccdaf283aa961dc8`

**Verification:** source and regression cases are pushed to `main`; Unity compilation and TestRunner execution pending. The tests cover the retry gate; the full Hard 30 transition and induced save-failure recovery still require Play Mode verification.

### Follow-up — route restart/retry through pending Normal restoration

The pending catch-up recovery state now also guards `RestartLevel`. If the durable profile has already returned to Normal while the old Hard board is still displayed, a restart action must not call `ResetActiveHardLevel` against a profile that is no longer Hard. It routes through the same exact Normal identity restoration used by `GenerateNextLevel`. `RetryCurrentSeed` inherits this behavior through `RestartLevel`.

- Restart/retry routing: `2c7035ef89fcb6140908b69da15f88b75c8f9b3e`

Unity execution and Play Mode failure injection remain pending.

## 2026-12-05 follow-up — Daily Challenge UTC rollover

Daily runs are keyed to a UTC date and their placement snapshots remain separate from endless progression. A live Daily session can nevertheless remain in memory across midnight. Without a completion-time date check, finishing yesterday's still-open board after rollover could award yesterday's Daily reward after the new UTC day had begun.

Added a completion guard in `PuzzleGameFlow.HandleLevelCompleted`: a Daily board can be recorded only when its stored date key matches the current UTC date. An expired board is paused and reports `DAILY CHALLENGE EXPIRED — START TODAY'S PUZZLE`; it is not rewarded or marked complete. Starting today's challenge continues through the existing date/seed path and replaces the active Daily snapshot with today's independent run.

Added EditMode coverage for current-date, previous-date, non-Daily, and empty-key cases.

- Runtime guard: `8dfc5304a6c091e90bb81dba414560545d09abed`
- Regression test: `c9990f1f0442a352e17aa0210e336fedfa4de6bf`

**Verification:** source and test are pushed; Unity compilation and TestRunner execution pending. The UTC rollover itself should also be exercised in Play Mode by leaving a Daily board open across midnight UTC and attempting completion.


## 2026-12-05 follow-up — interrupted profile rotation recovery

Reviewed the primary/backup/temp save protocol. The writer serializes to a temporary file before rotating the primary to the backup; the loader intentionally ignores the temporary file and falls back to the backup when the primary is absent or unreadable. Added a regression test for the crash window after the primary has been moved to backup but before the temporary file has been promoted:

- Test: `4cbb8d102e6c0bf8b5a60fba37364b1e675c24c3`
- Scenario: primary absent, valid backup present, partial `.tmp` present; load must restore the backup, and the next successful save must produce a new primary while retaining the known-good backup.

The test is source-added only. Unity compilation and TestRunner execution remain pending. Actual power-loss durability and filesystem semantics still require device testing.


## 2026-12-05 follow-up — enforce UTC date at the Daily reward boundary

The earlier rollover guard in `PuzzleGameFlow.HandleLevelCompleted` prevented the current gameplay route from awarding an expired Daily board. A further API-boundary review found that `GameProgression.RecordDailyCompletion` itself accepted any coherent active date key, so a stale or future caller could bypass the flow-level rule.

The public reward method now delegates to a deterministic internal overload that requires the date key to equal the supplied current UTC date before mutating coins, completion history, or the active Daily snapshot. The public method supplies `DateTime.UtcNow`; tests use the internal time-injected overload for stable previous-day/future-day rejection cases. Existing successful completion tests now derive today's UTC key.

- Runtime: `bdb211bbdadc663f351182266bbc0d752e9c536d`
- Regression tests: `97e777e56d3c02e0e9dce7f04cacd745b0505a51`

Unity compilation and TestRunner execution are pending. The flow-level guard remains in place for immediate player feedback; the progression-layer guard is the authoritative reward boundary.


## 2026-12-05 follow-up — remaining UI event subscriber isolation

A repository-wide event scan found seven presentation components that still invoked public UI events as a multicast delegate. A throwing observer could stop the remaining observers and unwind the originating click/tap action. Added shared `JT.Runtime.Presentation.UiEventDispatcher` and routed the following event sources through per-subscriber exception isolation:

- `PauseScreenLayout`: Resume, Restart, Home
- `GameOverLayout`: Retry, Home
- `HardDialogLayout`: Confirm
- `HomeScreenLayout`: Play, Daily, Ranks, Shop, Settings
- `RemoveAdsLayout`: Close
- `LevelCompleteLayout`: Next Level
- `RaileyAvatarView`: Tapped

Each subscriber is invoked independently; exceptions are logged with the owning Unity object as context, and later subscribers continue.

Regression coverage:
- `UiEventDispatcherTests`: no-subscriber and throwing-subscriber behavior
- `ModalScreenLayoutDesignTests`: Level Complete, Hard dialog, Game Over, Remove Ads, Pause
- `HomeScreenLayoutDesignTests`: Daily card
- `RaileyAvatarViewTests`: avatar tap

Implementation commits: `6a89220`, `b70ea0b`, `5de696a`, `c4bd1e0`, `fce28cc`, `d0103f7`, `f97e7c0`, `748aaed`.
Test commits: `16daeee`, `d75529e`, `8b1d0de`, `4337b10`.

**Verification:** source and EditMode tests are committed. Unity compilation and TestRunner execution remain pending.


### Test assembly access

The EditMode test assembly references `JT.Runtime` separately. The deterministic Daily-date overload and isolated UI dispatcher are intentionally internal runtime APIs, so added `AssemblyInfo.cs` with `InternalsVisibleTo("JT.Domain.Tests")` rather than widening those APIs to public. This is required for the new regression tests to compile.

- Assembly declaration: `769e5613556dfb5d65e3c891c976c99d21609bae`
- Unity metadata: `0fcefa42d7bdecf3cfdb3ec9451e5d203e954222`

Unity compilation remains pending.


### Daily UTC test determinism

Updated Daily completion regression cases to capture one UTC timestamp and pass that same snapshot to the internal date-injected completion overload. This avoids a midnight-boundary race between deriving the test date and invoking the public method. The active-run mismatch case now uses today's key so it actually exercises the missing/mismatched active-run predicate rather than failing only because its date is stale.

- Test updates: `8a48b0d`, `fa125ce`

Unity compilation and TestRunner execution remain pending.


## 2026-12-05 follow-up — leaderboard callback isolation and lifecycle guards

The optional Google Play Games bridge had external status/authentication callbacks that could throw back into provider callbacks. Its asynchronous authentication and score-submission callbacks also captured the service instance without checking whether Unity had destroyed it.

Extended `UiEventDispatcher` with typed `Action<T>` dispatch and routed leaderboard status/authentication callbacks through it. Authentication and score callbacks now return immediately when the service has been destroyed. This keeps platform callbacks from unwinding due to UI observers or accessing a destroyed Unity component.

- Dispatcher typed overload: `78843ba`
- GPGS callback/lifecycle guard: `a98feab`
- Typed dispatcher regression: `2f2ec7a`

The Google Play Games plugin is not imported/configured in the current project; provider integration and Android callback behavior remain unverified. Unity compilation and TestRunner execution remain pending.


## 2026-12-05 follow-up — audio worker-thread exception handling

`SoundDirector.RenderAll` performs procedural sample generation on a worker thread. Its failure path previously called `Debug.LogException` from that worker, despite the rendering contract intentionally avoiding Unity APIs off the main thread. The worker now stores the exception and publishes a volatile failure flag; `Update` logs the failure once on the Unity main thread. Successful sample publication continues to use the existing volatile completion flag.

- Runtime commits: `f8fd546`, `a8846bd`

Audio generation, playback, and failure injection still require Unity/Play Mode and device listening. Unity compilation and TestRunner execution remain pending.


## 2026-12-05 follow-up — prevent downgrade over an unsupported primary profile

A valid schema-v1 backup was previously allowed to replace an unsupported primary profile. That is safe when the primary is corrupt, but unsafe when it belongs to a newer app version: an older build could silently overwrite newer player data with the older backup.

The loader now distinguishes parseable unsupported-schema JSON from unreadable/corrupt JSON. If the primary parses but has a schema version other than 1, it may load the valid backup for inspection but sets `_saveBlocked`; initialization cannot become persistence-ready and no save can overwrite either file. Corrupt primary JSON still recovers from a valid backup as before.

- Runtime: `71cab4a`
- Regression: `a927cf0`

The regression verifies that a schema-99 primary and valid schema-1 backup both remain unchanged, while persistence readiness is denied. Unity compilation and TestRunner execution remain pending.


## 2026-12-05 follow-up — rollback non-durable grant mutations

Review of every `SaveAndNotify` caller found that most transactional mutations already restore in-memory state after a failed write, but the void grant methods `GrantCoins` and `GrantHints` did not. A failed save therefore left the current process showing a grant that was not durable and could disappear on restart.

Both methods now snapshot the previous value and restore it if `SaveAndNotify` fails. Added regression tests for failed coin and hint grants, verifying the in-memory values remain unchanged and no profile is created.

- Runtime: `359e839`
- Tests: `18fcd32`

Unity compilation and TestRunner execution remain pending.


## 2026-12-05 follow-up — reject placement writes after normal completion

The Hard and Daily save paths already reject writes after their active run is completed, but `SaveActivePuzzle` lacked the equivalent Normal-mode guard. A late/stale placement callback could therefore repopulate the placement snapshot after completion had durably cleared it.

Normal active-puzzle saves now reject when `currentLevelCompleted` is true. Added an EditMode regression that constructs a late placement against a completed Normal identity and verifies the completed flag and empty durable snapshot remain unchanged.

- Runtime: `a721c0e`
- Test: `e26d5d8`, with serialized-array correction `a0b34d0`

Unity compilation and TestRunner execution remain pending.


### Daily UTC rollover during the reward write

The flow checks the Daily date before calling the progression service, and the progression service independently checks it again at the reward boundary. If UTC midnight falls between those checks, the reward is correctly rejected; the flow now rechecks the date on the failure path and reports the expired-challenge message rather than a generic save failure.

- Runtime: `36e77fa`

Unity execution remains pending.


Grant-failure regression assertions were strengthened to verify that failed coin/hint writes also emit no `Changed` notification. Test update: `1d81a30`.

## 2026-12-05 follow-up — reject expired Daily snapshot writes

The Daily reward path already rejected completion after UTC rollover, but the placement-save API could still accept a stale date key. A delayed save from an expired Daily run could therefore overwrite the current day's active snapshot. `SaveActiveDailyPuzzle` now requires its date key to match the current UTC date before mutating or writing the profile. The public API supplies `DateTime.UtcNow`; an internal clock overload keeps historical-date persistence tests deterministic.

Added `SaveActiveDailyPuzzle_RejectsExpiredDateWithoutOverwritingCurrentSnapshot` to verify that an expired run cannot replace the current day's date, seed, or placements and does not touch the profile file. Existing historical-date tests now use the deterministic clock seam.

- Runtime: `b6c59bf45b6a1f3c2891a9fe99f312a36714c955`
- Regression test: `969da54f63f3e7688225240f13caef3f92928de1`
- Historical fixture updates: `b14190dbd99c79db6a2adca05262cd2469a958c0`

Unity compilation and TestRunner execution remain pending; UTC rollover behavior still needs Play Mode validation.

### Expired Daily placement-save handling

When a placement save is rejected because UTC rolled over, `PuzzleGameFlow.PersistProgress` now restores the last durable Daily board where a presenter is available, pauses the expired run, and reports the Daily-expired message instead of a generic save failure. Added `PuzzleGameFlow_ExpiredDailyPlacementSavePausesRun` to verify the stale write is rejected, the flow pauses, and the durable Daily snapshot remains unchanged.

- Runtime: `cc117ff60730e504085d41465a31848ece1cb0d0`
- Regression test: `6e654bf19afe55b3e6006fbdc3381b5243d7c930`

Unity compilation and TestRunner execution remain pending.

### Expired Daily restart/reset protection

The Daily snapshot reset API now enforces the same current-UTC-date boundary as Daily placement writes. Restarting an expired Daily run is rejected; the flow keeps the last durable snapshot intact, pauses interaction, and displays the expired-challenge message. Added EditMode regressions for both the progression reset API and the flow restart path. Historical reset tests use the deterministic clock overload.

- Runtime reset guard: `d1153a9f50efa7ac86aee288a86f32cd7f894ca6`
- Flow restart guard: `6ddc63b370879f8bef57783e670795710f015bc0`
- Regression tests: `2fcbbf909c58893b31694557f8ea6338ebbd4ae4`

Unity compilation and TestRunner execution remain pending.

### Runtime static-state and generated-audio lifecycle

Added `SubsystemRegistration` resets for the presentation feedback event hub, audio-service/director singleton references, and the reduced-motion session flag. This prevents stale static state from leaking across Unity Play Mode sessions when domain reload is disabled. `SoundDirector` now stops its sources and explicitly destroys generated SFX/music clips during teardown instead of leaving runtime-created native audio objects referenced after scene destruction.

- `GameplayFeedback` static event reset: `78a92be`
- `GameAudioService` singleton reset: `5d71d9f`
- `SoundDirector` singleton reset: `fd1e95f`
- Reduced-motion reset: `190c4d5`
- Generated clip cleanup: `bd7f093`

Unity Play Mode lifecycle and audio playback/teardown verification remain pending.

### Static-state reset regression coverage

Added EditMode coverage proving that `GameplayFeedback` listeners are cleared at subsystem registration, `UiMotionPreferences.ReduceMotion` returns to its default, and `GameAudioService.Instance` is reset. These tests complement the runtime reset hooks and remain pending Unity execution.

- Gameplay feedback test: `3699b9a`
- Reduced-motion test: `dfb5611`
- Audio-service singleton test: `1eb6fac`

### Avatar animation cancellation on screen disable

`RaileyAvatarView` used a coroutine for its tap-hop animation. Disabling the owning screen stops Unity coroutines, but the previous `OnDisable` only cleared the `_hopping` flag, leaving the avatar at its intermediate anchored position/scale and possibly in its temporary Cheer mood. The disable path now restores the neutral rig transform and base mood. Added `Disable_RestoresTransientHopPose` to cover the interrupted-animation pose reset.

- Runtime: `da994d6`
- Test: `0c2acf3`

Unity execution remains pending.

### CanvasGroup transition cancellation

`CanvasGroupTransition.OnDisable` previously stopped an active fade but left the CanvasGroup alpha at its intermediate value. Re-enabling that screen could therefore show a partially transparent surface even though the input state had already moved to its target. The disable path now settles alpha to the last requested visibility. Added `DisableDuringFade_SettlesCanvasGroupAtRequestedVisibility`.

- Runtime: `d042003`
- Test: `d9dc99b`, fixture initialization correction `e02c76c`

Unity execution remains pending.


## 2026-12-05 continuation — startup/restore UTC rollover

A final pass through the Daily lifecycle found one remaining date-boundary presentation gap. If UTC midnight occurred during initial Daily generation or snapshot restoration, the authoritative SaveActiveDailyPuzzle guard correctly rejected the stale snapshot, but the flow displayed a generic save-failure status. The flow now rechecks the UTC date on this failure path, pauses the run, and reports the Daily-expired state when the date has rolled over. A same-day persistence failure retains the existing retry status.

- Runtime: `56be63d2d6d4f4f4a35659e144d06119d73fea0e`

Unity compilation, the complete EditMode suite, and Play Mode rollover checks remain pending. This is a source-level correction, not a Unity verification result.


The startup/restore failure branch was extracted into a focused handler and now has two deterministic EditMode regression cases: an expired Daily date pauses the run, while a same-day persistence failure remains retryable. These tests are committed but have not been run in Unity.

- Runtime refactor: `7caa4b7fac384b5440ea612d4e1927d6b2cb89b7`
- Regression tests: `9ede0c9299d2f2a9441a972a4af8a598bf466029`
