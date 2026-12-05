# Android Device Test Matrix

Use only after a valid Android candidate exists. Editor Play Mode is not a substitute for device measurements. Record real measurements; do not invent target budgets before baselines exist.

## Device inventory
| Tier | Device/model | Android version | RAM | Screen/resolution | Refresh rate | Test build |
|---|---|---|---:|---|---:|---|
| Low | | | | | | |
| Mid | | | | | | |
| High | | | | | | |

## Scenario results
| Scenario | Device | Cold/warm | Measurement/evidence | Result | Issue |
|---|---|---|---|---|---|
| Install and first launch | | | | | |
| Cold start | | | | | |
| Warm resume | | | | | |
| Generate Normal level | | | | | |
| Generate Hard level | | | | | |
| Daily Challenge entry | | | | | |
| Drag / snap / reject / return | | | | | |
| Screen and modal transitions | | | | | |
| 20-minute continuous session | | | | | |
| Memory after repeated levels | | | | | |
| Background / foreground | | | | | |
| Process kill / relaunch / save recovery | | | | | |
| Incoming call / audio focus interruption | | | | | |
| Sound and Music mute independence | | | | | |
| Vibration preference and device support | | | | | |
| Android Back navigation | | | | | |
| Safe area / cutout / gesture navigation | | | | | |
| Narrow/tall display scaling | | | | | |
| Offline gameplay and leaderboard failure | | | | | |
| Low-storage / interrupted save behavior | | | | | |

## Measurement protocol
- App version and source SHA:
- Build type and scripting backend:
- Unity Profiler / Android profiling method:
- Start/end conditions:
- Frame-time summary (median / p95 / worst observed):
- Memory summary and measurement method:
- Startup and generation timing:
- Thermal / battery observations:
- Logs and evidence location:

## Acceptance
- [ ] No reproducible crash or progression blocker.
- [ ] Save recovery and duplicate reward protection verified.
- [ ] No unbounded generation or UI freeze.
- [ ] Input, safe area, audio, and lifecycle scenarios pass.
- [ ] Any failure has a linked issue and severity.
- [ ] Baseline and proposed budgets reviewed and approved.
