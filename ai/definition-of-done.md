# Definition of done

A change is complete only when applicable checks have evidence.

## Code changes
- Scope matches the request; no unrelated features or refactors.
- Relevant tests ran, or are explicitly marked not run with reason.
- No unreviewed package/configuration changes.
- Unity metadata and serialized assets were preserved.
- Diff was reviewed for accidental files, secrets, and unrelated changes.
- Any new product or architecture decision is recorded in an ADR.

## Puzzle engine
- Piece orientation remains fixed; translation is the only transform.
- Placement validation rejects overlap, out-of-bounds, and non-target cells.
- Completion uses exact target/occupied cell-set equality.
- Generator is deterministic for a given seed and version.
- Independent solver verifies generated level representation.
- Generation and solving are bounded and fail explicitly.

## Visible changes
- State what screen/state to inspect and what correct behavior looks like.
- Check touch targets, safe area, invalid/valid feedback, and responsive layout on device.
- Do not call visual behavior verified without a device or runtime check.

## Final report
List files changed, tests/commands actually run, results, known limitations, and the next concrete step. Documentation-only changes do not require Unity compilation; verify links and referenced paths instead.
