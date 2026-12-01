using System;

namespace Unknown.Manager.AudioManager {

    [System.Serializable]
    public class AudioID : IEquatable<AudioID> {

        public string id;
        public string groupName;

        public string Value => groupName + id;

        public bool Equals(AudioID other) {
            if(ReferenceEquals(other, null))
                return false;

            if(ReferenceEquals(this, other))
                return true;

            return Value == other.Value;
        }

        public override bool Equals(object obj) => Equals(obj as AudioID);

        public override int GetHashCode() {
            return Value?.GetHashCode() ?? 0;
        }

        public static bool operator ==(AudioID a, AudioID b) {
            if(ReferenceEquals(a, b))
                return true;

            if(ReferenceEquals(a, null) || ReferenceEquals(b, null))
                return false;

            return a.Equals(b);
        }
        public static bool operator !=(AudioID a, AudioID b) => !(a == b);

        public override string ToString() => Value;


        public static class NameOf {
            public static string ID = nameof(id);
            public static string GroupName = nameof(groupName);
        }


    }
}