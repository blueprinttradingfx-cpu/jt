# Official Mockup — Unity Scene Wiring

This is the scene-authoring checklist for the updated 390 × 844 gameplay design. `ai/design/level-mode-screens/Main.dc.html` is the current visual authority; `Progress.dc.html` and `Hard.dc.html` define its progression and Hard variants. Runtime layout components build most screen children dynamically. Do not use a screenshot as a stretched full-screen background.

## Scene hierarchy

```text
GameRoot
├── PuzzleGameFlow
├── PuzzleLevelPresenter
├── MockupHudController
├── ScreenFlowController
└── AndroidBackNavigationRelay

Canvas (Screen Space - Overlay, GraphicRaycaster)
├── HomeScreen [CanvasGroup] → HomeScreenLayout
├── GameplayScreen [CanvasGroup]
│   ├── GameplayBackground
│   └── SafeAreaRoot [SafeAreaFitter] → GameplayHudLayout
├── DailyScreen [CanvasGroup] → SecondaryScreenLayout (Daily)
├── RanksScreen [CanvasGroup] → SecondaryScreenLayout (Ranks)
├── ShopScreen [CanvasGroup] → SecondaryScreenLayout (Shop)
├── PauseModal [CanvasGroup] → PauseScreenLayout
├── CompleteModal [CanvasGroup] → LevelCompleteLayout
├── GameOverModal [CanvasGroup] → GameOverLayout
├── HardDialogModal [CanvasGroup] → HardDialogLayout
├── SettingsModal [CanvasGroup] → SecondaryScreenLayout (Settings)
├── RemoveAdsModal [CanvasGroup] → RemoveAdsLayout
└── EventSystem [InputSystemUIInputModule]

PieceViewPrefab (separate prefab asset)
```

HomeScreenLayout and SecondaryScreenLayout create a nested `SafeAreaRoot` with `SafeAreaFitter` at runtime; their full-screen background/dimmer remains outside it while the 390 × 844 content is fitted inside the safe area. The Gameplay `SafeAreaRoot` is created by the scene builder. Settings and Shop-purchase dialogs use safe-area content roots. Other centered modal panels retain the 390 × 844 composition and must be checked against device safe areas during visual QA; their dimmers cover the full screen.

PuzzleLevelPresenter references BoardRoot, BoardView, BoardCoordinateAdapter, optional BoardViewportFitter, PieceTrayLayout, PieceTray, the PieceView prefab, and the Canvas. Place BoardViewportFitter on BoardViewport and assign its Viewport to BoardViewport's RectTransform and its Board View to BoardRoot; it scales the generated board to the available viewport while keeping domain coordinates unchanged. PuzzleGameFlow references the presenter and the level/status labels. MockupHudController references the flow and HUD controls. Keep all five runtime controllers on GameRoot, not on visual objects that get rebuilt or hidden. Assign full-screen CanvasGroups to each listed screen/modal root. The central PauseModal replaces the legacy PausePanel in this older guide; do not configure both.

## Portrait layout proportions

Use a Canvas Scaler in **Scale With Screen Size** mode with a **390 × 844** reference resolution, matching the official design package. Use SafeAreaFitter on SafeAreaRoot.

The following are starting normalized regions, not replacements for screenshot comparison. Tune exact offsets against the supplied image in the Unity Editor:

| Region | Approximate vertical band | Layout intent |
|---|---:|---|
| Header | 2–10% | Avatar and pause at left, level centered, currency at right |
| Progress strip | 12–18% | Four circular nodes on a horizontal track, chest at end |
| No-ads | 21–29% | Right edge, clear of board interaction |
| Board viewport | 23–56% | Centered silhouette board, preserve negative space |
| Piece tray | 60–70% | One centered horizontal row, four pieces in the reference |
| Hint | 77–84% | Centered circular control and overlapping count badge |
| Banner reservation | 91–99% | Full-width inset dashed rounded rectangle |

The bands intentionally leave vertical breathing room. Use anchors and layout groups rather than absolute pixel placement. On shorter portrait screens, reduce board/tray cell scale and surrounding gaps before allowing controls to overlap.

## Visual hierarchy and styling

- Background: light aqua radial gradient (`#F2FCFA` → `#C6EFEE` → `#93D8DD`), with the target silhouette kept visually distinct.
- Header: raised teal panel with white Fredoka text; currency and current progress use warm yellow.
- Current progress node: warm orange/yellow fill with a soft ring. Upcoming nodes: pale aqua/white raised circles with teal outlines and ink labels.
- Board target cells: one fused, low-contrast silhouette with no visible grid lines. The silhouette is generated level data; do not hardcode the Level 11 shape.
- Pieces: orange, blue, green, pink; rounded dimensional cells with lighter upper highlights and darker lower shadows. A procedural rounded-cell sprite is the source-authored fallback; replace it with final original art when approved sprites are available. Character faces are optional sprite overlays on the anchor cell.
- Hint: yellow bulb icon on a circular blue-violet control; red count badge overlaps upper-right edge.
- Banner: pale reserved slot with a rounded outline and centered reserved-slot label.
- No-ads: floating right-side button, kept outside the board's pointer interaction area.

## Runtime hookup

