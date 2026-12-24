using DesktopMediaPlayer.Contracts;

namespace DesktopMediaPlayer.Engine.Mpv;

/// <summary>
/// Phase C-3: pure LGPL-2.1+ lavfi audio filter policy.
/// Single source of truth for preset af strings and whitelist verification.
/// </summary>
public static class AudioFilterPolicy
{
    public const string AfOff = "";
    public const string AfNight = "lavfi=[dynaudnorm=f=20:g=5:p=0.90:m=10,alimiter=limit=0.95:attack=5:release=50:latency=1]";
    public const string AfVoice = "lavfi=[highpass=f=85:p=2,equalizer=f=2500:t=q:w=1.2:g=4,acompressor=threshold=-20dB:ratio=3:attack=10:release=120:makeup=2,alimiter=limit=0.95:attack=5:release=50:latency=1]";
    public const string AfLoudness = "lavfi=[dynaudnorm=f=20:g=5:p=0.95:m=8,alimiter=limit=0.95:attack=5:release=50:latency=1]";

    private static readonly HashSet<string> AllowedFilters = new(StringComparer.Ordinal)
    {
        "dynaudnorm",
        "alimiter",
        "highpass",
        "equalizer",
        "acompressor",
    };

    public static IReadOnlySet<string> WhitelistedFilters => AllowedFilters;

    public static string BuildAf(AudioPreset preset)
    {
        var raw = preset switch
        {
            AudioPreset.Off => AfOff,
            AudioPreset.Night => AfNight,
            AudioPreset.Voice => AfVoice,
            AudioPreset.Loudness => AfLoudness,
            _ => AfOff,
        };

        return IsWhitelistedAf(raw) ? raw : AfOff;
    }

    public static bool IsWhitelistedAf(string? af)
    {
        if (string.IsNullOrEmpty(af))
        {
            return true;
        }

        if (!TryExtractFilterNames(af, out var names) || names.Count == 0)
        {
            return false;
        }

        foreach (var name in names)
        {
            if (!AllowedFilters.Contains(name))
            {
                return false;
            }
        }

        return true;
    }

    public static bool TryExtractFilterNames(string? af, out IReadOnlyList<string> filterNames)
    {
        filterNames = Array.Empty<string>();
        if (string.IsNullOrEmpty(af))
        {
            return true;
        }

        const string prefix = "lavfi=[";
        if (!af.StartsWith(prefix, StringComparison.Ordinal) || !af.EndsWith(']'))
        {
            return false;
        }

        var depth = 0;
        for (var i = 0; i < af.Length; i++)
        {
            if (af[i] == '[')
            {
                depth++;
            }
            else if (af[i] == ']')
            {
                depth--;
                if (depth < 0)
                {
                    return false;
                }
            }
        }

        if (depth != 0)
        {
            return false;
        }

        var inner = af.Substring(prefix.Length, af.Length - prefix.Length - 1);
        if (string.IsNullOrWhiteSpace(inner) || inner.IndexOfAny(new[] { '[', ']' }) >= 0)
        {
            return false;
        }

        var parts = inner.Split(',');
        var list = new List<string>(parts.Length);
        foreach (var part in parts)
        {
            var trimmed = part.Trim();
            if (trimmed.Length == 0)
            {
                return false;
            }

            var eq = trimmed.IndexOf('=');
            var name = eq >= 0 ? trimmed.Substring(0, eq).Trim() : trimmed;
            if (name.Length == 0)
            {
                return false;
            }

            list.Add(name);
        }

        filterNames = list;
        return true;
    }

    public static bool MatchesReadback(string? readback, string targetAf)
    {
        if (string.IsNullOrEmpty(targetAf))
        {
            return string.IsNullOrWhiteSpace(readback)
                || string.Equals(readback.Trim(), "[]", StringComparison.Ordinal);
        }

        if (string.IsNullOrWhiteSpace(readback))
        {
            return false;
        }

        if (!TryExtractFilterNames(targetAf, out var names) || names.Count == 0)
        {
            return false;
        }

        foreach (var name in names)
        {
            if (!readback.Contains(name, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }
}
