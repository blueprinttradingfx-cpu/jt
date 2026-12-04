# Railey's Jiga Cats Puzzle

Catamino-style redesign of the earlier Railey's Jigsaw Blocks Puzzle screen package for the current Railey's Jiga Cats Puzzle product.

- `*.dc.html` : HTML source for each screen and shared component (Play, Cat, Mat, Room, Mascot, Sound)
- `support.js` : runtime the `.dc.html` files load
- `index.html` : gallery linking every screen
- `png/*@2x.png` : 780x1688 renders of the 12 screens (390x844 at 2x)
- `canvas.json` : artboard layout for the design canvas

To run live, serve the folder over http (`python3 -m http.server`) and open `index.html`.
The interactive gameplay (`Main.dc.html`) has drag-and-drop, animated mascot and cat tiles, sfx and music; sound starts after the first tap.
Screens use the Fredoka font from Google Fonts.
