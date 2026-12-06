# SFX plan

**Implemented (procedural, uncompiled):** `Star1-3`, `Coin`, `Purchase`, `ToggleOn/Off`, `Undo`, `Aww` (game over, replaces `Nope`), `HardWarn`; new `GameplayFeedback` events (`StarAwarded`, `CoinsGained`, `PurchaseConfirmed`, `SettingToggled`, `HardWarned`); a one-shot overlap guard in `SoundDirector.Play`. **Still planned:** voice layer, cat/Railey clips, music ducking, daily/streak cues, pitch jitter.


## What Block Pals does (reference: `tetra-blocks/unity-starter-pack/Assets/_Main/Scripts/AudioManager.cs`, `ai/phases/GAME-07-audio-asset-brief.md`)
- **Two layers of sound.** Core effects (place, destroy, invalid drop, combo tiers, game over, fanfare) are short clips or code-built clips. On top sit **character voices**: 10 avatar lines ("Nice!", "Great!", "Amazing!", "Fantastic!", "Let's go!", "That's okay!", a giggle, a greeting) and 5 non-verbal creature sounds (idle chirp, tap squeak, placement coo, connection trill, combo trill). All 15 are AI-generated MP3s from ElevenLabs, from one voice-identity prompt each, cue-named files, mono, Vorbis at import.
- **Pool and priority.** 12 pooled sources, at most 3 overlapping instances of the same clip. Priority: effects 0, pal 1, priority pal 2, avatar 3, priority avatar 4, game-over 5. Voices never overlap each other; a higher-priority line stops a lower one; ordinary effects never cut a voice.
- **Cooldowns.** Avatar line at most every 0.45 s, pal sound every 1.25 s, unless flagged high-priority. Stops chatter on rapid moves.
- **Escalation without more files.** Line-clear pitch rises 7.5% per combo step (capped at 1.35x); combo tiers pick distinct lines (Nice, Great, Amazing, Fantastic).
- **Buses.** Optional AudioMixer with separate Music and SFX groups; the Sound slider/mute gates all voices; missing clips are a silent no-op.
- **Tooling.** Editor scripts assign the clip arrays in enum order and a validator checks array sizes and nulls. This avoids hand-editing the scene.
- **Their own known problems:** several clips far too long (laugh 7.8 s, pal tap 4 s), none listened to on device. We should set duration limits and trim before importing.

## What this means for Jiga Cats
Copy: the voice layer with priorities and cooldowns, pitch-stepped escalation, a mixer or equivalent bus split, and the assignment/validator tooling. Differ: our mascots are cats, so the non-verbal "pal" voices become meows and purrs (we already have `Purr` procedurally), and Railey can have a short voice bank. Do not copy their avatar's words or voice identity.


Current state: 11 procedural cues (`SfxCue`) plus a music loop, driven by `GameplayFeedback`. Spec and rules: `ai/phase-h-audio-asset-spec.md`. Constraint: keep the procedural path unless the owner approves imported clips.

## Gaps (moments with no distinct sound today)
| Moment | Today | Proposed cue |
|---|---|---|
| Piece lands (valid) | `Plot` + `Purr` + `Cheer` | Keep `Plot`; add a soft "pop" layer synced with the new ring VFX; drop `Cheer` unless the level completes |
| Level complete | `Win` | Split: `Win` fanfare, then per-star `StarChime` x3 (rising pitch, synced to the star pop), then `CoinTick` for the reward count-up |
| Coins gained / spent | none | `CoinTick` (short, pitched up per coin), `Purchase` (register-like two-note) |
| Hint used | `Hint` | Keep; add `BulbOn` click for the bulb button press |
| Undo | `Swish` 0.6 | Dedicated short reverse swish `Undo` |
| Toggle (Settings) | `Tap` | `ToggleOn` (rising blip) / `ToggleOff` (falling blip) |
| Screen change / nav | `Swish` 0.45 | Keep; add small random pitch (+/-5%) to avoid repetition |
| Daily day complete, streak | none | `DailyDone` (3-note arpeggio), `StreakUp` (bright sparkle) |
| Cat tap (Home mascots) | `Tap` | `Meow` variants x3 (one per cat, pitched synth formant blip), triggered by `MascotCatView` tap |
| Game over | `Nope` | Soft descending `Aww` (not harsh) |
| Hard badge / hard dialog | none | `HardWarn` (low two-note, brief) |

## Mix rules
- Master: SFX 1.0, music 0.5. Duck music to 0.25 for 1.2 s on `Win` and `DailyDone`.
- Cap simultaneous one-shots at 6; cues of the same type retrigger with +/-4% pitch and -2 dB so rapid placements do not stack harshly.
- Every cue under 0.5 s except `Win`, `Cheer` and `Hint`. Peak below -3 dBFS.
- All cues route through the Sound toggle, the music loop through the Music toggle (already true).

## Implementation order
1. Add the new `SfxCue` values and bump `CueCount` (SoundDirector) with `ProceduralSynth` voices; extend `ProceduralSynthTests` to loop all cues (already finite/audible checks).
2. Add `GameplayFeedback` events for: star awarded, coins changed, purchase, toggle changed, cat tapped, daily done.
3. Add pitch jitter and a one-shot cap in `SoundDirector.Play`.
4. Music ducking in `SoundDirector`.
5. Device listening pass on Android (loudness, clipping, focus loss), per the spec checklist.

## Proposed voice layer (from the Block Pals approach)
- **Railey lines** (6): Start, Nice, Great, Amazing (win), Oops/Nope (invalid), "That's okay" (game over). Original voice, one identity prompt, each under 0.9 s.
- **Cat sounds** (5): Home idle, Home tap (3 variants by cat), Landing coo, Win trill, Hint chirp. Non-verbal only.
- Rule set: priority and cooldowns as above; combo escalation by clear count or consecutive placements using pitch steps; all routed through the Sound toggle.

## Open questions for the owner
- Keep fully procedural, or approve generated clips like Block Pals (ElevenLabs/MegaScenes; the audio spec has MegaScenes drafts but the account had zero credits)? Meows and Railey's voice are the hardest cues to make convincing procedurally.
- Should the music change between Home and gameplay, or stay one loop?
