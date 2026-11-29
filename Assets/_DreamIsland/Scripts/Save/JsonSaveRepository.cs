using System;
using System.IO;
using UnityEngine;

namespace DreamIsland.Save
{
    /// <summary>
    /// Local JSON repository writing atomically via temp file + backup under persistentDataPath.
    /// </summary>
    public sealed class JsonSaveRepository : ISaveRepository
    {
        public const string DefaultFileName = "dream_island_save.json";

        public string SavePath { get; }
        public string BackupPath => SavePath + ".bak";
        public bool LastLoadRecoveredFromBackup { get; private set; }

        public JsonSaveRepository(string customSavePath = null)
        {
            SavePath = string.IsNullOrWhiteSpace(customSavePath)
                ? Path.Combine(Application.persistentDataPath, DefaultFileName)
                : customSavePath;
        }

        public bool Exists() => File.Exists(SavePath) || File.Exists(BackupPath);

        public bool TrySave(GameSaveData data, out string errorMessage)
        {
            if (data == null)
            {
                errorMessage = "Dữ liệu lưu rỗng.";
                return false;
            }

            try
            {
                string directory = Path.GetDirectoryName(SavePath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                string json = JsonUtility.ToJson(data, prettyPrint: true);
                string tempPath = SavePath + ".tmp";
                File.WriteAllText(tempPath, json);

                if (File.Exists(SavePath))
                {
                    File.Replace(tempPath, SavePath, BackupPath, ignoreMetadataErrors: true);
                }
                else
                {
                    File.Move(tempPath, SavePath);
                }

                errorMessage = string.Empty;
                return true;
            }
            catch (Exception ex)
            {
                errorMessage = $"Không thể ghi file lưu: {ex.Message}";
                return false;
            }
        }

        public bool TryLoad(out GameSaveData data, out string errorMessage)
        {
            data = null;
            LastLoadRecoveredFromBackup = false;

            if (TryReadAndParseSaveFile(SavePath, out data, out string primaryErr))
            {
                errorMessage = string.Empty;
                return true;
            }

            if (File.Exists(BackupPath) && TryReadAndParseSaveFile(BackupPath, out data, out _))
            {
                LastLoadRecoveredFromBackup = true;
                errorMessage = "File lưu chính gặp sự cố, đã tự động khôi phục từ bản sao lưu (.bak)!";
                return true;
            }

            errorMessage = File.Exists(SavePath) ? primaryErr : "Chưa có file lưu.";
            return false;
        }

        private static bool TryReadAndParseSaveFile(string path, out GameSaveData data, out string errorMessage)
        {
            data = null;
            if (!File.Exists(path))
            {
                errorMessage = "Chưa có file lưu.";
                return false;
            }

            try
            {
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json) || !json.TrimStart().StartsWith("{", StringComparison.Ordinal))
                {
                    errorMessage = "File lưu bị hỏng định dạng.";
                    return false;
                }

                GameSaveData parsed = JsonUtility.FromJson<GameSaveData>(json);
                if (parsed == null || parsed.schemaVersion <= 0)
                {
                    errorMessage = "File lưu không hợp lệ hoặc thiếu phiên bản schema.";
                    return false;
                }

                parsed.inventorySlots ??= new System.Collections.Generic.List<InventorySlotSaveData>();
                data = parsed;
                errorMessage = string.Empty;
                return true;
            }
            catch (Exception ex)
            {
                errorMessage = $"Lỗi đọc file lưu: {ex.Message}";
                return false;
            }
        }

        public bool TryDelete(out string errorMessage)
        {
            try
            {
                if (File.Exists(SavePath)) File.Delete(SavePath);
                if (File.Exists(BackupPath)) File.Delete(BackupPath);
                string tempPath = SavePath + ".tmp";
                if (File.Exists(tempPath)) File.Delete(tempPath);
                errorMessage = string.Empty;
                return true;
            }
            catch (Exception ex)
            {
                errorMessage = $"Không thể xóa file lưu: {ex.Message}";
                return false;
            }
        }
    }
}
