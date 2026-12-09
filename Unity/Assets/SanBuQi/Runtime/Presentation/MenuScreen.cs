using System;
using System.Collections;
using System.Collections.Generic;
using SanBuQi.Application;
using SanBuQi.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SanBuQi.Presentation
{
    public sealed partial class GameHud
    {
        private static Color Floor = new Color(.16f, .27f, .31f);
        private static Color FloorDeep = new Color(.10f, .18f, .215f);
        private static readonly Color PlayerTint = PieceLooks.DefaultColor;
        private static readonly Color LightTint = new Color(1f, .80f, .38f);

        private RectTransform menuPiece;
        private RectTransform menuPieceGlow;
        private Image menuPieceBody;
        private Image menuPieceLegend;
        private Image menuPushArrow;
        private float menuStride;

        private void BuildTitleScreen(int best, Action start, Action resume, Action replay, string replayLine, Action ranks, Action settings, Action help,
            Action quit, Action tutorial, Action appearance, PieceAppearance pieceAppearance)
        {
            menuActive = true;
            menuPulses.Clear();
            menuPhases.Clear();
            SetNavigation(true);
            Color menuPlate = Color.Lerp(Night, Ink, .18f);
            Image backdrop = Box(canvasRoot, TopLeft, 0, 0, 0, 0, Color.white, false);
            backdrop.sprite = Shapes.Block;
            backdrop.type = Image.Type.Simple;
            backdrop.material = StarSky.UiMaterial;
            Stretch(backdrop.rectTransform);
            backdrop.transform.SetAsFirstSibling();
            backdrop.raycastTarget = false;

            const float plateX = 80f, plateY = 88f, plateW = 700f, plateH = 724f;
            const float edge = 80f, column = 480f;
            menuStage = new GameObject("MenuStage", typeof(RectTransform)).GetComponent<RectTransform>();
            Place(menuStage, root, TopLeft, plateX, plateY, plateW, plateH);
            BuildStage(menuStage, menuPlate);
            SetMenuPiece(pieceAppearance);

            TextMeshProUGUI title = Label(root, TopRight, -edge, plateY + 16, column, 76, UiText.Get("game.title"),
                64, Ink, TextAlignmentOptions.Left);
            title.characterSpacing = 0;
            title.fontStyle = FontStyles.Bold;
            TextMeshProUGUI intro = Label(root, TopRight, -edge, plateY + 100, column, 72, UiText.Get("menu.intro"),
                Body, Ink, TextAlignmentOptions.TopLeft);
            intro.lineSpacing = 16;
            Label(root, TopRight, -edge, plateY + 180, column, 36, UiText.Format("menu.best", best), Body + 2, Ink, TextAlignmentOptions.Left);

            float y = plateY + 236;
            Button first = AddButton(root, TopRight, -edge, y, column, 64,
                UiText.Get(resume != null ? "menu.continue" : "menu.start"), resume ?? start, true);
            UseSize(first.GetComponentInChildren<TextMeshProUGUI>(), Title);
            DressMenuButton(first, column, 64, true, Color.Lerp(Accent, Color.white, .55f));
            menuDefault = first.gameObject;
            first.Select();
            y += 80;
            if (resume != null) y = MenuButton(edge, y, column, 52, UiText.Get("menu.start"), start, false);
            if (tutorial != null) y = MenuButton(edge, y, column, 52, UiText.Get("tutorial.menu"), tutorial, false);
            if (replay != null)
                y = MenuButton(edge, y, column, 52, UiText.Get("menu.replay"), replay, false);
            if (ranks != null)
                y = MenuButton(edge, y, column, 52, UiText.Get("menu.ranks"), ranks, false);
            if (appearance != null)
                MenuButton(edge, y, column, 52, UiText.Get("menu.appearance"), appearance, false);

            const float small = 148f;
            float smallY = plateY + plateH - 44f;
            MenuButton(edge + 2f * (small + 18f), smallY, small, 44, UiText.Get("menu.settings"), settings, false);
            MenuButton(edge + small + 18f, smallY, small, 44, UiText.Get("menu.help"), help, false);
            MenuButton(edge, smallY, small, 44, UiText.Get("menu.quit"), quit, false);
            Label(root, TopRight, -edge, smallY + 52, column, 28, UiText.Get("menu.controls"),
                Caption + 2, Ink, TextAlignmentOptions.Left);

            noticePlate.transform.SetAsLastSibling();
            flash.transform.SetAsLastSibling();
        }

        public void SetMenuPiece(PieceAppearance appearance)
        {
            var look = PieceLooks.Resolve(appearance);
            menuPieceBody.sprite = menuPieceLegend.sprite = look.Sprite;
            menuPieceBody.color = menuPieceLegend.color = look.Tint;
            menuPieceGlow.gameObject.SetActive(!look.Textured);
        }

        private Image replayShown;
        private Image replayIncoming;
        private Material replayShownMaterial;
        private Texture2D replayShownCells;
        private Material replayIncomingMaterial;
        private Texture2D replayIncomingCells;
        private RectTransform replayFrame;
        private RectTransform replayMarker;
        private Coroutine replayBoardMotion;
        private Coroutine replayMarkerMotion;
        private int replayBoardToken;
        private int replayFocus = -1;

        private ScrollRect rankScroll;
        private Button[] rankButtons;
        private float savedRankScroll=1f;
        public (string,float) RankPosition() {
            var focus=EventSystem.current?.currentSelectedGameObject;
            return (focus!=null?focus.name:null,rankScroll!=null?rankScroll.verticalNormalizedPosition:savedRankScroll);
        }
        public void RestoreRankPosition(string key,float position) {
            if(rankScroll==null)return;
            Canvas.ForceUpdateCanvases();
            savedRankScroll=position;
            rankScroll.verticalNormalizedPosition=position;
            var target=Array.Find(rankButtons,b=>b.name==key);
            if(target==null && rankButtons.Length>0)target=rankButtons[0];
            target?.Select();
        }
        public void RankKeyboard() {
            var kb=UnityEngine.InputSystem.Keyboard.current;
            if(kb==null || rankScroll==null || ModalOpen)return;
            var focus=EventSystem.current?.currentSelectedGameObject;
            if(kb.tabKey.wasPressedThisFrame && rankButtons.Length>0) {
                int current=Array.FindIndex(rankButtons,b=>b.gameObject==focus);
                int dir=kb.shiftKey.isPressed?-1:1;
                rankButtons[(current+dir+rankButtons.Length)%rankButtons.Length].Select();
            }
            var selected=EventSystem.current?.currentSelectedGameObject;
            if(selected!=null && selected.transform.IsChildOf(rankScroll.content)) {
                var r=selected.GetComponent<RectTransform>();
                float extent=Mathf.Max(0,rankScroll.content.rect.height-rankScroll.viewport.rect.height);
                float top=-r.anchoredPosition.y;
                float offset=(1-rankScroll.verticalNormalizedPosition)*extent;
                if(extent>0 && selected!=lastRankSelection) {
                    if(top<offset)rankScroll.verticalNormalizedPosition=1-top/extent;
                    else if(top+r.rect.height>offset+rankScroll.viewport.rect.height)
                        rankScroll.verticalNormalizedPosition=1-(top+r.rect.height-rankScroll.viewport.rect.height)/extent;
                }
            }
            lastRankSelection=selected;
        }
        private GameObject lastRankSelection;
        public void Ranks(string mode, string mapId, string board, string status, IReadOnlyList<RankMap> maps, IReadOnlyList<RankRow> rows,
            Action<string> watch, Action<string, string, string> choose, Action back, Action<bool> period=null, bool weekly=false, bool previous=false,
            WeeklyBoard data=null, MapDefinition mapPreview=null, Action challenge=null, Action history=null, Action rewards=null, Action retry=null)
        {
            menuActive = true;
            SetNavigation(true);
            Image backdrop = Box(canvasRoot, TopLeft, 0, 0, 0, 0, Color.white, false);
            backdrop.sprite = Shapes.Block;
            backdrop.material = StarSky.UiMaterial;
            backdrop.type = Image.Type.Simple;
            Stretch(backdrop.rectTransform);
            backdrop.transform.SetAsFirstSibling();
            backdrop.raycastTarget = false;

            RectTransform plate = Panel(root, TopLeft, 48, 36, 420, 828);
            Image plateImage = plate.GetComponent<Image>();
            plateImage.sprite = VerticalShade();
            plateImage.type = Image.Type.Simple;
            plateImage.color = new Color(.05f, .07f, .11f, .94f);
            TextMeshProUGUI heading = Label(plate, TopLeft, 28, 24, 360, 48, UiText.Get("menu.ranks"), Headline, Ink, TextAlignmentOptions.Left);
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
                if(mapPreview!=null) {
                    float tile=Mathf.Min(320f/mapPreview.Width,168f/mapPreview.Height);
                    for(int y=0;y<mapPreview.Height;y++)
                        for(int x=0;x<mapPreview.Width;x++)
                            if(mapPreview.rows[y][x]!='#') Box(plate,TopLeft,34+x*tile,274+y*tile,tile-.4f,tile-.4f,FloorDeep,false).raycastTarget=false;
                }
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
            Image boardImage = boardPlate.GetComponent<Image>();
            boardImage.sprite = VerticalShade();
            boardImage.type = Image.Type.Simple;
            boardImage.color = new Color(.05f, .07f, .11f, .92f);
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
            bool named = false;
            if (rows != null)
                for (int i = 0; i < rows.Count; i++)
                    if (!string.IsNullOrEmpty(rows[i].Name)) { named = true; break; }
            Label(boardPlate, TopLeft, 28, headY, 64, 28, "名次", Caption, Ink, TextAlignmentOptions.Left);
            if (named) Label(boardPlate, TopLeft, 96, headY, 200, 28, "玩家", Caption, Ink, TextAlignmentOptions.Left);
            Label(boardPlate, TopLeft, named ? 300 : 104, headY, 180, 28, board == Rankings.Steps ? "步数" : "分数", Caption, Ink, TextAlignmentOptions.Left);
            Label(boardPlate, TopLeft, named ? 470 : 330, headY, 140, 28, board == Rankings.Steps ? "分数" : "步数", Caption, Ink, TextAlignmentOptions.Left);

            float listHeight = (weekly?667f:756f) - headY;
            if(weekly && data!=null) {
                RankRow self=Array.Find(data.rows,r=>r.Self);
                string summary=self==null?(data.participated?"已参赛 · 暂未进入前 100":"本榜暂无个人成绩"):
                    $"你  第 {self.Rank} 名   ·   {self.Score} 分";
                if(previous) {
                    int sum=0;
                    foreach(var a in data.awards) {sum+=a.amount;summary+="   "+(a.mode=="hard"?"困难":"极限")+(a.rank>0?$" #{a.rank} +{a.amount}":" 未获奖");}
                    summary+="   合计 "+sum+" 棋印";
                } else if(self!=null) {
                    int r=self.Rank;
                    summary+="   ·   当前奖励 "+(r==1?20:r<=3?15:r<=10?10:5)+" 棋印";
                    if(r>1) {
                        int target=r<=3?1:r<=10?3:10;
                        summary+=$"   ·   第 {target} 名 {data.rows[target-1].Score} 分";
                    }
                }
                Label(boardPlate,TopLeft,28,752,850,68,summary,Body,Amber,TextAlignmentOptions.Left);
            }
            RectTransform scroll = new GameObject("RankScroll", typeof(RectTransform), typeof(ScrollRect), typeof(Image)).GetComponent<RectTransform>();
            Place(scroll, boardPlate, TopLeft, 16, headY + 36f, 876, listHeight);
            scroll.GetComponent<Image>().color = Color.clear;
            scroll.GetComponent<Image>().raycastTarget = true;
            ScrollRect scroller = scroll.GetComponent<ScrollRect>();
            rankScroll=scroller;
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
            Place(content, viewport, TopLeft, 0, 0, 876, Mathf.Max(72f, count * 72f));
            scroller.content = content;
            if (count == 0)
                Label(content, TopLeft, 12, 16, 800, 40, UiText.Get("rank.empty"), Body, Ink, TextAlignmentOptions.Left);
            for (int i = 0; i < count; i++)
            {
                RankRow row = rows[i];
                string runId = row.RunId;
                string main = board == Rankings.Steps ? row.Steps + " 步" : row.Score + " 分";
                string extra = board == Rankings.Steps ? row.Score + " 分" : row.Steps + " 步";
                Box(content, TopLeft, 8, i * 72f + 68f, 840, 1, new Color(1f, 1f, 1f, .08f), false).raycastTarget = false;
                bool mine = row.Self || row.Best;
                Label(content, TopLeft, 12, i * 72f, 64, 64, row.Rank.ToString(), Title, mine ? Amber : Ink, TextAlignmentOptions.MidlineLeft);
                if (named)
                {
                    TextMeshProUGUI name = Label(content, TopLeft, 80, i * 72f, 200, 64, row.Name ?? "", Body, mine ? Amber : Ink, TextAlignmentOptions.MidlineLeft);
                    name.richText = false;
                    name.enableWordWrapping = false;
                    name.overflowMode = TextOverflowModes.Ellipsis;
                }
                Label(content, TopLeft, named ? 284 : 88, i * 72f, 170, 64, main, Title, Ink, TextAlignmentOptions.MidlineLeft);
                Label(content, TopLeft, named ? 454 : 314, i * 72f, 140, 64, extra, Body, Ink, TextAlignmentOptions.MidlineLeft);
                if (!named && mine)
                    Label(content, TopLeft, 500, i * 72f, 150, 64, UiText.Get("rank.best"), Body, Amber, TextAlignmentOptions.MidlineLeft);
                Button detail=AddButton(content,TopLeft,8,i*72f,650,64,"",()=>{
                    OpenModal("第 "+row.Rank+" 名");
                    string nickname=(row.Name??"本机成绩").Replace("<","＜");
                    ModalText(nickname+"    "+row.Score+" 分    "+row.Steps+" 步",80);
                    if(row.CanWatch)ModalButton("观看回放",()=>watch(runId));
                    ModalButton("返回榜单",CloseModal,true);
                },false);
                detail.name="成绩 "+row.Rank;
                detail.targetGraphic.color=Color.clear;
                if (row.CanWatch)
                    RankChoice(content, 680, i * 72f + 12f, 160, 40, UiText.Get("rank.watch"), false, () => watch(runId));
            }
            rankButtons=root.GetComponentsInChildren<Button>();
            noticePlate.transform.SetAsLastSibling();
            flash.transform.SetAsLastSibling();
        }

        private void RankChoice(RectTransform parent, float x, float y, float width, float height, string label, bool selected, Action action)
        {
            Button button = AddButton(parent, TopLeft, x, y, width, height, label, action, selected);
            button.name=label;
            UseSize(button.GetComponentInChildren<TextMeshProUGUI>(), Body);
            DressMenuButton(button, width, height, selected, selected ? Amber : Accent);
        }

        public void ReplayLibrary(IReadOnlyList<ReplayPick> picks, Action<int> play, Action<int> remove, Action back)
        {
            menuActive = true;
            SetNavigation(true);
            ReleaseReplayPlates();
            replayFocus = -1;

            const float margin = 40f;
            const float column = 400f;
            const float rowH = 72f;
            TextMeshProUGUI title = Label(root, TopLeft, margin, margin, column, 48, UiText.Get("replay.pick"), Headline, Ink, TextAlignmentOptions.Left);
            title.fontStyle = FontStyles.Bold;
            TextMeshProUGUI library = Label(root, TopLeft, margin, 96, column, 72, UiText.Get("replay.library"), Body, Ink, TextAlignmentOptions.TopLeft);
            library.overflowMode = TextOverflowModes.Overflow;

            int count = picks == null ? 0 : picks.Count;
            RectTransform scroll = new GameObject("ReplayScroll", typeof(RectTransform), typeof(ScrollRect), typeof(Image)).GetComponent<RectTransform>();
            Place(scroll, root, TopLeft, margin, 184, column, 612);
            Image scrollImage = scroll.GetComponent<Image>();
            scrollImage.color = Color.clear;
            scrollImage.raycastTarget = true;
            ScrollRect scroller = scroll.GetComponent<ScrollRect>();
            scroller.horizontal = false;
            scroller.vertical = true;
            scroller.movementType = ScrollRect.MovementType.Clamped;
            scroller.scrollSensitivity = 28f;

            RectTransform viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask)).GetComponent<RectTransform>();
            Place(viewport, scroll, TopLeft, 0, 0, column, 612);
            viewport.GetComponent<Image>().color = Color.white;
            viewport.GetComponent<Mask>().showMaskGraphic = false;
            scroller.viewport = viewport;

            RectTransform content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            Place(content, viewport, TopLeft, 0, 0, column, Mathf.Max(rowH, count * rowH));
            scroller.content = content;

            replayFrame = new GameObject("ReplayFrame", typeof(RectTransform)).GetComponent<RectTransform>();
            Place(replayFrame, root, TopLeft, 468, 36, 932, 828);
            replayShown = MakeReplayPlate(replayFrame);
            replayIncoming = MakeReplayPlate(replayFrame);
            replayIncoming.gameObject.SetActive(false);
            TextMeshProUGUI empty = Label(root, TopLeft, 468, 400, 932, 40, UiText.Get("replay.empty"), Body, Ink, TextAlignmentOptions.Center);
            empty.gameObject.SetActive(count == 0);

            Button first = null;
            for (int i = 0; i < count; i++)
            {
                ReplayPick pick = picks[i];
                int index = pick.Index;
                int row = i;
                Button rowButton = MakeReplayRow(content, row * rowH, column, rowH, pick, () => play(index), () => remove(index));
                CanvasGroup group = rowButton.gameObject.AddComponent<CanvasGroup>();
                float delay = (i < 6 ? i : 6) * .032f;
                StartCoroutine(FadeReplayRow(group, delay));
                var signal = rowButton.gameObject.AddComponent<ReplayRowSignal>();
                signal.Focus = () => FocusReplay(pick.Map, row, false);
                if (i == 0) first = rowButton;
            }
            if (count > 0)
            {
                replayMarker = Place(new GameObject("Marker", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>(),
                    content, TopLeft, 0, rowH - 2f, column, 2f);
                DressDivider(replayMarker.GetComponent<Image>(), new Color(.92f, .66f, .32f, 1f));
                replayMarker.SetAsLastSibling();
            }

            Button leave = MakeReplayRow(root, 816, column, 44, null, back, null);
            TextMeshProUGUI leaveLabel = leave.GetComponentInChildren<TextMeshProUGUI>();
            leaveLabel.text = UiText.Get("menu.main");
            leaveLabel.alignment = TextAlignmentOptions.MidlineLeft;
            if (count == 0) leave.Select();
            else
            {
                FocusReplay(picks[0].Map, 0, true);
                first.Select();
            }
            menuDefault = (count == 0 ? leave : first).gameObject;
            noticePlate.transform.SetAsLastSibling();
            flash.transform.SetAsLastSibling();
        }

        private Button MakeReplayRow(RectTransform parent, float y, float width, float height, ReplayPick pick, Action action, Action remove)
        {
            float playWidth = remove == null ? width : width - 96f;
            Image hit = Box(parent, TopLeft, pick == null ? 40f : 0f, y, playWidth, height, Color.clear, false);
            hit.sprite = Shapes.Block;
            hit.color = Color.clear;
            hit.raycastTarget = true;
            Button button = hit.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.Automatic };
            button.onClick.AddListener(() => action());
            button.gameObject.AddComponent<ButtonSpring>();
            if (pick != null)
            {
                TextMeshProUGUI name = Label(hit.rectTransform, TopLeft, 8, 0, 130, height, pick.MapName, Body, Ink, TextAlignmentOptions.MidlineLeft);
                name.enableWordWrapping = false;
                name.overflowMode = TextOverflowModes.Ellipsis;
                TextMeshProUGUI score = Label(hit.rectTransform, TopLeft, 138, 0, playWidth - 150, height, UiText.Format("replay.row", pick.Score, pick.Steps),
                    Body, Ink, TextAlignmentOptions.MidlineRight);
                score.enableWordWrapping = false;
                score.overflowMode = TextOverflowModes.Ellipsis;
                DressDivider(Box(hit.rectTransform, TopLeft, 0, height - 2f, playWidth, 2f, Color.white, false), new Color(Ink.r, Ink.g, Ink.b, .28f));
                if (remove != null)
                {
                    Image erase = Box(parent, TopLeft, width - 88f, y + 16f, 80f, height - 32f, Color.clear, false);
                    erase.sprite = Shapes.Block;
                    erase.color = Color.clear;
                    Button drop = erase.gameObject.AddComponent<Button>();
                    drop.targetGraphic = erase;
                    drop.transition = Selectable.Transition.None;
                    drop.navigation = new Navigation { mode = Navigation.Mode.Automatic };
                    drop.onClick.AddListener(() => remove());
                    drop.gameObject.AddComponent<ButtonSpring>();
                    Label(erase.rectTransform, TopLeft, 0, 0, 80f, height - 32f, UiText.Get("replay.delete"), Body, Ink, TextAlignmentOptions.Center);
                }
            }
            else
            {
                DressDivider(Box(hit.rectTransform, TopLeft, 0, 0, width, 2f, Color.white, false), new Color(Ink.r, Ink.g, Ink.b, .28f));
                Label(hit.rectTransform, TopLeft, 8, 0, width - 16, height, "", Body, Ink, TextAlignmentOptions.MidlineLeft);
            }
            return button;
        }

        private static void DressDivider(Image line, Color color)
        {
            Sprite divider = UiSprites.Get("elements", "divider");
            if (divider != null) line.sprite = divider;
            line.type = Image.Type.Simple;
            line.color = color;
            line.raycastTarget = false;
        }

        private Image MakeReplayPlate(RectTransform parent)
        {
            Image image = new GameObject("Plate", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            image.rectTransform.SetParent(parent, false);
            Stretch(image.rectTransform);
            image.sprite = Shapes.Block;
            image.type = Image.Type.Simple;
            image.color = Color.white;
            image.raycastTarget = false;
            image.gameObject.SetActive(false);
            return image;
        }

        private void FocusReplay(MapDefinition map, int row, bool instant)
        {
            if (row == replayFocus) return;
            bool first = replayFocus < 0;
            replayFocus = row;
            MoveReplayMarker(row, instant || first);
            ShowReplayBoard(map, first);
        }

        private void MoveReplayMarker(int row, bool instant)
        {
            if (replayMarker == null) return;
            float target = -((row + 1) * 72f - 2f);
            if (replayMarkerMotion != null) StopCoroutine(replayMarkerMotion);
            if (instant)
            {
                replayMarker.anchoredPosition = new Vector2(0f, target);
                return;
            }
            replayMarkerMotion = StartCoroutine(GlideReplayMarker(target));
        }

        private IEnumerator GlideReplayMarker(float target)
        {
            float from = replayMarker.anchoredPosition.y;
            float start = Time.unscaledTime;
            const float duration = .16f;
            while (Time.unscaledTime - start < duration)
            {
                if (replayMarker == null) yield break;
                float t = Motion.Ease((Time.unscaledTime - start) / duration);
                replayMarker.anchoredPosition = new Vector2(0f, Mathf.Lerp(from, target, t));
                yield return null;
            }
            if (replayMarker != null) replayMarker.anchoredPosition = new Vector2(0f, target);
        }

        private void ShowReplayBoard(MapDefinition map, bool scan)
        {
            if (map == null || replayShown == null || replayFrame == null) return;
            FitReplayFrame(map);
            int token = ++replayBoardToken;
            if (replayBoardMotion != null) StopCoroutine(replayBoardMotion);
            if (replayIncomingMaterial != null) SettleIncomingPlate();
            else if (replayShownMaterial != null) replayShownMaterial.SetFloat("_Progress", 1f);

            Texture2D cells = new Texture2D(map.Width, map.Height, TextureFormat.RGBA32, false)
            {
                name = "SanBuQi.ReplayCells",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            BoardSurface.WriteCells(cells, map);
            Material material = BoardSurface.CreateMaterial(map, MapLook.For(map.id), cells);
            if (material == null)
            {
                Destroy(cells);
                return;
            }
            material.SetFloat("_Mode", 0f);
            material.SetFloat("_Opacity", 1f);

            if (replayShownMaterial == null)
            {
                AssignPlate(replayShown, ref replayShownMaterial, ref replayShownCells, material, cells);
                replayShown.gameObject.SetActive(true);
                if (!scan)
                {
                    material.SetFloat("_Progress", 1f);
                    return;
                }
                material.SetFloat("_Progress", 0f);
                replayBoardMotion = StartCoroutine(ScanReplayBoard(material, token));
                return;
            }

            material.SetFloat("_Progress", 1f);
            material.SetFloat("_Opacity", 0f);
            AssignPlate(replayIncoming, ref replayIncomingMaterial, ref replayIncomingCells, material, cells);
            replayIncoming.gameObject.SetActive(true);
            replayBoardMotion = StartCoroutine(CrossfadeReplayBoard(token));
        }

        private void FitReplayFrame(MapDefinition map)
        {
            float unitsW = map.Width + 2f + BoardSurface.Lip * 2f;
            float unitsH = map.Height + 2f + BoardSurface.Lip * 2f;
            const float frameW = 932f, frameH = 828f;
            float width = frameW;
            float height = width * unitsH / unitsW;
            if (height > frameH)
            {
                height = frameH;
                width = height * unitsW / unitsH;
            }
            Place(replayFrame, root, TopLeft, 468f + (frameW - width) * .5f, 36f + (frameH - height) * .5f, width, height);
        }

        private IEnumerator ScanReplayBoard(Material material, int token)
        {
            float start = Time.unscaledTime;
            const float duration = .62f;
            while (Time.unscaledTime - start < duration)
            {
                if (token != replayBoardToken || material == null) yield break;
                float u = Mathf.Clamp01((Time.unscaledTime - start) / duration);
                float eased = 1f - (1f - u) * (1f - u) * (1f - u);
                material.SetFloat("_Progress", eased);
                yield return null;
            }
            if (token == replayBoardToken && material != null) material.SetFloat("_Progress", 1f);
        }

        private IEnumerator CrossfadeReplayBoard(int token)
        {
            float start = Time.unscaledTime;
            const float duration = .18f;
            while (Time.unscaledTime - start < duration)
            {
                if (token != replayBoardToken) yield break;
                float u = Mathf.Clamp01((Time.unscaledTime - start) / duration);
                float eased = 1f - (1f - u) * (1f - u) * (1f - u);
                if (replayIncomingMaterial != null) replayIncomingMaterial.SetFloat("_Opacity", eased);
                if (replayShownMaterial != null) replayShownMaterial.SetFloat("_Opacity", 1f - eased);
                yield return null;
            }
            if (token != replayBoardToken) yield break;
            SettleIncomingPlate();
        }

        private void SettleIncomingPlate()
        {
            if (replayIncomingMaterial == null) return;
            ReleasePlate(ref replayShownMaterial, ref replayShownCells, replayShown);
            replayShownMaterial = replayIncomingMaterial;
            replayShownCells = replayIncomingCells;
            replayIncomingMaterial = null;
            replayIncomingCells = null;
            if (replayShown != null)
            {
                replayShown.material = replayShownMaterial;
                replayShown.gameObject.SetActive(true);
            }
            if (replayShownMaterial != null) replayShownMaterial.SetFloat("_Opacity", 1f);
            if (replayIncoming != null)
            {
                replayIncoming.material = null;
                replayIncoming.gameObject.SetActive(false);
            }
        }

        private static void AssignPlate(Image image, ref Material slot, ref Texture2D cells, Material material, Texture2D nextCells)
        {
            ReleasePlate(ref slot, ref cells, image);
            slot = material;
            cells = nextCells;
            if (image != null) image.material = material;
        }

        private static void ReleasePlate(ref Material material, ref Texture2D cells, Image image)
        {
            if (image != null && material != null && image.material == material) image.material = null;
            if (material != null) Destroy(material);
            if (cells != null) Destroy(cells);
            material = null;
            cells = null;
        }

        private void ReleaseReplayPlates()
        {
            if (replayBoardMotion != null) StopCoroutine(replayBoardMotion);
            replayBoardMotion = null;
            ReleasePlate(ref replayShownMaterial, ref replayShownCells, replayShown);
            ReleasePlate(ref replayIncomingMaterial, ref replayIncomingCells, replayIncoming);
        }

        private IEnumerator FadeReplayRow(CanvasGroup group, float delay)
        {
            group.alpha = 0f;
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            float start = Time.unscaledTime;
            const float duration = .14f;
            while (Time.unscaledTime - start < duration)
            {
                if (group == null) yield break;
                float u = Mathf.Clamp01((Time.unscaledTime - start) / duration);
                group.alpha = 1f - (1f - u) * (1f - u) * (1f - u);
                yield return null;
            }
            if (group != null) group.alpha = 1f;
        }

        private static Sprite verticalShade;
        private static Sprite tileShade;

        private static Sprite VerticalShade()
        {
            if (verticalShade != null) return verticalShade;
            const int width = 8, height = 64;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "SanBuQi.VerticalShade",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float t = y / (height - 1f);
                float lit = Mathf.Lerp(.58f, 1f, t * t);
                byte value = (byte)Mathf.RoundToInt(lit * 255f);
                for (int x = 0; x < width; x++) pixels[y * width + x] = new Color32(value, value, value, 255);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            verticalShade = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(.5f, .5f), 100);
            verticalShade.name = texture.name;
            return verticalShade;
        }

        // 格子只在顶上留一层浅光，深浅两色的方向一致。
        private static Sprite TileShade()
        {
            if (tileShade != null) return tileShade;
            const int width = 8, height = 64;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "SanBuQi.TileShade",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float t = y / (height - 1f);
                float lit = Mathf.Lerp(.9f, 1f, t);
                byte value = (byte)Mathf.RoundToInt(lit * 255f);
                for (int x = 0; x < width; x++) pixels[y * width + x] = new Color32(value, value, value, 255);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            tileShade = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(.5f, .5f), 100);
            tileShade.name = texture.name;
            return tileShade;
        }

        private void BuildStage(RectTransform stage, Color plateColor)
        {
            RectTransform plate = Panel(stage, TopLeft, 0, 0, 700, 724);
            Image plateImage = plate.GetComponent<Image>();
            plateImage.sprite = VerticalShade();
            plateImage.type = Image.Type.Simple;
            plateImage.color = Color.Lerp(plateColor, new Color(.05f, .07f, .11f), .45f);
            plateImage.raycastTarget = false;
            Box(stage, TopLeft, 22, 16, 656, 2, new Color(Ink.r, Ink.g, Ink.b, .40f), false).raycastTarget = false;
            Label(stage, TopLeft, 28, 28, 120, 28, UiText.Get("menu.board"), Body + 2, Ink, TextAlignmentOptions.Left);
            menuPieceLegend = Legend(stage, 250, Shapes.Disc, PlayerTint, UiText.Get("menu.player"));
            Legend(stage, 380, Shapes.Disc, LightTint, UiText.Get("menu.light"));
            Legend(stage, 510, Shapes.Frame, Accent, UiText.Get("menu.corner"));
            var bits = new List<MapBit>();
            string[] rows = {
                "  ######  ",
                " ######## ",
                "####L#####",
                "## P##L ##",
                "##### C###",
                " ######## ",
                "  ######  "
            };
            const float cell = 46f;
            const float gap = 6f;
            menuStride = cell + gap;
            float span = rows[0].Length * cell + (rows[0].Length - 1) * gap;
            float originX = (700f - span) * .5f;
            float originY = 84f;

            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < rows[y].Length; x++)
                {
                    char kind = rows[y][x];
                    if (kind == ' ') continue;
                    float left = originX + x * menuStride;
                    float top = originY + y * menuStride;
                    bool deep = (x + y) % 2 == 0;
                    Color tileLight = new Color(.64f, .58f, .50f);
                    Color tileDark = new Color(.30f, .25f, .20f);
                    Image tile = Icon(stage, TopLeft, left + 1f, top + 1f, cell - 2f, cell - 2f, TileShade(), deep ? tileDark : tileLight);
                    tile.type = Image.Type.Simple;
                    tile.raycastTarget = false;
                    Track(bits, tile, x, y, true, rows.Length);
                    if (kind == 'P') Marker(stage, left, top, cell, PlayerTint, true, bits, x, y, true, rows.Length);
                    else if (kind == 'L') Marker(stage, left, top, cell, LightTint, false, bits, x, y, true, rows.Length);
                    else if (kind == 'C')
                    {
                        Image corner = Icon(stage, TopLeft, left + 5, top + 5, cell - 10, cell - 10, Shapes.Frame, Accent);
                        corner.raycastTarget = false;
                        Track(bits, corner, x, y, true, rows.Length);
                    }
                }

            float centerX = originX + 3 * menuStride + cell * .5f;
            float centerY = originY + 2 * menuStride + cell * .5f;
            PathArrow(stage, centerX, centerY + menuStride * .5f, 0f, PlayerTint, bits, true, rows.Length);
            menuPushArrow = PathArrow(stage, centerX + menuStride * .5f, centerY, -90f, Amber, bits, true, rows.Length);

            float gridHeight = rows.Length * cell + (rows.Length - 1) * gap;
            Image line = Box(stage, TopLeft, originX, originY, span, 3, Amber, false);
            line.raycastTarget = false;
            menuMapReady = false;
            StartCoroutine(IntroduceMenuMap(bits, true, line, originY, gridHeight));

            DrawDebt(stage, originX, originY + gridHeight + 28, span);
        }

        private Image PathArrow(RectTransform stage, float x, float y, float angle, Color tint,
            List<MapBit> bits, bool reveal, int rows)
        {
            Image arrow = Icon(stage, TopLeft, x - 11, y - 11, 22, 22, Shapes.Arrow, tint);
            arrow.raycastTarget = false;
            Track(bits, arrow, 3, 3, reveal, rows);
            arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
            return arrow;
        }

        private Image Legend(RectTransform stage, float x, Sprite sprite, Color color, string caption)
        {
            Image icon = Icon(stage, TopLeft, x, 34, 16, 16, sprite, color);
            icon.raycastTarget = false;
            icon.preserveAspect = true;
            Label(stage, TopLeft, x + 22, 26, 120, 32, caption, Body, Ink, TextAlignmentOptions.Left);
            return icon;
        }

        private sealed class MapBit
        {
            public RectTransform rect;
            public Vector2 home;
            public float delay;
            public float from;
            public float gate;
        }

        private void Track(List<MapBit> bits, Image image, int x, int y, bool reveal, int rows)
        {
            RectTransform rect = image.rectTransform;
            Motion.CenterPivot(rect);
            rect.localScale = Vector3.zero;
            bits.Add(new MapBit
            {
                rect = rect,
                home = rect.anchoredPosition,
                delay = (x + y) * .04f,
                from = reveal ? 0f : (x + y) % 2 == 0 ? -14f : 14f,
                gate = rows <= 1 ? 0f : y / (rows - 1f) * .72f
            });
        }

        // 交错：格子从左右滑入。揭示：一条亮线自上而下扫过。都按时间缓动，不回弹。
        private IEnumerator IntroduceMenuMap(List<MapBit> bits, bool reveal, Image line, float gridTop, float gridHeight)
        {
            yield return null;
            float start = Time.unscaledTime;
            const float duration = 1.05f;
            while (Time.unscaledTime - start < duration)
            {
                float elapsed = Time.unscaledTime - start;
                float sweep = Motion.Ease(elapsed / .8f);
                if (line != null)
                {
                    Vector2 position = line.rectTransform.anchoredPosition;
                    position.y = -(gridTop + sweep * gridHeight);
                    line.rectTransform.anchoredPosition = position;
                    Color color = line.color;
                    color.a = sweep < .88f ? 1f : 1f - (sweep - .88f) / .12f;
                    line.color = color;
                }
                foreach (MapBit bit in bits)
                {
                    if (bit.rect == null) continue;
                    float local = reveal
                        ? Mathf.InverseLerp(bit.gate, bit.gate + .28f, sweep)
                        : Mathf.InverseLerp(bit.delay, bit.delay + .34f, elapsed);
                    float progress = Motion.Ease(local);
                    bit.rect.anchoredPosition = bit.home + new Vector2(bit.from * (1f - progress), 0f);
                    bit.rect.localScale = new Vector3(progress, progress, 1f);
                }
                yield return null;
            }
            foreach (MapBit bit in bits)
            {
                if (bit.rect == null) continue;
                bit.rect.anchoredPosition = bit.home;
                bit.rect.localScale = Vector3.one;
            }
            if (line != null) Destroy(line.gameObject);
            menuMapReady = true;
            if (menuPiece != null) StartCoroutine(PlaySample());
        }

        private IEnumerator PlaySample()
        {
            Vector2 pieceHome = menuPiece.anchoredPosition;
            Vector2 glowHome = menuPieceGlow.anchoredPosition;
            Vector2 up = new Vector2(0f, menuStride);
            Vector2 right = up + new Vector2(menuStride, 0f);
            yield return MovePiece(pieceHome, glowHome, Vector2.zero, up, .42f);
            yield return new WaitForSecondsRealtime(.1f);
            if (menuPushArrow != null) menuPushArrow.color = Color.white;
            yield return MovePiece(pieceHome, glowHome, up, right, .42f);
            if (menuPushArrow != null) menuPushArrow.color = Amber;
        }

        private IEnumerator MovePiece(Vector2 pieceHome, Vector2 glowHome, Vector2 from, Vector2 to, float duration)
        {
            float start = Time.unscaledTime;
            while (Time.unscaledTime - start < duration)
            {
                if (menuPiece == null) yield break;
                float progress = Motion.Ease((Time.unscaledTime - start) / duration);
                Vector2 delta = Vector2.Lerp(from, to, progress);
                menuPiece.anchoredPosition = pieceHome + delta;
                menuPieceGlow.anchoredPosition = glowHome + delta;
                yield return null;
            }
            if (menuPiece == null) yield break;
            menuPiece.anchoredPosition = pieceHome + to;
            menuPieceGlow.anchoredPosition = glowHome + to;
        }

        private void Marker(RectTransform stage, float left, float top, float cell, Color color, bool player,
            List<MapBit> bits, int x, int y, bool reveal, int rows)
        {
            float pad = player ? 8f : 14f;
            Image glow = Icon(stage, TopLeft, left - 2, top - 2, cell + 4, cell + 4, Shapes.Glow, new Color(color.r, color.g, color.b, .35f));
            glow.raycastTarget = false;
            menuPulses.Add(glow);
            menuPhases.Add(menuPulses.Count * .9f);
            Track(bits, glow, x, y, reveal, rows);
            Image body = Icon(stage, TopLeft, left + pad, top + pad, cell - pad * 2, cell - pad * 2, Shapes.Disc, color);
            body.raycastTarget = false;
            Track(bits, body, x, y, reveal, rows);
            if (!player) return;
            body.preserveAspect = true;
            menuPieceBody = body;
            menuPiece = body.rectTransform;
            menuPieceGlow = glow.rectTransform;
        }

        private void DrawDebt(RectTransform stage, float x, float y, float width)
        {
            Label(stage, TopLeft, x, y, width, 32, UiText.Get("menu.push"), Body + 1, Ink, TextAlignmentOptions.Left);
            float[] turns = { -90f, 0f, 90f };
            const float chip = 46f;
            float chipTop = y + 36;
            for (int i = 0; i < turns.Length; i++)
            {
                Image plate = Icon(stage, TopLeft, x + i * 56, chipTop, chip, chip, Shapes.Panel, i == 0 ? Amber : Surface);
                plate.raycastTarget = false;
                Image arrow = Icon(plate.rectTransform, Vector2.one * .5f, 0, 0, 26, 26, Shapes.Arrow, i == 0 ? Night : Ink);
                arrow.rectTransform.localEulerAngles = new Vector3(0, 0, turns[i]);
                arrow.raycastTarget = false;
            }
            TextMeshProUGUI copy = Label(stage, TopLeft, x, chipTop + chip + 12, width, 56, UiText.Get("menu.pushBody"), Body, Ink, TextAlignmentOptions.TopLeft);
            copy.lineSpacing = 12;
        }

        private float MenuButton(float edge, float y, float width, float height, string label, Action action, bool primary)
        {
            Button button = AddButton(root, TopRight, -edge, y, width, height, label, action, primary);
            TextMeshProUGUI text = button.GetComponentInChildren<TextMeshProUGUI>();
            UseSize(text, primary ? Title : Body);
            text.alignment = TextAlignmentOptions.Center;
            DressMenuButton(button, width, height, primary, primary ? Color.Lerp(Accent, Color.white, .55f) : Accent);
            return y + height + SpSm;
        }

        private void DressMenuButton(Button button, float width, float height, bool primary, Color rim)
        {
            Color face = primary ? Accent : Color.Lerp(Surface, Ink, .22f);
            Tint(button, face);
            if (button.targetGraphic != null)
                button.targetGraphic.CrossFadeColor(face, 0f, true, true);
            RectTransform rect = (RectTransform)button.transform;
            var kept = new List<Transform>();
            for (int i = 0; i < rect.childCount; i++) kept.Add(rect.GetChild(i));

            float top = Mathf.Min(8f, height * .18f);
            float bottom = Mathf.Min(8f, height * .18f);
            Color lit = Color.Lerp(face, Color.white, primary ? .30f : .16f);
            Color shade = Color.Lerp(face, Color.black, .30f);
            Color ledge = Color.Lerp(face, Color.black, .55f);
            Image cap = Box(rect, TopLeft, 0f, 0f, width, top, lit, false);
            cap.raycastTarget = false;
            Image foot = Box(rect, TopLeft, 0f, height - bottom, width, bottom, shade, false);
            foot.raycastTarget = false;
            Image thickness = Box(rect, TopLeft, 0f, height, width, 4f, ledge, false);
            thickness.raycastTarget = false;
            Image catchLight = Box(rect, TopLeft, 6f, 2f, width - 12f, 2f, new Color(1f, 1f, 1f, .38f), false);
            catchLight.raycastTarget = false;
            const float mark = 4f;
            Box(rect, TopLeft, 2f, 2f, mark, mark, rim, false).raycastTarget = false;
            Box(rect, TopLeft, width - 2f - mark, 2f, mark, mark, rim, false).raycastTarget = false;
            Box(rect, TopLeft, 2f, height - 2f - mark, mark, mark, rim, false).raycastTarget = false;
            Box(rect, TopLeft, width - 2f - mark, height - 2f - mark, mark, mark, rim, false).raycastTarget = false;

            for (int i = 0; i < kept.Count; i++) kept[i].SetAsLastSibling();
            TextMeshProUGUI text = button.GetComponentInChildren<TextMeshProUGUI>();
            if (text != null) text.color = primary ? Night : Ink;
        }

        private Image Icon(RectTransform parent, Vector2 anchor, float x, float y, float width, float height, Sprite sprite, Color color)
        {
            Image image = Box(parent, anchor, x, y, width, height, color, false);
            image.sprite = sprite;
            return image;
        }
    }

    // 深色星空。渐变留在屏幕上，星星分两层慢慢错开移动。
    static class StarSky
    {
        private static Material ui;
        private static Material world;
        private static Texture2D stars;
        private static Mesh quad;

        public static Material UiMaterial => Material(ref ui, true);
        private static Material WorldMaterial => Material(ref world, false);

        public static void Fit(Camera camera)
        {
            if (camera == null || WorldMaterial == null) return;
            Transform sky = camera.transform.Find("StarSky");
            if (sky == null)
            {
                var quadObject = new GameObject("StarSky", typeof(MeshFilter), typeof(MeshRenderer));
                quadObject.GetComponent<MeshFilter>().sharedMesh = SkyQuad();
                sky = quadObject.transform;
                sky.SetParent(camera.transform, false);
                MeshRenderer renderer = quadObject.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = WorldMaterial;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            sky.localRotation = Quaternion.identity;
            sky.localPosition = new Vector3(0f, 0f, 40f);
            float height = camera.orthographicSize * 2.4f;
            float width = height * Mathf.Max(camera.aspect, .01f);
            sky.localScale = new Vector3(width, height, 1f);
        }

        private static Mesh SkyQuad()
        {
            if (quad != null) return quad;
            quad = new Mesh { name = "SanBuQi.StarQuad" };
            quad.vertices = new[]
            {
                new Vector3(-.5f, -.5f, 0f), new Vector3(.5f, -.5f, 0f),
                new Vector3(-.5f, .5f, 0f), new Vector3(.5f, .5f, 0f)
            };
            quad.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
            quad.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            return quad;
        }

        private static Material Material(ref Material slot, bool overlay)
        {
            if (slot != null) return slot;
            string resource = overlay ? "Shaders/StarSkyUI" : "Shaders/StarSky";
            string named = overlay ? "SanBuQi/StarSkyUI" : "SanBuQi/StarSky";
            Shader shader = Resources.Load<Shader>(resource);
            if (shader == null) shader = Shader.Find(named);
            if (shader == null) return null;
            slot = new Material(shader) { name = "SanBuQi.StarSky" };
            slot.SetTexture("_Stars", Stars());
            return slot;
        }

        private static Texture2D Stars()
        {
            if (stars != null) return stars;
            const int size = 256;
            stars = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "SanBuQi.Stars",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Repeat
            };
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(0, 0, 0, 255);
            var random = new System.Random(41);
            for (int i = 0; i < 180; i++)
            {
                int x = random.Next(size);
                int y = random.Next(size);
                byte bright = (byte)random.Next(i % 11 == 0 ? 200 : 90, 255);
                Stamp(pixels, size, x, y, bright);
                if (i % 11 != 0) continue;
                Stamp(pixels, size, x + 1, y, (byte)(bright / 3));
                Stamp(pixels, size, x - 1, y, (byte)(bright / 3));
                Stamp(pixels, size, x, y + 1, (byte)(bright / 3));
                Stamp(pixels, size, x, y - 1, (byte)(bright / 3));
            }
            stars.SetPixels32(pixels);
            stars.Apply(false, false);
            return stars;
        }

        private static void Stamp(Color32[] pixels, int size, int x, int y, byte bright)
        {
            x = (x % size + size) % size;
            y = (y % size + size) % size;
            pixels[y * size + x] = new Color32(bright, bright, (byte)Mathf.Min(255, bright + 18), 255);
        }
    }

    // 列表行被点到或用键盘选中时，只换右边的棋盘，不开始播放。
    sealed class ReplayRowSignal : MonoBehaviour, IPointerEnterHandler, ISelectHandler
    {
        public Action Focus;
        public void OnPointerEnter(PointerEventData eventData) => Focus?.Invoke();
        public void OnSelect(BaseEventData eventData) => Focus?.Invoke();
    }
}
