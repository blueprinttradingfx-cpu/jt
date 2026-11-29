# Code style

These are defaults, not an architecture mandate. Follow established project conventions where they are sound.

- Use PascalCase for types/methods/properties and camelCase for locals/parameters. Private fields use `_camelCase`.
- Prefer one primary public type per file; name the file after that type.
- Keep puzzle/domain logic in plain C# where practical. Use MonoBehaviours as thin Unity lifecycle, input, and presentation adapters.
- Prefer composition and small interfaces over inheritance chains.
- Serialize private fields with `[SerializeField]`; avoid public mutable fields.
- Cache component references. Avoid scene-wide searches and GetComponent calls in per-frame paths.
- Subscribe/unsubscribe symmetrically to events, typically in OnEnable/OnDisable.
- Avoid LINQ, allocations, string construction, and logging in hot paths unless profiling justifies them.
- Comment on rationale and non-obvious constraints, not obvious syntax.
- Verify Unity APIs against the actual Editor/package version. Do not assume an API is available because it exists in another Unity 6 patch.
