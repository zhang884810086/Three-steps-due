using System;
using SanBuQi.Application;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SanBuQi.Presentation
{
    public sealed partial class GameHud
    {
        // 主相机始终画全图。近景相机直接重绘棋盘与棋子，避免把全图中的几十个像素拉大。
        private Camera lens;
        private RenderTexture lensTarget;
        private RawImage closeView;
        private RectTransform sideSlot, viewportMark;
        private Image frameRim, sidePanel;
        private Button[] zoomButtons;
        private TextMeshProUGUI lensTitle;
        private Action<int> rememberZoom;
        private int zoom;
        private float nextWheel;
        private const float InsetSize = 238;
        private const float BoardSize = 750;
        private const float WindowSize = 654; // 画面延伸到金边下方，外侧和圆角处保持透明。

        public void EnableBoardZoom(int saved, PieceAppearance appearance, Action<int> save, bool entrance = false)
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            rememberZoom = save;
            var panel = Panel(root, TopRight, -Margin, 48, SideWidth, 402);
            sidePanel = panel.GetComponent<Image>();
            lensTitle = Label(panel, TopLeft, 17, 10, 124, 38, "", 22, Ink, TextAlignmentOptions.Left);
            bool ornate = PieceLooks.Tier(appearance) > 0;
            string pieceName = "";
            foreach (var option in AppearanceOptions)
                if (option.Appearance == appearance) pieceName = UiText.Get(option.Key);
            if (!ornate || replay)
                Label(panel, TopRight, -17, 10, 122, 38, pieceName, 20, RankTint(appearance), TextAlignmentOptions.Right);
            sideSlot = Place(new GameObject("Overview", typeof(RectTransform)).GetComponent<RectTransform>(),
                panel, TopLeft, 15, 57, InsetSize, InsetSize);
            viewportMark = Place(new GameObject("VisibleArea", typeof(RectTransform)).GetComponent<RectTransform>(),
                sideSlot, Center, 0, 0, 1, 1);
            Trim(viewportMark, new Color(1, .94f, .63f, .98f)).pixelsPerUnitMultiplier = 1.4f;
            closeView = new GameObject("CloseView", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            closeView.raycastTarget = false;
            Trim(closeView.rectTransform, new Color(1, .91f, .68f, .48f));
            frameRim = Art(boardArea, Center, 0, 0, BoardSize, BoardSize, MoonArt.Picture("Rim.png"), Color.white);

            if (ornate) BuildSkinDisplay(panel, appearance, pieceName);
            zoomButtons = new Button[PlayerSettings.MaxBoardZoom];
            const float gap = 8f;
            float stride = (InsetSize + gap) / zoomButtons.Length;
            for (int i = 0; i < zoomButtons.Length; i++)
            {
                int level = i + 1;
                var button = AddButton(panel, TopLeft, 15 + i * stride, 310, stride - gap, 44,
                    i == 0 ? "全图" : level + "×", () => ChooseZoom(level), false);
                UseSize(button.GetComponentInChildren<TextMeshProUGUI>(), 21);
                zoomButtons[i] = button;
            }
            Label(panel, TopLeft, 12, 361, 244, 32, ornate && !replay ? "滚轮缩放  ·  点击棋子鉴赏" : "滚轮缩放棋盘", 17, Dim, TextAlignmentOptions.Center);
            var go = new GameObject("BoardLens", typeof(Camera));
            go.transform.SetParent(transform, false);
            lens = go.GetComponent<Camera>();
            lens.enabled = false;
            lens.orthographic = true;
            lens.nearClipPlane = .1f;
            lens.farClipPlane = 16f;
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = Night;
            lens.allowHDR = lens.allowMSAA = false;
            lens.useOcclusionCulling = false;
            ChooseZoom(Mathf.Clamp(saved, 1, zoomButtons.Length), false);
            if (entrance && !replay && skinStage != null) ShowSkin(true);
        }

        private void ChooseZoom(int level, bool save = true)
        {
            if (level == zoom) { HideSkin(); return; }
            zoom = level;
            bool full = level == 1;
            HideSkin();
            bool exhibit = full && portrait != null;
            lensTitle.text = exhibit ? skinHeading : full ? "棋子近景" : "全图定位";
            if (portrait != null)
            {
                portrait.SetActive(full);
                lensTitle.color = exhibit ? RankTint(equippedSkin) : Ink;
            }
            closeView.gameObject.SetActive(!exhibit);
            sidePanel.enabled = full;
            viewportMark.gameObject.SetActive(!full);
            float size = full ? InsetSize : WindowSize;
            Place(closeView.rectTransform, full ? sideSlot : boardArea, Center, 0, 0, size, size);
            frameRim.gameObject.SetActive(!full);
            frameRim.transform.SetAsLastSibling();
            if (skinStage != null) skinStage.SetAsLastSibling();
            for (int i = 0; i < zoomButtons.Length; i++)
            {
                var button = zoomButtons[i];
                bool active = level == i + 1;
                Color face = active ? Accent : Surface;
                Tint(button, face);
                button.targetGraphic.CrossFadeColor(face, 0, true, true);
                button.GetComponentInChildren<TextMeshProUGUI>().color = active ? Night : Ink;
            }
            if (save) rememberZoom?.Invoke(level);
        }

        private void ReadBoardWheel()
        {
            if (lens == null || ModalOpen || Time.unscaledTime < nextWheel || Mouse.current == null) return;
            float wheel = Mouse.current.scroll.ReadValue().y;
            if (wheel == 0) return;
            var pointer = Mouse.current.position.ReadValue();
            if (!BoardArea.Contains(pointer) && !ScreenBounds(sideSlot).Contains(pointer)) return;
            nextWheel = Time.unscaledTime + .12f;
            ChooseZoom(Mathf.Clamp(zoom + Math.Sign(wheel), 1, zoomButtons.Length));
        }

        public void FrameBoard(BoardView board)
        {
            if (lens == null)
            {
                HideSkin();
                board.Frame(BoardArea);
                return;
            }
            bool full = zoom == 1;
            board.Frame(full ? BoardArea : ScreenBounds(sideSlot), miniMap: !full);
            if (full && portrait != null)
            {
                UpdateSkinDisplay(board, Camera.main, BoardArea, true);
                return;
            }
            var bounds = ScreenBounds(closeView.rectTransform);
            if (bounds.width < 1 || bounds.height < 1) return;
            // 与 pixelPerfect 画布的四条边分别对齐，避免相差一像素造成二次插值。
            int w = Mathf.Clamp(Mathf.RoundToInt(bounds.xMax) - Mathf.RoundToInt(bounds.xMin), 128, 2048);
            int h = Mathf.Clamp(Mathf.RoundToInt(bounds.yMax) - Mathf.RoundToInt(bounds.yMin), 128, 2048);
            if (lensTarget == null || !lensTarget.IsCreated() || lensTarget.width != w || lensTarget.height != h)
            {
                ReleaseLens();
                lensTarget = new RenderTexture(w, h, 16, RenderTextureFormat.ARGB32)
                {
                    name = "BoardFocus", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
                };
                if (!lensTarget.Create())
                {
                    ReleaseLens();
                    board.Frame(BoardArea);
                    closeView.gameObject.SetActive(false);
                    sideSlot.parent.gameObject.SetActive(false);
                    frameRim.gameObject.SetActive(false);
                    Destroy(lens.gameObject);
                    lens = null;
                    return;
                }
                lens.targetTexture = lensTarget;
                lens.aspect = (float)w / h;
                closeView.texture = lensTarget;

            }
            var region = board.FocusRegion(zoom);
            lens.orthographicSize = region.height * .5f * (full ? 1f : WindowSize / BoardSize);
            lens.transform.position = new Vector3(region.center.x, region.center.y, -10);
            // 在棋子与相机位置更新后渲染一次，切换视图的当帧也有完整画面。
            board.RenderFocus(lens);
            if (portrait != null) UpdateSkinDisplay(board, lens, bounds, false);
            if (!full)
            {
                var visible = board.NormalizedWindow(region, zoom);
                viewportMark.anchoredPosition = (visible.center - Center) * InsetSize;
                viewportMark.sizeDelta = visible.size * InsetSize;
            }
        }

        private void ReleaseLens()
        {
            if (lens != null)
            {
                lens.enabled = false;
                lens.targetTexture = null;
            }
            if (lensTarget == null) return;
            if (closeView != null) closeView.texture = null;
            lensTarget.Release();
            Destroy(lensTarget);
            lensTarget = null;
        }
    }
}
