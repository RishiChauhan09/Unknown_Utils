using UnityEditor;
using UnityEngine;

namespace Unknown.Manager.AudioManager
{
    public partial class LibraryManager : EditorWindow {

        private void UpdateStatsUI() {

        }

        private LibraryStatsInfo GetLibraryStats() {

            LibraryStatsInfo libraryStatsInfo = new LibraryStatsInfo();

            AudioDatabase database = AudioDatabase.GetDatabase();

            int totalAudioConfigs, totalEmptyGroups, totalClipReferences, totalMissingClips, totalMonoClips, totalStereoClips, totalEmptyConfigs;
            foreach(UnknownAudioGroup audioGroup in database.audioGroups) {
                
            }

            return libraryStatsInfo;

        }

    }

    public class LibraryStatsInfo {

        // groups
        public int audioGroups;                 // total audio groups
        public int audioConfigs;                // total audio configs
        public int audioTypes;                  // total audio types
        public int emptyGroups;                 // total empty groups

        // configs
        public int clipReferences;              // total references in all audio configs
        public int missingClips;                // total clips with null clips
        public int monoClips;                   // total mono clips 
        public int stereoClips;                 // total stereo clips
        public int emptyConfigs;                // total empty configs

    }
}
