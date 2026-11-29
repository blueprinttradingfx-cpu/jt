# Phase 0 — Bootstrap

## Objective
Establish a reproducible Unity project and project-specific AI workflow before gameplay implementation.

## Work packages
### P0.1 — Repository guidance
- [x] Add project brief and product decisions.
- [x] Add AI entry-point instructions.
- [x] Add concise coding, gameplay/data, UI, testing, mobile, and Git rules.
- [x] Add definition of done and kit integration notes.

### P0.2 — Unity project creation
- [x] Record the Unity Editor version reported by the user: `6000.5.f1` (same Editor installation used for Railey’s Block Pals).
- [x] Agree on baseline: 2D Core template, Built-in Render Pipeline, uGUI, Input System, portrait orientation, 60 FPS target.
- [ ] Create the project using the approved template and confirmed Editor.
- [ ] Create the project using the agreed template and confirmed Editor.
- [ ] Record render pipeline, UI framework, input package, orientation, Android minimum/target API, and target frame rate.
- [ ] Configure visible meta files and text asset serialization if compatible with the selected project workflow.
- [ ] Commit the clean Unity project baseline.

### P0.3 — Validation baseline
- [x] Add EditMode test assembly and initial domain tests (execution pending Unity project creation).
- [ ] Add PlayMode test assembly only where runtime integration requires it.
- [ ] Confirm compile and test commands against the installed Editor; run the tests.
- [ ] Record baseline results; do not enable Unity CI until licensing and trust configuration are understood.

## Exit criteria
- The repository contains a valid Unity project created by the confirmed Editor version.
- Project settings and package dependencies are documented from the actual project, not assumptions.
- Baseline compile and relevant tests have been run and their results recorded.
- AI guidance is concise, provider-neutral, and aligned with the project decisions.

## Constraints
Do not implement gameplay scripts during Phase 0. Do not add packages, choose a render pipeline, or alter project settings by guesswork.