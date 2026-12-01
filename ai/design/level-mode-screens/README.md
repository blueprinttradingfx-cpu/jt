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

## Light theme and Jigsaw identity (current)

The complete screen set uses the light aqua Jigsaw theme: radial aqua backgrounds (`#F2FCFA` → `#C6EFEE` → `#93D8DD`), ink text (`#12404F`), orange accents, white raised cards, teal controls, and Fredoka typography. Gameplay uses a fused target silhouette with no visible cell grid. Home uses a freestyle cluster of faced blocks and `JigsawMascot` (Railey in a teal puzzle cap). The HTML files are the visual source of truth for Home, Main, Hard, Progress, Complete, HardDialog, RemoveAds, Settings, GameOver, Daily, Ranks, and Shop. Runtime implementations must preserve approved gameplay/product decisions where mockup placeholder content is intentionally excluded (for example, removed Swap/Bomb offers and fabricated leaderboard entries).
