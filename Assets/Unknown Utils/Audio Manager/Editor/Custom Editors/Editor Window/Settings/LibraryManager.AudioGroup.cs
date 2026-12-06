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

            UpdateGroupListViewInfo();
            ShowGroupListView();
        }

        /// <summary>
        /// One-time list view configuration (item factory, binding, event handlers).
        /// Handlers are unsubscribed before subscribing so calling setup twice never duplicates them.
        /// </summary>
        private void ShowGroupListView() {

            audioGroupsHeadingLabel.text = $"Audio Groups ({audioGroupNames.Count})";

            audioGroupsListView.makeItem = () => {
                VisualElement visualElement = new VisualElement();
                visualElement.style.flexDirection = FlexDirection.Row;

                AudioPickerStyle.SetMargin(visualElement, 2f, 2f, 0f, 0f);
                AudioPickerStyle.SetRadius(visualElement, 5f);
                AudioPickerStyle.SetPadding(visualElement, 0f, 5f);

                visualElement.style.alignItems = Align.Center;

                visualElement.style.height = 30f;

                // ===============================================
                // drag & drop
                // ===============================================

                visualElement.RegisterCallback<DragUpdatedEvent>(e => {
                    if(!CanDropConfigOn(visualElement, out var config, out var source, out var target)) 
                        return;
                    

                    DragAndDrop.visualMode = DragAndDropVisualMode.Move;
                    visualElement.AddToClassList("drop-hover");
                    e.StopPropagation();
                });

                visualElement.RegisterCallback<DragLeaveEvent>(_ => visualElement.RemoveFromClassList("drop-hover"));
                visualElement.RegisterCallback<DragExitedEvent>(_ => visualElement.RemoveFromClassList("drop-hover"));

                visualElement.RegisterCallback<DragPerformEvent>(e => {
                    visualElement.RemoveFromClassList("drop-hover");

                    if(!CanDropConfigOn(visualElement, out var config, out var source, out var target)) 
                        return;

                    DragAndDrop.AcceptDrag();
                    e.StopPropagation();
                    MoveConfigToGroup(config, source, target);
                });

                // ===============================================
                // end of drag & drop
                // ===============================================

                return visualElement;
            };

            audioGroupsListView.bindItem = (element, index) => {
                if(index < 0 || index >= audioGroupNames.Count)
                    return;

                VisualElement rootVisual = element as VisualElement;

                rootVisual.Clear();

                Image folderIcon = new Image();
                folderIcon.sprite = folderIconSprite;
                folderIcon.style.width = 17;
                folderIcon.style.height = 17;
                folderIcon.tintColor = new Color32(105, 125, 177, 255);
                folderIcon.style.marginRight = 5;
                rootVisual.Add(folderIcon);

                Label groupName = new Label(audioGroupNames[index]);
                rootVisual.Add(groupName);

                ToolbarSpacer spacer = new ToolbarSpacer();
                spacer.style.flexGrow = 1;
                rootVisual.Add(spacer);

                VisualElement configCountVisualParent = new VisualElement();
                configCountVisualParent.style.backgroundColor = Color.gray2;
                configCountVisualParent.style.alignItems = Align.Center;
                configCountVisualParent.style.justifyContent = Justify.Center;
                AudioPickerStyle.SetRadius(configCountVisualParent, 10f);
                AudioPickerStyle.SetPadding(configCountVisualParent, 0f, 2f);

                configCountVisualParent.style.height = Length.Percent(80);
                configCountVisualParent.style.width = 40f;

                Label configsCount = new Label(AudioDatabase.GetDatabase().GetGroup(audioGroupNames[index]).audioConfigs.Count.ToString());
                configsCount.style.unityFontStyleAndWeight = FontStyle.Bold;
                configCountVisualParent.Add(configsCount);

                rootVisual.Add(configCountVisualParent);

                element.userData = audioGroupNames[index];
                element.RemoveFromClassList("drop-hover");
            };

            audioGroupsListView.itemsSource = audioGroupNames;

            // ===== setting up add group and all things =====
            audioGroupsListView.selectionChanged -= OnAudioGroupsChosen;
            audioGroupsListView.selectionChanged += OnAudioGroupsChosen;

            groupAddButton.clicked -= PromptAddGroup;
            groupAddButton.clicked += PromptAddGroup;

            groupRemoveButton.clicked -= RemoveSelectedAudioGroups;
            groupRemoveButton.clicked += RemoveSelectedAudioGroups;

            UpdateGroupEmptyElement();
        }

        private void UpdateGroupEmptyElement() {
            bool isEmpty = audioGroupsListView.itemsSource.Count == 0;
            emptyAudioGroupListElement.style.display = isEmpty ? DisplayStyle.Flex : DisplayStyle.None;
            audioGroupsListView.style.display = isEmpty ? DisplayStyle.None : DisplayStyle.Flex;
        }

        /// <summary>
        /// For updating audio group list
        /// </summary>
        private void UpdateGroupListViewInfo() {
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

        /// <summary>
        /// Switches to the config view of the given audio group and binds the name field.
        /// </summary>
        private void OpenAudioGroup(UnknownAudioGroup audioGroup) {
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
                UpdateGroupListViewInfo();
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

            UpdateGroupListViewInfo();
            UpdateGroupEmptyElement();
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

            //if(audioGroup.audioConfigs != null && audioGroup.audioConfigs.Count > 0) {
            //    EditorUtility.DisplayDialog("Audio group deletion", "Make sure there is no audio config in audio group you want to delete", "Ok");
            //    return;
            //}

            string message = $"You sure you want to delete {audioGroup.groupName}";

            if(!EditorUtility.DisplayDialog("Delete Audio Group", message 
                + "\nThis cannot be undone." 
                + "\n Also all audio configs will be deleted", "Delete", "Cancel"))
                return;

            string pathToDelete = AssetDatabase.GetAssetPath(audioGroup);

            // delete the asset first; if that fails, the database stays untouched
            if(!string.IsNullOrEmpty(pathToDelete) && !AssetDatabase.DeleteAsset(pathToDelete)) {
                Debug.LogError($"Failed to delete audio group asset at {pathToDelete}");
                return;
            }

            List<int> indices = Enumerable.Range(0, audioGroup.audioConfigs.Count).Reverse().ToList();

            RemoveAudioConfg(audioGroup, indices, false);

            Undo.RecordObject(audioDatabase, "Remove Audio Group");
            audioDatabase.audioGroups.RemoveAll(g => g == null || g == audioGroup);
            EditorUtility.SetDirty(audioDatabase);

            AssetDatabase.SaveAssets();

            audioGroupsListView.ClearSelection();
            UpdateGroupListViewInfo();
            UpdateGroupEmptyElement();
        }

        #region Helper Methods

        private static bool CanDropConfigOn(VisualElement row, out UnknownAudioConfig config, out UnknownAudioGroup source, out UnknownAudioGroup target) {
            config = DragAndDrop.GetGenericData("AudioConfig") as UnknownAudioConfig;
            source = DragAndDrop.GetGenericData("SourceGroup") as UnknownAudioGroup;
            target = null;

            if(config == null || source == null || row.userData is not string groupName)
                return false;

            if(!AudioDatabase.IsAudioGroupValid(groupName, out target) || target == null)
                return false;

            return target != source;
        }

        private void MoveConfigToGroup(UnknownAudioConfig config, UnknownAudioGroup source, UnknownAudioGroup target) {
            if(config == null || source == null || target == null || source == target)
                return;

            string id = config.GetAudioID().id;

            if(target.HasAudioConfigOfName(id)) {
                ShowNotification(new GUIContent($"'{id}' already exists in {target.groupName}"), 1f);
                return;
            }

            // move the asset file into the target group's folder
            string mainPath = AudioManagerSettings.GetAudiomanagerSettings().mainFolderPath;
            string newFolder = Path.Combine(mainPath, target.groupName);

            if(!Directory.Exists(newFolder)) {
                Directory.CreateDirectory(newFolder);
                AssetDatabase.Refresh();
            }

            string oldPath = AssetDatabase.GetAssetPath(config);
            string newPath = Path.Combine(newFolder, id + ".asset").Replace('\\', '/');

            // unbind the inspectors first so no editor points at the asset while it moves
            audioConfigListView.ClearSelection();
            audioConfigListView.itemsSource = null;

            string error = AssetDatabase.MoveAsset(oldPath, newPath);
            if(!string.IsNullOrEmpty(error)) {
                Debug.LogError($"Couldn't move audio config: {error}");
                audioConfigListView.itemsSource = source.audioConfigs;
                return;
            }

            // update data
            config.GetAudioID().groupName = target.groupName;

            int index = source.audioConfigs.IndexOf(config);
            if(index >= 0)
                source.RemoveConfig(index);

            target.AddConfig(config);

            EditorUtility.SetDirty(config);
            EditorUtility.SetDirty(source);
            EditorUtility.SetDirty(target);
            AssetDatabase.SaveAssets();

            // refresh the config list and the group counts
            UpdateAudioConfigListWithCurrentGroup();
        }

        #endregion

    }

}