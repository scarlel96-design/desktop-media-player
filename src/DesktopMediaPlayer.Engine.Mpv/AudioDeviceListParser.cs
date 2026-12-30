using System.Text.Json;
using DesktopMediaPlayer.Contracts;

namespace DesktopMediaPlayer.Engine.Mpv;

/// <summary>Phase C-3: pure JSON parser for mpv audio-device-list property.</summary>
public static class AudioDeviceListParser
{
    public static bool TryParse(string? json, out IReadOnlyList<AudioDeviceInfo> devices)
    {
        devices = Array.Empty<AudioDeviceInfo>();
        if (string.IsNullOrWhiteSpace(json))
        {
            return false;
        }

        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Array)
            {
                return false;
            }

            var list = new List<AudioDeviceInfo>();
            foreach (var elem in doc.RootElement.EnumerateArray())
            {
                if (elem.ValueKind != JsonValueKind.Object)
                {
                    return false;
                }

                if (!elem.TryGetProperty("name", out var nameProp) || nameProp.ValueKind != JsonValueKind.String)
                {
                    return false;
                }

                var name = nameProp.GetString();
                if (string.IsNullOrWhiteSpace(name))
                {
                    return false;
                }

                string? description = null;
                if (elem.TryGetProperty("description", out var descProp) && descProp.ValueKind == JsonValueKind.String)
                {
                    description = descProp.GetString();
                }

                var effectiveDesc = string.IsNullOrWhiteSpace(description) ? name : description;
                var isAuto = string.Equals(name, "auto", StringComparison.Ordinal);
                list.Add(new AudioDeviceInfo(name, effectiveDesc, isAuto));
            }

            devices = list;
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
