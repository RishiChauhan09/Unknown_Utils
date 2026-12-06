using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Unknown.Manager.AudioManager {

    public partial class LibraryManager : EditorWindow {

        private class SearchEntry {
            public UnknownAudioGroup group;
            public UnknownAudioConfig config;
            public int count;       // no. of matches header only

            public bool IsHeader => config == null;
        }

        private readonly struct SearchToken {
            public readonly string key;     // "t" -> Type, "g" -> Group, "n" -> Name
            public readonly string value;

            public SearchToken(string key, string value) {
                this.key = key;
                this.value = value;
            }
        }

        private readonly List<SearchEntry> searchEntries = new();

        // ------------------------------------------------------------------
        // Setup
        // ------------------------------------------------------------------

        private void SetupSearchBar() {

            searchListView.makeItem = () => new VisualElement();

            searchListView.bindItem = (element, index) => {
                if(index < 0 || index >= searchEntries.Count)
                    return;

                SearchEntry entry = searchEntries[index];

                if(entry.IsHeader)
                    BuildGroupHeaderRow(element, entry);
                else
                    BuildAudioConfigRow(element, entry.config, null, showGroupName: false);
            };

            searchListView.unbindItem = (element, index) => {
                if(element.userData is Editor editor) {
                    Object.DestroyImmediate(editor);
                    element.userData = null;
                }
                element.Clear();
            };

            searchListView.reorderable = false;
            searchListView.selectionType = SelectionType.None;
            searchListView.virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight;
            searchListView.itemsSource = searchEntries;

            audioConfigSearchBar.tooltip = "Filters: g:group \nn:name  \nt:type";
            audioConfigSearchBar.RegisterValueChangedCallback(evt => RefreshSearchContainer(evt.newValue));
        }

        // ==================================================================
        // Search
        // ==================================================================
        private void RefreshSearchContainer(string searchValue) {

            bool isSearchEmpty = string.IsNullOrWhiteSpace(searchValue);

            mainGroupNConfigContainer.style.display = isSearchEmpty ? DisplayStyle.Flex : DisplayStyle.None;
            searchContainer.style.display = !isSearchEmpty ? DisplayStyle.Flex : DisplayStyle.None;

            searchEntries.Clear();

            if(isSearchEmpty) {
                searchListView.Rebuild();

                // changed may have been happened so
                audioConfigListView.RefreshItems();
                audioGroupsListView.RefreshItems();
                return;
            }

            AudioDatabase database = AudioDatabase.GetDatabase();
            if(database == null)
                return;

            List<SearchToken> tokens = ParseSearch(searchValue);
            var matches = new List<UnknownAudioConfig>();

            foreach(UnknownAudioGroup group in database.audioGroups) {
                if(group == null || group.audioConfigs == null)
                    continue;

                matches.Clear();

                foreach(UnknownAudioConfig config in group.audioConfigs) {
                    if(config != null && MatchesSearch(config, tokens))
                        matches.Add(config);
                }

                // groups with no matches never get a header
                if(matches.Count == 0)
                    continue;

                searchEntries.Add(new SearchEntry { group = group, count = matches.Count });

                foreach(UnknownAudioConfig config in matches)
                    searchEntries.Add(new SearchEntry { group = group, config = config });
            }

            searchListView.Rebuild();
        }

        /// <summary>
        /// "t:UnknownAudioConfig g:Music jump" -> 3 tokens.
        /// Quotes keep spaces together: g:"Sound Effects"
        /// </summary>
        private static List<SearchToken> ParseSearch(string text) {
            var tokens = new List<SearchToken>();
            int i = 0;

            while(i < text.Length) {
                if(char.IsWhiteSpace(text[i])) {
                    i++;
                    continue;
                }

                string key = "";
                int start = i;
                while(i < text.Length && char.IsLetter(text[i]))
                    i++;

                if(i < text.Length && text[i] == ':' && i > start) {
                    key = text.Substring(start, i - start).ToLowerInvariant();
                    i++;
                } else {
                    i = start; // not a filter, plain word
                }

                // read value (quoted or until whitespace)
                string value;
                if(i < text.Length && text[i] == '"') {
                    int end = text.IndexOf('"', i + 1);
                    if(end < 0)
                        end = text.Length;
                    value = text.Substring(i + 1, end - i - 1);
                    i = Mathf.Min(end + 1, text.Length);

                } else {
                    int valueStart = i;
                    while(i < text.Length && !char.IsWhiteSpace(text[i]))
                        i++;
                    value = text.Substring(valueStart, i - valueStart);
                }

                // incomplete filters like "g:" are skipped until a value is typed
                if(value.Length > 0)
                    tokens.Add(new SearchToken(key, value));
            }

            return tokens;
        }

        /// <summary>
        /// A config must match every token.
        /// </summary>
        private static bool MatchesSearch(UnknownAudioConfig config, List<SearchToken> tokens) {
            AudioID audioID = config.GetAudioID();
            if(audioID == null)
                return false;

            string name = audioID.id ?? "";
            string group = audioID.groupName ?? "";
            var compare = System.StringComparison.OrdinalIgnoreCase;

            foreach(SearchToken token in tokens) {
                bool ok = token.key switch {
                    "t" => config.GetType().Name.Contains(token.value, compare),
                    "g" => group.Contains(token.value, compare),
                    "n" => name.Contains(token.value, compare),
                    "" => name.Contains(token.value, compare) || group.Contains(token.value, compare),
                    _ => false
                };

                if(!ok)
                    return false;
            }

            return true;
        }

        // ------------------------------------------------------------------
        // Group header row
        // ------------------------------------------------------------------

        private void BuildGroupHeaderRow(VisualElement element, SearchEntry entry) {
            // rows are recycled, so reset everything first
            element.style.opacity = 1f;
            element.Clear();

            if(element.userData is Editor oldEditor) {
                Object.DestroyImmediate(oldEditor);
                element.userData = null;
            }

            // main element 
            VisualElement header = new VisualElement();
            header.pickingMode = PickingMode.Ignore;
            header.style.flexDirection = FlexDirection.Row;
            header.style.alignItems = Align.Center;
            header.style.justifyContent = Justify.SpaceBetween;
            header.style.height = 26;
            header.style.marginTop = 6;
            AudioPickerStyle.SetPadding(header, 0f, 6f);
            header.style.borderBottomWidth = 1;
            header.style.borderBottomColor = new Color(1f, 1f, 1f, 0.15f);

            // group name label
            Label title = new Label(entry.group.groupName);
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            title.style.fontSize = 13;
            title.pickingMode = PickingMode.Ignore;

            // count bg 
            VisualElement countBadge = new VisualElement();
            countBadge.style.backgroundColor = Color.gray2;
            countBadge.style.alignItems = Align.Center;
            countBadge.style.justifyContent = Justify.Center;
            countBadge.style.minWidth = 28;
            countBadge.pickingMode = PickingMode.Ignore;
            AudioPickerStyle.SetRadius(countBadge, 10f);
            AudioPickerStyle.SetPadding(countBadge, 0f, 6f);

            // count
            Label count = new Label(entry.count.ToString());
            count.style.unityFontStyleAndWeight = FontStyle.Bold;
            count.pickingMode = PickingMode.Ignore;

            countBadge.Add(count);
            header.Add(title);
            header.Add(countBadge);
            element.Add(header);
        }

    }
}