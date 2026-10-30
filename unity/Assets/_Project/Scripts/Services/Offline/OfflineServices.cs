using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Lumo.Core;

namespace Lumo.Services.Offline
{
    /// <summary>
    /// Save file in a folder (Unity passes Application.persistentDataPath). Writes go to a temporary file first and
    /// then replace the save, keeping the previous one as a backup; a corrupt save falls back to the backup,
    /// and if that is bad too, to a fresh SaveData. Loading never throws, so no screen can fail on a bad file.
    /// </summary>
    public sealed class FileSaveService : ISaveService
    {
        public const string FileName = "save.json";
        public const string BackupName = "save.bak";

        readonly string _path;
        readonly string _backup;

        public FileSaveService(string folder)
        {
            if (string.IsNullOrEmpty(folder)) throw new ArgumentException("folder is required", nameof(folder));
            Directory.CreateDirectory(folder);
            _path = Path.Combine(folder, FileName);
            _backup = Path.Combine(folder, BackupName);
        }

        public event Action<SaveData> RemoteMerged
        {
            add { }
            remove { }
        }

        /// <summary>Set when the last Load could not read the main save (for a "save restored" notice).</summary>
        public bool RecoveredFromBackup { get; private set; }

        public SaveData Load()
        {
            RecoveredFromBackup = false;
            if (TryRead(_path, out var save)) return save;
            if (TryRead(_backup, out save))
            {
                RecoveredFromBackup = File.Exists(_path);
                return save;
            }
            return new SaveData();
        }

        public void Save(SaveData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            var tmp = _path + ".tmp";
            File.WriteAllText(tmp, SaveJson.Write(data));

            if (File.Exists(_path))
            {
                // Keep the last good save as the backup, then swap the new one in.
                if (TryRead(_path, out _)) File.Copy(_path, _backup, overwrite: true);
                File.Delete(_path);
            }
            File.Move(tmp, _path);
        }

        static bool TryRead(string path, out SaveData save)
        {
            save = null;
            if (!File.Exists(path)) return false;
            try
            {
                save = SaveJson.Read(File.ReadAllText(path));
                return true;
            }
            catch (SaveFormatException)
            {
                return false;
            }
            catch (IOException)
            {
                return false;
            }
        }
    }

    /// <summary>Save kept in memory, for tests and the editor.</summary>
    public sealed class MemorySaveService : ISaveService
    {
        string _json;

        public event Action<SaveData> RemoteMerged
        {
            add { }
            remove { }
        }

        public int SaveCount { get; private set; }

        public SaveData Load() => _json == null ? new SaveData() : SaveJson.Read(_json);

        public void Save(SaveData data)
        {
            _json = SaveJson.Write(data);
            SaveCount++;
        }
    }

    /// <summary>Always offline. Used when Firebase cannot start, and in the fully offline build.</summary>
    public sealed class OfflineConnectivity : IConnectivity
    {
        public bool IsOnline => false;

        public event Action<bool> Changed
        {
            add { }
            remove { }
        }
    }

    public sealed class NoOpAnalytics : IAnalytics
    {
        public void Log(string evt, params (string key, object value)[] parameters) { }
    }

    /// <summary>Remote Config without a network: the in-app defaults, optionally overridden for tests.</summary>
    public sealed class DefaultRemoteConfig : IRemoteConfig
    {
        readonly Dictionary<string, object> _values = new Dictionary<string, object>
        {
            [ConfigKeys.ConsentAge] = ConfigKeys.ConsentAgeDefault,
            [ConfigKeys.AutoHintSeconds] = ConfigKeys.AutoHintSecondsDefault,
            [ConfigKeys.StoreEnabled] = ConfigKeys.StoreEnabledDefault,
        };

        public void Set(string key, object value) => _values[key] = value;

        public T Get<T>(string key, T fallback) => _values.TryGetValue(key, out var v) && v is T t ? t : fallback;
    }

    /// <summary>No server: every submit waits in the SyncQueue; there is no world list to show.</summary>
    public sealed class OfflineLeaderboardService : ILeaderboardService
    {
        public Task<SubmitResult> Submit(string playerId, PendingScore score) =>
            Task.FromResult(new SubmitResult(SubmitStatus.RetryLater));

        public Task<IReadOnlyList<LeaderboardEntry>> Top(string boardId, int count) =>
            Task.FromResult<IReadOnlyList<LeaderboardEntry>>(Array.Empty<LeaderboardEntry>());
    }

    /// <summary>A local id per install until Firebase Auth gives a real one.</summary>
    public sealed class OfflineAuthService : IAuthService
    {
        public OfflineAuthService(string localId) => PlayerId = localId;

        public string PlayerId { get; private set; }
        public bool IsLinked => false;

        public Task SignInAnonymously() => Task.CompletedTask;
    }
}
