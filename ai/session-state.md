# Session state

## Current milestone
Phase 1 — domain foundation and runtime integration contract are committed; Unity project bootstrap remains pending.

## Completed
- [x] Created canonical repository `blueprinttradingfx-cpu/jt`.
- [x] Added project-specific AI instructions, brief, decisions, rules, and definition of done.
- [x] Adapted the provider-neutral Unity AI Kit guidance.
- [x] Recorded fixed piece orientation, procedural generation, and original visual direction.
- [x] Added Unity-oriented `.gitignore`.
- [x] Recorded user-reported Unity Editor version `6000.5.f1`.
- [x] Approved baseline: 2D Core, Built-in Render Pipeline, uGUI, Input System, portrait, 60 FPS.
- [x] Added plain-C# domain types, placement validation, bounded solver, deterministic PRNG, and constructive procedural generator.
- [x] Added initial EditMode test assembly and domain tests.
- [x] Added first playable scope, invariants, generation pipeline, tests, and acceptance criteria.
- [x] Added runtime integration contract for scene composition, coordinates, drag/drop state flow, input, rendering, and failure handling.
- [x] Added `PuzzleSession` as the authoritative play-session state owner for placements, occupancy, and exact completion.
- [x] Added EditMode coverage for valid/invalid placement, duplicate placement rejection, overlap rejection, and completion.
- [x] Added `PuzzleSession.Reset()` to clear placements and occupancy for same-level replay; added reset/idempotency/replay coverage.
- [x] Hardened `GenerationResult` factories: success now requires solver-confirmed status and a complete, non-overlapping witness with one known placement per piece; failure requires a reason and cannot carry solved validation.
- [x] Added EditMode coverage for invalid and valid generation witnesses.

## Pending
- [ ] Create the Unity project using the approved baseline and push generated `ProjectSettings/` and `Packages/manifest.json`.
- [ ] Verify actual Input System package version, Android API levels, orientation, and frame target in Project Settings.
- [ ] Open the repository in Unity and resolve import/compiler issues.
- [ ] Run EditMode tests in the installed Unity Editor.
- [ ] Implement runtime board/tray presentation and pointer/touch drag adapters.
- [ ] Run PlayMode tests, Android build, and physical-device smoke test.

## Current blockers / unknowns
- The repository root currently has no `ProjectSettings/` and no `Packages/manifest.json`; it is not yet a complete Unity project.
- Domain source and tests are committed, but Unity import, compilation, and tests have not been run.
- Android minimum/target API levels remain TBD.
- No scenes, prefabs, runtime presentation components, or input adapters exist yet.

## Next actions
1. Create a clean Unity 2D Core project with the approved settings in Unity Hub.
2. Merge generated `Assets`, `Packages`, and `ProjectSettings` into this repository, preserving existing `Assets/JT` source files; let Unity generate all `.meta` files.
3. Commit and push the baseline.
4. Inspect the actual manifest/settings, open the project in Unity, run EditMode tests, and fix any import/compiler/test failures.
5. Implement runtime components in the order specified by `ai/phase-1-runtime-integration.md`, using `PuzzleSession` as the authoritative play-state API.

## Verification status
Repository documentation and plain-C# domain implementation are committed. No Unity Editor import, compilation, EditMode/PlayMode test run, Android build, or device verification has been performed. Do not describe these as passing until actual Editor/build evidence is available.
