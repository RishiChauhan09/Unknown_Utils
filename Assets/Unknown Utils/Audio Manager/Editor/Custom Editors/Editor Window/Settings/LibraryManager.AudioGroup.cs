using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Unknown.Manager.AudioManager {

    public partial class LibraryManager : EditorWindow {

        /// <summary>
        /// Backing list for the audio group ListView.
        /// The same instance is kept and refilled so RefreshItems() always shows fresh data.
        /// </summary>
        private readonly List<string> audioGroupNames = new();

        /// <summary>
        /// Whole setup for audio group listview
        /// </summary>
        private void SetupAudioGroupListView() {

            // updating audio database
            AudioDatabase.GetDatabase().UpdateMissingGroups();

            audioGroupsListView.Clear();

            InitGroupListView();
            UpdateGroupListView();
        }

        /// <summary>
        /// One-time list view configuration (item factory, binding, event handlers).
        /// Handlers are unsubscribed before subscribing so calling setup twice never duplicates them.
        /// </summary>
        private void InitGroupListView() {

            audioGroupsListView.makeItem = () => {
                var label = new Label();
                label.style.paddingLeft = 15;
                label.style.unityTextAlign = TextAnchor.MiddleLeft;
                return label;
            };

            audioGroupsListView.bindItem = (element, index) => {
                if(index < 0 || index >= audioGroupNames.Count)
                    return;

                ((Label)element).text = audioGroupNames[index];
            };

            audioGroupsListView.itemsSource = audioGroupNames;

            audioGroupsListView.itemsChosen -= OnAudioGroupsChosen;
            audioGroupsListView.itemsChosen += OnAudioGroupsChosen;

            audioGroupsListView.onAdd -= OnAddGroupClicked;
            audioGroupsListView.onAdd += OnAddGroupClicked;

            audioGroupsListView.onRemove -= OnRemoveGroupClicked;
            audioGroupsListView.onRemove += OnRemoveGroupClicked;
        }

        /// <summary>
        /// For updating audio group list
        /// </summary>
        private void UpdateGroupListView() {
            audioGroupNames.Clear();
            audioGroupNames.AddRange(AudioDatabase.GetGroupsName());

            audioGroupsListView.RefreshItems();
        }

        // ------------------------------------------------------------------
        // Event handlers
        // ------------------------------------------------------------------

        private void OnAudioGroupsChosen(IEnumerable<object> items) {
            string selectedItem = items.FirstOrDefault() as string;

            if(string.IsNullOrEmpty(selectedItem))
                return;

            AudioDatabase.IsAudioGroupValid(selectedItem, out UnknownAudioGroup audioGroup);

            if(audioGroup == null)
                return;

            OpenAudioGroup(audioGroup);
        }

        private void OnAddGroupClicked(BaseListView _) => PromptAddGroup();

        private void OnRemoveGroupClicked(BaseListView _) => RemoveSelectedAudioGroups();

        /// <summary>
        /// Switches to the config view of the given audio group and binds the name field.
        /// </summary>
        private void OpenAudioGroup(UnknownAudioGroup audioGroup) {

            audioGroupVisualElement.style.display = DisplayStyle.None;
            audioConfigVisualElement.style.display = DisplayStyle.Flex;

            if(groupNameChangedCallback != null)
                audioGroupNameTextField.UnregisterValueChangedCallback(groupNameChangedCallback);

            audioGroupNameTextField.Unbind();

            // commit only when editing finishes (Enter / focus lost), not on every keystroke
            audioGroupNameTextField.isDelayed = true;

            var so = new SerializedObject(audioGroup);
            audioGroupNameTextField.bindingPath = UnknownAudioGroup.NameOf.AudioGroupName;
            audioGroupNameTextField.Bind(so);

            groupNameChangedCallback = evt => {
                string newGroupName = evt.newValue;

                if(string.IsNullOrWhiteSpace(newGroupName))
                    return;

                ChangeAssetName(audioGroup, newGroupName);

                if(audioGroup.audioConfigs != null) {
                    foreach(UnknownAudioConfig config in audioGroup.audioConfigs) {
                        if(config == null)
                            continue;

                        AudioID audioID = config.GetAudioID();

                        if(audioID is null || (!string.IsNullOrEmpty(audioID.groupName) && audioID.groupName == newGroupName))
                            continue;

                        Undo.RecordObject(config, "Rename Audio Group");
                        audioID.groupName = newGroupName;
                        EditorUtility.SetDirty(config);
                    }
                }

                EditorUtility.SetDirty(audioGroup);
                AssetDatabase.SaveAssets();

                // keep the list in sync with the new name
                UpdateGroupListView();
            };
            audioGroupNameTextField.RegisterValueChangedCallback(groupNameChangedCallback);

            UpdateAudioConfigListView(audioGroup);
        }

        // ------------------------------------------------------------------
        // Add
        // ------------------------------------------------------------------

        /// <summary>
        /// Gives prompt to add new audio group
        /// </summary>
        private void PromptAddGroup() {
            AudioDatabase audioDatabase = AudioDatabase.GetDatabase();
            if(audioDatabase == null)
                return;

            NamePromptWindow.Show(
                "New Audio Group",
                "Group Name:",
                validator: name => {
                    if(string.IsNullOrWhiteSpace(name))
                        return "Audio Group Name can't be empty.";

                    if(name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                        return "Name contains invalid characters.";

                    foreach(var c in audioDatabase.audioGroups)
                        if(c != null && c.groupName == name)
                            return "An audio group already exists";

                    return null;
                },
                onConfirm: name => CreateGroup(audioDatabase, name));
        }

        /// <summary>
        /// Creates a new audio group on this name
        /// </summary>
        private void CreateGroup(AudioDatabase audioDatabase, string name) {
            // put the new asset in the "Groups" folder under the main folder
            string mainPath = AudioManagerSettings.GetAudiomanagerSettings().mainFolderPath;
            string folder = "Groups";

            string parentDirectory = Path.Combine(mainPath, folder).Replace('\\', '/');
            string assetPath = $"{parentDirectory}/{name}.asset";

            if(!Directory.Exists(parentDirectory)) {
                Directory.CreateDirectory(parentDirectory);
                AssetDatabase.Refresh();
            }

            // avoids silently overwriting a stale asset that isn't in the database
            assetPath = AssetDatabase.GenerateUniqueAssetPath(assetPath);

            var audioGroup = ScriptableObject.CreateInstance<UnknownAudioGroup>();
            audioGroup.groupName = name;

            AssetDatabase.CreateAsset(audioGroup, assetPath);
            Undo.RegisterCreatedObjectUndo(audioGroup, "Add Audio Group");

            Undo.RecordObject(audioDatabase, "Add Audio Group");
            audioDatabase.audioGroups.Add(audioGroup);

            EditorUtility.SetDirty(audioDatabase);
            EditorUtility.SetDirty(audioGroup);
            AssetDatabase.SaveAssets();

            UpdateGroupListView();
        }

        // ------------------------------------------------------------------
        // Remove
        // ------------------------------------------------------------------

        /// <summary>
        /// To remove audio group from database
        /// </summary>
        private void RemoveSelectedAudioGroups() {
            AudioDatabase audioDatabase = AudioDatabase.GetDatabase();
            if(audioDatabase == null)
                return;

            // look the group up by name instead of trusting that list index == database index
            string selectedName = audioGroupsListView.selectedItem as string;

            if(string.IsNullOrEmpty(selectedName))
                return;         // nothing is selected

            if(!AudioDatabase.IsAudioGroupValid(selectedName, out UnknownAudioGroup audioGroup) || audioGroup == null)
                return;

            if(audioGroup.audioConfigs != null && audioGroup.audioConfigs.Count > 0) {
                EditorUtility.DisplayDialog("Audio group deletion", "Make sure there is no audio config in audio group you want to delete", "Ok");
                return;
            }

            string message = $"You sure you want to delete {audioGroup.groupName}";

            if(!EditorUtility.DisplayDialog("Delete Audio Group", message + "\nThis cannot be undone.", "Delete", "Cancel"))
                return;

            string pathToDelete = AssetDatabase.GetAssetPath(audioGroup);

            // delete the asset first; if that fails, the database stays untouched
            if(!string.IsNullOrEmpty(pathToDelete) && !AssetDatabase.DeleteAsset(pathToDelete)) {
                Debug.LogError($"Failed to delete audio group asset at {pathToDelete}");
                return;
            }

            Undo.RecordObject(audioDatabase, "Remove Audio Group");
            audioDatabase.audioGroups.RemoveAll(g => g == null || g == audioGroup);
            EditorUtility.SetDirty(audioDatabase);

            AssetDatabase.SaveAssets();

            audioGroupsListView.ClearSelection();
            UpdateGroupListView();
        }

    }

}