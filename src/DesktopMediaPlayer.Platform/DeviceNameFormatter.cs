using System.Globalization;

namespace DesktopMediaPlayer.Platform;

/// <summary>Phase C-3: friendly audio device name formatting (24-char middle ellipsis, Korean (으)로 particle).</summary>
public static class DeviceNameFormatter
{
    public const string DefaultDeviceLabel = "기본 장치";
    public const int DefaultMaxTextElements = 24;

    public static string MiddleEllipsis(string? name, int maxTextElements = DefaultMaxTextElements)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return DefaultDeviceLabel;
        }

        var s = name.Trim();
        if (maxTextElements < 2)
        {
            return s;
        }

        var si = StringInfo.GetTextElementEnumerator(s);
        var elements = new List<string>();
        while (si.MoveNext())
        {
            elements.Add(si.GetTextElement());
        }

        if (elements.Count <= maxTextElements)
        {
            return s;
        }

        var keep = maxTextElements - 1;
        var head = (keep + 1) / 2;
        var tail = keep - head;
        return string.Concat(elements.Take(head)) + "…" + string.Concat(elements.Skip(elements.Count - tail));
    }

    /// <summary>
    /// Appends the Korean instrumental particle "로" or "으로".
    /// Hangul syllable with no final consonant (종성 0) or ㄹ (종성 8) -> "로"; other final consonant -> "으로"; non-Hangul -> "로".
    /// </summary>
    public static string WithRoParticle(string? name)
    {
        var label = string.IsNullOrWhiteSpace(name) ? DefaultDeviceLabel : name.Trim();
        var last = label[^1];
        if (last >= '가' && last <= '힣')
        {
            var jong = (last - '가') % 28;
            return jong == 0 || jong == 8 ? $"{label}로" : $"{label}으로";
        }

        return $"{label}로";
    }
}
