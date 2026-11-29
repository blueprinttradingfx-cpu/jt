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
- [ ] Confirm project template and project configuration.
- [ ] Create the Unity project and record actual project settings.
- [ ] Establish baseline compile and test configuration.
- [x] Add the first playable phase plan and acceptance criteria.

## Current blockers / unknowns
- Project template, render pipeline, UI framework, input package, orientation, Android API levels, and frame target are not yet selected.
- No Unity project, scenes, assets, or gameplay code exist yet.

## Next actions
1. Select a lightweight Unity project template and agree on the render pipeline, UI framework, input handling, orientation, Android API levels, and frame target.
2. Create the Unity project with the user's installed Editor and commit the untouched baseline.
3. Capture actual project settings and package versions in this file and `AGENTS.md`.
4. Add EditMode test assembly and confirm compile/test commands.
5. Start Phase 1 with the plain-C# puzzle domain, then add generation and independent solver validation before runtime presentation.

## Verification status
Repository documentation and planning only. No Unity project has been created in this repository. No Unity compile, tests, Android build, or device verification has been performed.