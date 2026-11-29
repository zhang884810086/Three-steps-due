using System.Collections.Generic;
using SanBuQi.Core;

namespace SanBuQi.Application
{
    // 这些名字要和 Steamworks 后台的 API Name 一致。游戏不能自己创建成就。
    public static class Achievements
    {
        public const string Light = "sbq_light";                 // 初光
        public const string Clear = "sbq_clear";                 // 归零
        public const string Bonus = "sbq_bonus";                 // 余光
        public const string Score20 = "sbq_score_20";            // 小成
        public const string Steps100 = "sbq_steps_100";          // 上路
        public const string Thousand = "sbq_thousand";           // 长路
        public const string Second = "sbq_second";               // 双轨
        public const string Hard = "sbq_hard";                   // 险途
        public const string HardScore = "sbq_hard_score";        // 立住
        public const string Extreme = "sbq_extreme";             // 绝境
        public const string ExtremeScore = "sbq_extreme_score";  // 残灯
        public const string ExtremeSteps = "sbq_extreme_steps";  // 独行
        public const string Hard100 = "sbq_hard_100";            // 破阵
        public const string Hard500 = "sbq_hard_500";            // 天才
        public const string Extreme100 = "sbq_extreme_100";      // 绝顶
        public const string Extreme500 = "sbq_extreme_500";      // 人类终极
        public const string Steps2000 = "sbq_steps_2000";        // 旅行者

        public static List<string> Earned(GameState state)
        {
            var earned = new List<string>();
            if (state?.map == null || state.rules == null) return earned;
            if (state.collected >= 1) earned.Add(Light);
            if (state.settles >= 1) earned.Add(Clear);
            if (state.bonus >= 1) earned.Add(Bonus);
            if (state.score >= 20) earned.Add(Score20);
            if (state.steps >= 100) earned.Add(Steps100);
            if (state.steps >= 1000) earned.Add(Thousand);
            if (state.steps >= 2000 && !state.dead) earned.Add(Steps2000);
            if (GameEngine.SecondRowVisible(state)) earned.Add(Second);
            bool ranked = state.map.difficulty == "hard";
            bool extreme = ranked && state.rules.initialHealth <= 1;
            bool hard = ranked && state.rules.initialHealth > 1;
            if (hard && state.steps >= 1) earned.Add(Hard);
            if (hard && state.score >= 30) earned.Add(HardScore);
            if (hard && state.score >= 100) earned.Add(Hard100);
            if (hard && state.score >= 500) earned.Add(Hard500);
            if (extreme && state.steps >= 1) earned.Add(Extreme);
            if (extreme && state.score >= 10) earned.Add(ExtremeScore);
            if (extreme && state.score >= 100) earned.Add(Extreme100);
            if (extreme && state.score >= 500) earned.Add(Extreme500);
            if (extreme && state.steps >= 100) earned.Add(ExtremeSteps);
            return earned;
        }
    }
}
