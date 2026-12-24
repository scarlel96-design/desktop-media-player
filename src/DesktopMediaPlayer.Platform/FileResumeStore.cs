using System.Collections.Concurrent;
using System.Linq;
using System.Text.Json;
using DesktopMediaPlayer.Contracts;

namespace DesktopMediaPlayer.Platform;

/// <summary>JSON file under LocalAppData for resume positions.</summary>
public sealed class FileResumeStore : IResumeStore
{
    private readonly string _filePath;
    private readonly ConcurrentDictionary<string, double> _map = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _io = new();
    private readonly SpikeLogger? _logger;

    public FileResumeStore(SpikeLogger? logger = null)
        : this(AppDataPaths.Current.Resume, logger)
    {
    }

    public FileResumeStore(string filePath, SpikeLogger? logger = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        _logger = logger;
        _filePath = filePath;
        var dir = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        Load();
    }

    public void Save(string path, double positionSeconds, double durationSeconds)
    {
        if (string.IsNullOrWhiteSpace(path) || positionSeconds < 1)
        {
            return;
        }

        // Near end: treat as finished — clear resume.
        if (durationSeconds > 0 && positionSeconds >= durationSeconds - 2)
        {
            Clear(path);
            return;
        }

        _map[path] = positionSeconds;
        Persist();
    }

    public bool TryLoad(string path, out double positionSeconds)
    {
        return _map.TryGetValue(path, out positionSeconds) && positionSeconds > 0;
    }

    public void Clear(string path)
    {
        if (_map.TryRemove(path, out _))
        {
            Persist();
        }
    }

    private void Load()
    {
        if (!AtomicFileWriter.TryReadJson<Dictionary<string, double>>(
                _filePath,
                options: null,
                out var data,
                out var quarantinedPath,
                out var error))
        {
            if (error is not null)
            {
                var suffix = quarantinedPath is not null
                    ? $" (quarantined: {Path.GetFileName(quarantinedPath)})"
                    : string.Empty;
                _logger?.Log("warn", "resume_load_failed", $"FileResumeStore: {error.GetType().Name}: {error.Message}{suffix}");
            }

            return;
        }

        if (data is null)
        {
            return;
        }

        foreach (var kv in data)
        {
            _map[kv.Key] = kv.Value;
        }
    }

    private void Persist()
    {
        lock (_io)
        {
            try
            {
                var snapshot = _map.ToDictionary(static kv => kv.Key, static kv => kv.Value, StringComparer.OrdinalIgnoreCase);
                var json = JsonSerializer.Serialize(snapshot);
                AtomicFileWriter.WriteAllText(_filePath, json);
            }
            catch (Exception ex)
            {
                _logger?.Log("warn", "resume_persist_failed", $"FileResumeStore: {ex.GetType().Name}: {ex.Message}");
                // Best-effort.
            }
        }
    }
}
