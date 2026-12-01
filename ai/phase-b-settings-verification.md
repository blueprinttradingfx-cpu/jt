# Phase B — Settings verification

Status: Settings UI, persisted preference wiring, independent audio-channel muting, and placement haptics are source-authored. EditMode regression coverage for independent SoundEffect/Music routing is added; Unity Editor verification is pending. Android device vibration checks remain deferred to the final device QA gate.

## Editor checks
- [ ] Open Settings from Gameplay and confirm it appears as a blocking modal.
- [ ] Toggle Sound off and on; confirm the switch state updates immediately.
- [ ] Toggle Music independently; confirm changing Music does not change the Sound toggle.
- [ ] Toggle Vibration and confirm its state updates.
- [ ] Exit Play Mode and re-enter; confirm all three settings restore from the local profile.
- [ ] Add a temporary AudioSource with AudioChannelSource set to SoundEffect. Confirm Sound off mutes it and Sound on unmutes it; Music changes must not affect it.
- [ ] Add a temporary AudioSource with AudioChannelSource set to Music. Confirm Music off mutes it and Music on unmutes it; Sound changes must not affect it.
- [ ] Confirm an AudioChannelSource registered after GameAudioService startup also receives the current preferences.
- [x] Add EditMode regression tests proving SoundEffect and Music channels follow only their respective preferences (Unity execution pending).

## Device checks (deferred)
- [ ] On a supported Android device, confirm successful piece placement vibrates when Vibration is on.
- [ ] Confirm successful piece placement does not vibrate when Vibration is off.
- [x] Gate placement haptics on the saved preference, mobile platform, and `SystemInfo.supportsVibration`; unsupported devices safely skip the vibration request. EditMode coverage added (Unity execution pending).

## Known limits
- No production sound/music clips or AudioSource scene assignments are included yet. Any production AudioSource that should respect preferences must carry AudioChannelSource and use the appropriate channel.
- Vibration is currently triggered on successful placement only; additional UI/gameplay haptic cues can be added during polish.
- These source changes have not been compiled or runtime-tested in Unity by the assistant.
