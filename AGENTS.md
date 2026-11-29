# JT — AI coding instructions

Unity 6000.5.f1 · Target: Android · Language: C#

This file is the project-specific entry point for Codex, Claude, Gemini, Cursor, Copilot, and other coding assistants. Keep it concise; detailed guidance lives in `ai/`.

## Start every session
1. Read this file, `ai/project-brief.md`, and `ai/session-state.md`.
2. Read relevant decisions in `ai/decisions/` and the matching rule file before changing code.
3. For substantial work, agree on scope and acceptance criteria before editing. Avoid unnecessary task IDs or trackers for small changes.
4. Preserve the product decisions below. If a request conflicts, surface the conflict instead of silently changing direction.
5. Update session state when blockers, milestones, or next actions change.

## Non-negotiable product constraints
- Puzzle is square-grid polyomino packing into a target silhouette.
- Pieces are translation-only. Rotation and flipping are not supported by the rules, generator, solver, UI, or data model.
- Levels are procedurally generated from the start.
- Visual identity, branding, art, UI, effects, audio, and level content must be original.
- This is not a falling-block, line-clearing, or gravity-based game.

## Engineering guardrails
- Keep core puzzle logic in plain C# where practical; Unity components should primarily handle lifecycle, input, and presentation.
- Generate a known-valid solution witness first, derive the target and pieces, then independently solve/validate the serialized level representation.
- Completion requires exact set equality between occupied board cells and target cells.
- Use deterministic seeds and record the generator version. Bound generation and solver work; return an explicit failure rather than hanging.
- Solvability is required. Unique solutions are not required for the first playable.
- Do not hand-edit, create, move, or delete Unity `.meta` files. Use the Unity Editor for asset operations.
- Do not hand-edit scene, prefab, or ScriptableObject YAML. Prefer Editor tooling or explicit Editor steps.
- Do not change Unity version, render pipeline, packages, input system, or project settings without a clear need and explicit approval.
- Never claim compile, test, build, or device verification unless it was actually run. State what remains unverified.
- Never commit credentials, signing keys, keystores, passwords, or service-account files.
- Keep diffs focused. Avoid unrelated refactors and unrequested features.

## Rule routing
- C# and architecture: `ai/rules/code-style.md`
- Puzzle rules and data: `ai/rules/gameplay-and-data.md`
- UI and input: `ai/rules/ui.md`
- Testing and verification: `ai/rules/testing.md`
- Android and performance: `ai/rules/performance-mobile.md`
- Git and dependencies: `ai/rules/safety-and-git.md`

## Project configuration (confirm before implementation)
- Unity Editor: `6000.5.f1` (user-reported; same installation used for Railey’s Block Pals)
- Project template: 2D Core (approved baseline; actual project not yet created)
- Render pipeline: Built-in (approved baseline; actual project not yet created)
- UI framework: uGUI / Unity UI (approved baseline; actual project not yet created)
- Input package: Input System (approved baseline; package installation not yet verified)
- Orientation and target aspect ratios: Portrait; validate tall and 16:9 layouts (approved baseline)
- Android minimum/target API: TBD
- Build and test commands: TBD

Do not infer these settings from the phrase “Unity 6”.