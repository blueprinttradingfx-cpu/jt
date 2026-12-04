# Initialize the Unity Project Root

The Git repository contains the game source and Editor bootstrap, but it is not yet a complete Unity project: `ProjectSettings/ProjectVersion.txt` and `Packages/manifest.json` are intentionally not authored by hand. Initialize these using Unity Hub before opening the first-playable scene builder.

## If a Unity project already exists locally

Do not overwrite it. Confirm that it uses Unity **6000.6.5f1**, that its root is this repository, and that it has the required packages. Then proceed to the [First Playable Scene Builder](../Assets/JT/Editor/README.md).

## New project initialization

1. In Unity Hub, create a temporary **2D Core** project using Editor **6000.6.5f1** in a sibling folder, for example `jt-unity-template`.
2. Wait for the template project to finish opening, then close Unity.
3. Copy the generated `Packages/` and `ProjectSettings/` folders from the temporary project into the root of the cloned `jt` repository. Keep the repository's existing `Assets/JT/`, `ai/`, `.gitignore`, and Git metadata. Do not replace the repository's Assets folder with the template Assets folder.
4. Open the `jt` repository root from Unity Hub using **Add project from disk**.
5. In Package Manager, confirm/install:
   - **Unity UI (uGUI)** package `com.unity.ugui`.
   - **Input System** package `com.unity.inputsystem`.
6. In Project Settings → Player → Other Settings, set Active Input Handling to **Input System Package (New)**. Restart the Editor if prompted.
7. Wait for all scripts to compile. Resolve any compile errors before running the scene builder.

Unity Hub's template-generated `ProjectVersion.txt`, package manifest/lock, and ProjectSettings are the source of truth. Do not manually guess serialized Unity settings or package versions.

## Continue

Once the repository opens and compiles, follow [First Playable Scene Builder](../Assets/JT/Editor/README.md) and run **Tools → Railey's Jigsaw Blocks → Create First Playable Scene**.

## Important

- The temporary project is only a source of Unity-generated project configuration. It is not the game project and its sample Assets are not copied.
- Keep the temporary project until the repository opens successfully, then it can be removed.
- The scene builder creates `JT_FirstPlayable.unity` and `PieceView.prefab` in the repository using Unity Editor APIs.
- The generated scene and prefab should be committed only after Unity has saved them and the user has reviewed the hierarchy and serialized references.
