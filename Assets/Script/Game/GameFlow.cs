using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using DailyPlan.Core;
using DailyPlan.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace DailyPlan.Game
{
    /// <summary>
    /// M0 核心循環：匿名登入 → 選種族（首次）→ 三國任務看板 → 打勾 → 王國計分。
    /// 場景無關（RuntimeInitializeOnLoadMethod 自動掛載），不需手動擺 GameObject。
    /// </summary>
    public class GameFlow : MonoBehaviour
    {
        private ApiClient _api;
        private Transform _uiRoot;

        private PlayerProfile _profile;
        private DailyBoard _board;
        private Dictionary<string, int> _scores;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (FindAnyObjectByType<GameFlow>() != null)
                return;
            var go = new GameObject("GameFlow");
            DontDestroyOnLoad(go);
            go.AddComponent<GameFlow>();
        }

        private void Start()
        {
            EnsureEventSystem();
            var canvas = UiKit.CreateCanvas("GameCanvas");
            canvas.transform.SetParent(transform, false);
            _uiRoot = canvas.transform;
            _api = new ApiClient(ServerConfig.BaseUrl);
            RunAsync().Forget();
        }

        private async UniTaskVoid RunAsync()
        {
            ShowStatus("連線中…");
            try
            {
                await GameData.EnsureLoadedAsync();
                _profile = await LoginAsync();

                if (string.IsNullOrEmpty(_profile.race))
                    ShowRaceSelect();
                else
                    await LoadBoardAndShowAsync();
            }
            catch (Exception e)
            {
                ShowError(e);
            }
        }

        /// <summary>取得（或建立）身分並回傳玩家檔案；token 失效時重新匿名註冊一次</summary>
        private async UniTask<PlayerProfile> LoginAsync()
        {
            var session = PlayerSession.Load();
            if (session == null)
                session = await RegisterAsync();

            _api.SetToken(session.token);
            try
            {
                return await _api.GetAsync<PlayerProfile>("/v1/players/me");
            }
            catch (ApiException e) when (e.Status == 401)
            {
                // L0 server 是 in-memory，重啟後舊 token 失效 → 重新註冊
                session = await RegisterAsync();
                _api.SetToken(session.token);
                return await _api.GetAsync<PlayerProfile>("/v1/players/me");
            }
        }

        private async UniTask<PlayerSession> RegisterAsync()
        {
            PlayerSession.Clear();
            var auth = await _api.PostAsync<AuthResponse>("/v1/auth/anonymous");
            var session = new PlayerSession { playerId = auth.playerId, token = auth.token };
            session.Save();
            return session;
        }

        private void ShowRaceSelect()
        {
            UiKit.Clear(_uiRoot);
            RaceSelectScreen.Show(_uiRoot, race => SubmitRaceAsync(race).Forget());
        }

        private async UniTaskVoid SubmitRaceAsync(string race)
        {
            ShowStatus("建立身分中…");
            try
            {
                try
                {
                    _profile = await _api.PostAsync<PlayerProfile>(
                        "/v1/players/me/race", new ChooseRaceRequest { race = race });
                }
                catch (ApiException e) when (e.Status == 409)
                {
                    // 已選過（例如另一台裝置）：直接拉最新檔案
                    _profile = await _api.GetAsync<PlayerProfile>("/v1/players/me");
                }
                await LoadBoardAndShowAsync();
            }
            catch (Exception e)
            {
                ShowError(e);
            }
        }

        private async UniTask LoadBoardAndShowAsync()
        {
            ShowStatus("載入今日任務…");
            _board = await _api.GetAsync<DailyBoard>("/v1/daily");
            _scores = await _api.GetAsync<Dictionary<string, int>>("/v1/kingdoms/scores");
            ShowBoard();
        }

        private void ShowBoard()
        {
            UiKit.Clear(_uiRoot);
            BoardScreen.Show(_uiRoot, _profile, _board, _scores,
                taskId => CompleteAsync(taskId).Forget(),
                stage => ClaimAsync(stage).Forget());
        }

        private async UniTaskVoid CompleteAsync(int taskId)
        {
            try
            {
                var result = await _api.PostAsync<CompleteResponse>($"/v1/daily/{taskId}/complete");
                _profile = result.profile;
                _scores = result.kingdomScores;
                _board.points = result.points;
                _board.stages = result.stages;
                var task = _board.tasks.Find(t => t.taskId == taskId);
                if (task != null)
                    task.completed = true;
                ShowBoard();
            }
            catch (ApiException e) when (e.Status == 409 || e.Status == 404)
            {
                // 看板過期或已完成（例如跨過凌晨 3 點、另一台裝置完成）：重拉看板
                await LoadBoardAndShowSafeAsync();
            }
            catch (Exception e)
            {
                ShowError(e);
            }
        }

        private async UniTaskVoid ClaimAsync(int stage)
        {
            try
            {
                var result = await _api.PostAsync<ClaimResponse>($"/v1/daily/rewards/{stage}/claim");
                _profile = result.profile;
                _board.points = result.points;
                _board.stages = result.stages;
                ShowBoard();
            }
            catch (ApiException e) when (e.Status == 409)
            {
                // 已領過或門檻未達（畫面過期）：重拉看板對齊 server 狀態
                await LoadBoardAndShowSafeAsync();
            }
            catch (Exception e)
            {
                ShowError(e);
            }
        }

        private async UniTask LoadBoardAndShowSafeAsync()
        {
            try
            {
                await LoadBoardAndShowAsync();
            }
            catch (Exception e)
            {
                ShowError(e);
            }
        }

        private void ShowStatus(string message)
        {
            UiKit.Clear(_uiRoot);
            var content = UiKit.CreateScreen(_uiRoot, "Status");
            UiKit.CreateText(content, message, 36, UiKit.TextDim);
        }

        private void ShowError(Exception e)
        {
            Debug.LogException(e);
            UiKit.Clear(_uiRoot);
            var content = UiKit.CreateScreen(_uiRoot, "Error");
            UiKit.CreateText(content, "連線失敗", 48, UiKit.TextMain);
            UiKit.CreateText(content,
                $"無法連到 server（{ServerConfig.BaseUrl}）。\n請確認已啟動：go run ./cmd/server",
                30, UiKit.TextDim);
            UiKit.CreateText(content, e.Message, 24, UiKit.TextDim);
            var retry = UiKit.CreateButton(content, "重試", UiKit.WingColor, new Vector2(360, 110));
            retry.onClick.AddListener(() => RunAsync().Forget());
        }

        private static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null)
                return;
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            DontDestroyOnLoad(go);
        }
    }
}
