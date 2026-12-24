namespace DesktopMediaPlayer.Engine.Mpv;

public enum AudioFailureLogKind
{
    None = 0,
    RuntimeFilterFailure,
    LoadFilterFailure,
    OutputFailure,
}

/// <summary>Phase C-3: pure classifier for mpv v0.40.0 audio filter and output failure log messages.</summary>
public static class AudioFailureLogClassifier
{
    public static AudioFailureLogKind Classify(string? prefix, string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return AudioFailureLogKind.None;
        }

        if (text.Contains("Audio filter initialized failed!", StringComparison.OrdinalIgnoreCase))
        {
            return AudioFailureLogKind.LoadFilterFailure;
        }

        if (text.Contains("Could not open/initialize audio device", StringComparison.OrdinalIgnoreCase)
            || text.Contains("Failed to initialize audio driver", StringComparison.OrdinalIgnoreCase))
        {
            return AudioFailureLogKind.OutputFailure;
        }

        if (IsFilterPrefix(prefix)
            && (text.Contains("Disabling filter", StringComparison.OrdinalIgnoreCase)
                || text.Contains("parsing the filter graph failed", StringComparison.OrdinalIgnoreCase)
                || text.Contains("Creating filter", StringComparison.OrdinalIgnoreCase)))
        {
            return AudioFailureLogKind.RuntimeFilterFailure;
        }

        return AudioFailureLogKind.None;
    }

    private static bool IsFilterPrefix(string? prefix)
    {
        if (string.IsNullOrWhiteSpace(prefix))
        {
            return false;
        }

        var trimmed = prefix.Trim();
        return string.Equals(trimmed, "af", StringComparison.OrdinalIgnoreCase)
            || string.Equals(trimmed, "lavfi", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("af/", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("lavfi/", StringComparison.OrdinalIgnoreCase);
    }
}
