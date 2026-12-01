using UnityEditor;
using UnityEngine;

namespace Unknown.Manager.AudioManager {

    public partial class LibraryManager : EditorWindow {


        private static void ChangeAssetName<T>(T asset, string newName) where T : ScriptableObject {
            if(asset == null)
                return;

            if(string.IsNullOrWhiteSpace(newName))
                return;

            newName = SanitizeFileName(newName);

            // Nothing to do if it already matches
            if(asset.name == newName)
                return;

            EditorApplication.delayCall += () => {
                if(asset == null)
                    return;

                // Re-fetch the path here in case it changed since scheduling
                string path = AssetDatabase.GetAssetPath(asset);
                if(string.IsNullOrEmpty(path))
                    return;

                if(asset.name == newName)
                    return;

                string error = AssetDatabase.RenameAsset(path, newName);

                if(!string.IsNullOrEmpty(error)) {
                    Debug.LogWarning($"Could not rename '{asset.name}' to '{newName}': {error}");
                } else {
                    AssetDatabase.SaveAssets();
                }
            };
        }

        private static string SanitizeFileName(string name) {
            foreach(char c in System.IO.Path.GetInvalidFileNameChars())
                name = name.Replace(c.ToString(), "_");

            return name.Trim();
        }

        private bool TryGetProjectRelativePath(string absolutePath, out string relativePath) {
            absolutePath = absolutePath.Replace('\\', '/');
            string dataPath = Application.dataPath.Replace('\\', '/'); // ".../Project/Assets"

            if(absolutePath == dataPath) {
                relativePath = "Assets";
                return true;
            }

            if(absolutePath.StartsWith(dataPath + "/")) {
                relativePath = "Assets" + absolutePath.Substring(dataPath.Length);
                return true;
            }

            relativePath = null;
            return false; // outside the project's Assets folder
        }


    }

}