using System.Collections.Generic;
using UnityEngine;

namespace Unknown.Manager.AudioManager {
    public class RandomClipSelection : IClipSelectionStrategy {

        public IAudioClip PickAudio(List<IAudioClip> audioClips, out int index) {
            index = -1;
            if(audioClips.Count == 0) {
                return null;
            }

            index = Random.Range(0, audioClips.Count);
            return audioClips[index];
        }

        public void ResetSelectionStrategy() {

        }
    }
}