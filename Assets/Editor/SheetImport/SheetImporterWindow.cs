using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Cysharp.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;
using Debug = UnityEngine.Debug;
using Process = System.Diagnostics.Process;

namespace DailyPlan.EditorTools
{
    /// <summary>
    /// 從 Google Sheet 抓最新 xlsx 並用 sheeter 轉檔進專案的編輯器工具。
    /// 流程：下載 xlsx → 修正（分頁改名、整數 .0）→ sheeter build → 複製 codeCs/json 進 Assets。
    /// 選單：DailyPlan > Sheet Importer。
    /// </summary>
    public class SheetImporterWindow : EditorWindow
    {
        private SheetImportConfig _config;
        private string _status = "";
        private bool _busy;
        private Vector2 _scroll;

        [MenuItem("DailyPlan/Sheet Importer")]
        public static void Open()
        {
            GetWindow<SheetImporterWindow>("Sheet Importer");
        }

        private void OnEnable()
        {
            if (_config != null) return;
            var guids = AssetDatabase.FindAssets("t:SheetImportConfig");
            if (guids.Length > 0)
                _config = AssetDatabase.LoadAssetAtPath<SheetImportConfig>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        private void OnGUI()
        {
            _config = (SheetImportConfig)EditorGUILayout.ObjectField("設定檔", _config, typeof(SheetImportConfig), false);

            if (_config == null)
            {
                EditorGUILayout.HelpBox("先建立設定檔：Assets > Create > DailyPlan > Sheet Import Config，填入各表的 spreadsheetId。", MessageType.Info);
                return;
            }

            using (new EditorGUI.DisabledScope(_busy || _config.tables.Count == 0))
            {
                if (GUILayout.Button("更新全部（下載 + 轉檔）", GUILayout.Height(30)))
                    RunAsync(downloadAll: true).Forget();
                if (GUILayout.Button("僅轉檔（用現有 xlsx）"))
                    RunAsync(downloadAll: false).Forget();
            }

            EditorGUILayout.Space(4);
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            foreach (var entry in _config.tables)
            {
                EditorGUILayout.BeginHorizontal();
                var label = string.IsNullOrWhiteSpace(entry.tableName) ? "（未命名）" : entry.tableName;
                EditorGUILayout.LabelField(label, GUILayout.MinWidth(80));
                EditorGUILayout.LabelField(
                    string.IsNullOrEmpty(entry.lastDownloadedAt) ? "尚未抓取" : entry.lastDownloadedAt,
                    EditorStyles.miniLabel, GUILayout.Width(130));
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndScrollView();

            if (!string.IsNullOrEmpty(_status))
                EditorGUILayout.HelpBox(_status, _status.StartsWith("錯誤") ? MessageType.Error : MessageType.Info);
        }

        private async UniTask RunAsync(bool downloadAll)
        {
            _busy = true;
            try
            {
                if (downloadAll)
                {
                    foreach (var entry in _config.tables)
                    {
                        _status = $"下載中：{entry.tableName}…";
                        Repaint();
                        if (!await DownloadOneAsync(entry))
                            return;
                    }
                    EditorUtility.SetDirty(_config);
                    AssetDatabase.SaveAssetIfDirty(_config);
                }

                _status = "sheeter 轉檔中…";
                Repaint();
                if (!RunSheeterAndCopy())
                    return;

                AssetDatabase.Refresh();
                _status = $"完成：{_config.tables.Count} 張表已更新（{DateTime.Now:HH:mm:ss}）";
            }
            finally
            {
                _busy = false;
                Repaint();
            }
        }

        private async UniTask<bool> DownloadOneAsync(SheetTableEntry entry)
        {
            if (string.IsNullOrWhiteSpace(entry.tableName) ||
                !Regex.IsMatch(entry.tableName.Trim(), "^[A-Za-z][A-Za-z0-9_]*$"))
            {
                _status = $"錯誤：表名「{entry.tableName}」不合法，限英文開頭的英數與底線。";
                return false;
            }

            byte[] data;
            try
            {
                using var req = UnityWebRequest.Get(_config.BuildUrl(entry));
                req.timeout = 60;
                await req.SendWebRequest();
                data = req.downloadHandler.data;
            }
            catch (UnityWebRequestException e)
            {
                _status = $"錯誤：{entry.tableName} 下載失敗（HTTP {e.ResponseCode}）。{e.Message}";
                return false;
            }
            catch (Exception e)
            {
                _status = $"錯誤：{entry.tableName} 下載失敗。{e.Message}";
                return false;
            }

            // xlsx 是 zip，開頭必為 PK；權限不對時 Google 會回登入頁 HTML
            if (data == null || data.Length < 2 || data[0] != 'P' || data[1] != 'K')
            {
                _status = $"錯誤：{entry.tableName} 回應不是 xlsx，請確認試算表已設為「知道連結的任何人可檢視」。";
                return false;
            }

            var path = _config.XlsxPath(entry);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, data);
            SanitizeXlsx(path, entry.tableName.Trim());
            entry.lastDownloadedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            Debug.Log($"[SheetImporter] {entry.tableName} → {path}（{data.Length:N0} bytes）");
            return true;
        }

        /// <summary>
        /// Google 匯出的 xlsx 有兩個問題要修：
        /// 1. 分頁名通常是「工作表1」，sheeter 只接受英數，且分頁名會決定讀取器名稱 → 改名為表名。
        /// 2. 整數會被寫成 10001.0，sheeter 的 int 欄位解析會失敗 → 去掉 .0。
        /// </summary>
        private static void SanitizeXlsx(string path, string sheetName)
        {
            using var archive = new ZipArchive(File.Open(path, FileMode.Open, FileAccess.ReadWrite), ZipArchiveMode.Update);
            foreach (var entry in archive.Entries.ToList())
            {
                var isWorkbook = entry.FullName == "xl/workbook.xml";
                var isSheet = Regex.IsMatch(entry.FullName, @"^xl/worksheets/sheet\d+\.xml$");
                if (!isWorkbook && !isSheet)
                    continue;

                string content;
                using (var reader = new StreamReader(entry.Open(), Encoding.UTF8))
                    content = reader.ReadToEnd();

                content = isWorkbook
                    ? new Regex("(<sheet [^>]*name=\")[^\"]*(\")").Replace(content, $"${{1}}{sheetName}${{2}}", 1)
                    : Regex.Replace(content, @"<v>(-?\d+)\.0</v>", "<v>$1</v>");

                var name = entry.FullName;
                entry.Delete();
                var newEntry = archive.CreateEntry(name);
                using var writer = new StreamWriter(newEntry.Open(), new UTF8Encoding(false));
                writer.Write(content);
            }
        }

        private bool RunSheeterAndCopy()
        {
            var sheeterPath = FindSheeter();
            if (sheeterPath == null)
            {
                _status = "錯誤：找不到 sheeter.exe（PATH 或 %USERPROFILE%\\go\\bin）。安裝：go install github.com/yinweli/Sheeter/v3/cmd/sheeter@latest";
                return false;
            }

            var gamedataDir = Path.GetFullPath(_config.gamedataFolder);
            var outputDir = Path.Combine(gamedataDir, "output");
            if (Directory.Exists(outputDir))
                Directory.Delete(outputDir, true);

            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = sheeterPath,
                Arguments = $"build --tag {_config.buildTag} --config sheeter.yaml",
                WorkingDirectory = gamedataDir,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
            };

            string log;
            int exitCode;
            using (var proc = Process.Start(psi))
            {
                log = proc!.StandardOutput.ReadToEnd() + proc.StandardError.ReadToEnd();
                proc.WaitForExit();
                exitCode = proc.ExitCode;
            }
            Debug.Log($"[SheetImporter] sheeter exit={exitCode}\n{log}");

            // 確認每張表的 json 都有產出（sheeter 的 json 檔名是表名首字母小寫）
            var missing = _config.tables
                .Select(t => t.tableName.Trim())
                .Where(n => !File.Exists(Path.Combine(outputDir, "json", JsonFileName(n))))
                .ToList();
            if (exitCode != 0 || missing.Count > 0)
            {
                _status = $"錯誤：sheeter 轉檔失敗（缺少：{string.Join(", ", missing)}），詳見 Console。常見原因：表單的型別列與資料不符。";
                return false;
            }

            CopyOutput(Path.Combine(outputDir, "codeCs"), _config.codeOutputFolder, "*.cs");
            CopyOutput(Path.Combine(outputDir, "json"), _config.jsonOutputFolder, "*.json");
            if (!string.IsNullOrWhiteSpace(_config.serverJsonFolder))
                CopyOutput(Path.Combine(outputDir, "json"), _config.serverJsonFolder, "*.json");
            Directory.Delete(outputDir, true);
            return true;
        }

        private static string JsonFileName(string tableName)
        {
            return char.ToLowerInvariant(tableName[0]) + tableName.Substring(1) + ".json";
        }

        private static void CopyOutput(string sourceDir, string targetDir, string pattern)
        {
            Directory.CreateDirectory(targetDir);
            foreach (var stale in Directory.GetFiles(targetDir, pattern))
                File.Delete(stale);
            foreach (var file in Directory.GetFiles(sourceDir, pattern))
                File.Copy(file, Path.Combine(targetDir, Path.GetFileName(file)), true);
        }

        private static string FindSheeter()
        {
            var candidates = new List<string>
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "go", "bin", "sheeter.exe"),
            };
            var pathEnv = Environment.GetEnvironmentVariable("PATH") ?? "";
            candidates.AddRange(pathEnv.Split(';').Where(d => !string.IsNullOrWhiteSpace(d))
                .Select(d => Path.Combine(d.Trim(), "sheeter.exe")));
            return candidates.FirstOrDefault(File.Exists);
        }
    }
}
