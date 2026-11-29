# Session state

## Current milestone
Phase 0 — repository and Unity project bootstrap.

## Completed
- [x] Created canonical repository `blueprinttradingfx-cpu/jt`.
- [x] Added README and project-specific AI entry-point instructions.
- [x] Adapted the provider-neutral Unity AI Kit guidance.
- [x] Added project brief, session state, Phase 0 plan, definition of done, and engineering rules.
- [x] Recorded fixed piece orientation, procedural generation, and original visual direction as accepted decisions.
- [x] Added Unity-oriented `.gitignore`.

## Not yet completed
- [x] Record the user's Unity Editor version as reported: `6000.5.f1`, the same Editor installation used for Railey’s Block Pals.
- [x] Agree on baseline: 2D Core, Built-in Render Pipeline, uGUI, Input System, portrait, 60 FPS.
- [ ] Create the Unity project and verify the actual package/settings state.
- [ ] Create the Unity project and record actual project settings.
- [x] Add domain EditMode test assembly and initial test cases.
- [ ] Run compile and tests in the installed Unity Editor.
- [x] Add the first playable phase plan and acceptance criteria.

## Current blockers / unknowns
- Project template, render pipeline, UI framework, input package, orientation, Android API levels, and frame target are not yet selected.
- No Unity project settings, scenes, or runtime presentation code exist yet.
- Plain-C# domain model, placement validation, bounded solver, constructive procedural generator, and EditMode tests have been added under `Assets/JT`; Unity import/compile/test verification is pending.

## Next actions
1. Create the Unity project with the approved 2D Core/Built-in/uGUI/Input System/portrait baseline and commit the clean baseline.
2. Verify the actual Input System package, Android API levels, orientation, and frame target in Project Settings.
3. Open the repository in the installed Editor, resolve import/compiler issues, and run the EditMode suite.
4. Fix domain/test issues based on actual Unity output.
5. Implement board/tray presentation and pointer/touch drag adapters using the shared domain validator.

## Verification status
Repository documentation plus initial plain-C# domain implementation. The Unity project has not yet been created/imported in the Editor. No Unity compile, tests, Android build, or device verification has been performed.