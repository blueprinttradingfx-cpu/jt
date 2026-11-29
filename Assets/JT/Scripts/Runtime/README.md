# Runtime

Unity-facing presentation and input adapters live here. Keep `JT.Domain` free of Unity dependencies.

## Assembly

- `JT.Runtime.asmdef` references `JT.Domain` and Unity UI (`Unity.ugui`).
- Do not add an Input System assembly reference until the actual package manifest is generated and its version confirmed.
- Mouse/touch interaction must later use the installed Input System APIs and feed one shared pointer abstraction.

## Initial implementation

- `Board/BoardView`: renders the generated target cells from `PuzzleLevel`; owns no placement rules.
- `Board/BoardCoordinateAdapter`: converts screen positions to board-local coordinates and delegates cell snapping to `BoardGridLayout`.
- `Pieces/PieceView`: renders immutable piece-cell offsets and optional decorative face sprites.\n- `Pieces/PieceTrayLayout`: centers piece views in a responsive horizontal tray and scales them to available width.
- Future tray, pointer drag, preview, and flow components must use `PuzzleSession.PreviewPlacement()` and `PuzzleSession.TryPlace()` rather than duplicating domain validation.

The first runtime slice uses standard UnityEngine and uGUI APIs only. It is source-authored but remains unverified until imported and compiled in the user's Unity 6000.5.f1 Editor.
