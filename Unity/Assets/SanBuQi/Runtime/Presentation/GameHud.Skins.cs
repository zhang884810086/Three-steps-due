using SanBuQi.Application;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SanBuQi.Presentation
{
    public sealed partial class GameHud
    {
        private PieceAppearance equippedSkin;
        private string skinHeading;
        private GameObject portrait;
        private PieceShowcase smallArt, stageArt;
        private RectTransform skinStage, floatingPiece;
        private CanvasGroup skinBackdrop, stageOpacity;
        private TextMeshProUGUI skinHint, viewLabel;
        private RawImage detailWindow;
        private RectTransform detailFrame;
        private Rect artworkUV;
        private Vector2 focalPoint;
        private float skinStarted;
        private bool entrancePlaying;
        private int skinOpenedFrame;
        private const float ExhibitDiameter = 408f;

        private void BuildSkinDisplay(RectTransform panel, PieceAppearance piece, string title)
        {
            equippedSkin = piece;
            Color tint = RankTint(piece);
            string grade = PieceLooks.Grade(piece);
            skinHeading = replay ? grade : grade + " · " + title;
            lensTitle.rectTransform.sizeDelta = new Vector2(replay ? 124 : 170, 38);
            UseSize(lensTitle, 20);
            var frame = Place(new GameObject("Portrait", typeof(RectTransform)).GetComponent<RectTransform>(),
                sideSlot, Center, 0, 0, InsetSize, InsetSize);
            portrait = frame.gameObject;
            smallArt = new PieceShowcase(this, frame, InsetSize / 2, InsetSize / 2, 201);
            smallArt.Show(piece);
            if (replay) return;

            var view = AddButton(panel, TopRight, -14, 9, 68, 39, "鉴赏", ToggleSkin, false);
            viewLabel = view.GetComponentInChildren<TextMeshProUGUI>();
            UseSize(viewLabel, 19);
            viewLabel.color = tint;

            // 直接从原图选择纹理区域，避开已经缩小的主画面和左右相邻的图集切片。
            Sprite sprite = PieceLooks.Resolve(piece).Sprite;
            artworkUV = sprite.rect;
            artworkUV.x /= sprite.texture.width;
            artworkUV.width /= sprite.texture.width;
            artworkUV.y /= sprite.texture.height;
            artworkUV.height /= sprite.texture.height;
            focalPoint = piece == PieceAppearance.MoonDragon ? new Vector2(.574f, .723f)
                : piece == PieceAppearance.Phoenix ? new Vector2(.56f, .774f) : Center;
            detailFrame = Box(sideSlot, Center, 0, 0, InsetSize, InsetSize, Night, true).rectTransform;
            detailWindow = new GameObject("Magnifier", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            Place(detailWindow.rectTransform, detailFrame, Center, 0, 0, 226, 226);
            detailWindow.texture = sprite.texture;
            detailWindow.raycastTarget = false;
            Trim(detailFrame, tint);
            detailFrame.gameObject.SetActive(false);

            // 原画在棋盘内单独绘制，位置与相机无关。收起时才追踪当前格。
            skinStage = Place(new GameObject("SkinStage", typeof(RectTransform)).GetComponent<RectTransform>(),
                boardArea, Center, 0, 0, 648, 648);
            stageOpacity = skinStage.gameObject.AddComponent<CanvasGroup>();
            stageOpacity.blocksRaycasts = false;
            var backdrop = Box(skinStage, Center, 0, 0, 648, 648, new Color(.012f,.035f,.073f,.93f), true);
            skinBackdrop = backdrop.gameObject.AddComponent<CanvasGroup>();
            var plate = backdrop.rectTransform;
            var wash = PieceLooks.Accent(piece);
            wash.a = .34f;
            Art(plate, Center, 0, 18, 738, 640, Shapes.Glow, wash);
            for (int i = -1; i <= 1; i += 2)
            {
                Art(plate, Center, i * 118, 274, 117, 1, Shapes.Block, new Color(tint.r, tint.g, tint.b, .58f));
                Art(plate, Center, i * 56, 274, 9, 9, Shapes.Block, tint).rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            }
            Label(plate, Center, 0, 274, 100, 46, grade, 25, tint, TextAlignmentOptions.Center);
            Label(plate, Center, 0, -246, 514, 66, title, Headline, Ink, TextAlignmentOptions.Center);
            skinHint = Label(plate, Center, 0, -293, 608, 40, "", 20, tint, TextAlignmentOptions.Center);
            floatingPiece = Place(new GameObject("OriginalArt", typeof(RectTransform)).GetComponent<RectTransform>(),
                skinStage, Center, 0, 0, 0, 0);
            stageArt = new PieceShowcase(this, floatingPiece, 0, 0, ExhibitDiameter);
            HideSkin();
        }

        private void ToggleSkin()
        {
            if (skinStage == null || ModalOpen) return;
            if (skinStage.gameObject.activeSelf && !entrancePlaying) HideSkin();
            else ShowSkin(false);
        }

        private void ShowSkin(bool entrance)
        {
            skinStage.gameObject.SetActive(true);
            frameRim.gameObject.SetActive(true);
            entrancePlaying = entrance;
            skinOpenedFrame = Time.frameCount;
            skinStarted = Time.unscaledTime;
            skinHint.text = entrance ? "移动棋子即可开始" : "移动鼠标查看细节  ·  Esc 收起";
            detailFrame.gameObject.SetActive(true);
            viewportMark.gameObject.SetActive(false);
            portrait.SetActive(false);
            lensTitle.text = "纹理特写";
            viewLabel.text = entrance ? "鉴赏" : "收起";
            Magnify(focalPoint);
            stageArt.Show(equippedSkin);
        }

        internal void HideSkin()
        {
            if (skinStage == null || !skinStage.gameObject.activeSelf) return;
            skinStage.gameObject.SetActive(false);
            frameRim.gameObject.SetActive(zoom > 1);
            detailFrame.gameObject.SetActive(false);
            viewportMark.gameObject.SetActive(zoom > 1);
            portrait.SetActive(zoom == 1);
            lensTitle.text = zoom == 1 ? skinHeading : "全图定位";
            viewLabel.text = "鉴赏";
            entrancePlaying = false;
        }

        internal bool CloseSkinView()
        {
            if (skinStage == null || !skinStage.gameObject.activeSelf || entrancePlaying) return false;
            HideSkin();
            return true;
        }

        private void Magnify(Vector2 center)
        {
            const float portion = .36f;
            float x = Mathf.Clamp(center.x - portion * .5f, .002f, .998f - portion);
            float y = Mathf.Clamp(center.y - portion * .5f, .002f, .998f - portion);
            detailWindow.uvRect = new Rect(artworkUV.x + x * artworkUV.width, artworkUV.y + y * artworkUV.height,
                artworkUV.width * portion, artworkUV.height * portion);
        }

        internal void SkinPickup() => smallArt?.Pulse();

        private void UpdateSkinDisplay(BoardView board, Camera view, Rect bounds, bool full)
        {
            if (full && portrait.activeSelf) smallArt.Tick();
            if (skinStage == null || view == null) return;
            if (!skinStage.gameObject.activeSelf && (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame)) return;
            if (ModalOpen)
            {
                HideSkin();
                return;
            }
            Vector2 position;
            float pixels;
            if (full)
            {
                position = view.WorldToScreenPoint(board.PieceCenter);
                pixels = Screen.height * board.PieceDiameter / (2 * view.orthographicSize);
            }
            else
            {
                Vector2 uv = view.WorldToViewportPoint(board.PieceCenter);
                position = bounds.min + Vector2.Scale(uv, bounds.size);
                pixels = bounds.height * board.PieceDiameter / (2 * view.orthographicSize);
            }
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && Time.frameCount != skinOpenedFrame)
            {
                Vector2 pointer = mouse.position.ReadValue();
                bool hit = BoardArea.Contains(pointer);
                if ((hit || ScreenBounds(sideSlot).Contains(pointer)) && skinStage.gameObject.activeSelf) HideSkin();
                else if ((hit && Vector2.Distance(pointer, position) <= Mathf.Max(20, pixels * .54f))
                         || (full && ScreenBounds(sideSlot).Contains(pointer))) ToggleSkin();
            }
            if (!skinStage.gameObject.activeSelf) return;
            float t = Time.unscaledTime - skinStarted;
            float release = entrancePlaying ? Motion.Ease((t - 1.12f) / .52f) : 0;
            if (t >= 1.64f && entrancePlaying)
            {
                HideSkin();
                return;
            }
            stageArt.Tick();
            if (!entrancePlaying && mouse != null)
            {
                Vector2 offset = stageArt.ArtOffset(mouse.position.ReadValue());
                if (offset.sqrMagnitude <= .25f) Magnify(Center + offset);
            }
            float start = Motion.Ease(t / .18f);
            skinBackdrop.alpha = 1 - release;
            stageOpacity.alpha = start * (1 - Motion.Ease((release - .8f) * 5));
            Vector2 target = skinStage.InverseTransformPoint(position);
            floatingPiece.anchoredPosition = Vector2.Lerp(Vector2.up * 17, target, release);
            float finalScale = pixels / (skinStage.lossyScale.x * ExhibitDiameter);
            floatingPiece.localScale = Vector3.one * Mathf.Lerp(.9f + .1f * start, finalScale, release);
        }
    }
}
