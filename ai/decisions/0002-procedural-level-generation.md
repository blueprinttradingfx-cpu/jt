# ADR 0002 — Procedural level generation

- Status: Accepted
- Date: 2026-11-29

## Context
The product is intended to generate levels procedurally from the beginning rather than depend on a hand-authored level catalog.

## Decision
Use constructive generation: first create a valid arrangement (the solution witness), then derive the target silhouette and piece set. Independently run a solver against the resulting level representation.

Each generated level must be reproducible from a seed and generator version. Generation and solving must have explicit bounds and return a structured failure if a valid level cannot be produced within those bounds.

Require at least one solution. Unique-solution enforcement is deferred until supported by measured gameplay value.

## Consequences
- Generator, solver, and level validator are separate responsibilities.
- Tests cover determinism, witness validity, independent solver validation, and bounded failure.
- Runtime must handle generation failure without hanging or silently presenting an invalid level.