using System;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace DailyPlan.Core
{
    /// <summary>
    /// 本地保存的登入身分（playerId + token），落地 persistentDataPath。
    /// server 為權威來源，這裡只存「我是誰」。
    /// </summary>
    [Serializable]
    public class PlayerSession
    {
        public string playerId;
        public string token;

        private static string FilePath => Path.Combine(Application.persistentDataPath, "session.json");

        public static PlayerSession Load()
        {
            try
            {
                if (!File.Exists(FilePath))
                    return null;
                var session = JsonConvert.DeserializeObject<PlayerSession>(File.ReadAllText(FilePath));
                return string.IsNullOrEmpty(session?.token) ? null : session;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[PlayerSession] 讀取失敗，視為未登入：{e.Message}");
                return null;
            }
        }

        public void Save()
        {
            File.WriteAllText(FilePath, JsonConvert.SerializeObject(this));
        }

        public static void Clear()
        {
            if (File.Exists(FilePath))
                File.Delete(FilePath);
        }
    }
}
