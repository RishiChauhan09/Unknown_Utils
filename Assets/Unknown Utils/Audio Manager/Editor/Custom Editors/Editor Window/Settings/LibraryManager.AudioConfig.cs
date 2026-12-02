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
        /// For updating audio config list
        /// </summary>
        private void UpdateAudioConfigListView(UnknownAudioGroup audioGroup) {
            audioGroup.UpdateMissing();

            currentAudioGroup = audioGroup;

            if(currentAudioGroup != null)
                currentAudioGroup.OnAudioConfigsUpdate -= UpdateAudioConfigListWithCurrentGroup;

            currentAudioGroup.OnAudioConfigsUpdate += UpdateAudioConfigListWithCurrentGroup;

            audioConfigListView.itemsSource = null;
            audioConfigListView.bindItem = null;
            audioConfigListView.unbindItem = null;

            audioConfigListView.makeItem = () => new VisualElement();

            audioConfigListView.bindItem = (element, index) => {
                if(index < 0 || index >= audioGroup.audioConfigs.Count)
                    return;

                element.Clear();

                // Destroy previous editor
                if(element.userData is Editor oldEditor) {
                    Object.DestroyImmediate(oldEditor);
                    element.userData = null;
                }

                UnknownAudioConfig config = audioGroup.audioConfigs[index];

                // Create editor for the current config
                Editor editor = Editor.CreateEditor(config);

                //Debug.Log($"Index: {index} | Config: {config.name} | Editor Target: {editor.target.name}");

                var foldout = new Foldout {
                    text = config.GetAudioID().id,
                    name = config.GetAudioID().id,
                    value = false
                };

                var inspector = new InspectorElement(editor);

                inspector.TrackSerializedObjectValue(editor.serializedObject, so => {
                    foldout.text = config.GetAudioID().id;
                    ChangeAssetName(config, config.GetAudioID().id);
                });

                foldout.Add(inspector);
                element.Add(foldout);

                element.userData = editor;
            };

            audioConfigListView.makeItem = () => new Label();

            audioConfigListView.unbindItem = (element, index) => {

                if(element.userData is Editor editor) {
                    Object.DestroyImmediate(editor);
                    element.userData = null;
                }

                element.Clear();
            };

            audioConfigListView.onAdd = _ => PromptAddConfig();

            audioConfigListView.onRemove = _ => RemoveSelectedConfigs();

            audioConfigListView.reorderable = false;
            audioConfigListView.RegisterCallback<DragUpdatedEvent>(OnConfigListDragUpdated);
            audioConfigListView.RegisterCallback<DragPerformEvent>(OnConfigListDragPerform);

            audioConfigListView.itemsSource = audioGroup.audioConfigs;

        }

        /// <summary>
        /// Back button updation & configuration
        /// </summary>
        private void SetupBackButton() {
            backButtonAudioConfig.clicked += () => {
                audioConfigVisualElement.style.display = DisplayStyle.None;
                audioGroupVisualElement.style.display = DisplayStyle.Flex;

                if(currentAudioGroup != null)
                    currentAudioGroup.OnAudioConfigsUpdate -= UpdateAudioConfigListWithCurrentGroup;

                currentAudioGroup = null;

                UpdateGroupListView();
            };
        }

        #region config events 

        /// <summary>
        /// Gives prompt to add new config
        /// </summary>
        private void PromptAddConfig() {
            UnknownAudioGroup group = currentAudioGroup;
            if(group == null)
                return;

            NamePromptWindow.Show(
                "New Audio Config",
                "Audio name:",
                validator: name => {
                    if(string.IsNullOrWhiteSpace(name))
                        return "Name can't be empty.";

                    if(name.IndexOfAny(System.IO.Path.GetInvalidFileNameChars()) >= 0)
                        return "Name contains invalid characters.";

                    foreach(var c in group.audioConfigs)
                        if(c != null && c.GetAudioID().id == name)
                            return "An audio with this name already exists in the group.";

                    return null;
                },
                onConfirm: name => CreateConfig(group, name));
        }

        /// <summary>
        /// Creates a new config fild in path 
        /// </summary>
        private UnknownAudioConfig CreateConfig(UnknownAudioGroup group, string name) {
            // put the new asset next to the group asset
            string mainPath = AudioManagerSettings.GetAudiomanagerSettings().mainFolderPath;
            string folder = group.groupName;

            string parentDirectory = Path.Combine(mainPath, folder);
            string assetPath = Path.Combine(parentDirectory, name + ".asset");

            if(!Directory.Exists(parentDirectory)) {
                Directory.CreateDirectory(parentDirectory);
                AssetDatabase.Refresh();
            }

            var config = ScriptableObject.CreateInstance<UnknownAudioConfig>();

            AudioID audioID = config.GetAudioID();
            audioID.id = name;
            audioID.groupName = group.groupName;

            AssetDatabase.CreateAsset(config, assetPath);

            Undo.RecordObject(group, "Add Audio Config");
            group.AddConfig(config);
            EditorUtility.SetDirty(group);
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();

            config.InitialzeAudioConfig();

            audioConfigListView.Rebuild();

            return config;
        }

        /// <summary>
        /// To remove audio config & delete it
        /// </summary>
        private void RemoveSelectedConfigs() {
            UnknownAudioGroup group = currentAudioGroup;
            if(group == null)
                return;

            // copy and sort descending so removing items doesn't shift the remaining indices
            List<int> indices = audioConfigListView.selectedIndices
                .Where(i => i >= 0 && i < group.audioConfigs.Count)
                .OrderByDescending(i => i)
                .ToList();

            if(indices.Count == 0)
                return; // nothing selected

            string message = indices.Count == 1
                ? $"Delete '{group.audioConfigs[indices[0]]?.GetAudioID().id}' and its asset file?"
                : $"Delete {indices.Count} audio configs and their asset files?";

            if(!EditorUtility.DisplayDialog("Delete Audio Config", message + "\nThis cannot be undone.", "Delete", "Cancel"))
                return;

            Undo.RecordObject(group, "Remove Audio Config");

            var pathsToDelete = new List<string>();

            foreach(int index in indices) {
                UnknownAudioConfig config = group.audioConfigs[index];

                if(config != null) {
                    string path = AssetDatabase.GetAssetPath(config);
                    if(!string.IsNullOrEmpty(path))
                        pathsToDelete.Add(path);
                }

                group.RemoveConfig(index);
            }

            EditorUtility.SetDirty(group);

            // Rebuild first so the inspectors/editors in the list are unbound and destroyed
            // before the assets they point at disappear.
            audioConfigListView.ClearSelection();
            audioConfigListView.Rebuild();

            foreach(string path in pathsToDelete)
                AssetDatabase.DeleteAsset(path);

            AssetDatabase.SaveAssets();
        }

        private static bool IsInsideInspector(EventBase evt) =>
            evt.target is VisualElement ve && ve.GetFirstAncestorOfType<InspectorElement>() != null;

        private void OnConfigListDragUpdated(DragUpdatedEvent evt) {
            if(currentAudioGroup == null || IsInsideInspector(evt))
                return;

            bool hasClips = DragAndDrop.objectReferences.Any(o => o is AudioClip);
            DragAndDrop.visualMode = hasClips ? DragAndDropVisualMode.Copy : DragAndDropVisualMode.Rejected;

            if(hasClips)
                evt.StopPropagation();
        }

        private void OnConfigListDragPerform(DragPerformEvent evt) {
            if(currentAudioGroup == null || IsInsideInspector(evt))
                return;

            List<AudioClip> clips = DragAndDrop.objectReferences.OfType<AudioClip>().ToList();
            if(clips.Count == 0)
                return;

            DragAndDrop.AcceptDrag();
            evt.StopPropagation();

            string name = GetUniqueConfigName(currentAudioGroup, clips[0].name);
            if(name == null)
                return;

            UnknownAudioConfig config = CreateConfig(currentAudioGroup, name);
            if(config == null)
                return;

            foreach(AudioClip clip in clips)
                config.AddAudioClip(clip);

            EditorUtility.SetDirty(config);
            EditorUtility.SetDirty(currentAudioGroup);
            AssetDatabase.SaveAssets();

            audioConfigListView.RefreshItems(); // count changed, same itemsSource
        }

        private static string GetUniqueConfigName(UnknownAudioGroup group, string baseName) {
            string name = baseName;
            int i = 0;

            while(group.HasAudioConfigOfName(name)) {
                if(i >= 1000)
                    return null;
                name = $"{baseName}_{i++}";
            }

            return name;
        }

        #endregion

        #region event methods 

        private void UpdateAudioConfigListWithCurrentGroup() {
            UpdateAudioConfigListView(currentAudioGroup);
        }

        #endregion


    }

}