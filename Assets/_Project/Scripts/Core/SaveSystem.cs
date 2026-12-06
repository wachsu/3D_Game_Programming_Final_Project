using System;
using System.IO;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// save.json 的讀寫（Application.persistentDataPath）。
    /// 先寫暫存檔再替換，避免寫到一半當機而毀掉原本的存檔；讀取失敗不丟例外，回傳 false。
    /// </summary>
    public static class SaveSystem
    {
        public static string Path => System.IO.Path.Combine(Application.persistentDataPath, "save.json");
        public static bool HasSave => File.Exists(Path);

        public static bool Write(SaveData data)
        {
            try
            {
                data.Version = SaveData.CurrentVersion;
                data.SavedAtUtc = DateTime.UtcNow.ToString("o");
                string json = JsonUtility.ToJson(data, true);

                string tmp = Path + ".tmp";
                File.WriteAllText(tmp, json);
                if (File.Exists(Path)) File.Delete(Path);
                File.Move(tmp, Path);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] 存檔失敗：{e.Message}");
                return false;
            }
        }

        public static bool TryRead(out SaveData data)
        {
            data = null;
            try
            {
                if (!File.Exists(Path)) return false;
                data = JsonUtility.FromJson<SaveData>(File.ReadAllText(Path));
                if (data == null || data.Version != SaveData.CurrentVersion || data.Level < 1)
                {
                    Debug.LogWarning("[SaveSystem] 存檔格式不符或已損毀，忽略。");
                    data = null;
                    return false;
                }
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] 讀檔失敗：{e.Message}");
                data = null;
                return false;
            }
        }

        public static void Delete()
        {
            try { if (File.Exists(Path)) File.Delete(Path); }
            catch (Exception e) { Debug.LogError($"[SaveSystem] 刪除存檔失敗：{e.Message}"); }
        }
    }
}
