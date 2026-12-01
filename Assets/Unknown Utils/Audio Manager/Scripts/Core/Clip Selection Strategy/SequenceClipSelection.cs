using System.Collections.Generic;
using UnityEngine;

namespace Unknown.Manager.AudioManager {

    public class SequenceClipSelection : IClipSelectionStrategy {

        private int currentAudioIndex = 0;

        public IAudioClip PickAudio(List<IAudioClip> audioClips, out int index) {
            index = -1;
            if(audioClips.Count == 0)
                return null;

            if(currentAudioIndex >= audioClips.Count)
                currentAudioIndex = currentAudioIndex % audioClips.Count;

            IAudioClip clipData = audioClips[currentAudioIndex];
            index = currentAudioIndex;

            currentAudioIndex = (currentAudioIndex + 1) % audioClips.Count;
            return clipData;
        }

        public void ResetSelectionStrategy() {
            currentAudioIndex = 0;
        }
    }
}