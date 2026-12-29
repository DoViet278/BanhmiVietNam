using System;
using System.IO;
using UnityEngine;

namespace BanhMi
{
    /// <summary>
    /// Reads and writes the save file. The previous version is kept as a backup, so an interrupted
    /// write never costs the player everything.
    /// </summary>
    public static class SaveFile
    {
        private const string FileName = "savegame.json";

        /// <summary>Tests use their own folder, so they never touch a real save.</summary>
        public static string FolderOverride { get; set; }

        public static string FilePath => Path.Combine(FolderOverride ?? Application.persistentDataPath, FileName);
        private static string BackupPath => FilePath + ".bak";
        private static string TempPath => FilePath + ".tmp";

        public static bool Write(SaveData data)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllText(TempPath, JsonUtility.ToJson(data, true));
                if (File.Exists(FilePath)) File.Copy(FilePath, BackupPath, true);
                File.Copy(TempPath, FilePath, true);
                File.Delete(TempPath);
                return true;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                Debug.LogError($"Saving failed: {exception.Message}");
                return false;
            }
        }

        /// <summary>The saved game, or null when there is none that can be used.</summary>
        public static SaveData Read() => ReadFrom(FilePath) ?? ReadFrom(BackupPath);

        public static void Delete()
        {
            // File.Delete ignores missing files, but not a missing folder.
            if (!Directory.Exists(Path.GetDirectoryName(FilePath))) return;
            File.Delete(FilePath);
            File.Delete(BackupPath);
        }

        private static SaveData ReadFrom(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                if (data != null && data.version >= 1 && data.version <= SaveData.CurrentVersion) return data;
                Debug.LogWarning($"Ignoring save file with an unknown version: {path}");
            }
            catch (Exception exception) when (exception is IOException || exception is ArgumentException
                || exception is UnauthorizedAccessException)
            {
                Debug.LogWarning($"Ignoring unreadable save file {path}: {exception.Message}");
            }
            return null;
        }
    }
}
