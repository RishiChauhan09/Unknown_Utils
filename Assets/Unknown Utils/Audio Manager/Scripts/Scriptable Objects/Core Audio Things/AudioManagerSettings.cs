using UnityEngine;

namespace Unknown.Manager.AudioManager {
    //[CreateAssetMenu(fileName = "AudioManagerSettings", menuName = "Scriptable Objects/AudioManagerSettings")]
    public class AudioManagerSettings : ScriptableObject {

        public string mainFolderPath;

        public static AudioManagerSettings GetAudiomanagerSettings() {
            return Resources.Load<AudioManagerSettings>(nameof(AudioManagerSettings));
        }

    }

}