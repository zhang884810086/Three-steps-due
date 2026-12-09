using System;

namespace SanBuQi.Core
{
    /// <summary>
    /// 游戏难度枚举
    /// </summary>
    public enum GameDifficulty
    {
        Hard = 3  // 仅困难模式
    }

    /// <summary>
    /// 游戏规则配置
    /// 定义游戏的所有可调参数
    /// </summary>
    public struct GameRules
    {
        public int InitialHealth;
        public int InitialL;
        public int MaxL;
        public int LimitEvery;
        public int BonusEvery;
        public int FastAfter;
        public float LightRefreshEarly;
        public float LightRefreshLate;
        public int HungerSteps;
        public int SettleCost;
        public int LightPointCount;
        public int LightStay;
        public int DualRow;
        public string DifficultyName;

        // 方向很快记满，而且几乎不再增加。光点少、回来得慢，清空更贵。
        public static GameRules Hard => new()
        {
            InitialHealth = 3,
            InitialL = 2,
            MaxL = 3,
            LimitEvery = 20,
            BonusEvery = 8,
            FastAfter = 24,
            LightRefreshEarly = 1.0f,
            LightRefreshLate = 0.8f,
            HungerSteps = 16,
            SettleCost = 8,
            LightPointCount = 4,
            LightStay = 20,
            DualRow = 1,
            DifficultyName = "困难"
        };

        // 与困难相同，只剩 1 点生命。
        public static GameRules Extreme
        {
            get
            {
                GameRules rules = Hard;
                rules.InitialHealth = 1;
                rules.DifficultyName = "极限";
                return rules;
            }
        }

        /// <summary>
        /// 标准模式规则（保持原有参数）
        /// </summary>
        public static GameRules Standard => new()
        {
            InitialHealth = 5,
            InitialL = 3,
            MaxL = 6,
            LimitEvery = 10,
            BonusEvery = 5,
            FastAfter = 20,
            LightRefreshEarly = 0.5f,
            LightRefreshLate = 0.3f,
            HungerSteps = 30,
            SettleCost = 5,
            LightPointCount = 8,
            LightStay = 0,
            DualRow = 0,
            DifficultyName = "标准"
        };

        /// <summary>
        /// 根据难度等级获取规则
        /// </summary>
        public static GameRules FromDifficulty(GameDifficulty difficulty)
        {
            return difficulty switch
            {
                GameDifficulty.Hard => Hard,
                _ => Standard
            };
        }

        public Rules ToRules() => new Rules
        {
            initialHealth = InitialHealth,
            initialLimit = InitialL,
            maximumLimit = MaxL,
            limitEvery = LimitEvery,
            bonusEvery = BonusEvery,
            fastAfter = FastAfter,
            lightCount = LightPointCount,
            settleCost = SettleCost,
            hungerSteps = HungerSteps,
            lightStay = LightStay,
            dualRow = DualRow,
            initialRefreshMs = ToMilliseconds(LightRefreshEarly),
            fastRefreshMs = ToMilliseconds(LightRefreshLate)
        };

        private static int ToMilliseconds(float seconds) => (int)Math.Round(seconds * 1000.0);

        public string GetDisplayName() => DifficultyName;

        /// <summary>
        /// 获取难度描述
        /// </summary>
        public string GetDescription() => DifficultyName switch
        {
            "困难" => $"血量{InitialHealth}，方向从{InitialL}个涨到{MaxL}个，{LightPointCount}个光点，{HungerSteps}步没吃到掉血，清空{SettleCost}分。光点连续{LightStay}步没吃到会换地方。有滑格和菱形。第一排记满后再转向{GameEngine.SecondRowAfter}次出现第二排。",
            "极限" => $"血量{InitialHealth}，其余与困难相同。光点连续{LightStay}步没吃到会换地方。有滑格、菱形和第二排。",
            _ => $"血量{InitialHealth}，方向从{InitialL}个涨到{MaxL}个，{LightPointCount}个光点，{HungerSteps}步没吃到掉血，清空{SettleCost}分"
        };
    }
}
