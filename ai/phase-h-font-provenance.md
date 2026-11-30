# Phase H — Fredoka font provenance and import gate

## Approved design requirement

The official screen mockups specify the Fredoka family, using weights 500, 600, and 700. Keep the existing font assignment fallback until the real font asset is imported and visually checked against the 390 × 844 references.

## Verified source and license

- Family: Fredoka
- Designers: Milena Brandão and Hafontia
- Google Fonts family directory: `google/fonts/ofl/fredoka/`
- Google Fonts metadata identifies the license as SIL Open Font License (OFL).
- Variable font file: `Fredoka[wdth,wght].ttf`
- Declared variable axes: width 75–125 and weight 300–700.
- Metadata's upstream source commit: `35c584ff23450c9bcdf8819706e12fcdeefe1712`
- Copyright metadata: `Copyright 2016 The Fredoka Project Authors (https://github.com/hafontia/Fredoka-One)`

Authoritative references:
- Google Fonts metadata: https://github.com/google/fonts/blob/main/ofl/fredoka/METADATA.pb
- Google Fonts license file: https://github.com/google/fonts/blob/main/ofl/fredoka/OFL.txt
- Upstream project: https://github.com/hafontia-zz/Fredoka-One

The OFL permits font software to be bundled and redistributed with an application, subject to its conditions. Include the complete Fredoka OFL notice alongside the redistributed font files. Do not sell the font files by themselves. Do not modify the font or use a reserved name for a modified version.

## Unity import decision

No font binary is committed by this documentation change. The font must be imported in the actual Unity project and verified before assignment because the current runtime uses legacy uGUI `Text` and serialized `displayFont` fields. The exact upstream OFL text is now committed at `Assets/JT/Fonts/Fredoka/OFL.txt`. The variable font remains available at `https://github.com/google/fonts/blob/main/ofl/fredoka/Fredoka%5Bwdth%2Cwght%5D.ttf` (Google Fonts blob SHA `349b6ecef8a358ede29b7bf74a08196be5d71b25`); download that file into `Assets/JT/Fonts/Fredoka/` through the Unity project, then let Unity generate its `.meta` file.

Before committing the font asset:

1. Obtain the variable font and exact matching OFL file from the authoritative Google Fonts family directory, or obtain static instances generated from that same licensed source.
2. Prefer static instances for the required 500, 600, and 700 weights if the Unity legacy Text importer cannot select the variable weight axis reliably.
3. Import into a dedicated project font folder and preserve the original license notice beside the font files.
4. Test punctuation, numerals, Latin extended glyphs, fallback behavior, font metrics, line height, and truncation in all screens.
5. Assign the imported font to every production layout's `displayFont` field; verify that no screen silently retains the Arial fallback.
6. Compare the Home, HUD, modal, Shop, Daily, and Settings screens with the official 390 × 844 mockups.
7. Commit the font files, license, Unity-generated metadata, and assignment changes together after Editor verification.

## Current status

- [x] Source family and license identified from Google Fonts metadata.
- [x] Weight/width axis range recorded.
- [x] Exact upstream OFL license copied to `Assets/JT/Fonts/Fredoka/OFL.txt` and committed.
- [ ] Font binary imported into Unity (the variable TTF remains a separate binary asset).
- [ ] Import behavior and weight selection verified.
- [ ] All production UI font assignments verified.
- [ ] Visual comparison completed at reference and narrow portrait sizes.

Do not claim Fredoka is integrated until all unchecked import and verification steps are complete.
