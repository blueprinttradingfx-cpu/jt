# Branding and Store Asset Checklist

**Status:** Repository inventory and production checklist; no artwork approval or Unity import verification is implied.  
**Unity Editor:** 6000.6.5f1  
**Product:** Railey's Jiga Cats Puzzle  
**Android application ID:** com.raileygames.jigacatspuzzle

## 1. Executive finding

The repository contains runtime mascot source art, licensed font files, and extensive UI/design mockups. It does not currently contain a complete release-ready app identity and store listing asset set.

The serialized PlayerSettings snapshot has empty Android platform icon texture assignments. Unity splash is enabled, but the custom splash logo list is empty and the Android splash image is null. No project-owned Play Store feature graphic or final store screenshot package was found in the repository asset inventory.

Do not promote a mockup, competitor/reference screenshot, or the Railey blank-face source image into a release asset without an explicit design approval pass.

## 2. Existing assets and correct use

| Asset / location | Current role | Release disposition |
|---|---|---|
| Assets/JT/Resources/Branding/railey_blank.png | Runtime mascot base image; face details are drawn by runtime presentation code | Keep as in-game source art. Not an app icon, adaptive icon, or store graphic |
| Assets/JT/Resources/Fonts/Fredoka/Fredoka-Medium.ttf | UI font face, weight 500 | Retain; Unity import/runtime visual verification remains open |
| Assets/JT/Resources/Fonts/Fredoka/Fredoka-SemiBold.ttf | UI font face, weight 600 | Retain; explicit hierarchy assignments and visual verification remain open |
| Assets/JT/Resources/Fonts/Fredoka/Fredoka-Bold.ttf | UI font face, weight 700 | Retain; Unity import/runtime visual verification remains open |
| Assets/JT/Resources/Fonts/Fredoka/OFL.txt and Assets/JT/Fonts/Fredoka/OFL.txt | Font license notice | Retain with distributed font assets |
| design/railey-cozy-cats/png/*.png | Screen mockups for the current visual direction | Reference only; not final store screenshots |
| ai/design/level-mode-screens/screenshots/*.png | Earlier screen mockup/reference captures | Reference only; not final store screenshots |
| ai/design/Screenshot_*.jpg | Third-party/reference app screenshots | Research reference only; must not be used as store listing art |
| design/railey-cozy-cats/Mascot.dc.html | Editable mascot design reference | Design reference; not a Unity production sprite sheet |

The source inventory found no separate production app icon, adaptive icon foreground/background artwork, branded splash logo, Play Store feature graphic, or approved final store screenshot set.

## 3. Missing production deliverables

### Android launcher identity

- [ ] Approved primary app icon artwork, designed to remain recognizable at small launcher sizes.
- [ ] Adaptive icon foreground artwork and background treatment, with important content kept inside the platform safe area.
- [ ] Confirm the icon is legible against light and dark launcher surfaces and does not rely on fine text.
- [ ] Export/import through Unity's Android icon settings and verify the generated launcher icon on a device or emulator.
- [ ] Confirm the icon reflects the final product name and approved Railey/Jiga Cats visual identity.

### Splash / launch branding

- [ ] Decide whether the launch screen should use a branded logo/wordmark or the platform/Unity default presentation.
- [ ] If branded, supply an approved logo asset and background treatment appropriate for portrait mobile.
- [ ] Assign through Unity's splash settings; do not use the blank-face mascot source image as a substitute logo.
- [ ] Verify crop, scaling, background color, and transition into the first playable scene on target aspect ratios.

### Google Play listing assets

- [ ] 512 × 512 store listing icon, exported as a clean high-resolution source.
- [ ] 1024 × 500 feature graphic.
- [ ] Final in-game screenshots captured from the approved Unity build, not mockups or third-party references.
- [ ] Screenshot set should show the actual Home, gameplay, progression/mode, and other approved core features without misleading UI or placeholder content.
- [ ] Store title, short description, full description, and support/contact details supplied and reviewed separately.
- [ ] Verify each asset against current Play Console upload constraints at submission time.

### Optional marketing assets

- [ ] Promotional video only if an actual production capture and approved script are available.
- [ ] Additional social/marketing crops only after the primary icon, feature graphic, and screenshot set are approved.

## 4. Design and production rules

1. Preserve the current cozy-cat visual direction and existing runtime mascot implementation unless a deliberate redesign is approved.
2. Do not invent a new Railey face, logo, cat character pack, or board skin during a technical release-preflight task.
3. Do not use competitor/reference screenshots in public store materials.
4. Capture store screenshots from the final Unity build after Phase 3 Editor and visual QA are complete.
5. Keep source artwork at a resolution suitable for export variants; avoid enlarging small runtime assets to meet store requirements.
6. Keep font license notices with the Fredoka files and retain the required attribution/license text.
7. Record final source filenames, dimensions, color profile, transparency behavior, and Unity import settings when assets are supplied.

## 5. Unity integration and verification gates

- [ ] Import approved icon and splash source assets into the project with stable .meta files.
- [ ] Assign Android platform icon slots, including adaptive icon layers where supported by the selected Unity version.
- [ ] Verify no platform icon slot remains unintentionally empty.
- [ ] Assign or explicitly approve the default splash presentation.
- [ ] Verify asset import settings and generated outputs in Unity 6000.6.5f1.
- [ ] Compare in-game visuals against the approved 390 × 844 mockups.
- [ ] Capture final store screenshots from a verified build.
- [ ] Reinspect generated Android package icon/splash behavior after the plugin/dependency set is finalized.

## 6. Current release gate

**Not ready for store submission.** This is an asset-readiness finding, not a judgment on gameplay completion.

No art was generated, modified, imported, or assigned during this audit. No Unity settings or project files were changed. Phase 2 remains skipped; Phase 3 Editor verification remains pending; plugin installation, Android build/signing, and device QA remain deferred.
