namespace DesktopMediaPlayer.Playback;

/// <summary>
/// Pure helper mapping a persisted playlist index to the restored list index after skipping blank/missing entries.
/// </summary>
public static class PlaylistRestoreMap
{
    public static int MapIndex(IReadOnlyList<string>? paths, int savedIndex, Func<string, bool> keep)
    {
        ArgumentNullException.ThrowIfNull(keep);

        if (paths is null || paths.Count == 0 || savedIndex < 0 || savedIndex >= paths.Count)
        {
            return -1;
        }

        var restoredIndex = 0;
        for (var i = 0; i < paths.Count; i++)
        {
            var path = paths[i];
            if (string.IsNullOrWhiteSpace(path) || !keep(path))
            {
                if (i == savedIndex)
                {
                    return -1;
                }

                continue;
            }

            if (i == savedIndex)
            {
                return restoredIndex;
            }

            restoredIndex++;
        }

        return -1;
    }
}
