using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Unknown.Manager.AudioManager {

    public partial class LibraryManager : EditorWindow {

        public VisualTreeAsset mainUxml;

        #region elements and their names

        // =================== Audio Settings ===================
        private const string REFRESH_DATABASE_BUTTON = "RefreshDatabaseButton";
        private Button refreshDatabaseButton;
        private const string REFRESH_LIBRARY_BUTTON = "RefreshLibraryButton";
        private Button refreshLibraryButton;

        // ===== Group Panel Related =====
        private const string GROUP_CONTAINER = "GroupContainer";
        private VisualElement audioGroupVisualElement;
        private const string GROUP_LIST_VIEW = "GroupListView";
        private ListView audioGroupsListView;


        // ===== Config Panel Related =====
        private const string AUDIO_CONFIG_CONTAINER = "AudioConfigContainer";
        private VisualElement audioConfigVisualElement;
        private const string BACK_BUTTON_AUDIO_CONFIG = "BackButton";
        private Button backButtonAudioConfig;
        private const string AUDIO_GROUP_TEXT_FIELD = "GroupNameTextField";
        private TextField audioGroupNameTextField;
        private const string AUDIO_CONFIG_LIST_VIEW = "AudioConfigList";
        private ListView audioConfigListView;

        // =================== Overall Settings ===================
        private const string SELECT_FOLDER_BUTTON = "SelectFolderButton";
        private Button selectFolderButton;
        private const string PROJECT_PATH_TEXT_FIELD = "ProjectPathTextField";
        private TextField projectPathTextField;

        #endregion

        // private cache 
        private EventCallback<ChangeEvent<string>> groupNameChangedCallback;
        private UnknownAudioGroup currentAudioGroup;

        [MenuItem(UnknownNames.ToolbarPath + "/Library Manager")]
        public static void ShowWindow() {
            LibraryManager window = GetWindow<LibraryManager>();
            window.titleContent = new GUIContent("Library Manager");
            window.Show();
        }

        public void CreateGUI() {
            VisualElement root = rootVisualElement;

            root.Clear();

            mainUxml.CloneTree(root);

            // ========== setting up elements ==========
            UpdateElements(root);

            // ========== main panel ==========
            SetupMainPanelButtons();

            // ========== group panel updating ==========
            SetupAudioGroupListView();      // this automatically updates audio config List when group is double clicked

            // ========== audio config updating ==========
            SetupBackButton();

            // ========== overall settings ==========
            SetupOverallSettingsUI();
        }

        #region Private methods 

        private void UpdateElements(VisualElement root) {
            // main panel
            refreshDatabaseButton = root.Q<Button>(REFRESH_DATABASE_BUTTON);
            refreshLibraryButton = root.Q<Button>(REFRESH_LIBRARY_BUTTON);

            // audio group
            audioGroupVisualElement = root.Q<VisualElement>(GROUP_CONTAINER);
            audioGroupsListView = root.Q<ListView>(GROUP_LIST_VIEW);

            // audio config
            audioConfigVisualElement = root.Q<VisualElement>(AUDIO_CONFIG_CONTAINER);
            backButtonAudioConfig = root.Q<Button>(BACK_BUTTON_AUDIO_CONFIG);
            audioGroupNameTextField = root.Q<TextField>(AUDIO_GROUP_TEXT_FIELD);
            audioConfigListView = root.Q<ListView>(AUDIO_CONFIG_LIST_VIEW);

            // overall settings
            selectFolderButton = root.Q<Button>(SELECT_FOLDER_BUTTON);
            projectPathTextField = root.Q<TextField>(PROJECT_PATH_TEXT_FIELD);
        }

        #endregion

        #region Other Functions Methods 

        private void SetupMainPanelButtons() {
            refreshDatabaseButton.clicked += () => {
                AudioDatabaseUpdater.RefreshDatabase();
            };

            refreshLibraryButton.clicked += () => {
                audioGroupVisualElement.style.display = DisplayStyle.Flex;
                audioConfigVisualElement.style.display = DisplayStyle.None;

                foreach(UnknownAudioGroup audioGroup in AudioDatabase.GetDatabase().audioGroups) {
                    audioGroup.ResetAudioConfigChangeEvent();
                }

                SetupAudioGroupListView();
            };
        }

        #endregion

    }
}