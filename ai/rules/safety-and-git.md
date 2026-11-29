# Safety and Git

- Do not force-push, rewrite shared history, hard-reset, clean untracked files, or discard user changes without explicit approval.
- Inspect status and diff before broad edits. Keep commits focused and recoverable.
- Do not hand-create, edit, move, or delete Unity `.meta` files. Use the Unity Editor for asset operations.
- Do not hand-edit scene, prefab, or ScriptableObject YAML. Use Editor tooling or ask for explicit Editor steps.
- Do not modify ProjectSettings or package manifests/lockfiles without a clear task requirement and review.
- Do not add packages or third-party assets without approval and license/size review.
- Never commit credentials, service-account files, signing keys, keystores, passwords, or local environment files.
- Exclude Unity-generated folders and local IDE/build output from Git.
- Do not copy third-party code or art until its license is confirmed.
