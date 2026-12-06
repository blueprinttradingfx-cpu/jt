# SFX mapping

Status key: **Done** = synthesized, wired to an event in source. **Gap** = no sound yet. **Needs clips** = needs generated or recorded audio. Nothing here has been compiled, run through TestRunner or heard on device. Last updated with commit `02e8af0`.

Code: cue list `Audio/SfxCue.cs`, synthesis `Audio/ProceduralSynth.cs`, playback `Audio/SoundDirector.cs`, events `Flow/GameplayFeedback.cs`. All sounds are mono, 32 kHz, rendered once at startup, with a shared reverb and delay send. The Sound toggle mutes effects and the Music toggle mutes music, independently.

## Implemented cues
| Cue | What it sounds like | Trigger (event, where raised) | Mix level | Status |
|---|---|---|---|---|
| `Tap` | Very short soft "pip", rising sine blip | `UiTapped`: any UI button press (`UiButtonFeedback`); also cat taps on Home (`MascotCatView`) | quiet (0.45) | Done |
| `Pick` | One cat meow, rising then falling, about 0.4 s | `PiecePicked`: pick up a piece (`PieceDragController`) | 0.75 | Done |
| `TickUp` | Tiny bright rising triangle tick | `PlacementHover(valid)`: piece hovers over a legal spot | quiet (0.4) | Done |
| `TickDown` | Tiny low falling thud | `PlacementHover(invalid)`: piece hovers over an illegal spot | 0.5 | Done |
| `Plot` | Soft low "plop" with a short noise puff (a paw landing) | `PiecePlotted`: piece placed (`PieceDragController`) | loud (0.9) | Done |
| `Purr` | Warm, low rumbling purr, about 1.4 s | `PiecePlotted` (non-final), at 80% volume | 0.5 | Done |
| `Cheer` | Bright rising three-note chime arpeggio | `PiecePlotted` (non-final), at 70% volume | 0.75 | Done |
| `Nope` | Short low buzz with a sad downward meow | `PieceRejected`: dropped on an illegal spot | 0.75 | Done |
| `Hint` | Two high glassy bell notes (E6 then A6) | `HintShown`: hint used (`PuzzleLevelPresenter`) | 0.55 | Done |
| `Swish` | Filtered noise sweep, airy whoosh | `LevelRestarted` (full volume), `ScreenChanged` (45%) | quiet (0.45) | Done |
| `Win` | Five-note rising chime fanfare, then a happy meow and a purr, about 3.6 s | `PiecePlotted(completesLevel)`: last piece placed | 0.75 | Done |
| `Undo` | Quick reverse swish, noise sweeping from high to low | `PlacementUndone` | quiet (0.4) | Done (new) |
| `Aww` | Soft two-note falling sigh, gentle, never harsh | `GameOverShown` (replaced `Nope`) | 0.55 | Done (new) |
| `Star1` / `Star2` / `Star3` | Bell chime with an octave shimmer at G5, B5, D6 (Star3 adds a low shimmer) | `StarAwarded(i)`: each result star popping in (`LevelCompleteLayout`) | 0.75 | Done (new) |
| `Coin` | Two-note "ka-ching", short high G6 then C7 | `CoinsGained`: result reward shown (`LevelCompleteLayout`) | 0.75 | Done (new) |
| `Purchase` | Coin sound followed by a quick rising three-note flourish | `PurchaseConfirmed`: Buy pressed in the Shop (`SecondaryScreenLayout`) | 0.75 | Done (new) |
| `ToggleOn` | Short rising triangle blip | `SettingToggled(true)`: Settings switch on | quiet (0.4) | Done (new) |
| `ToggleOff` | Short falling triangle blip | `SettingToggled(false)`: Settings switch off | quiet (0.4) | Done (new) |
| `HardWarn` | Low, muted two-note warning (G3 then E3, saw wave) | `HardWarned`: Hard dialog opens (`ScreenFlowController`) | 0.6 | Done (new) |
| Music loop | Lo-fi pad chords, soft kick and shaker, sparse triangle melody; 84 BPM, about 23 s seamless loop | Starts with the Music toggle on | 0.5 | Done |

## Gaps and planned
| Moment | Proposed sound | Why it is not done | Status |
|---|---|---|---|
| Level presented / new level start | Soft ascending two-note "ready" blip | `LevelPresented` event exists but nothing plays on it | Gap |
| Final-piece moment | Win already plays; add ducking of music for about 1.2 s | No ducking support in `SoundDirector` yet | Gap |
| Daily day completed / streak up | Three-note bright arpeggio / sparkle | No event or call site for it | Gap |
| Cat tap on Home (per cat) | A meow or trill, one per cat | Cats use `Tap` now; a convincing meow needs clips | Needs clips |
| Railey lines (Start, Nice, Great, Amazing, oops, "That's okay") | Original short voice lines, each under 0.9 s | Voice cannot be synthesized convincingly | Needs clips |
| Cat sounds (idle chirp, landing coo, win trill, hint chirp) | Non-verbal creature sounds | Same | Needs clips |
| Repeated cue variation | Random pitch jitter of about 5% per play | `PlayOneShot` shares one source pitch; needs per-voice sources | Gap |
| Voice priority and cooldowns | Block Pals style priorities and cooldowns | Only matters once voice clips exist | Gap |
| Nav and dialog open/close | Currently a quiet `Swish` for any screen change | Could use dedicated open and close sounds | Gap (optional) |
| Hover tick fatigue | `TickUp`/`TickDown` fire on every hover state change | May be too busy on device; needs a listening pass | Check on device |

## Known risks to check when listening
- `ToggleOn/Off` play together with `Tap` (every button fires `UiTapped`), so Settings switches get two sounds.
- Final placement plays `Plot` plus `Win` (which includes a meow and purr); the star and coin cues then follow on the result panel about half a second later.
- A burst guard skips quiet cues (volume under 0.7) fired within 0.12 s of the sixth-last play. Loud cues are never skipped.
