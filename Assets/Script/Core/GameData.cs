using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace DailyPlan.Core
{
    /// <summary>
    /// 資料表入口：把 Resources/SheetData 的 json 預載（主執行緒）後，
    /// 交給 sheeter 生成的讀取器解析（FromData 內部在 thread pool 跑）。
    /// </summary>
    public static class GameData
    {
        public static Sheeter.Sheeter Tables { get; private set; }

        public static async UniTask EnsureLoadedAsync()
        {
            if (Tables != null)
                return;

            var loader = new PreloadedLoader("SheetData");
            var tables = new Sheeter.Sheeter(loader);
            if (!await tables.FromData())
                throw new Exception("資料表載入失敗：" + loader.Errors);
            Tables = tables;
        }

        /// <summary>任務顯示名稱：Quest.TitleID → Language.zh_tw</summary>
        public static string QuestTitle(int questId)
        {
            if (Tables != null
                && Tables.Quest.TryGetValue(questId, out var quest)
                && Tables.Language.TryGetValue(quest.TitleID, out var text))
                return text.Zh_tw;
            return $"任務 {questId}";
        }

        private class PreloadedLoader : Sheeter.Loader
        {
            private readonly Dictionary<string, string> _texts = new();

            public string Errors { get; private set; } = "";

            public PreloadedLoader(string resourcesFolder)
            {
                foreach (var asset in Resources.LoadAll<TextAsset>(resourcesFolder))
                    _texts[asset.name] = asset.text;
            }

            public string Load(Sheeter.FileName filename)
            {
                return _texts.TryGetValue(filename.Name, out var text) ? text : null;
            }

            public void Error(string name, string message)
            {
                Errors += $"{name}: {message}\n";
                Debug.LogError($"[GameData] {name}: {message}");
            }
        }
    }
}
