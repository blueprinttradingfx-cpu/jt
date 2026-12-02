using System.IO;
using UnityEditor;
using UnityEngine;

namespace JT.Editor
{
    /// <summary>Development-only reset for the local JSON profile used by GameProgression.</summary>
    public static class LocalProgressionResetMenu
    {
        private const string ProfileFileName = "jt-profile-v1.json";
        private const string BackupFileName = "jt-profile-v1.backup.json";

        [MenuItem("Tools/Railey's Jigsaw Blocks/Reset Local Progression Save", false, 1000)]
        private static void ResetLocalProgressionSave()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(
                    "Stop Play Mode First",
                    "Stop Play Mode before resetting the local progression save. The active GameProgression component can otherwise write the old profile back when the game exits.",
                    "OK");
                return;
            }

            string directory = Application.persistentDataPath;
            string primary = Path.Combine(directory, ProfileFileName);
            string backup = Path.Combine(directory, BackupFileName);
            string temporary = primary + ".tmp";
            string[] files = { primary, backup, temporary };
            bool hasFiles = false;
            for (int i = 0; i < files.Length; i++)
                hasFiles |= File.Exists(files[i]);

            if (!EditorUtility.DisplayDialog(
                "Reset Local Progression?",
                "This permanently deletes the local progression profile and its recovery backup. Coins, hints, completed levels, and active placements will return to new-profile defaults.\n\nLocation:\n" + directory,
                "Delete Save",
                "Cancel"))
                return;

            for (int i = 0; i < files.Length; i++)
                if (File.Exists(files[i])) File.Delete(files[i]);

            Debug.Log("JT local progression reset. Removed profile files: " + (hasFiles ? "yes" : "none found") + ". Save directory: " + directory);
            EditorUtility.DisplayDialog(
                "Progression Reset",
                "The local profile and backup have been deleted. Enter Play Mode again to create a fresh profile.",
                "OK");
        }

        [MenuItem("Tools/Railey's Jigsaw Blocks/Reset Local Progression Save", true)]
        private static bool ValidateResetLocalProgressionSave()
        {
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }
    }
}
