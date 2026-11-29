# JT — Procedural Polyomino Packing Puzzle

A Unity Android puzzle game built around drag-and-drop polyomino silhouette filling.

## Product decisions
- Pieces do not rotate or flip; placement is translation-only.
- Levels are procedurally generated from the beginning.
- The generator constructs a valid solution witness, then an independent solver verifies the generated level representation.
- Visual identity, artwork, UI, effects, audio, and level content are original.
- This is a placement puzzle, not a falling-block or line-clearing game.

## Current status
Repository bootstrap only. The Unity project, scenes, assets, and gameplay code have not yet been created.

## Development framework
Use the provider-neutral [Unity AI Kit](https://github.com/blueprinttradingfx-cpu/unity-ai-kit) as a workflow foundation, adapted to this project's constraints. See `AGENTS.md` and `ai/`.
