using System;

namespace DailyPlan.Core
{
    // 欄位名對齊 server JSON（camelCase），合約見 local_server 文件 §5

    [Serializable]
    public class AuthResponse
    {
        public string playerId;
        public string token;
        public string friendCode;
    }

    [Serializable]
    public class PlayerProfile
    {
        public string playerId;
        public string friendCode;
        public string race;        // "" = 尚未選擇；"dog" | "cat" | "wing"
        public string homeKingdom;
        public int totalContribution;
        public int currentStreak;  // 有效連勝（昨日未達標 server 會回 0）
        public int longestStreak;
        public int stardust;       // 星砂（階段/最終獎勵貨幣）
        public string rank;
        public string createdAt;
    }

    [Serializable]
    public class ChooseRaceRequest
    {
        public string race;
    }

    [Serializable]
    public class DailyBoard
    {
        public string gameDay;
        public string resetAt;
        public int points; // 今日活躍分數
        public System.Collections.Generic.List<RewardStage> stages;
        public System.Collections.Generic.List<DailyTask> tasks;
    }

    [Serializable]
    public class RewardStage
    {
        public int threshold;
        public int stardust;  // 最終階段為「今日達標可領」的預估量（隨連勝變好）
        public bool final;
        public bool claimed;
    }

    [Serializable]
    public class DailyTask
    {
        public int taskId;
        public string kingdom;
        public int difficulty;  // 1 簡單 / 2 普通 / 3 挑戰
        public int basePoints;
        public bool completed;
    }

    [Serializable]
    public class CompleteResponse
    {
        public int gained;
        public DailyTask task;
        public int points;
        public System.Collections.Generic.List<RewardStage> stages;
        public System.Collections.Generic.Dictionary<string, int> kingdomScores;
        public PlayerProfile profile;
    }

    [Serializable]
    public class ClaimResponse
    {
        public int gained; // 本次領到的星砂
        public int points;
        public System.Collections.Generic.List<RewardStage> stages;
        public PlayerProfile profile;
    }
}
