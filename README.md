# JT — Procedural Polyomino Packing Puzzle

A Unity Android puzzle game built around drag-and-drop polyomino silhouette filling.

## Product decisions
- Pieces do not rotate or flip; placement is translation-only.
- Levels are procedurally generated from the beginning.
- The generator constructs a valid solution witness, then an independent solver verifies the generated level representation.
- Visual identity, artwork, UI, effects, audio, and level content are original.
- This is a placement puzzle, not a falling-block or line-clearing game.

## Current status
The first playable puzzle loop is implemented. The user has confirmed the core Unity Editor flow works, including placement, hints, completion, progression, pause/resume, restart, touch interaction, and responsive layout.

Local progression, save-game persistence, Settings preferences, and the Daily Challenge system are committed. Daily challenges use UTC date-based deterministic seeds, one-time rewards, and persisted calendar/streak records while keeping endless progress isolated. See [the implementation roadmap](ai/implementation-roadmap.md) and the [Daily Challenge Editor checklist](ai/phase-c-daily-challenge-verification.md).

Source commits are not a substitute for Unity compilation or runtime verification. Phase A/B/C Editor checks remain pending. Android build and physical-device validation are intentionally deferred until feature completion.

## Development framework
Use the provider-neutral [Unity AI Kit](https://github.com/blueprinttradingfx-cpu/unity-ai-kit) as a workflow foundation, adapted to this project's constraints. See `AGENTS.md` and `ai/`.
