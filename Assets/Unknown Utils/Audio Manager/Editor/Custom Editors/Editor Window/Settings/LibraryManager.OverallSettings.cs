using UnityEditor;
using UnityEngine;

namespace Unknown.Manager.AudioManager {

    public partial class LibraryManager : EditorWindow {
        private void SetupOverallSettingsUI() {
            projectPathTextField.value = AudioManagerSettings.GetAudiomanagerSettings().mainFolderPath;

            selectFolderButton.clicked += () => {
                SetupBrowseSettings();
            };
        }

        private void SetupBrowseSettings() {
            string folderPath = EditorUtility.OpenFolderPanel("Select Audio Folder", Application.dataPath, null);

            if(string.IsNullOrWhiteSpace(folderPath))
                return;

            AudioManagerSettings audioManagerSettings = AudioManagerSettings.GetAudiomanagerSettings();

            if(TryGetProjectRelativePath(folderPath, out string relativePath)) {
                audioManagerSettings.mainFolderPath = relativePath;

                EditorUtility.SetDirty(audioManagerSettings);
                AssetDatabase.SaveAssets();

                projectPathTextField.value = AudioManagerSettings.GetAudiomanagerSettings().mainFolderPath;
            }
        }

    }

}