# UI and interaction

- The UI framework and input package are not selected yet. Do not add dependencies or implement against an assumed stack before project configuration is confirmed.
- UI displays game state and sends commands; it must not independently implement puzzle rules.
- Dragging changes a piece's proposed translation only. There is no rotate or flip gesture, button, or alternate orientation state.
- Preview placement using the same validator used to commit placement. Do not duplicate placement rules in view code.
- Invalid placement must provide clear feedback and leave the board state unchanged.
- Respect device safe areas and touch target sizing. Validate on tall and 16:9 screens when the device matrix is selected.
- Use visual, motion, and audio feedback consistently, but do not make color the only indicator of valid/invalid placement.
- All player-facing text should be suitable for localization even if the first release ships in one language.
