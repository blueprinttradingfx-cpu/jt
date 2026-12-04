# Phase H — Fredoka font provenance and import gate

## Approved design requirement

The official screen mockups specify the Fredoka family, using weights 500, 600, and 700. Static font files and the complete OFL notice are committed under `Assets/JT/Resources/Fonts/Fredoka/`; Unity import metadata and visual verification remain pending.

## Verified source and license

- Family: Fredoka
- Designers: Milena Brandão and Hafontia
- Google Fonts family directory: `google/fonts/ofl/fredoka/`
- Google Fonts metadata identifies the license as SIL Open Font License (OFL).
- Variable font file: `Fredoka[wdth,wght].ttf`
- Declared variable axes: width 75–125 and weight 300–700.
- Verified static instances from the same upstream source are available for the exact mockup weights: `Fredoka-Medium.ttf` (500), `Fredoka-SemiBold.ttf` (600), and `Fredoka-Bold.ttf` (700).
- Metadata's upstream source commit: `35c584ff23450c9bcdf8819706e12fcdeefe1712`
- Copyright metadata: `Copyright 2016 The Fredoka Project Authors (https://github.com/hafontia/Fredoka-One)`

Authoritative references:
- Google Fonts metadata: https://github.com/google/fonts/blob/main/ofl/fredoka/METADATA.pb
- Google Fonts license file: https://github.com/google/fonts/blob/main/ofl/fredoka/OFL.txt
- Upstream project: https://github.com/hafontia-zz/Fredoka-One
- Static weight 500: https://github.com/hafontia-zz/Fredoka-One/blob/gh-pages/fonts/ttf/Fredoka-Medium.ttf (blob SHA `ee41f0936e4d9802230c6eb8c5c733fc93e55e81`)
- Static weight 600: https://github.com/hafontia-zz/Fredoka-One/blob/gh-pages/fonts/ttf/Fredoka-SemiBold.ttf (blob SHA `309c649f1d644e9e936dcb065e964f55aa1eab18`)
- Static weight 700: https://github.com/hafontia-zz/Fredoka-One/blob/gh-pages/fonts/ttf/Fredoka-Bold.ttf (blob SHA `0a729a388457e47c6946e5e0986a2fe6388c1a4d`)

The OFL permits font software to be bundled and redistributed with an application, subject to its conditions. Include the complete Fredoka OFL notice alongside the redistributed font files. Do not sell the font files by themselves. Do not modify the font or use a reserved name for a modified version.

## Unity import decision

The three verified static TTF faces are committed under `Assets/JT/Resources/Fonts/Fredoka/`, with the complete upstream OFL notice copied beside them. Runtime-generated uGUI labels use `UiFont.Apply`: Normal resolves to Fredoka Medium 500, Bold resolves to Fredoka Bold 700, and `GetSemibold()` exposes the 600 face for explicit use. Existing serialized `displayFont` overrides remain supported. The 600 face is imported but not yet assigned to specific labels pending mockup comparison.

Unity must open the project to generate `.meta` files and verify actual font import. No Unity-generated metadata, compilation, runtime rendering, or visual comparison is claimed by the source commits.

Before Phase H font acceptance:

1. Open the project in Unity 6000.6.5f1 and allow the three TTF files to import; commit the generated `.meta` files.
2. Verify that `Resources.Load<Font>` resolves all three static faces in the Editor and Android runtime.
3. Test punctuation, numerals, Latin extended glyphs, fallback behavior, font metrics, line height, and truncation in all screens.
4. Compare the Home, HUD, modal, Shop, Daily, and Settings screens with the official 390 × 844 mockups; assign the 600 face to labels that match the approved hierarchy.
5. Review explicit serialized `displayFont` overrides and ensure no production screen silently retains the built-in `LegacyRuntime.ttf` / OS Arial fallback.

## Current status

- [x] Source family and license identified from Google Fonts metadata.
- [x] Weight/width axis range recorded.
- [x] Exact upstream OFL license copied to `Assets/JT/Resources/Fonts/Fredoka/OFL.txt` and committed.
- [x] Static TTF instances for weights 500, 600, and 700 committed under `Assets/JT/Resources/Fonts/Fredoka/` with OFL notice.
- [ ] Unity import behavior, generated `.meta` files, and weight selection verified.
- [ ] All production UI font assignments verified.
- [ ] Visual comparison completed at reference and narrow portrait sizes.

Do not claim Fredoka is integrated until all unchecked import and verification steps are complete.
