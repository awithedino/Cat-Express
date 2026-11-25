using System;

namespace CatExpress.Core.Flow
{
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;
        public int version = CurrentVersion;
        public bool hasLaunched;
        public string currentLevelId = "";
        public bool playlistCompleted;

        public SaveData Copy() => new SaveData
        {
            version = version, hasLaunched = hasLaunched,
            currentLevelId = currentLevelId, playlistCompleted = playlistCompleted
        };
    }
}
