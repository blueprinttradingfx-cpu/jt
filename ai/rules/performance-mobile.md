# Android and performance

These are measurement targets, not assumptions about the current project configuration.

- Confirm minimum supported device and Android API requirements before setting budgets.
- Profile development builds on real devices; Editor performance is not representative.
- Avoid avoidable allocations and expensive searches in frame/input paths.
- Bound procedural generation and solver work. Generation must never block indefinitely or freeze the UI.
- Keep heavy generation off the main thread only after domain code and Unity API boundaries are clearly separated.
- Record device, build type, frame time, memory, and measurement method for performance claims.
- Handle pause/resume, app backgrounding, interrupted drags, low-memory conditions, and no-network operation.
- Keep signing keys, keystores, and passwords outside the repository.
