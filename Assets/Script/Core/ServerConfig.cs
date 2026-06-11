namespace DailyPlan.Core
{
    /// <summary>
    /// Server base URL 設定：本地開發預設 localhost，
    /// LAN 手機測試或正式環境用 PlayerPrefs 覆寫（只改 config 不改程式）。
    /// </summary>
    public static class ServerConfig
    {
        public const string BaseUrlPrefsKey = "server.baseUrl";
        private const string DefaultBaseUrl = "http://localhost:8080";

        public static string BaseUrl =>
            UnityEngine.PlayerPrefs.GetString(BaseUrlPrefsKey, DefaultBaseUrl);
    }
}
