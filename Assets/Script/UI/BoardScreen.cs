using System;
using System.Collections.Generic;
using DailyPlan.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DailyPlan.UI
{
    /// <summary>
    /// 三國任務看板：王國分數、每日活躍度（階段獎勵＋最終獎勵＝連勝判定）、
    /// 全任務列表（玩家自選、可跨國打勾）。
    /// </summary>
    public static class BoardScreen
    {
        public static void Show(
            Transform root,
            PlayerProfile profile,
            DailyBoard board,
            Dictionary<string, int> scores,
            Action<int> onComplete,
            Action<int> onClaim)
        {
            var content = UiKit.CreateScrollScreen(root, "Board");

            UiKit.CreateText(content, $"日常王國　{board.gameDay}", 44, UiKit.TextMain);

            // 王國拉鋸條的 M0 簡化版：三色分數列
            var scoreRow = CreateRow(content, 12);
            AddKingdomScore(scoreRow, "dog", scores);
            AddKingdomScore(scoreRow, "cat", scores);
            AddKingdomScore(scoreRow, "wing", scores);

            AddDailyMeter(content, board, profile, onClaim);

            // 任務依王國分組
            foreach (var kingdom in new[] { "dog", "cat", "wing" })
            {
                var header = UiKit.CreateText(content,
                    $"── {RaceName(kingdom)}國 ──", 34, KingdomColor(kingdom));
                header.rectTransform.sizeDelta = new Vector2(950, 50);

                foreach (var task in board.tasks)
                {
                    if (task.kingdom == kingdom)
                        AddTaskRow(content, task, onComplete);
                }
            }

            UiKit.CreateText(content,
                $"{RaceName(profile.race)}族 · 總貢獻 {profile.totalContribution} · 連勝 {profile.currentStreak} 天 · 好友碼 {profile.friendCode}",
                26, UiKit.TextDim);
        }

        /// <summary>每日活躍度面板：進度條 + 階段獎勵 + 最終獎勵（達標即連勝 +1）</summary>
        private static void AddDailyMeter(Transform parent, DailyBoard board, PlayerProfile profile, Action<int> onClaim)
        {
            var finalThreshold = board.stages[^1].threshold;

            var panel = new GameObject("Meter", typeof(Image), typeof(VerticalLayoutGroup)).GetComponent<Image>();
            panel.transform.SetParent(parent, false);
            panel.color = new Color(1f, 1f, 1f, 0.06f);
            panel.rectTransform.sizeDelta = new Vector2(950, 240);

            var layout = panel.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(24, 24, 16, 16);
            layout.spacing = 12;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var title = UiKit.CreateText(panel.transform,
                $"今日活躍　{Mathf.Min(board.points, finalThreshold)} / {finalThreshold}　·　星砂 {profile.stardust}",
                32, UiKit.TextMain, 900);
            title.rectTransform.sizeDelta = new Vector2(900, 44);

            // 進度條
            var barBg = new GameObject("Bar", typeof(Image)).GetComponent<Image>();
            barBg.transform.SetParent(panel.transform, false);
            barBg.color = new Color(0f, 0f, 0f, 0.35f);
            barBg.rectTransform.sizeDelta = new Vector2(880, 22);

            var fill = new GameObject("Fill", typeof(Image)).GetComponent<Image>();
            fill.transform.SetParent(barBg.transform, false);
            fill.color = UiKit.WingColor;
            var fillRt = fill.rectTransform;
            fillRt.anchorMin = new Vector2(0, 0);
            fillRt.anchorMax = new Vector2(0, 1);
            fillRt.pivot = new Vector2(0, 0.5f);
            fillRt.anchoredPosition = Vector2.zero;
            fillRt.sizeDelta = new Vector2(880 * Mathf.Clamp01(board.points / (float)finalThreshold), 0);

            // 階段獎勵列
            var stageRow = CreateRow(panel.transform, 14);
            for (var i = 0; i < board.stages.Count; i++)
                AddStageCell(stageRow, board, i, onClaim);
        }

        private static void AddStageCell(Transform row, DailyBoard board, int index, Action<int> onClaim)
        {
            var stage = board.stages[index];
            var size = new Vector2(210, 96);
            var label = stage.final ? $"最終 {stage.threshold}分\n星砂 {stage.stardust}"
                                    : $"{stage.threshold}分\n星砂 {stage.stardust}";

            if (stage.claimed)
            {
                var text = UiKit.CreateText(row, $"✓ 已領取\n{stage.threshold}分", 26, UiKit.TextDim, size.x);
                text.rectTransform.sizeDelta = size;
            }
            else if (board.points >= stage.threshold)
            {
                var color = stage.final ? UiKit.DogColor : UiKit.CatColor;
                var btn = UiKit.CreateButton(row, $"領取！\n{label}", color, size);
                btn.GetComponentInChildren<Text>().fontSize = 24;
                btn.onClick.AddListener(() =>
                {
                    btn.interactable = false;
                    onClaim(index);
                });
            }
            else
            {
                var text = UiKit.CreateText(row, label, 26, UiKit.TextDim, size.x);
                text.rectTransform.sizeDelta = size;
            }
        }

        private static void AddKingdomScore(Transform row, string kingdom, Dictionary<string, int> scores)
        {
            scores.TryGetValue(kingdom, out var score);
            var text = UiKit.CreateText(row, $"{RaceName(kingdom)}國 {score}", 36, KingdomColor(kingdom), 300);
            text.rectTransform.sizeDelta = new Vector2(300, 60);
        }

        private static void AddTaskRow(Transform parent, DailyTask task, Action<int> onComplete)
        {
            var row = new GameObject("Task", typeof(Image), typeof(HorizontalLayoutGroup)).GetComponent<Image>();
            row.transform.SetParent(parent, false);
            row.color = new Color(1f, 1f, 1f, 0.06f);
            row.rectTransform.sizeDelta = new Vector2(950, 100);

            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(24, 24, 10, 10);
            layout.spacing = 16;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            // 王國色塊
            var tag = new GameObject("Kingdom", typeof(Image)).GetComponent<Image>();
            tag.transform.SetParent(row.transform, false);
            tag.color = KingdomColor(task.kingdom);
            tag.rectTransform.sizeDelta = new Vector2(14, 80);

            var title = UiKit.CreateText(row.transform,
                $"{GameData.QuestTitle(task.taskId)}　{new string('★', task.difficulty)}",
                32, task.completed ? UiKit.TextDim : UiKit.TextMain, 600);
            title.alignment = TextAnchor.MiddleLeft;
            title.rectTransform.sizeDelta = new Vector2(600, 80);

            if (task.completed)
            {
                var done = UiKit.CreateText(row.transform, $"✓ +{task.basePoints}", 30, UiKit.TextDim, 220);
                done.rectTransform.sizeDelta = new Vector2(220, 80);
            }
            else
            {
                var btn = UiKit.CreateButton(row.transform,
                    $"完成 +{task.basePoints}", KingdomColor(task.kingdom), new Vector2(220, 80));
                var id = task.taskId;
                btn.onClick.AddListener(() =>
                {
                    btn.interactable = false;
                    onComplete(id);
                });
            }
        }

        private static Transform CreateRow(Transform parent, float spacing)
        {
            var row = new GameObject("Row", typeof(HorizontalLayoutGroup)).GetComponent<HorizontalLayoutGroup>();
            row.transform.SetParent(parent, false);
            row.spacing = spacing;
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = false;
            row.childControlHeight = false;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            row.GetComponent<RectTransform>().sizeDelta = new Vector2(950, 100);
            return row.transform;
        }

        public static string RaceName(string raceOrKingdom)
        {
            return raceOrKingdom switch
            {
                "dog" => "犬",
                "cat" => "貓",
                "wing" => "翼",
                _ => "？",
            };
        }

        public static Color KingdomColor(string kingdom)
        {
            return kingdom switch
            {
                "dog" => UiKit.DogColor,
                "cat" => UiKit.CatColor,
                "wing" => UiKit.WingColor,
                _ => UiKit.TextMain,
            };
        }
    }
}
