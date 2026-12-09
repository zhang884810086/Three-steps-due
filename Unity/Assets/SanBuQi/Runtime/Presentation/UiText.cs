using System.Collections.Generic;

namespace SanBuQi.Presentation
{
    // 菜单和 HUD 共用的文字。键名固定，以后加语言只在这里加表，界面代码不用动。
    public static class UiText
    {
        private static readonly Dictionary<string, string> Chinese = new Dictionary<string, string> {
            ["game.title"] = "三步棋",
            ["menu.intro"] = "穿过棋盘，收集光点。\n方向记满后再拐弯，会被推一格。",
            ["menu.board"] = "棋盘图例",
            ["menu.player"] = "棋子",
            ["menu.light"] = "光点",
            ["menu.corner"] = "转向标记",
            ["menu.push"] = "方向队列",
            ["menu.pushBody"] = "队列已满时，按 ↑ 先向上走，\n再被最亮的箭头向右推。",
            ["menu.controls"] = "方向键选择    Enter 确认    Esc 返回",
            ["menu.best"] = "个人最佳     {0} 分",
            ["menu.start"] = "开始游戏",
            ["menu.difficulty"] = "选择难度",
            ["menu.easy"] = "标准",
            ["menu.hard"] = "困难",
            ["menu.extreme"] = "极限",
            ["menu.easyBody"] = "5 点生命 · 初始 3 格方向队列\n从十张棋盘中随机开局。",
            ["menu.hardBody"] = "3 点生命，方向从 2 记到 3，4 个光点。\n16 步没吃到掉血，清空花费 8 分。\n光点连续 20 步没吃到就会换地方。\n菱形顺着箭头吃，滑格再走一格。\n再转 6 次出第二排，满了会连推两次。",
            ["menu.extremeBody"] = "1 点生命，其余规则与困难相同。\n光点同样 20 步没吃到会换地方。\n第二排、菱形和滑格也与困难相同。",
            ["menu.continue"] = "继续游戏",
            ["menu.replay"] = "观看回放",
            ["menu.ranks"] = "排行榜",
            ["menu.appearance"] = "外观",
            ["appearance.default"] = "默认棋子",
            ["appearance.jade"] = "方玉",
            ["appearance.chalcedony"] = "白玉髓",
            ["appearance.amethyst"] = "紫晶",
            ["appearance.selected"] = "使用中",
            ["appearance.apply"] = "应用外观",
            ["appearance.board"] = "棋盘预览",
            ["appearance.default.detail"] = "青色圆棋 · 柔光轮廓",
            ["appearance.jade.detail"] = "浅青玉 · 温润的圆角方形",
            ["appearance.chalcedony.detail"] = "白玉髓 · 带细层纹的圆角三角",
            ["appearance.amethyst.detail"] = "紫水晶 · 可见细裂纹的六边切面",
            ["menu.settings"] = "设置",
            ["menu.help"] = "玩法",
            ["menu.quit"] = "退出",
            ["tutorial.menu"] = "新手教学",
            ["tutorial.progress"] = "新手教学    {0} / {1}",
            ["tutorial.scoreLabel"] = "本段得分",
            ["tutorial.retry"] = "从头重练",
            ["tutorial.tryKey"] = "跟着高亮提示操作。",
            ["tutorial.move.up"] = "↑  向上",
            ["tutorial.move.down"] = "↓  向下",
            ["tutorial.move.left"] = "←  向左",
            ["tutorial.move.right"] = "→  向右",
            ["tutorial.score"] = "吃光点得分",
            ["tutorial.score.0"] = "点亮起的光点，或按 → 走过去。",
            ["tutorial.score.done"] = "吃到光点，得了 1 分。",
            ["tutorial.turn"] = "转向留下记录",
            ["tutorial.turn.0"] = "再向右直走一格，留意高亮的方向队列。",
            ["tutorial.turn.1"] = "直走时队列保持原样。向上转一次，看看队尾。",
            ["tutorial.turn.done"] = "转向留下了一支新箭头。箭头朝下，表示将来会向下推。",
            ["tutorial.repay"] = "转向时还债",
            ["tutorial.repay.0"] = "队列已满。向右转后，棋子会先向右走，再顺亮箭头向下。",
            ["tutorial.repay.done"] = "先向右走一格，再向下推一格。最早的记录已还掉。",
            ["tutorial.tail"] = "队尾限制转向",
            ["tutorial.tail.0"] = "最右边的箭头朝右。试着向左转。",
            ["tutorial.tail.done"] = "这次转向与最右边的箭头相反，棋子留在原地。",
            ["tutorial.settle"] = "在标记点清空箭头",
            ["tutorial.settle.0"] = "已有 5 分。点亮起的标记，或按 ↓ 走过去。",
            ["tutorial.settle.1"] = "点亮起的按钮，或按 {0}，花 5 分清空箭头。",
            ["tutorial.settle.done"] = "花了 5 分，箭头已清空。\n教学结束，即将返回主菜单。",
            ["menu.back"] = "返回",
            ["menu.main"] = "返回主菜单",
            ["menu.unfinished"] = "还有一局没打完",
            ["menu.unfinishedBody"] = "开新局会丢掉现在这一局，当前分数不会计入最高分。",
            ["menu.abandon"] = "丢掉这局，开新局",
            ["game.pause"] = "暂停  Esc",
            ["game.paused"] = "已暂停",
            ["game.resume"] = "继续",
            ["game.restart"] = "重新开始",
            ["game.restartTitle"] = "丢掉这一局？",
            ["game.restartBody"] = "当前分数不会计入最高分。新的一局会重新随机决定地图。",
            ["game.restartYes"] = "丢掉，重新开始",
            ["game.again"] = "再来一局",
            ["game.ended"] = "对局结束",
            ["game.settle"] = "清空箭头    {0}",
            ["game.warmup"] = "继续换方向，记满箭头",
            ["game.armed"] = "再换方向，可能会被推",
            ["hud.room"] = "当前棋盘",
            ["hud.roomDetails"] = "{0}   ·   已走 {1} 步",
            ["hud.queue"] = "方向队列     {0} / {1}",
            ["hud.queueDual"] = "转向记录     {0} / {1}",
            ["hud.secondQueue"] = "随机记录     {0} / {1}",
            ["game.firstMove"] = "移动一步，记录第一个方向",
            ["game.firstMoveDual"] = "移动一步，先记下转向记录",
            ["game.warmupDual"] = "随机记录会跟着变长。两排都记满后，亮着的都会推你",
            ["game.armedDual"] = "再换方向，两排亮箭头都会推你",
            ["game.secondWaiting"] = "转向记录已满。再转向 {0} 次，出现随机记录",
            ["settings.duplicate"] = "这个键已有用途，原键位已保留。",
            ["hud.health"] = "剩余生命",
            ["hud.hunger"] = "饥饿倒计时",
            ["hud.hungerLeft"] = "还剩 {0} 步",
            ["hud.score"] = "本局得分",
            ["hud.combo"] = "连吃 {0}",
            ["hud.best"] = "个人最佳    {0} 分",
            ["hud.replay"] = "正在播放回放。回放不会改动存档或成绩。",
            ["hud.replayProgress"] = "第 {0} / {1} 步",
            ["menu.replayLine"] = "{0} · {1} 分 · {2} 步",
            ["replay.replaceTitle"] = "盖掉已有回放？",
            ["replay.replaceBody"] = "现在这份是{0}，{1} 分，{2} 步。保存后会被换掉。",
            ["replay.replaceYes"] = "盖掉，保存这一局",
            ["replay.paused"] = "回放已暂停",
            ["replay.pick"] = "回放",
            ["replay.library"] = "选择一局观看。回放不会改动存档或成绩。",
            ["replay.empty"] = "还没有保存的回放。",
            ["replay.row"] = "{0} 分 · {1} 步",
            ["replay.pause"] = "暂停",
            ["replay.resume"] = "继续",
            ["replay.back"] = "退一步",
            ["replay.forward"] = "进一步",
            ["replay.leave"] = "返回回放",
            ["replay.delete"] = "删除",
            ["replay.deleteTitle"] = "删掉这一局？",
            ["replay.deleteYes"] = "删掉",
            ["rank.score"] = "分数最高",
            ["rank.steps"] = "生存步数",
            ["rank.window"] = "1000 步以内",
            ["rank.empty"] = "还没有成绩。",
            ["rank.watch"] = "观看",
            ["rank.best"] = "你的最好",
            ["rank.back"] = "返回排行榜",
            ["hud.canSettle"] = "现在可清空箭头，花 {0} 分。",
            ["hud.keys"] = "方向键  移动         {0}  清空箭头         Esc  暂停",
            ["hud.result"] = "{0}     ·     共走 {1} 步",
            ["hud.newBest"] = "刷新个人最佳",
            ["replay.save"] = "保存回放",
            ["replay.saved"] = "回放已保存。",
            ["replay.speed"] = "回放速度 ×{0}",
            ["replay.ended"] = "回放结束",
            ["replay.again"] = "从头播放",
            ["replay.previousDamage"] = "上一处扣血",
            ["replay.nextDamage"] = "下一处扣血",
            ["replay.damageStep"] = "第 {0} 步扣血",
            ["replay.indexingDamage"] = "正在定位扣血点",
            ["replay.deathReview"] = "回看致死一步",
            ["replay.backToResult"] = "返回结算",
            ["settings.volume"] = "音量",
            ["settings.feedback"] = "晃动和红闪",
            ["settings.windowed"] = "改成窗口",
            ["settings.fullscreen"] = "改成全屏",
            ["settings.themeWarm"] = "改成暖色界面",
            ["settings.themeCool"] = "改成冷色界面",
            ["settings.graphicsCode"] = "改用代码图形",
            ["settings.graphicsSprites"] = "改用界面图集",
            ["settings.keys"] = "选择要更换的键位。方向键始终可用。",
            ["settings.keyNames"] = "上,下,左,右,清空",
            ["settings.save"] = "保存并返回",
            ["settings.rebind"] = "按下新的按键，或按 Esc 取消。",
            // 左栏 {0} 是开局可记录的方向数量。
            ["help.left"] = "每局随机一张地图。吃光点得分，血量归零结束。\n" +
                "方向键或已设定的移动键，按一次走一格。\n" +
                "{1} 清空箭头。Esc 暂停。\n\n" +
                "【箭头怎么出现】\n" +
                "开局第一步会记下方向，顶部出现箭头。\n" +
                "之后继续按同一方向，不增加箭头。\n" +
                "没记满时，每次换方向再加一个箭头。\n" +
                "开局可记 {0} 个方向；记满后再换方向，\n" +
                "通常会被亮着的箭头推一格。\n\n" +
                "【被推时怎么走】\n" +
                "箭头指被推的方向，亮着的先起作用。\n" +
                "先朝你按的方向走一格，\n" +
                "再朝亮箭头指的方向移动一格。\n" +
                "例如亮箭头 ←，按 ↑：\n" +
                "先向上走，再被向左推。\n" +
                "继续按同一方向时，只走一格。\n" +
                "亮箭头 ← 时按 →，只走一格，不会被推。\n" +
                "按最右边箭头的反方向，人物不会动；\n" +
                "如果它同时是亮箭头，就能走一格。\n\n" +
                "滑格会沿原方向再走一格。\n" +
                "困难和极限：记满后再转向 6 次出现第二排，\n" +
                "两排都满时再拐弯会连推两次，清空后重等。",
            // 右栏 {0} 清空花费 {1} 奖励间隔 {2} 未进食次数 {3} 初始血量 {4} 扩容间隔 {5} 最大可记方向数。
            ["help.right"] = "【什么时候能清空箭头】\n" +
                "记下方向时，出发的格子会留下标记。\n" +
                "有箭头时回到任一标记格，\n" +
                "且分数达到 {0} 分，\n" +
                "按清空键花 {0} 分清空所有箭头。\n" +
                "清空后，下一步重新记录方向。\n\n" +
                "【得分】\n" +
                "吃到一个光点得 1 分。\n" +
                "不撞墙时，每吃满 {1} 个光点，\n" +
                "额外得 1 分。没吃到光点也不会中断累计。\n" +
                "每累计吃到 {4} 个光点，\n" +
                "可记录的方向增加一个，最多 {5} 个。\n\n" +
                "【掉血】\n" +
                "撞墙停在原地，扣 1 血；\n" +
                "被推时撞墙，也扣 1 血。\n" +
                "移动或清空后，若连续 {2} 次\n" +
                "都没吃到光点，再扣 1 血。开局有 {3} 血。\n\n" +
                "【困难和极限】\n" +
                "光点连续 20 步没吃到会换地方。\n" +
                "菱形要顺着画出的箭头走进去才吃到。\n" +
                "假箭头不会和真箭头相同。\n" +
                "极限只有 1 点生命，其余与困难相同。"
        };
        public static string Get(string key) => Chinese[key];
        public static string Format(string key, params object[] values) => string.Format(Get(key), values);
    }
}
