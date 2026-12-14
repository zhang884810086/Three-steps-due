using System;
using System.Collections;
using System.Collections.Generic;
using SanBuQi.Application;
using SanBuQi.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SanBuQi.Presentation
{
    public sealed partial class GameHud
    {
        private Image replayRim;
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

        public void ReplayLibrary(IReadOnlyList<ReplayPick> picks, Action<int> play, Action<int> remove, Action back)
        {
            Landscape(.83f);
            menuActive = true;
            SetNavigation(true);
            ReleaseReplayPlates();
            replayFocus = -1;

            const float margin = 40f;
            const float column = 400f;
            const float rowH = 72f;
            int count = picks == null ? 0 : picks.Count;
            Panel(root, TopLeft, 18, 28, 444, 844);
            Art(root, TopLeft, margin + 4, 62, 38, 38, MoonArt.Symbol(Glyph.Replay), Gold);
            Label(root, TopLeft, margin + 60, 50, 222, 60, UiText.Get("replay.pick"), Headline, Ink, TextAlignmentOptions.Left);
            Label(root, TopLeft, margin + 248, 60, 142, 44, $"共 {count} 局", Caption, Gold, TextAlignmentOptions.Right);
            Label(root, TopLeft, margin + 6, 115, column, 40, "选择一局播放，存档与成绩保持不变。", 20, Dim, TextAlignmentOptions.Left);
            Divider(root, margin, 166, column);
            RectTransform scroll = new GameObject("ReplayScroll", typeof(RectTransform), typeof(ScrollRect), typeof(Image)).GetComponent<RectTransform>();
            Place(scroll, root, TopLeft, margin, 184, column, 576);
            Image scrollImage = scroll.GetComponent<Image>();
            scrollImage.color = Color.clear;
            scrollImage.raycastTarget = true;
            ScrollRect scroller = scroll.GetComponent<ScrollRect>();
            scroller.horizontal = false;
            scroller.vertical = true;
            scroller.movementType = ScrollRect.MovementType.Clamped;
            scroller.scrollSensitivity = 28f;

            RectTransform viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask)).GetComponent<RectTransform>();
            Place(viewport, scroll, TopLeft, 0, 0, column, 576);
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
            replayRim = Art(replayFrame, Center, 0, 0, 0, 0, MoonArt.Picture("Rim.png"), Color.white);
            Stretch(replayRim.rectTransform);
            replayRim.enabled = false;
            TextMeshProUGUI empty = Label(root, TopLeft, 468, 400, 932, 40, UiText.Get("replay.empty"), Body, Ink, TextAlignmentOptions.Center);
            empty.gameObject.SetActive(count == 0);

            Button first = null;
            for (int i = 0; i < count; i++)
            {
                ReplayPick pick = picks[i];
                int index = pick.Index;
                int row = i;
                Button rowButton = MakeReplayRow(content, row * rowH, column, rowH, pick, () => play(index), () => remove(index), out var deleteButton);
                CanvasGroup group = rowButton.gameObject.AddComponent<CanvasGroup>();
                float delay = (i < 6 ? i : 6) * .032f;
                StartCoroutine(FadeReplayRow(group, delay));
                var signal = rowButton.gameObject.AddComponent<ReplayRowSignal>();
                signal.Focus = () => FocusReplay(pick.Map, row, false);
                void Reveal()
                {
                    scroller.StopMovement();
                    Vector2 offset = content.anchoredPosition;
                    offset.y = Mathf.Clamp(offset.y, (row + 1) * rowH - viewport.rect.height, row * rowH);
                    content.anchoredPosition = offset;
                }
                signal.Selected = Reveal;
                var erase = deleteButton.gameObject.AddComponent<ReplayRowSignal>();
                erase.Focus = signal.Focus;
                erase.Selected = Reveal;
                if (i == 0) first = rowButton;
            }
            if (count > 0)
            {
                replayMarker = Place(new GameObject("Marker", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>(),
                    content, TopLeft, 0, rowH - 2f, column, 2f);
                DressDivider(replayMarker.GetComponent<Image>(), new Color(.92f, .66f, .32f, 1f));
                replayMarker.SetAsLastSibling();
            }

            Divider(root, margin, 784, column);
            Button leave = AddButton(root, TopLeft, margin, 802, column, 50, UiText.Get("menu.main"), back, false);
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

        private Button MakeReplayRow(RectTransform parent, float y, float width, float height, ReplayPick pick, Action action, Action remove, out Button drop)
        {
            float playWidth = width - 96;
            Button button = AddButton(parent, TopLeft, 0, y + 4, playWidth, height - 10, pick.MapName, action, false);
            var rect = (RectTransform)button.transform;
            Art(rect, TopLeft, 21, 18, 26, 26, MoonArt.Symbol(Glyph.Play), Accent);
            var name = button.GetComponentInChildren<TextMeshProUGUI>();
            Place(name.rectTransform, rect, TopLeft, 60, 1, playWidth - 70, 32);
            name.alignment = TextAlignmentOptions.MidlineLeft;
            UseSize(name, Caption);
            name.enableWordWrapping = false;
            name.overflowMode = TextOverflowModes.Ellipsis;
            var score = Label(rect, TopLeft, 60, 31, playWidth - 70, 28,
                UiText.Format("replay.row", pick.Score, pick.Steps), 18, Dim, TextAlignmentOptions.MidlineLeft);
            score.enableWordWrapping = false;
            score.overflowMode = TextOverflowModes.Ellipsis;
            drop = AddButton(parent, TopLeft, width - 84, y + 4, 84, height - 10, UiText.Get("replay.delete"), remove, false);
            var delete = drop.GetComponentInChildren<TextMeshProUGUI>();
            delete.color = Color.Lerp(Danger, Ink, .42f);
            UseSize(delete, 20);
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
            replayRim.enabled = replayRim.sprite != null && map.Width == 21 && map.Height == 21;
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
    }
}
