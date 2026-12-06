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

            if(currentAudioGroup == null)
                return;

            currentAudioGroup.OnAudioConfigsUpdate += UpdateAudioConfigListWithCurrentGroup;

            audioConfigsHeaderLabel.text = $"Audio Configs ({currentAudioGroup.audioConfigs.Count})";

            audioConfigListView.itemsSource = null;
            audioConfigListView.bindItem = null;
            audioConfigListView.unbindItem = null;

            audioConfigListView.makeItem = () => new VisualElement();

            audioConfigListView.bindItem = (element, index) => BindAudioConfigItem_ListView(element, index, audioGroup);

            audioConfigListView.makeItem = () => new Label();

            audioConfigListView.unbindItem = (element, index) => {

                if(element.userData is Editor editor) {
                    Object.DestroyImmediate(editor);
                    element.userData = null;
                }

                element.Clear();
            };

            audioConfigListView.reorderable = false;
            audioConfigListView.RegisterCallback<DragUpdatedEvent>(OnConfigListDragUpdated);
            audioConfigListView.RegisterCallback<DragPerformEvent>(OnConfigListDragPerform);

            configAddButton.clicked -= PromptAddConfig;
            configAddButton.clicked += PromptAddConfig;

            configRemoveButton.clicked -= RemoveSelectedConfigs;
            configRemoveButton.clicked += RemoveSelectedConfigs;

            audioConfigListView.itemsSource = audioGroup.audioConfigs;

            UpdateConfigEmptyElement();
        }

        private void UpdateConfigEmptyElement() {
            bool isEmpty = audioConfigListView.itemsSource.Count == 0;
            emptyAudioConfigListElement.style.display = isEmpty ? DisplayStyle.Flex : DisplayStyle.None;
            audioConfigListView.style.display = isEmpty ? DisplayStyle.None : DisplayStyle.Flex;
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

            UpdateConfigEmptyElement();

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

            RemoveAudioConfg(group, indices);
        }

        /// <summary>
        /// Used to remove audio config from audio group using list of indexes
        /// </summary>
        private void RemoveAudioConfg(UnknownAudioGroup group, List<int> indices, bool setGroupDirty = true) {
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

            if(setGroupDirty)
                EditorUtility.SetDirty(group);

            // Rebuild first so the inspectors/editors in the list are unbound and destroyed
            // before the assets they point at disappear.
            audioConfigListView.ClearSelection();
            audioConfigListView.Rebuild();

            foreach(string path in pathsToDelete)
                AssetDatabase.DeleteAsset(path);

            AssetDatabase.SaveAssets();

            UpdateConfigEmptyElement();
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
            SetupAudioGroupListView();
        }

        #endregion

        #region list creation methods 

        #region list creation methods

        /// <summary>
        /// ListView bind callback for the config list of a group
        /// </summary>
        private void BindAudioConfigItem_ListView(VisualElement element, int index, UnknownAudioGroup audioGroup) {
            if(index < 0 || index >= audioGroup.audioConfigs.Count)
                return;

            BuildAudioConfigRow(element, audioGroup.audioConfigs[index], audioGroup);
        }

        /// <summary>
        /// dragGroup     = group the config is dragged from (null disables dragging).
        /// showGroupName = adds a group badge in the header (used by the search list).
        /// </summary>
        private void BuildAudioConfigRow(VisualElement element, UnknownAudioConfig config, UnknownAudioGroup dragGroup, bool showGroupName = false) {

            // rows are recycled, so reset everything first
            element.style.opacity = 1f;
            element.Clear();

            // Destroy previous editor
            if(element.userData is Editor oldEditor) {
                Object.DestroyImmediate(oldEditor);
                element.userData = null;
            }

            if(config == null)
                return;

            // Create editor for the current config
            Editor editor = Editor.CreateEditor(config);

            Foldout foldout = new Foldout {
                text = config.GetAudioID().id,
                name = config.GetAudioID().id,
                value = false
            };

            // disabling checkmark
            VisualElement checkMark = foldout.Q<VisualElement>(className: Foldout.checkmarkUssClassName);
            if(checkMark != null) {
                checkMark.style.display = DisplayStyle.None;
            }

            // label padding
            VisualElement foldoutLabel = foldout.Q<VisualElement>(className: Foldout.textUssClassName);
            if(foldoutLabel != null) {
                foldoutLabel.style.display = DisplayStyle.None;
            }

            // header settings
            Toggle header = foldout.Q<Toggle>();

            // setting all to display none
            foreach(VisualElement child in header.Children()) {
                child.style.display = DisplayStyle.None;
            }

            Image audioIcon = new Image();
            audioIcon.sprite = audioIconSprite;
            audioIcon.style.width = 30;
            audioIcon.style.height = 16;
            audioIcon.tintColor = new Color32(105, 125, 177, 255);

            header.Add(audioIcon);

            // custom name label
            Label foldoutCustomLabel = new Label(config.GetAudioID().id);
            header.Add(foldoutCustomLabel);

            ToolbarSpacer spacer = new ToolbarSpacer();
            spacer.style.flexGrow = 1;

            header.Add(spacer);

            // group badge (search list only)
            if(showGroupName) {
                VisualElement groupBadge = new VisualElement();
                groupBadge.style.backgroundColor = Color.gray2;
                groupBadge.style.alignItems = Align.Center;
                groupBadge.style.justifyContent = Justify.Center;
                groupBadge.style.marginRight = 6;
                groupBadge.style.maxWidth = 120;
                groupBadge.pickingMode = PickingMode.Ignore;
                AudioPickerStyle.SetRadius(groupBadge, 10f);
                AudioPickerStyle.SetPadding(groupBadge, 1f, 8f);

                Label groupLabel = new Label(config.GetAudioID().groupName);
                groupLabel.style.fontSize = 11;
                groupLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
                groupLabel.style.opacity = 0.85f;
                groupLabel.style.overflow = Overflow.Hidden;
                groupLabel.style.textOverflow = TextOverflow.Ellipsis;
                groupLabel.pickingMode = PickingMode.Ignore;

                groupBadge.Add(groupLabel);
                header.Add(groupBadge);
            }

            // play button
            UnknownAudioConfigEditor audioConfigEditor = editor as UnknownAudioConfigEditor;
            Button playButton = new Button();
            playButton.text = "▶";
            playButton.style.width = 40;
            AudioPickerStyle.SetPadding(playButton, 0, 6);
            playButton.clicked += () => {
                if(config.GetAudioClips().Count == 0) {
                    ShowNotification(
                        new GUIContent("Make sure there is single audio clip assigned!"),
                        .75f
                    );
                    return;
                }

                audioConfigEditor?.PlayAudioFromExternal(playButton);
            };

            header.Add(playButton);

            // header more style
            header.style.height = 25;
            header.style.alignItems = Align.Center;
            AudioPickerStyle.SetPadding(header, 2, 2);

            // ========================================================
            // drag and drop (only when we know the source group)
            // ========================================================

            if(dragGroup != null) {
                Vector2 downPos = default;
                bool pressed = false;

                header.RegisterCallback<PointerDownEvent>(e => {
                    // ignore presses that start on the play button
                    if(e.button != 0 || (e.target as VisualElement)?.GetFirstAncestorOfType<Button>() != null || e.target is Button)
                        return;

                    pressed = true;
                    downPos = e.position;
                }, TrickleDown.TrickleDown);

                header.RegisterCallback<PointerMoveEvent>(e => {
                    if(!pressed || (e.pressedButtons & 1) == 0)
                        return;

                    if(((Vector2)e.position - downPos).sqrMagnitude < 36f)
                        return;

                    pressed = false;
                    header.ReleasePointer(e.pointerId);

                    DragAndDrop.PrepareStartDrag();
                    DragAndDrop.SetGenericData("AudioConfig", config);
                    DragAndDrop.SetGenericData("SourceGroup", dragGroup);
                    DragAndDrop.StartDrag(string.Empty);

                    BeginConfigDragVisual(element, config.GetAudioID().id, e.position);
                });

                header.RegisterCallback<PointerUpEvent>(_ => pressed = false);
            }

            // inspector settings
            var inspector = new InspectorElement(editor);

            inspector.TrackSerializedObjectValue(editor.serializedObject, so => {
                foldout.text = config.GetAudioID().id;
                ChangeAssetName(config, config.GetAudioID().id);
            });

            foldout.Add(inspector);
            element.Add(foldout);

            element.userData = editor;
        }

        #endregion

        #endregion

        #region Ghost Drag & Drop

        private VisualElement dragGhost;
        private VisualElement dragSourceRow;

        private void BeginConfigDragVisual(VisualElement sourceRow, string configName, Vector2 panelPos) {
            EndConfigDragVisual();

            dragSourceRow = sourceRow;
            sourceRow.style.opacity = 0.35f;

            dragGhost = new VisualElement();
            dragGhost.pickingMode = PickingMode.Ignore;
            dragGhost.style.position = Position.Absolute;
            dragGhost.style.flexDirection = FlexDirection.Row;
            dragGhost.style.alignItems = Align.Center;
            dragGhost.style.width = 220;
            dragGhost.style.height = 26;
            dragGhost.style.opacity = 0.6f;
            dragGhost.style.backgroundColor = new StyleColor(new Color32(70, 90, 140, 255));
            AudioPickerStyle.SetRadius(dragGhost, 4f);
            AudioPickerStyle.SetPadding(dragGhost, 2, 6);

            var icon = new Image {
                sprite = audioIconSprite,
                tintColor = new Color32(200, 210, 240, 255),
                pickingMode = PickingMode.Ignore
            };
            icon.style.width = 24;
            icon.style.height = 16;

            var label = new Label(configName) { pickingMode = PickingMode.Ignore };

            dragGhost.Add(icon);
            dragGhost.Add(label);
            rootVisualElement.Add(dragGhost);

            MoveDragGhost(panelPos);

            rootVisualElement.RegisterCallback<DragUpdatedEvent>(OnGhostDragUpdated, TrickleDown.TrickleDown);
            rootVisualElement.RegisterCallback<DragExitedEvent>(OnGhostDragExited, TrickleDown.TrickleDown);
        }

        private void OnGhostDragUpdated(DragUpdatedEvent evt) => MoveDragGhost(evt.mousePosition);
        private void OnGhostDragExited(DragExitedEvent evt) => EndConfigDragVisual();

        private void MoveDragGhost(Vector2 panelPos) {
            if(dragGhost == null)
                return;

            Vector2 local = rootVisualElement.WorldToLocal(panelPos);
            dragGhost.style.left = local.x + 12;
            dragGhost.style.top = local.y + 12;
        }

        private void EndConfigDragVisual() {
            rootVisualElement.UnregisterCallback<DragUpdatedEvent>(OnGhostDragUpdated, TrickleDown.TrickleDown);
            rootVisualElement.UnregisterCallback<DragExitedEvent>(OnGhostDragExited, TrickleDown.TrickleDown);

            dragGhost?.RemoveFromHierarchy();
            dragGhost = null;

            if(dragSourceRow != null) {
                dragSourceRow.style.opacity = 1f;
                dragSourceRow = null;
            }
        }

        #endregion

    }

}