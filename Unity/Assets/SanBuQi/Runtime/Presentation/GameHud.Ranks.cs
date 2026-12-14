using System;
using System.Collections.Generic;
using SanBuQi.Application;
using SanBuQi.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace SanBuQi.Presentation
{
    public sealed partial class GameHud
    {
        private ScrollRect rankScroll;
        private const float RankStride = 72f;
        private Button[] rankButtons;
        private GameObject lastRankSelection;

        public (string, float) RankPosition()
        {
            GameObject focus = ModalOpen ? returnFocus : EventSystem.current?.currentSelectedGameObject;
            return (focus != null ? focus.name : null, rankScroll != null ? rankScroll.verticalNormalizedPosition : 1f);
        }

        public void RestoreRankPosition(string key, float position)
        {
            if (rankScroll == null) return;
            Canvas.ForceUpdateCanvases();
            rankScroll.verticalNormalizedPosition = Mathf.Clamp01(position);
            Button target = Array.Find(rankButtons, button => button.name == key);
            if (target == null && rankButtons.Length > 0) target = rankButtons[0];
            target?.Select();
            RevealRankSelection();
        }

        public void RankKeyboard()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (rankScroll == null || ModalOpen) return;
            if (keyboard != null && keyboard.tabKey.wasPressedThisFrame && rankButtons.Length > 0)
            {
                GameObject focus = EventSystem.current?.currentSelectedGameObject;
                int current = Array.FindIndex(rankButtons, button => button.gameObject == focus);
                int direction = keyboard.shiftKey.isPressed ? -1 : 1;
                if (current < 0 && direction < 0) current = 0;
                rankButtons[(current + direction + rankButtons.Length) % rankButtons.Length].Select();
            }
            RevealRankSelection();
        }

        private void RevealRankSelection()
        {
            GameObject selected = EventSystem.current?.currentSelectedGameObject;
            if (selected == lastRankSelection) return;
            lastRankSelection = selected;
            if (selected == null || !selected.transform.IsChildOf(rankScroll.content)) return;
            var rect = selected.GetComponent<RectTransform>();
            float height = rankScroll.viewport.rect.height;
            float extent = rankScroll.content.rect.height - height;
            if (extent <= 0) return;
            // 按钮动画会把轴心移到中央。以整行定位，让较矮的回放按钮和成绩一起进入视野。
            float buttonTop = -rect.anchoredPosition.y - (1f - rect.pivot.y) * rect.rect.height;
            float top = Mathf.Floor(buttonTop / RankStride) * RankStride;
            float offset = (1 - rankScroll.verticalNormalizedPosition) * extent;
            rankScroll.StopMovement();
            if (top < offset) rankScroll.verticalNormalizedPosition = 1 - top / extent;
            else if (top + RankStride > offset + height)
                rankScroll.verticalNormalizedPosition = 1 - (top + RankStride - height) / extent;
        }

        public void Ranks(string mode, string mapId, string board, string status, IReadOnlyList<RankMap> maps, IReadOnlyList<RankRow> rows,
            Action<string> watch, Action<string, string, string> choose, Action back, Action<bool> period=null, bool weekly=false, bool previous=false,
            WeeklyBoard data=null, MapDefinition mapPreview=null, Action challenge=null, Action history=null, Action rewards=null, Action retry=null)
        {
            menuActive = true;
            SetNavigation(true);
            Landscape(.73f);

            RectTransform plate = Panel(root, TopLeft, 48, 24, 420, 840);

            Art(plate,TopLeft,28,31,39,39,MoonArt.Symbol(Glyph.Cup),Gold);
            TextMeshProUGUI heading = Label(plate, TopLeft, 84, 24, 310, 48, UiText.Get("menu.ranks"), Headline, Ink, TextAlignmentOptions.Left);
            heading.fontStyle = FontStyles.Bold;
            if(period!=null) {
                RankChoice(plate,28,85,170,44,"本周榜",weekly,()=>period(true));
                RankChoice(plate,214,85,170,44,"长期榜",!weekly,()=>period(false));
            }
            RankChoice(plate, 28, 148, 170, 44, UiText.Get("menu.hard"), mode == "hard", () => choose("hard", mapId, board));
            RankChoice(plate, 214, 148, 170, 44, UiText.Get("menu.extreme"), mode == "extreme", () => choose("extreme", mapId, board));
            float mapY = 215f;
            if(weekly) {
                Label(plate,TopLeft,28,218,360,44,mapPreview?.name ?? "本周地图",Title,Ink,TextAlignmentOptions.Left);
                if (mapPreview != null) RankMapPreview(plate, mapPreview);
                if(data!=null) Label(plate,TopLeft,28,455,364,42,DateTimeOffset.FromUnixTimeSeconds(data.ends).ToOffset(TimeSpan.FromHours(8)).ToString("MM/dd HH:mm")+" 北京时间封榜",Caption,Dim,TextAlignmentOptions.Left);
                if(!previous && challenge!=null) RankChoice(plate,28,525,364,54,"挑战本周地图",true,challenge);
                RankChoice(plate,28,600,170,48,previous?"返回本周":"上周结果",previous,history);
                RankChoice(plate,214,600,170,48,"奖励规则",false,rewards);
                RankChoice(plate,28,665,364,48,"刷新榜单",false,retry);
            }
            if (!weekly && maps != null)
                for (int i = 0; i < maps.Count; i++)
                {
                    RankMap map = maps[i];
                    string id = map.Id;
                    RankChoice(plate, 28, mapY, 364, 56, map.Name, map.Id == mapId, () => choose(mode, id, board));
                    mapY += 68f;
                }
            RankChoice(plate, 28, 748, 364, 48, UiText.Get("menu.main"), false, back);

            RectTransform boardPlate = Panel(root, TopLeft, 488, 24, 908, 840);

            string[] boards = { Rankings.Score, Rankings.Steps, Rankings.WindowBoard };
            string[] labels = { "rank.score", "rank.steps", "rank.window" };
            if(weekly) Label(boardPlate,TopLeft,28,20,840,48,(previous?"上周最终榜":"本周得分榜")+"  ·  "+(mode=="hard"?"困难":"极限"),Headline,Ink,TextAlignmentOptions.Left);
            for (int i = 0; !weekly && i < boards.Length; i++)
            {
                string next = boards[i];
                RankChoice(boardPlate, 16 + i * 294, 20, 282, 48, UiText.Get(labels[i]), board == next, () => choose(mode, mapId, next));
            }
            float headY = 84f;
            if (!string.IsNullOrEmpty(status))
            {
                Label(boardPlate, TopLeft, 28, 78, 820, 28, status, Caption, Dim, TextAlignmentOptions.Left);
                headY = 112f;
            }
            bool named = weekly;
            if (rows != null)
                for (int i = 0; i < rows.Count; i++)
                    if (!string.IsNullOrEmpty(rows[i].Name)) { named = true; break; }
            Label(boardPlate, TopLeft, 28, headY, 64, 28, "名次", Caption, Ink, TextAlignmentOptions.Left);
            if (named) Label(boardPlate, TopLeft, 96, headY, 200, 28, "玩家", Caption, Ink, TextAlignmentOptions.Left);
            float firstColumn = named ? 284 : 88;
            float secondColumn = named ? 454 : 314;
            Label(boardPlate, TopLeft, 16 + firstColumn, headY, 160, 28, board == Rankings.Steps ? "步数" : "分数", Caption, Ink, TextAlignmentOptions.Right);
            Label(boardPlate, TopLeft, 16 + secondColumn, headY, 160, 28, board == Rankings.Steps ? "分数" : "步数", Caption, Ink, TextAlignmentOptions.Right);

            Divider(boardPlate, 24, headY + 32, 852);
            if (weekly) Divider(boardPlate, 24, 732, 852);
            float listHeight = (weekly ? 8 : 9) * RankStride;
            if (weekly && data != null)
                Label(boardPlate, TopLeft, 28, 748, 850, 76, data.Summary(previous), Caption, Amber, TextAlignmentOptions.Left);
            RectTransform scroll = new GameObject("RankScroll", typeof(RectTransform), typeof(ScrollRect), typeof(Image)).GetComponent<RectTransform>();
            Place(scroll, boardPlate, TopLeft, 16, headY + 36f, 876, listHeight);
            scroll.GetComponent<Image>().color = Color.clear;
            scroll.GetComponent<Image>().raycastTarget = true;
            ScrollRect scroller = scroll.GetComponent<ScrollRect>();
            rankScroll=scroller;
            scroller.scrollSensitivity = 36;
            scroller.horizontal = false;
            scroller.vertical = true;
            scroller.movementType = ScrollRect.MovementType.Clamped;
            RectTransform viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask)).GetComponent<RectTransform>();
            Place(viewport, scroll, TopLeft, 0, 0, 876, listHeight);
            viewport.GetComponent<Image>().color = Color.white;
            viewport.GetComponent<Mask>().showMaskGraphic = false;
            scroller.viewport = viewport;
            int count = rows == null ? 0 : rows.Count;
            RectTransform content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            Place(content, viewport, TopLeft, 0, 0, 876, Mathf.Max(1, count) * RankStride);
            scroller.content = content;
            if (count * RankStride > listHeight)
            {
                var track = Box(scroll, TopLeft, 866, 0, 4, listHeight, Surface, false);
                track.raycastTarget = false;
                float thumbHeight = Mathf.Max(28, listHeight * listHeight / (count * RankStride));
                var thumb = Box(track.rectTransform, TopLeft, 0, 0, 4, thumbHeight, Accent, false);
                thumb.raycastTarget = false;
                scroller.onValueChanged.AddListener(value => thumb.rectTransform.anchoredPosition =
                    new Vector2(0, (Mathf.Clamp01(value.y) - 1) * (listHeight - thumbHeight)));
            }
            if (count == 0)
            {
                string message = weekly && data == null
                    ? (status != null && status.EndsWith("正在读取", StringComparison.Ordinal) ? "正在读取榜单…" : "周榜需要联网，可切换到长期榜查看本机成绩。")
                    : UiText.Get("rank.empty");
                float middle = listHeight * .45f;
                Art(content, TopLeft, 330, middle - 154, 216, 216, MoonArt.Picture("Orbit.png"), new Color(1,1,1,.7f));
                Art(content, TopLeft, 389, middle - 96, 98, 98, MoonArt.Symbol(Glyph.Cup), Gold);
                Label(content, TopLeft, 18, middle + 74, 840, 42, message, Body, Ink, TextAlignmentOptions.Center);
                if (!weekly || (data != null && !previous))
                {
                    string prompt = weekly ? "挑战本周地图，得分后完成对局即可上榜。" : "完成困难或极限对局后，可在对应地图查看成绩。";
                    Label(content, TopLeft, 18, middle + 124, 840, 34, prompt, Caption, Dim, TextAlignmentOptions.Center);
                }
            }
            Button previousDetail = null;
            Button leftControl = plate.GetComponentInChildren<Button>();
            Button firstControl = boardPlate.GetComponentInChildren<Button>() ?? leftControl;
            for (int i = 0; i < count; i++)
            {
                RankRow row = rows[i];
                string runId = row.RunId;
                string main = board == Rankings.Steps ? row.Steps + " 步" : row.Score + " 分";
                string extra = board == Rankings.Steps ? row.Score + " 分" : row.Steps + " 步";
                Box(content, TopLeft, 8, i * RankStride + 68f, 840, 1, new Color(1f, 1f, 1f, .08f), false).raycastTarget = false;
                bool mine = row.Self || row.Best;
                if (mine)
                    Box(content, TopLeft, 0, i * RankStride, 856, 64, new Color(Amber.r, Amber.g, Amber.b, .11f), false).raycastTarget = false;
                Label(content, TopLeft, 12, i * RankStride, 64, 64, row.Rank.ToString(), Title, mine ? Amber : row.Rank <= 3 ? Gold : Ink, TextAlignmentOptions.MidlineLeft);
                if (named)
                {
                    string displayName = row.Self && row.Name != "你" && row.Name != "你（本机）" ? "你 · " + row.Name : row.Name ?? "";
                    TextMeshProUGUI name = Label(content, TopLeft, 80, i * RankStride, 200, 64, displayName, Body, mine ? Amber : Ink, TextAlignmentOptions.MidlineLeft);
                    name.richText = false;
                    name.enableWordWrapping = false;
                    name.overflowMode = TextOverflowModes.Ellipsis;
                }
                Label(content, TopLeft, firstColumn, i * RankStride, 160, 64, main, Title, Ink, TextAlignmentOptions.MidlineRight);
                Label(content, TopLeft, secondColumn, i * RankStride, 160, 64, extra, Body, Ink, TextAlignmentOptions.MidlineRight);
                if (!named && mine)
                    Label(content, TopLeft, 510, i * RankStride, 146, 64, UiText.Get("rank.best"), Body, Amber, TextAlignmentOptions.MidlineLeft);
                Button detail=AddButton(content,TopLeft,0,i*RankStride,658,64,"",()=>{
                    OpenModal("第 "+row.Rank+" 名");
                    var nickname = ModalLabel(row.Name ?? "本机成绩", 92, Caption);
                    nickname.richText = false;
                    ModalText($"得分 {row.Score}    ·    步数 {row.Steps}", 40);
                    if(row.CanWatch)ModalButton("观看回放",()=>watch(runId));
                    ModalButton("返回榜单",CloseModal,true);
                },false, rowFocus:true);
                detail.name="成绩 "+row.Rank;
                detail.targetGraphic.color=Color.clear;
                // 让上下键逐行移动，向右进入该行回放。每个回放按钮有独立的焦点标识。
                Navigation nav = detail.navigation;
                nav.mode = Navigation.Mode.Explicit;
                nav.selectOnUp = previousDetail ?? firstControl;
                nav.selectOnLeft = leftControl;
                if (previousDetail != null)
                {
                    Navigation above = previousDetail.navigation;
                    above.selectOnDown = detail;
                    previousDetail.navigation = above;
                    if (above.selectOnRight != null)
                    {
                        Navigation adjacent = above.selectOnRight.navigation;
                        adjacent.selectOnDown = detail;
                        above.selectOnRight.navigation = adjacent;
                    }
                }
                if (row.CanWatch)
                {
                    Button replayButton = RankChoice(content, 680, i * RankStride + 12f, 160, 40, UiText.Get("rank.watch"), false, () => watch(runId));
                    replayButton.name = "回放 " + row.Rank;
                    nav.selectOnRight = replayButton;
                    Navigation replayNav = replayButton.navigation;
                    replayNav.mode = Navigation.Mode.Explicit;
                    replayNav.selectOnLeft = detail;
                    replayNav.selectOnUp = nav.selectOnUp;
                    replayButton.navigation = replayNav;
                }
                detail.navigation = nav;
                previousDetail = detail;
            }
            rankButtons=root.GetComponentsInChildren<Button>();
            noticePlate.transform.SetAsLastSibling();
            flash.transform.SetAsLastSibling();
        }

        private void RankMapPreview(RectTransform plate, MapDefinition map)
        {
            float tile = Mathf.Min(340f / map.Width, 168f / map.Height);
            float left = 210 - map.Width * tile * .5f;
            float top = 358 - map.Height * tile * .5f;
            Color path = Color.Lerp(Floor, Accent, .28f);
            for (int y = 0; y < map.Height; y++)
                for (int x = 0; x < map.Width; x++)
                {
                    char cell = map.rows[y][x];
                    if (cell == '#') continue;
                    Color color = cell == 'S' ? Accent : path;
                    Box(plate, TopLeft, left + x * tile, top + y * tile, tile - .7f, tile - .7f, color, false).raycastTarget = false;
                }
        }

        private Button RankChoice(RectTransform parent, float x, float y, float width, float height, string label, bool selected, Action action)
        {
            Button button = AddButton(parent, TopLeft, x, y, width, height, label, action, selected);
            button.name=label;
            UseSize(button.GetComponentInChildren<TextMeshProUGUI>(), Body);
            return button;
        }
    }
}
