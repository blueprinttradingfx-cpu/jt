# SFX plan (planning only, nothing implemented)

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

## Open questions for the owner
- Keep fully procedural, or approve a few generated or recorded clips (meows, win fanfare)? Meows are the hardest cue to make convincing procedurally.
- Should the music change between Home and gameplay, or stay one loop?
