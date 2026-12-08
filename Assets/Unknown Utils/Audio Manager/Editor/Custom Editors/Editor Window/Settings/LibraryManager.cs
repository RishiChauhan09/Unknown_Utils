using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Unknown.Manager.AudioManager {

    public partial class LibraryManager : EditorWindow {

        [Header("Main References")]
        public VisualTreeAsset mainUxml;

        [Header("Icon References")]
        [SerializeField] private Sprite audioIconSprite;
        [SerializeField] private Sprite folderIconSprite;

        #region elements and their names

        // =================== Audio Settings ===================
        private const string REFRESH_DATABASE_BUTTON = "RefreshDatabaseButton";
        private Button refreshDatabaseButton;
        private const string REFRESH_LIBRARY_BUTTON = "RefreshLibraryButton";
        private Button refreshLibraryButton;

        // ===== Main Panel =====
        private const string MAIN_GROUP_N_CONFIG_CONTAINER = "MainGroupsNConfigContainer";
        private VisualElement mainGroupNConfigContainer;
        private const string SEARCH_CONTAINER = "SearchContainer";
        private VisualElement searchContainer;

        // ===== Audio Group Related =====
        private const string AUDIO_GROUPS_HEADING_LABEL = "AudioGroupsLabel";
        private Label audioGroupsHeadingLabel;
        private const string GROUP_ADD_BUTTON = "AddAudioGroupButton";
        private Button groupAddButton;
        private const string GROUP_REMOVE_BUTTON = "RemoveAudioGroupButton";
        private Button groupRemoveButton;
        private const string AUDIO_GROUP_TEXT_FIELD = "GroupNameTextField";
        private TextField audioGroupNameTextField;
        private const string GROUP_LIST_VIEW = "GroupListView";
        private ListView audioGroupsListView;
        private const string EMPTY_AUDIO_GROUP_ELEMENT = "EmptyAudioGroupListElement";
        private VisualElement emptyAudioGroupListElement;

        // ===== Search Things =====
        private const string AUDIO_CONFIG_SEARCH_BAR = "AudioConfigSearchBar";
        private ToolbarSearchField audioConfigSearchBar;
        private const string SEARCH_LISTVIEW = "SearchListView";
        private ListView searchListView;


        // ===== Audio Config Related =====
        private const string AUDIO_CONFIGS_HEADER_LABEL = "AudioConfigsLabel";
        private Label audioConfigsHeaderLabel;
        private const string CONFIG_ADD_BUTTON = "AddAudioConfigButton";
        private Button configAddButton;
        private const string CONFIG_REMOVE_BUTTON = "RemoveAudioConfigButton";
        private Button configRemoveButton;
        private const string AUDIO_CONFIG_LIST_VIEW = "AudioConfigList";
        private ListView audioConfigListView;
        private const string EMPTY_AUDIO_CONFIG_ELEMENT = "EmptyAudioConfigListElement";
        private VisualElement emptyAudioConfigListElement;


        // =================== Overall Settings ===================
        private const string SELECT_FOLDER_BUTTON = "SelectFolderButton";
        private Button selectFolderButton;
        private const string PROJECT_PATH_TEXT_FIELD = "ProjectPathTextField";
        private TextField projectPathTextField;

        // =================== Stats ===================
        private const string STATS_AUDIO_GROUP = "Stats_AudioGroups";
        private Label statsAudioGroups;

        private const string STATS_AUDIO_CONFIG = "Stats_AudioConfigs";
        private Label statsAudioConfigs;

        private const string STATS_AUDIO_TYPES = "Stats_AudioTypes";
        private Label statsAudioTypes;

        private const string STATS_EMPTY_AUDIO_GROUPS = "Stats_EmptyAudioGroups";
        private Label statsEmptyAudioGroups;

        private const string STATS_CLIP_REFERENCES = "Stats_ClipReferences";
        private Label statsClipReferences;

        private const string STATS_MISSING_CLIPS = "Stats_MissingClips";
        private Label statsMissingClips;

        private const string STATS_MONO_CLIPS = "Stats_MonoClips";
        private Label statsMonoClips;

        private const string STATS_STEREO_CLIPS = "Stats_StereoClips";
        private Label statsStereoClips;

        private const string STATS_EMPTY_CONFIGS = "Stats_EmptyConfigs";
        private Label statsEmptyConfigs;

        private const string STATS_PIE_CHART = "PieChartVisualElement";
        private VisualElement statsPieChart;

        #endregion

        // private cache 
        private EventCallback<ChangeEvent<string>> groupNameChangedCallback;
        private UnknownAudioGroup currentAudioGroup;

        [MenuItem(UnknownNames.ToolbarPath + "/Library Manager")]
        public static void ShowWindow() {
            LibraryManager window = GetWindow<LibraryManager>();
            window.titleContent = new GUIContent("Audio Library Manager");
            window.Show();
        }

        public void CreateGUI() {
            VisualElement root = rootVisualElement;

            root.Clear();

            mainUxml.CloneTree(root);

            // ========== setting up elements ==========
            UpdateElements(root);

            // ========== serach bar ==========
            SetupSearchBar();

            // ========== group panel updating ==========
            SetupAudioGroupListView();      // this automatically updates audio config List when group is clicked

            // ========== overall settings ==========
            SetupOverallSettingsUI();

            // ========== bottom panel ==========
            SetupMainPanelButtons();
        }

        #region Private methods 

        private void UpdateElements(VisualElement root) {
            // main panel
            mainGroupNConfigContainer = root.Q<VisualElement>(MAIN_GROUP_N_CONFIG_CONTAINER);
            searchContainer = root.Q<VisualElement>(SEARCH_CONTAINER);

            // bottom panel
            refreshDatabaseButton = root.Q<Button>(REFRESH_DATABASE_BUTTON);
            refreshLibraryButton = root.Q<Button>(REFRESH_LIBRARY_BUTTON);

            // audio group
            audioGroupsHeadingLabel = root.Q<Label>(AUDIO_GROUPS_HEADING_LABEL);
            audioGroupsListView = root.Q<ListView>(GROUP_LIST_VIEW);
            groupAddButton = root.Q<Button>(GROUP_ADD_BUTTON);
            groupRemoveButton = root.Q<Button>(GROUP_REMOVE_BUTTON);
            emptyAudioGroupListElement = root.Q<VisualElement>(EMPTY_AUDIO_GROUP_ELEMENT);

            // search things
            audioConfigSearchBar = root.Q<ToolbarSearchField>(AUDIO_CONFIG_SEARCH_BAR);
            searchListView = root.Q<ListView>(SEARCH_LISTVIEW);

            // audio config
            audioConfigsHeaderLabel = root.Q<Label>(AUDIO_CONFIGS_HEADER_LABEL);
            configAddButton = root.Q<Button>(CONFIG_ADD_BUTTON);
            configRemoveButton = root.Q<Button>(CONFIG_REMOVE_BUTTON);
            audioGroupNameTextField = root.Q<TextField>(AUDIO_GROUP_TEXT_FIELD);
            audioConfigListView = root.Q<ListView>(AUDIO_CONFIG_LIST_VIEW);
            emptyAudioConfigListElement = root.Q<VisualElement>(EMPTY_AUDIO_CONFIG_ELEMENT);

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
                foreach(UnknownAudioGroup audioGroup in AudioDatabase.GetDatabase().audioGroups) {
                    audioGroup.ResetAudioConfigChangeEvent();
                }

                SetupAudioGroupListView();
            };
        }

        #endregion

    }
}