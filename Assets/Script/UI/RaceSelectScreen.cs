using System;
using UnityEngine;
using UnityEngine.UI;

namespace DailyPlan.UI
{
    /// <summary>
    /// 首次流程：選種族（企畫書 §3.1、§10）。
    /// 種族純身分外觀、不影響分數；M0 簡化版（無開場動畫與三族介紹）。
    /// </summary>
    public static class RaceSelectScreen
    {
        public static void Show(Transform root, Action<string> onChosen)
        {
            var content = UiKit.CreateScreen(root, "RaceSelect");

            UiKit.CreateText(content, "日常王國", 72, UiKit.TextMain);
            UiKit.CreateText(content, "選擇你的種族", 48, UiKit.TextMain);
            UiKit.CreateText(content,
                "種族只是你的外觀身分，不影響任何分數。\n之後你可以自由承接三國的任務。",
                30, UiKit.TextDim);

            var buttonSize = new Vector2(640, 130);
            Button dog = null, cat = null, wing = null;

            void Choose(string race)
            {
                dog.interactable = cat.interactable = wing.interactable = false;
                onChosen(race);
            }

            dog = UiKit.CreateButton(content, "犬族 · 行動與活力", UiKit.DogColor, buttonSize);
            dog.onClick.AddListener(() => Choose("dog"));

            cat = UiKit.CreateButton(content, "貓族 · 照顧與正念", UiKit.CatColor, buttonSize);
            cat.onClick.AddListener(() => Choose("cat"));

            wing = UiKit.CreateButton(content, "翼族 · 學習與探索", UiKit.WingColor, buttonSize);
            wing.onClick.AddListener(() => Choose("wing"));
        }
    }
}
