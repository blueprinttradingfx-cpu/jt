# Phase H — Production audio asset specification

## Scope

Original audio for the JigaBlox-inspired puzzle game. The sound palette should feel tactile, rounded, upbeat, and polished without sounding overly juvenile. Keep effects short and unobtrusive. Do not introduce sounds for removed Bomb or Swap mechanics.

## Generated asset drafts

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

1. Generate and audition each asset; reject artifacts, clipping, harsh transients, audible tails that overlap the next action, and any melody too close to existing music.
2. Export final audio files to `Assets/JT/Audio/SFX/` and `Assets/JT/Audio/Music/`. Keep source exports and generation provenance outside runtime folders if the provider supplies them.
3. Use separate AudioSources for Music and SoundEffect channels. Attach `AudioChannelSource` and set the serialized channel correctly.
4. Route all effects through the Sound preference and background music through the Music preference. Preserve independent persisted toggles.
5. Set conservative import volume/quality settings and test on a physical Android device. Avoid clipping and ensure music ducks or pauses appropriately during foreground UI transitions if later approved.
6. Do not create or hand-author Unity `.meta` files. Let Unity generate metadata after import.
7. Verify mute/unmute, pause/resume, app focus loss, scene re-entry, repeated placement, and completion playback. Avoid duplicate AudioSources or repeated completion triggers.
8. Do not commit generated audio as final until the listening review is accepted.

## Current status

- [x] Audio palette and asset list specified.
- [x] Five SFX prompts saved as MegaScenes drafts.
- [x] Thirty-second instrumental music prompt saved as a MegaScenes draft.
- [ ] Generate final SFX and music (9 estimated credits at the time of estimation).
- [ ] Listen and approve the generated assets.
- [ ] Import audio files into Unity and let Unity create metadata.
- [ ] Create/assign production AudioSources with independent SoundEffect/Music routing.
- [ ] Complete Editor and Android device audio QA.

Audio routing code and independent-channel EditMode tests already exist; production clips and scene AudioSource assignments do not.