- PuzzleGameFlow generates and owns the session. Do not create a second session in the HUD.
- PuzzleLevelPresenter renders the generated session and connects pieces to the board.
- MockupHudController updates the level label/progress nodes, routes pause/restart/next-level through ScreenFlowController, and consumes a hint only when a witness hint is successfully shown.
- Hint action uses the generator's validated witness to highlight the next unplaced piece and its target cells. It does not auto-place the piece.
- NoAdsRequested, ProfileRequested, and RewardChestRequested are UI events only. No purchase, account, or reward backend is included.
- BannerReservation is a layout reservation only. SetBannerReservationVisible(false) is available for a future no-ads entitlement integration.
- EventSystem must use the Input System UI module matching the package actually installed by Unity. The drag controller uses uGUI EventSystem interfaces for a shared pointer path.

## Development auto play control

In the Unity Editor and Development Builds, `GameplayHudLayout` adds a compact **AUTO** button beside the Hint control. `MockupHudController` wires it to `PuzzleGameFlow.AutoPlayCurrentLevel()`.

The button applies the active level's generated witness through each live `PieceDragController`, `PuzzleLevelPresenter`, and the existing `PlacementCommitted` / `LevelCompleted` event path. This means board visuals, hard-mode hit state, save snapshots, completion rewards, and result-screen navigation use the same runtime handlers as manual play. The action solves only the current level; use the normal Next Level flow between levels.

If a placement is rejected, rolled back by persistence, or the witness does not complete the session, the Unity Console receives a `[AUTO PLAY]` error with the level, seed, piece, translation, and failure context. The button is compiled out of non-development production builds. This is a testing aid, not a production gameplay feature.
## Acceptance checks

- Compare a 390 × 844 screenshot against the official mockup.
- Check at least one shorter portrait ratio and one narrow portrait ratio.
- Verify safe-area offsets with a notched device/simulator.
- Confirm board, tray, hint, and banner never overlap.
- Confirm four piece colors, fixed orientations, decorative faces, and target silhouette remain distinct.
- Confirm hint highlights a correct remaining piece and target placement without mutating the session.
- Confirm pause/resume, restart, and next-level controls work; no-ads/profile/chest remain non-purchasing placeholders.

## Canonical design source in the repository

The current official design package is committed under `ai/design/level-mode-screens/`. These files supersede any earlier single-screen mockup when defining the product's current visual direction and broader screen scope.

- `README.md` identifies the files as design references, not production code.
- `Main.dc.html` is the primary gameplay reference (390 × 844).
- `Complete.dc.html` and `GameOver.dc.html` define the two gameplay terminal states.
- `Home.dc.html` defines the entry screen and navigation.
- `Hard.dc.html`, `HardDialog.dc.html`, and `Progress.dc.html` provide level-mode variants.
- `Daily.dc.html`, `Ranks.dc.html`, and `Shop.dc.html` define secondary destinations.
- `RemoveAds.dc.html` and `Settings.dc.html` define their respective dialogs.
- `Board.dc.html` and `Mascot.dc.html` are shared character/block visual components.
- `screenshots/` contains the screen previews; use these for visual comparison alongside the source designs.

Branding and visual language are explicit: **Railey's Jigsaw Blocks Puzzle**, Fredoka typography, light aqua radial backgrounds, ink text (`#12404F`), orange accents, white raised cards, teal HUD controls, Railey's teal puzzle cap, and expressive colored block characters. Gameplay targets are fused silhouettes without a visible cell grid. Keep the game mechanics translation-only: visual character facing/limbs in the design assets are artwork, not permission to rotate or flip puzzle pieces. The Shop contains only Hints ×5 and Remove Ads; Swap and Bomb are removed product features. Leaderboard mockup names/scores are illustrative only and must not be presented as real player data.

The design canvases are 390 × 844. Use a matching 390 × 844 Canvas Scaler reference resolution for first-pass layout, then validate responsive scaling and safe areas in Unity. The previous 780 × 1688 screenshot dimensions represent approximately the same portrait aspect ratio, but the checked-in design files are the more complete screen-by-screen reference.


## Central navigation and Input System Back

Add `ScreenFlowController` and `AndroidBackNavigationRelay` to GameRoot. Assign the Home, Gameplay, Daily, Ranks, Shop, Pause, Complete, GameOver, Hard Dialog, Settings, and Remove Ads CanvasGroups in the controller Inspector. These groups must be full-screen siblings under the persistent Canvas. Settings and Remove Ads are modal siblings, not nested inside Shop or Gameplay.

Assign Game Flow and Screen Flow on MockupHudController. Do not wire pause/resume/restart/next-level buttons to duplicate Inspector callbacks; the controller binds them at runtime. The legacy `PausePanel` in older hierarchy notes is superseded by the dedicated `PauseModal` CanvasGroup and runtime `PauseScreenLayout`.

Create a Button action named `Back` in the generated Input System actions asset. Configure PlayerInput to Invoke Unity Events and bind the Back action's performed event to `AndroidBackNavigationRelay.OnBackPerformed()`. Confirm the physical Android Back binding against the installed Input System version on-device. The relay avoids adding a guessed package/assembly reference to the runtime asmdef.

For the complete component assignment table and scene setup sequence, see [`unity-scene-integration.md`](unity-scene-integration.md).
