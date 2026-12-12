using System;
using System.Collections;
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
        private string weeklyStatus="";
        private int weeklyRequest;
        private bool weeklyBusy;
        private float weeklyRefresh;
        private void SetPeriod(bool weekly) {
            weeklyRequest++;weeklyBusy=false;session.WeeklyTab=weekly;weeklyRefresh=0;RebuildHud();
        }
        private void BuildWeekly() {
            string mode=session.WeeklyMode;
            if(weeklyData==null && session.Weekly!=null) {
                weeklyData=session.Weekly.Cached(mode,session.PreviousWeek);
                if(weeklyData!=null)weeklyStatus="缓存 · "+DateTimeOffset.FromUnixTimeSeconds(weeklyData.fetched).LocalDateTime.ToString("MM/dd HH:mm");
            }
            hud.Ranks(mode,weeklyData?.map,Rankings.Score,session.Weekly==null?"周榜服务尚未连接":weeklyStatus,null,weeklyData?.rows,
                token=>Go(()=>session.WatchWeekly(token,weeklyData.map,mode)),
                (next,map,board)=>{session.WeeklyMode=next;ResetWeekly();},ToMenu,SetPeriod,true,session.PreviousWeek,weeklyData,
                weeklyData==null?null:session.WeeklyMap(weeklyData.map),weeklyData!=null && session.Weekly!=null?(Action)ConfirmWeekly:null,
                ()=>{session.PreviousWeek=!session.PreviousWeek;ResetWeekly();},()=>{
                    hud.OpenModal("周榜奖励");escape=Close;
                    hud.ModalText("困难榜、极限榜分别发奖，可以同时获得。",64);
                    hud.ModalText("第 1 名  20 棋印     第 2–3 名  15 棋印\n第 4–10 名  10 棋印     第 11–100 名  5 棋印",100);
                    hud.ModalButton("返回",Close,true);
                },()=>weeklyRefresh=0);
            hud.RestoreRankPosition(session.RankFocus,session.RankScroll);
        }
        private void ResetWeekly() { weeklyRequest++;weeklyBusy=false;weeklyData=null;weeklyStatus="正在读取";weeklyRefresh=0;RebuildHud(); }
        private async void ReadWeekly() {
            if(session.Weekly==null || weeklyBusy || hud.ModalOpen || Time.unscaledTime<weeklyRefresh) return;
            weeklyBusy=true;int request=++weeklyRequest;
            try {
                await session.Weekly.Flush();
                var result=await session.Weekly.Request("board",session.WeeklyMode,session.PreviousWeek);
                if(this==null || request!=weeklyRequest)return;
                foreach(var row in result.rows) row.CanWatch=row.Self && session.HasWeeklyReplay(row.RunId);
                weeklyData=result;weeklyStatus="更新于 "+DateTime.Now.ToString("HH:mm")+"    周榜棋印 "+result.balance;
            } catch(Exception) { if(this!=null && request==weeklyRequest)weeklyStatus="连接失败，可刷新重试"; }
            if(this==null || request!=weeklyRequest)return;
            weeklyBusy=false;weeklyRefresh=Time.unscaledTime+60;
            if(!hud.ModalOpen)RebuildHud();
        }
        private void ConfirmWeekly() {
            if(!session.HasRun){StartWeekly();return;}
            hud.OpenModal(UiText.Get("menu.unfinished"));escape=Close;
            hud.ModalText(UiText.Get("menu.unfinishedBody"),72);
            hud.ModalButton("保留原局",Close,true);
            hud.ModalButton("放弃原局并参赛",StartWeekly);
        }
        private async void StartWeekly() {
            if(session.Weekly==null)return;
            int request=++weeklyRequest;
            string mode=session.WeeklyMode;
            hud.OpenModal("正在连接周榜");escape=()=>{weeklyRequest++;weeklyBusy=false;Close();};
            hud.ModalButton("取消",escape,true);
            try {
                var data=await session.Weekly.Request("start",mode);
                if(this!=null && request==weeklyRequest)Go(()=>session.StartWeekly(data,mode));
            } catch(Exception) {if(this!=null && request==weeklyRequest){Close();hud.SetNotice("周榜连接失败，请重试");weeklyBusy=false;}}
        }
        private float nextRankCheck;
        private void RefreshRanksView()
        {
            if (Time.unscaledTime < nextRankCheck) return;
            nextRankCheck = Time.unscaledTime + 1f;
            session.RefreshPublicRanks(() =>
            {
                if (this != null && SceneManager.GetActiveScene().name == "Ranks") RebuildHud();
            });
        }

        private async void ShowWeeklyResult(TMPro.TextMeshProUGUI label,GameState state) {
            if(session.Weekly==null){label.text="周榜服务未连接";return;}
            if(session.WeeklyEnd<=DateTimeOffset.UtcNow.ToUnixTimeSeconds()){label.text="本周已封榜 · 长期榜照常结算";return;}
            try {
                string difficulty=Rankings.ModeOf(state);
                session.WeeklyMode=difficulty;
                await session.Weekly.Flush();
                var confirmed=await session.Weekly.Request("board",difficulty);
                if(label==null)return;
                string place=confirmed.personalRank>0?"第 "+confirmed.personalRank+" 名":"暂未上榜";
                label.text=session.Weekly.Pending(session.CurrentRunId)?"成绩待上传 · 联网后重试":$"当周最佳 {confirmed.personalScore} 分   ·   {place}";
            } catch(Exception){if(label!=null)label.text="连接暂不可用 · 稍后进入周榜查看";}
        }
    }
}
