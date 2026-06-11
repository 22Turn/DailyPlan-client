using System;
using System.Collections.Generic;
using UnityEngine;

namespace DailyPlan.EditorTools
{
    /// <summary>
    /// Google Sheet 匯入＋sheeter 轉檔設定。
    /// 一個 Google 試算表（spreadsheetId）對應一張資料表，下載成 gamedata/{tableName}.xlsx，
    /// 第一個分頁會自動改名為 tableName（符合 sheeter 命名規則，分頁名只能英數）。
    /// 試算表需設為「知道連結的任何人可檢視」。
    /// </summary>
    [CreateAssetMenu(fileName = "SheetImportConfig", menuName = "DailyPlan/Sheet Import Config")]
    public class SheetImportConfig : ScriptableObject
    {
        [Header("路徑（相對於專案根目錄）")]
        [Tooltip("sheeter 工作目錄，內含 sheeter.yaml，xlsx 下載到這裡")]
        public string gamedataFolder = "gamedata";

        [Tooltip("產生的 C# Reader 複製到這裡")]
        public string codeOutputFolder = "Assets/Script/SheetCode";

        [Tooltip("產生的 JSON 複製到這裡（Resources 下，執行期用 Resources.Load 讀）")]
        public string jsonOutputFolder = "Assets/Resources/SheetData";

        [Tooltip("JSON 同步給本地 server 的資料夾（留空則不同步）")]
        public string serverJsonFolder = "../server/data";

        [Header("sheeter")]
        [Tooltip("client 輸出標籤：B=共用 C=client S=server")]
        public string buildTag = "BC";

        public List<SheetTableEntry> tables = new();

        public string BuildUrl(SheetTableEntry entry)
        {
            if (!string.IsNullOrWhiteSpace(entry.overrideUrl))
                return entry.overrideUrl.Trim();
            return $"https://docs.google.com/spreadsheets/d/{entry.spreadsheetId.Trim()}/export?format=xlsx";
        }

        public string XlsxPath(SheetTableEntry entry)
        {
            return $"{gamedataFolder.TrimEnd('/')}/{entry.tableName.Trim()}.xlsx";
        }
    }

    [Serializable]
    public class SheetTableEntry
    {
        [Tooltip("表名，同時是 xlsx 檔名與 sheeter 讀取器名稱（限英數與底線，如 Task）")]
        public string tableName;

        [Tooltip("試算表網址 /d/ 與 /edit 之間那段 ID")]
        public string spreadsheetId;

        [Tooltip("留空則由 spreadsheetId 組出 export 網址；有填則直接用此網址")]
        public string overrideUrl;

        [Tooltip("最近一次成功抓取的時間（工具自動填寫）")]
        public string lastDownloadedAt;
    }
}
