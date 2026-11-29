# Adapted Unity AI Kit principles

Use the Unity AI Kit as a provider-neutral workflow and documentation foundation, not as a game-code starter pack.

## Guidance categories
- **Safety/integrity guardrails:** protect credentials, avoid destructive operations without authorization, preserve Unity metadata/serialized references, and report verification honestly.
- **Engineering defaults:** architecture, coding style, testing, data ownership, performance, and coordination are recommendations. Adapt them to the actual project.
- **Project-owned decisions:** Unity version, packages, render pipeline, input/UI stack, architecture, platforms, folder layout, CI trust model, and release process belong to this project owner.

## Adaptation rules
1. Read project decisions and actual project configuration before applying a kit convention.
2. Keep reusable guidance generic; keep game-specific facts in this repository.
3. Do not import unrelated game code, packages, CI workflows, or assets from the kit.
4. Record consequential decisions in `ai/decisions/`.
5. Prefer the lightest coordination process that supports the work; do not create overhead for small tasks.
