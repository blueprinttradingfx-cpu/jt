# Phase H — Production audio asset specification

## Scope

Original audio for the JigaBlox-inspired puzzle game. The sound palette should feel tactile, rounded, upbeat, and polished without sounding overly juvenile. Keep effects short and unobtrusive. Do not introduce sounds for removed Bomb or Swap mechanics.

## Current runtime implementation

The current Unity runtime uses the procedural implementation in `Assets/JT/Scripts/Runtime/Audio/`:

- `ProceduralSynth` generates 11 mono SFX cues and a seamless looping music bed at 32 kHz.
- `SoundDirector` renders samples off the main thread, creates Unity `AudioClip` objects on the main thread, and routes effects/music through separate `AudioChannelSource` components.
- `GameplayFeedback` drives presentation-only playback; it does not own or modify puzzle state.
- Sound and Music settings remain independently persisted and routed through `GameAudioService`.
- `ProceduralSynthTests` exercise every cue for finite, audible-range samples and validate the music render. Owner reports the full Unity TestRunner currently passes.

This procedural implementation is the active runtime audio path. The generated prompts below are optional alternative asset drafts only; they have not been generated, approved, imported, or wired into the game. Do not replace the current synth or add external clips unless the owner explicitly approves that direction.

## Optional generated asset drafts

The following MegaScenes drafts were saved. They are prompts/settings only; no audio was generated and no credits were charged because the connected account had a zero-credit balance.

| Asset key | Intended use | Duration | Estimated generation cost | Draft |
|---|---|---:|---:|---|
| `ui-tap` | Button press | 1 s | 1 credit | https://megascenes.com/studio?draft=dr_aeb64df0d8e0ef51007ad0b7 |
| `piece-pickup` | Begin dragging a piece | 1 s | 1 credit | https://megascenes.com/studio?draft=dr_157890a3fa03926f7f1339dd |
| `piece-placement` | Valid piece placement | 1 s | 1 credit | https://megascenes.com/studio?draft=dr_092b4ffae262f8609a2ec28b |
| `invalid-drop` | Invalid placement feedback | 1 s | 1 credit | https://megascenes.com/studio?draft=dr_063ddd5d99831ddbb55247c7 |
| `level-complete` | Completion celebration | 5 s | 3 credits | https://megascenes.com/studio?draft=dr_4f370098941dfe9d6c983331 |
| `background-music` | Short instrumental gameplay bed | 30 s | 2 credits | https://megascenes.com/studio?draft=dr_88ebb11327f780dcaafb047f |

Estimated total for this initial set: **9 credits**. Re-estimate before generation because model pricing can change. No generation should start until the account has sufficient credits and the user has been told the current total.

## Import and integration requirements

1. If the owner elects to replace any procedural cue, generate and audition each replacement; reject artifacts, clipping, harsh transients, audible tails that overlap the next action, and any melody too close to existing music.
2. Export final audio files to `Assets/JT/Audio/SFX/` and `Assets/JT/Audio/Music/`. Keep source exports and generation provenance outside runtime folders if the provider supplies them.
3. Use separate AudioSources for Music and SoundEffect channels. Attach `AudioChannelSource` and set the serialized channel correctly.
4. Route all effects through the Sound preference and background music through the Music preference. Preserve independent persisted toggles.
5. Set conservative import volume/quality settings and test on a physical Android device. Avoid clipping and ensure music ducks or pauses appropriately during foreground UI transitions if later approved.
6. Do not create or hand-author Unity `.meta` files. Let Unity generate metadata after import.
7. Verify mute/unmute, pause/resume, app focus loss, scene re-entry, repeated placement, and completion playback. Avoid duplicate AudioSources or repeated completion triggers.
8. Do not commit generated audio as final until the listening review is accepted.

## Current status

- [x] Procedural SFX and music runtime implemented.
- [x] Eleven cue slots and looping music generated at runtime without imported audio assets.
- [x] Separate SoundEffect/Music AudioSources are created and registered with preference routing by `SoundDirector`.
- [x] Independent Sound/Music preference routing is covered by EditMode tests.
- [x] Procedural synthesis tests cover finite, audible-range samples for all cues and the music render (owner reports full TestRunner pass).
- [ ] Listen to the complete mix in Unity and approve perceived loudness, tonal direction, transitions, and loop seam.
- [ ] Verify playback, mute/unmute, pause/resume, app focus loss, and repeated event behavior on target devices.
- [ ] Decide whether any optional external replacement assets are needed; if approved, generate/import them with provenance and licensing recorded.

The current runtime does not require production audio files or preassigned scene AudioSources: `SoundDirector` creates and owns its two AudioSources at runtime. Device listening and playback verification remain open.
