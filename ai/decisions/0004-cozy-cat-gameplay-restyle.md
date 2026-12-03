# ADR 0004 — Cozy cat gameplay restyle with procedural audio

- Status: Accepted (user-directed)
- Date: 2026-12-03

## Context
The gameplay screen used the light aqua Railey Block Pals look from the official mockups. The user supplied a cozy cat redesign (`design/railey-cozy-cats/`) with an animated HUD cat, animated cat pieces, effects, sound effects and music, and asked for it to be implemented in the game.

## Decision
- Restyle the gameplay screen only: wood floor, plank HUD, pink rug board, cream tray, cat-shaped pieces and an orange mascot cat. All art is drawn procedurally in code (no new art assets).
- Presentation is driven by a static event hub (`GameplayFeedback`) raised by existing game logic after outcomes are decided. Sound, mascot and effects only listen; they never change game state.
- Audio is synthesized in code (`ProceduralSynth`) and rendered on a worker thread at startup. No audio files are added, so no import settings or `.meta` files are needed for audio. Output goes through `AudioChannelSource`, so the existing Sound and Music settings keep working.
- Reduced motion (`UiMotionPreferences.ReduceMotion`) disables particles and idle/jelly motion; moods and sounds still change.

## Relation to ADR 0003
The art is original and drawn in code; it takes the cozy cat mood only and reproduces no third-party artwork or branding.

## Consequences
- The official Level 11 mockup is no longer the visual reference for the gameplay screen; `design/railey-cozy-cats/` is.
- Synthesized meows and music sound synthetic; real recorded clips can later replace a cue by swapping its clip in `SoundDirector`.
- Home, dialogs and other screens still use the aqua Railey look until restyled.
- Unverified in Unity: layout, sprite quality, animation timing, audio mix and runtime behaviour need device review.
