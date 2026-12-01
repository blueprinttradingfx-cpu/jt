# Phase B — Settings verification

Status: Settings UI, durable preference writes with rollback, independent audio-channel routing, and platform-gated placement haptics are source-authored. EditMode coverage now includes preference save/reload, failed-write rollback, channel isolation, GameAudioService propagation, late channel registration, and haptic capability gating. Unity Editor verification is pending; Android device vibration checks remain deferred to the final device QA gate.

## Editor checks
- [ ] Open Settings from Gameplay and confirm it appears as a blocking modal.
- [ ] Toggle Sound off and on; confirm the switch state updates immediately.
- [ ] Toggle Music independently; confirm changing Music does not change the Sound toggle.
- [ ] Toggle Vibration and confirm its state updates.
- [x] Add EditMode regression coverage confirming all three settings restore from a reloaded local profile (Unity execution pending).
- [x] Add EditMode regression coverage confirming SoundEffect AudioSources follow Sound only; Unity scene verification remains pending.
- [x] Add EditMode regression coverage confirming Music AudioSources follow Music only; Unity scene verification remains pending.
- [x] Add EditMode regression coverage confirming late-registered AudioChannelSource components receive current preferences (Unity execution pending).
- [x] Add EditMode regression tests proving SoundEffect and Music channels follow only their respective preferences and GameAudioService propagation (Unity execution pending).
- [x] Add EditMode regression coverage proving failed preference writes roll back all three values and reject changes when persistence is not ready (Unity execution pending).

## Device checks (deferred)
- [ ] On a supported Android device, confirm successful piece placement vibrates when Vibration is on.
- [ ] Confirm successful piece placement does not vibrate when Vibration is off.
- [x] Gate placement haptics on the saved preference, mobile platform, and `SystemInfo.supportsVibration`; unsupported devices safely skip the vibration request. EditMode coverage added (Unity execution pending).

## Known limits
- No production sound/music clips or AudioSource scene assignments are included yet. Any production AudioSource that should respect preferences must carry AudioChannelSource and use the appropriate channel.
- Vibration is currently triggered on successful placement only; additional UI/gameplay haptic cues can be added during polish.
- These source changes have not been compiled or runtime-tested in Unity by the assistant.
