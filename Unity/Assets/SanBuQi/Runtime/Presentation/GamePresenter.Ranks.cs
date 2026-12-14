using System;
using SanBuQi.Application;
using SanBuQi.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SanBuQi.Presentation
{
    public sealed partial class GamePresenter
    {
        private WeeklyBoard weeklyData;
        private string weeklyStatus = "正在读取";
        private int weeklyRequest;
        private bool weeklyBusy, ranksDirty;
        private float weeklyRefresh, nextRankCheck;

        private void SetPeriod(bool weekly)
        {
            if (session.WeeklyTab == weekly) return;
            if (session.PreviousWeek) session.WeeklyMode = session.CurrentWeekMode;
            session.PreviousWeek = false;
            session.WeeklyTab = weekly;
            ResetWeekly(weekly ? "本周榜" : "长期榜");
        }

        private void ToggleHistory()
        {
            if (!session.PreviousWeek) session.CurrentWeekMode = session.WeeklyMode;
            else session.WeeklyMode = session.CurrentWeekMode;
            session.PreviousWeek = !session.PreviousWeek;
            ResetWeekly(session.PreviousWeek ? "返回本周" : "上周结果");
        }

        private void ResetWeekly(string focus)
        {
            weeklyRequest++;
            weeklyBusy = ranksDirty = false;
            weeklyData = null;
            weeklyStatus = "正在读取";
            weeklyRefresh = 0;
            session.FocusWeeklySelf = false;
            session.RankScroll = 1;
            session.RankFocus = focus;
            RebuildHud(false);
        }

        private static string CacheTime(WeeklyBoard data) =>
            DateTimeOffset.FromUnixTimeSeconds(data.fetched).LocalDateTime.ToString("MM/dd HH:mm");

        private void BuildWeekly()
        {
            string mode = session.WeeklyMode;
            if (weeklyData == null && session.Weekly != null)
            {
                weeklyData = session.Weekly.Cached(mode, session.PreviousWeek);
                if (weeklyData != null) weeklyStatus = "缓存 · " + CacheTime(weeklyData);
            }
            WeeklyBoard page = weeklyData;
            MapDefinition map = page == null ? null : session.WeeklyMap(page.map);
            if (page != null)
            {
                try { session.AttachWeeklyReplays(page, mode); }
                catch (Exception) { weeklyStatus += " · 本机回放不可用"; }
            }
            string status = session.Weekly == null ? "周榜服务未连接 · 可查看本机长期榜" : weeklyStatus;
#if SBQ_RANK_PREVIEW
            status = "本机试玩 · " + status;
#endif
            hud.Ranks(mode, page?.map, Rankings.Score, status, null, page?.rows,
                token => Go(() => session.WatchWeekly(token, page.map, mode)),
                (next, id, board) =>
                {
                    if (next == mode) return;
                    session.WeeklyMode = next;
                    ResetWeekly(UiText.Get("menu." + next));
                }, ToMenu, SetPeriod, true, session.PreviousWeek, page, map,
                map != null && session.Weekly != null ? (Action)ConfirmWeekly : null,
                ToggleHistory, ShowRewards, () => weeklyRefresh = 0);
            if (session.FocusWeeklySelf && page != null && !session.PreviousWeek)
            {
                RankRow self = Array.Find(page.rows, row => row.Self);
                if (self != null) session.RankFocus = "成绩 " + self.Rank;
            }
            hud.RestoreRankPosition(session.RankFocus, session.RankScroll);
#if SBQ_RANK_PREVIEW
            if (page != null) Debug.Log($"本机周榜加载完成 · {mode} · {page.map} · {page.rows.Length} 条成绩");
#endif
        }

        private void ShowRewards()
        {
            hud.OpenModal("周榜奖励");
            escape = Close;
            hud.ModalText("每周一北京时间 04:00 封榜。困难、极限分别发奖，可以同时获得。", 82);
            hud.ModalText("第 1 名  20 棋印     第 2–3 名  15 棋印\n第 4–10 名  10 棋印     第 11–100 名  5 棋印", 88);
            hud.ModalText("按最高分排名。同分时步数少的在前，步数也相同时先确认的在前。", 84);
            hud.ModalButton("返回", Close, true);
        }

        private async void ReadWeekly()
        {
            if (session.Weekly == null || weeklyBusy || hud.ModalOpen) return;
            if (ranksDirty) { ranksDirty = false; RebuildHud(); session.FocusWeeklySelf = false; return; }
            if (Time.unscaledTime < weeklyRefresh) return;
            weeklyBusy = true;
            int request = ++weeklyRequest;
            string mode = session.WeeklyMode;
            bool previous = session.PreviousWeek;
            try
            {
                await session.Weekly.Flush();
                if (this == null || request != weeklyRequest) return;
                var result = await session.Weekly.Request("board", mode, previous);
                if (this == null || request != weeklyRequest) return;
                weeklyData = result;
                weeklyStatus = $"更新于 {DateTime.Now:HH:mm}    周榜棋印 {result.balance}";
            }
            catch (Exception)
            {
                if (this == null || request != weeklyRequest) return;
                weeklyData = session.Weekly.Cached(mode, previous);
                weeklyStatus = weeklyData == null ? "连接失败，请刷新重试" : "离线缓存 · " + CacheTime(weeklyData);
            }
            weeklyBusy = false;
            weeklyRefresh = Time.unscaledTime + 60;
            ranksDirty = true;
        }

        private void ConfirmWeekly()
        {
            if (!session.HasRun) { StartWeekly(); return; }
            hud.OpenModal(UiText.Get("menu.unfinished"));
            escape = Close;
            hud.ModalText(UiText.Get("menu.unfinishedBody"), 72);
            hud.ModalButton("保留原局", Close, true);
            hud.ModalButton("放弃原局并参赛", StartWeekly);
        }

        private void CancelWeeklyStart()
        {
            weeklyRequest++;
            weeklyBusy = false;
            if (session.Mode == SessionMode.Finished) EndMenu();
            else Close();
        }

        private async void StartWeekly()
        {
            if (session.Weekly == null) return;
            int request = ++weeklyRequest;
            string mode = session.WeeklyMode;
            hud.OpenModal("正在连接周榜");
            escape = CancelWeeklyStart;
            hud.ModalButton("取消", CancelWeeklyStart, true);
            try
            {
                var data = await session.Weekly.Request("start", mode);
                if (this == null || request != weeklyRequest) return;
                if (weeklyData != null && data.week != weeklyData.week)
                {
                    CancelWeeklyStart();
                    ResetWeekly("本周榜");
                    hud.SetNotice("已跨周，请确认新地图后再挑战。", 4f);
                    return;
                }
                session.StartWeekly(data, mode);
                enabled = false;
                navigate("Game");
            }
            catch (Exception error)
            {
                if (this == null || request != weeklyRequest) return;
                CancelWeeklyStart();
                hud.SetNotice(error is InvalidOperationException ? error.Message : "周榜连接失败，请重试", 4f);
            }
        }

        private void RefreshRanksView()
        {
            if (ranksDirty) { ranksDirty = false; RebuildHud(); return; }
            if (Time.unscaledTime < nextRankCheck) return;
            nextRankCheck = Time.unscaledTime + 1f;
            session.RefreshPublicRanks(() =>
            {
                if (this != null && !session.WeeklyTab && SceneManager.GetActiveScene().name == "Ranks") ranksDirty = true;
            });
        }

        private void ViewWeeklyResult()
        {
            session.ReturnToMenu();
            session.WeeklyTab = session.FocusWeeklySelf = true;
            session.PreviousWeek = false;
            session.RankFocus = "本周榜";
            session.RankScroll = 1;
            navigate("Ranks");
        }

        private async void ShowWeeklyResult(TextMeshProUGUI label, GameState state)
        {
            string difficulty = Rankings.ModeOf(state);
            session.WeeklyMode = difficulty;
            if (session.Weekly == null) { label.text = "周榜服务未连接"; return; }
            if (session.WeeklyEnd <= DateTimeOffset.UtcNow.ToUnixTimeSeconds())
            { label.text = "本周已封榜 · 长期榜照常结算"; return; }
            string runId = session.CurrentRunId;
            try
            {
                await session.Weekly.Flush();
                if (label == null) return;
                if (session.Weekly.Pending(runId)) { label.text = "成绩待上传 · 联网后重试"; return; }
                var confirmed = await session.Weekly.Request("board", difficulty);
                if (label == null) return;
                string place = confirmed.personalRank > 0 ? $"第 {confirmed.personalRank} 名" :
                    confirmed.participated ? "暂未进入前 100" : "暂未上榜";
                label.text = confirmed.ends != session.WeeklyEnd ? "已跨周 · 请查看上周结果" :
                    $"当周最佳 {confirmed.personalScore} 分   ·   {place}";
            }
            catch (Exception) { if (label != null) label.text = "连接暂不可用 · 稍后进入周榜查看"; }
        }
    }
}
