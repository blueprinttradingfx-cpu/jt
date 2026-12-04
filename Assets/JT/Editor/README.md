# First Playable Scene Builder

The scene builder creates a reproducible Unity hierarchy using Unity's own scene, prefab, and metadata serializers. The generated scene and PieceView prefab are committed; rerun the builder when the hierarchy or serialized references need to be regenerated.

## Requirements

- Unity Editor **6000.6.5f1**.
- Initialize the repository as a Unity project using [Unity Project Initialization](../../../ai/unity-project-initialization.md). The repository intentionally does not contain hand-authored ProjectSettings or a package manifest.
- Runtime scripts and assembly definitions must compile before the menu command is available.
- The Input System package (`com.unity.inputsystem`) is required. The builder refuses to generate a scene when `InputSystemUIInputModule` is unavailable; it does not add a legacy `StandaloneInputModule` fallback.

## Generate or validate

1. Complete [Unity Project Initialization](../../../ai/unity-project-initialization.md) if this repository has not yet been opened as a Unity project.
2. Open the project in Unity and wait for script compilation to finish.
3. Select **Tools → Railey's Jigsaw Blocks → Create First Playable Scene** to regenerate the scene and prefab, or **Validate First Playable Scene** to check serialized references.
4. Confirm the replacement prompt when regenerating.
5. Open `Assets/JT/Scenes/JT_FirstPlayable.unity` and inspect the hierarchy and serialized references.
6. Optional preferred Input System Back route: add a `PlayerInput` component to `GameRoot`, assign an Input Action Asset containing an action named `Back`, and set Behavior to **Invoke Unity Events**. The current Both-mode project also has a legacy Escape fallback; physical Android Back still needs device verification.
7. Connect the Back action's **Performed** event to `GameRoot/AndroidBackNavigationRelay.OnBackPerformed()`, following [Unity Scene Integration](../../../ai/unity-scene-integration.md).
8. Run **Tools → Railey's Jigsaw Blocks → Validate First Playable Scene**. The validator checks for the Input System UI module and rejects the legacy StandaloneInputModule. A PlayerInput Back action is preferred; when the legacy Input Manager is also enabled, the validator accepts the compiled Escape fallback but warns that physical Android Back mapping still needs device verification. If switching to Input System-only mode, add PlayerInput with a Back action and connect its performed event to the relay.
9. Add the generated scene to Build Profiles / Scenes In Build when preparing an Android build.

## What the builder wires

- Persistent `GameRoot` with `PuzzleLevelPresenter`, `PuzzleGameFlow`, `ScreenFlowController`, `MockupHudController`, `BoardCoordinateAdapter`, and `AndroidBackNavigationRelay`.
- Canvas, CanvasScaler (390 × 844), GraphicRaycaster, primary-screen CanvasGroups, modal CanvasGroups, and EventSystem.
- Gameplay background, safe area, board viewport, BoardView, BoardViewportFitter, piece tray, PieceTrayLayout, progress markers, basic HUD controls, and the PieceView prefab.
- Serialized references between presenter, game flow, screen flow, and HUD. At runtime, `MockupHudController` replaces the scaffold controls with the current `GameplayHudLayout`.
- Runtime layouts build the complete approved screen set: Home; normal gameplay (Main/Progress); Hard gameplay and Hard introduction; Level Complete; Daily; Ranks; Shop; Settings; Remove Ads; Game Over; and the inferred Pause overlay.
- Shared mascot and block-character presentation is built by the original `RaileyAvatarView`, `BlockFaceView`, and `PieceView` components. Gameplay uses the fused target silhouette and the current light aqua Jigsaw theme.

## Deliberate integration boundaries

- The 12 HTML designs in `ai/design/level-mode-screens/` are the visual source of truth. Runtime layouts reproduce their composition with responsive uGUI elements; they do not copy the HTML viewer runtime or render the screenshots as bitmaps.
- Fredoka static font assets and the Railey blank-face source image are committed. Unity import metadata, Editor rendering, and 390 × 844 visual comparison still require verification.
- Character expressions, block faces, board cells, and HUD ornaments are generated from original runtime sprite helpers. No additional approved production art pack is currently present.
- Procedural SFX/music playback is implemented through `ProceduralSynth` and `SoundDirector`; runtime AudioSources use independent Sound/Music preference routing. Unity listening, final mix approval, and device audio QA remain open.
- Local progression, Daily Challenge, Hint inventory/economy, and Sound/Music/Vibration settings are implemented. Their Unity regression tests remain pending.
- Ranks has GPGS source integration: one leaderboard ID, native Daily/All Time timeframes, and submissions after durable normal completion. Play Console resource creation, plugin import, GameRoot component configuration, and Android verification remain pending. Client scores are not cheat-proof and offline completions are not backfilled. Remove Ads purchase/restore and banner delivery remain unavailable until compliant ad/billing providers and verified product configuration exist.
- The Shop contains only Hints ×5 and Remove Ads. Removed Swap/Bomb offers are not recreated from illustrative mockup content.
- The official Home design has no mode selector. Hard mode is reachable through `ScreenFlowController.OpenHardDialog()`; do not add an unapproved Home control.
- No user-facing locale selector or reduced-motion setting is added until its UX is approved.

## Verification after generation

Follow [Phase 1 Scene Integration Checklist](../../../ai/phase-1-scene-integration-checklist.md) and [Phase I Release Gate](../../../ai/phase-i-release-gate.md). Record the Unity compile result, full EditMode/PlayMode result, Play Mode smoke test, screenshots at 390 × 844 and narrow portrait, and physical Android Back behavior.

Source commits and source-level tests are not proof of Unity compilation, visual acceptance, PlayMode success, or device verification.


## Reset local progression during development

Progression is stored as JSON under `Application.persistentDataPath`, not in PlayerPrefs. To start a clean local profile in the Unity Editor:

1. Stop Play Mode.
2. Select **Tools → Railey's Jigsaw Blocks → Reset Local Progression Save**.
3. Confirm the deletion. The command removes only `jt-profile-v1.json`, `jt-profile-v1.backup.json`, and the primary temporary write file.
4. Enter Play Mode again; `GameProgression` creates a new profile with the default starting level and inventory.

The menu command is Editor-only and disabled during Play Mode so the active profile cannot be written back over the deleted files when the game exits. For an installed Android build, use Android Settings → Apps → Railey's Jigsaw Blocks → Storage → Clear data; clearing PlayerPrefs alone does not clear the JSON profile.

## Batch auto play and solvability diagnostics

1. Open **Window → JT → Level Auto Play Validator**.
2. Set the starting level, number of levels, starting seed, and generation settings. Defaults validate 100 levels beginning at level 1.
3. Click **AUTO PLAY / VALIDATE LEVEL RANGE**.
4. Read the Unity Console report. Every scheduled tenth level is generated as Hard Mode; all other levels use the normal generator. The validator applies every constructive witness placement to a fresh session and checks the final completion state (and all Hard coin pickups).

Passing levels are logged with seed, target count, piece count, and placement count. Failed levels are logged with the exact failed placement or generator failure counters (out-of-bounds shapes, missing touching placements, solver-unsolvable candidates, or solver budget exhaustion). The report includes an ASCII target grid; Hard grids label numbered cells `1`/`2`/`3` and coin cells `$`. If generation fails before a valid candidate exists, the report explicitly says that no candidate grid was produced and prints the generator's failure cause.

This tool is Editor-only and does not modify the active profile, award currency, alter progression, or simulate Unity drag events. It validates deterministic generator output and the domain session's autoplay/completion path; it is not a substitute for UI drag, scene, save, or Android testing.
