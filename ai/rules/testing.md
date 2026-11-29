# Testing and verification

## Test layers
- EditMode tests: grid math, piece definitions, placement validation, generator determinism, solver correctness, exact completion.
- PlayMode tests: input-to-placement integration, board presentation, restart/regenerate flows.
- Device checks: touch behavior, safe area, frame pacing, lifecycle interruptions, and real Android build behavior.

## Required puzzle-engine coverage
- Translation-only placement accepts legal positions and rejects overlap/out-of-bounds/non-target cells.
- No rotation or reflection is generated or accepted.
- Exact completion uses set equality, not only cell counts.
- Same seed + generator version produces the same level representation.
- Generated witness is valid, and an independent solver finds at least one solution.
- Bounded generation/search returns an explicit failure on exhausted limits.

## Reporting
- State exact commands, Editor version, test counts, and outcomes.
- Mark checks not run and explain why. Do not claim compilation, tests, builds, or device behavior without evidence.
- For a bug fix, add a regression test where practical and retain it.
