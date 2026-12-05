using System.Collections.Generic;
using UnityEngine;

namespace Unknown.Manager.AudioManager {

    [CreateAssetMenu(fileName = "Audio Config", menuName = "Unknown/Audio Manager/Audio Config")]
    public class UnknownAudioConfig : ScriptableObject, IAudioConfig {

        [SerializeField] private AudioID audioID = new();

        // global settings variables
        [SerializeField] private Vector2 masterVolume;
        [SerializeField] private Vector2 pitch;
        [SerializeField] private bool isLoop;
        [SerializeField] private bool loopSameAudio;
        [SerializeField] private RandomFlags randomFlags;
        [SerializeField] private AudioType audioType;
        [SerializeField] private int audioPriority;

        // clip selection settings variables
        [SerializeField] private ClipSelectionStrategy clipSelectionStrategyType;

        // audio clips settings variables
        [SerializeField] private List<UnknownAudioClip> audioClips = new();
        [SerializeField] private Audio3DSettings audio3dSettings;

        // private variables
        private List<IAudioClip> cachedAudioClips;
        private IClipSelectionStrategy clipSelectionStrategy;

        private void OnEnable() {
            cachedAudioClips = null;
            UpdateAudioDetails();
        }

        private void OnValidate() {
            cachedAudioClips = null;
            UpdateAudioDetails();
        }

        #region interface methods 

        public float GetMasterVolume() {
            if((randomFlags & RandomFlags.Volume) > 0) {
                return Random.Range(masterVolume.x, masterVolume.y);
            } else {
                return masterVolume.y;
            }
        }

        public float GetPitch() {
            if((randomFlags & RandomFlags.Pitch) > 0) {
                return Random.Range(pitch.x, pitch.y);
            } else {
                return pitch.y;
            }
        }

        public bool IsLooped() => isLoop;

        public bool IsSameAudioLooped() => loopSameAudio;

        public UnknownAudioClip PickNewClip() {
            switch(clipSelectionStrategyType) {
                case ClipSelectionStrategy.Single: EnsureClipSelectionStrategy<SingleClipSelection>(); break;
                case ClipSelectionStrategy.Random: EnsureClipSelectionStrategy<RandomClipSelection>(); break;
                case ClipSelectionStrategy.Shuffle: EnsureClipSelectionStrategy<ShuffleClipSelection>(); break;
                case ClipSelectionStrategy.Sequence: EnsureClipSelectionStrategy<SequenceClipSelection>(); break;
                case ClipSelectionStrategy.PingPong: EnsureClipSelectionStrategy<PingPongClipSelection>(); break;
            }

            clipSelectionStrategy.PickAudio(GetAudioClips(), out int index);

            UnknownAudioClip audioClip = index >= 0 && index < audioClips.Count ? audioClips[index] : null;
            if(audioClip == null) {
                Debug.LogWarning("Audio clip is null " + index);
            }
            return audioClip;
        }

        public UnknownAudioClip PickNewClip(out int index) {
            switch(clipSelectionStrategyType) {
                case ClipSelectionStrategy.Single: EnsureClipSelectionStrategy<SingleClipSelection>(); break;
                case ClipSelectionStrategy.Random: EnsureClipSelectionStrategy<RandomClipSelection>(); break;
                case ClipSelectionStrategy.Shuffle: EnsureClipSelectionStrategy<ShuffleClipSelection>(); break;
                case ClipSelectionStrategy.Sequence: EnsureClipSelectionStrategy<SequenceClipSelection>(); break;
                case ClipSelectionStrategy.PingPong: EnsureClipSelectionStrategy<PingPongClipSelection>(); break;
            }

            clipSelectionStrategy.PickAudio(GetAudioClips(), out index);

            UnknownAudioClip audioClip = index >= 0 && index < audioClips.Count ? audioClips[index] : null;
            return audioClip;
        }

        public void ResetClipSelectionStrategy() {
            clipSelectionStrategy.ResetSelectionStrategy();
        }

        public AudioType GetAudioType() => audioType;

        public List<IAudioClip> GetAudioClips() {
            if(cachedAudioClips == null) {
                cachedAudioClips = new List<IAudioClip>(audioClips);
            }

            return cachedAudioClips;
        }

        public AudioID GetAudioID() {
            return audioID;
        }


        public Audio3DSettings GetAudio3DSettings() {
            return audio3dSettings;
        }

        public int GetPriority() {
            return audioPriority;
        }

        #endregion

        #region private methods 

        // Makes new clip selection strategy if it's null
        private void EnsureClipSelectionStrategy<T>() where T : IClipSelectionStrategy, new() {
            if(clipSelectionStrategy == null || clipSelectionStrategy.GetType() != typeof(T)) {
                clipSelectionStrategy = new T();
            }
        }


        // Updates the Audio Config details
        private void UpdateAudioDetails() {
            // checking for pitch
            if((randomFlags & RandomFlags.Pitch) != 0) {
                if(pitch.x == 0 && pitch.y == 0) {
                    pitch.y = 1;
                }
            } else {
                if(pitch.y == 0) {
                    pitch.y = 1;
                }
            }

            if(audioClips == null || audioClips.Count == 0)
                return;

            foreach(UnknownAudioClip ac in audioClips) {
                if(ac == null)
                    continue;

                ac.volume = Mathf.Clamp01(ac.volume);

                ac.startPosition = Mathf.Clamp01(ac.startPosition);
                ac.endPosition = Mathf.Clamp01(ac.endPosition);

                if(ac.startPosition > ac.endPosition)
                    ac.startPosition = ac.endPosition;
            }
        }

        #endregion

        #region public methods 

        public void SetRandomFlag(RandomFlags flag) {
            randomFlags |= flag;
        }

        public void UnSetRandomFlag(RandomFlags flag) {
            randomFlags &= ~flag;
        }

        public void InitialzeAudioConfig() {
            audioID.id = name;

            masterVolume.x = .9f;
            masterVolume.y = 1;

            pitch.x = .9f;
            pitch.y = 1;

            audioPriority = 128;
        }

        public void AddAudioClip(AudioClip clip) {
            UnknownAudioClip uAudioCilp = new UnknownAudioClip();
            uAudioCilp.audioClip = clip;
            uAudioCilp.volume = 1;
            uAudioCilp.startPosition = 0;
            uAudioCilp.endPosition = 1;

            audioClips.Add(uAudioCilp);
        }

        #endregion

        public class NameOf {
            public static string AudioConfigName = nameof(audioID) + "." + nameof(audioID.id);
            public static string AudioGroupName = nameof(audioID) + "." + nameof(audioID.groupName);
            public static string MasterVolume = nameof(masterVolume);
            public static string Pitch = nameof(pitch);
            public static string IsLoop = nameof(isLoop);
            public static string RandomFlags = nameof(randomFlags);
            public static string AudioType = nameof(audioType);
            public static string ClipSelectionStrategyType = nameof(clipSelectionStrategyType);
            public static string AudioClips = nameof(audioClips);
            public static string Audio3DSettings = nameof(audio3dSettings);
            public static string AudioPriority = nameof(audioPriority);
        }

    }
}