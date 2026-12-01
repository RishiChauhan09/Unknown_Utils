using System.Collections.Generic;
using UnityEngine;

namespace Unknown.Manager.AudioManager {
    public interface IClipSelectionStrategy {

        public IAudioClip PickAudio(List<IAudioClip> audioClips, out int index);

        public void ResetSelectionStrategy();

    }
}