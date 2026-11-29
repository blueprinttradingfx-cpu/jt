# Phase 0 — Bootstrap

## Objective
Establish a reproducible Unity project and project-specific AI workflow before gameplay implementation.

## Work packages
### P0.1 — Repository guidance
- [x] Add project brief and product decisions.
- [x] Add AI entry-point instructions.
- [ ] Add concise coding, gameplay/data, UI, testing, mobile, and Git rules.
- [ ] Add definition of done and Unity configuration reference pointer.

### P0.2 — Unity project creation
- [ ] Confirm exact Unity 6 Editor patch.
- [ ] Create the project using an agreed template.
- [ ] Record render pipeline, UI framework, input package, orientation, Android minimum/target API, and target frame rate.
- [ ] Configure visible meta files and text asset serialization if compatible with the selected project workflow.
- [ ] Commit the clean Unity project baseline.

### P0.3 — Validation baseline
- [ ] Add EditMode test assembly for pure puzzle-domain logic.
- [ ] Add PlayMode test assembly only where runtime integration requires it.
- [ ] Confirm compile and test commands against the installed Editor.
- [ ] Record baseline results; do not enable Unity CI until licensing and trust configuration are understood.

## Exit criteria
- The repository contains a valid Unity project created by the confirmed Editor version.
- Project settings and package dependencies are documented from the actual project, not assumptions.
- Baseline compile and relevant tests have been run and their results recorded.
- AI guidance is concise, provider-neutral, and aligned with the project decisions.

## Constraints
Do not implement gameplay scripts during Phase 0. Do not add packages, choose a render pipeline, or alter project settings by guesswork.