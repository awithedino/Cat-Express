using System;
using System.Collections.Generic;

namespace CatExpress.Core.Flow
{
    public static class FlowRules
    {
        public static bool StartsAtGame(SaveData save) => !save.hasLaunched;

        public static bool AllowsExitButtons(int levelIndex) => levelIndex >= 1;

        public static int StartingLevelIndex(SaveData save, IReadOnlyList<string> ids)
        {
            if (ids == null || ids.Count == 0) throw new ArgumentException("Playlist is empty.", nameof(ids));
            for (var i = 0; i < ids.Count; i++)
                if (ids[i] == save.currentLevelId)
                    return save.playlistCompleted && i + 1 < ids.Count ? i + 1 : i;
            return 0;
        }

        public static bool IsPlaylistComplete(SaveData save, IReadOnlyList<string> ids) =>
            save.playlistCompleted && ids.Count > 0 && ids[ids.Count - 1] == save.currentLevelId;

        public static void RecordWin(SaveData save, IReadOnlyList<string> ids, int levelIndex)
        {
            if (ids == null || levelIndex < 0 || levelIndex >= ids.Count) throw new ArgumentOutOfRangeException(nameof(levelIndex));
            // Replays and out-of-order wins must not move progress backwards or skip levels.
            if (IsPlaylistComplete(save, ids) || levelIndex != StartingLevelIndex(save, ids)) return;
            save.playlistCompleted = levelIndex == ids.Count - 1;
            save.currentLevelId = ids[save.playlistCompleted ? levelIndex : levelIndex + 1];
        }
    }
}
