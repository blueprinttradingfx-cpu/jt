# Railey's Jigsaw Blocks Puzzle — level-mode screen designs

Design reference mockups (not production code). Branding follows Railey Games / Railey Block Pals:
Fredoka type, navy gradient, the Block Pals top HUD (blue panel, Railey avatar, inset score box, round pause button),
and the real Railey and block-character components.

Design canvas: https://claude.ai/artifact/H4cBfnbzAdy7RshStf4esd (private to the owner).

| Screen | File |
|---|---|
| Home | `Home.dc.html` |
| Level 11 gameplay | `Main.dc.html` |
| Level 10 hard level (numbered tiles, coin cells) | `Hard.dc.html` |
| Level 3 mid-play | `Progress.dc.html` |
| Level complete / Hard level / Remove ads / Settings dialogs | `Complete`, `HardDialog`, `RemoveAds`, `Settings` `.dc.html` |
| Game over | `GameOver.dc.html` |
| Daily, Ranks, Shop | `Daily`, `Ranks`, `Shop` `.dc.html` |

`Mascot.dc.html` and `Board.dc.html` are the shared Railey and block components. Previews are in `screenshots/`.
To view a screen, serve this folder (for example `python3 -m http.server`) and open the `.dc.html` file.
`support.js` and `vendor/` are the viewer runtime, not part of the design.

## Light theme and Jigsaw identity (latest)

All boards use the light aqua theme (ink text `#12404F`, orange accents, white cards) and no cell grid on gameplay (the target is a fused silhouette). Home uses a freestyle cluster of faced blocks and `JigsawMascot` (Railey in a teal puzzle cap). Unity currently implements only Home in this theme; the other screens still use the earlier navy theme.
