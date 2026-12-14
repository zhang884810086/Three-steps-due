using System;
using System.Collections;
using SanBuQi.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace SanBuQi.Presentation
{
    public sealed partial class GameHud
    {
        public void OpenModal(string title, bool wide = false)
        {
            if (overlay == null)
                returnFocus = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            else RemoveDialog();
            menuCardIndex = 0;

            contentGroup.interactable = contentGroup.blocksRaycasts = false;
            SetNavigation(true);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            Color scrim = Color.Lerp(Night, Color.black, .45f);
            scrim.a = .84f;
            overlay = Box(canvasRoot, TopLeft, 0, 0, 0, 0, scrim, false).rectTransform;
            Stretch(overlay);
            dialog = Panel(overlay, Vector2.one * .5f, 0, 0, wide ? 1056 : ModalWidth + 80, 180);
            dialogGroup = dialog.gameObject.AddComponent<CanvasGroup>();
            float inside = dialog.sizeDelta.x - 80;
            Box(dialog, TopLeft, 40, 30, 40, 3, Accent, false);
            Label(dialog, TopLeft, 40, 44, inside, 54, title, Headline, Ink, TextAlignmentOptions.Left);
            Divider(dialog, 40, 108, inside);
            modalY = 130;
            noticePlate.transform.SetAsLastSibling();
        }

        private static void SetNavigation(bool enabled)
        {
            EventSystem events = EventSystem.current;
            if (events == null) return;
            var module = events.GetComponent<InputSystemUIInputModule>();
            if (module != null) GameInput.SetMenuNavigation(module, enabled);
            else events.sendNavigationEvents = enabled;
        }

        public void SetBindingCapture(bool capturing)
        {
            if (dialogGroup == null) return;
            dialogGroup.interactable = !capturing;
            SetNavigation(!capturing);
        }

        private void RemoveDialog()
        {
            overlay.gameObject.SetActive(false);
            Destroy(overlay.gameObject);
            overlay = null;
            dialog = null;
            dialogGroup = null;
        }

        public void CloseModal()
        {
            if (overlay == null) return;
            RemoveDialog();
            contentGroup.interactable = contentGroup.blocksRaycasts = true;
            SetNavigation(menuActive);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(menuActive ? (returnFocus != null ? returnFocus : menuDefault) : null);
            returnFocus = null;
        }

        private void AdvanceDialog(float height)
        {
            modalY += height;
            dialog.sizeDelta = new Vector2(dialog.sizeDelta.x, modalY + 24);
        }

        public void ModalText(string value, float height, float size = 0) => ModalLabel(value,height,size);

        public TextMeshProUGUI ModalLabel(string value, float height, float size = 0)
        {
            if (size <= 0) size = Body;
            var label=Label(dialog, TopCenter, 0, modalY, ModalWidth, height, value, size, Ink, TextAlignmentOptions.TopLeft);
            AdvanceDialog(height + SpMd);
            return label;
        }

        public void ModalColumns(string left, string right)
        {
            void Page(float x, string column)
            {
                float y = modalY;
                foreach (var block in column.Split(new[] { "\n\n" }, StringSplitOptions.None))
                {
                    int line = block.IndexOf('\n');
                    if (line < 0) continue;
                    Label(dialog, TopCenter, x, y, 460, 32, block.Substring(0, line), Body, Gold, TextAlignmentOptions.Left);
                    var text = Label(dialog, TopCenter, x, y + 39, 460, 180, block.Substring(line + 1), 20, Ink, TextAlignmentOptions.TopLeft);
                    text.lineSpacing = 10;
                    y += 191;
                }
            }
            Page(-252, left);
            Page(252, right);
            AdvanceDialog(580);
        }

        public void DifficultyOption(string title, string description, Action action, bool primary, bool warm = false)
        {
            const float cardHeight = 406, width = 312, spacing = 332;
            int order = menuCardIndex++;
            bool spread = dialog.sizeDelta.x >= 1056;
            if (spread && order == 0) AdvanceDialog(cardHeight + 24);
            Button button = AddButton(dialog, TopCenter, spread ? (order - 1) * spacing : 0,
                spread ? 130 : modalY, width, cardHeight, title, action, false);
            var rect = (RectTransform)button.transform;
            int lives = order == 0 ? 5 : order == 1 ? 3 : 1;
            Color tint = !warm ? Accent : order == 1 ? Gold : new Color(1f,.58f,.50f);
            Trim(rect, new Color(tint.r,tint.g,tint.b,.46f));
            var name = button.GetComponentInChildren<TextMeshProUGUI>();
            Place(name.rectTransform, rect, TopLeft, 24, 24, 178, 48);
            name.alignment = TextAlignmentOptions.Left;
            name.color = tint;
            UseSize(name, Title);
            for (int i = 0; i < lives; i++)
                Art(rect, TopLeft, width - 43 - 23*i, 38, 21, 21, MoonArt.Symbol(Glyph.Heart), tint);
            Divider(rect, 24, 86, width - 48);
            var body = Label(rect, TopLeft, 24, 108, width - 48, 220, description, 20, Ink, TextAlignmentOptions.TopLeft);
            body.lineSpacing = 16;
            var foot = Box(rect, TopLeft, 18, 338, width - 36, 50, tint, true);
            foot.raycastTarget = false;
            Label(foot.rectTransform, Center, 0, 0, width - 36, 50, "开始" + title + "局", Caption, Night, TextAlignmentOptions.Center);
            CanvasGroup group = button.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            Vector2 home = rect.anchoredPosition;
            rect.anchoredPosition = home + new Vector2(0f, -18f);
            StartCoroutine(RevealCard(rect, group, home, order * .06f));
            if (primary) button.Select();
            if (!spread) AdvanceDialog(cardHeight + 12f);
        }

        private IEnumerator RevealCard(RectTransform rect, CanvasGroup group, Vector2 home, float delay)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            float start = Time.unscaledTime;
            const float duration = .28f;
            Vector2 from = home + new Vector2(0f, -18f);
            while (Time.unscaledTime - start < duration)
            {
                float progress = Motion.Ease((Time.unscaledTime - start) / duration);
                if (rect == null) yield break;
                rect.anchoredPosition = Vector2.Lerp(from, home, progress);
                group.alpha = progress;
                yield return null;
            }
            if (rect == null) yield break;
            rect.anchoredPosition = home;
            group.alpha = 1f;
        }

        public void ResultSummary(GameState state, bool newBest)
        {
            RectTransform summary = Panel(dialog, TopCenter, 0, modalY, ModalWidth, 164);
            summary.GetComponent<Image>().color = Surface;
            Label(summary, TopLeft, 24, 14, 300, 28, UiText.Get("hud.score"), Body, Dim, TextAlignmentOptions.Left);
            Label(summary, TopLeft, 24, 44, 300, 68, state.score.ToString(), Display, newBest ? Amber : Ink, TextAlignmentOptions.Left);
            if (newBest)
                Label(summary, TopRight, -24, 18, 190, 30, UiText.Get("hud.newBest"), Body, Amber, TextAlignmentOptions.Right);
            Label(summary, TopLeft, 24, 116, ModalWidth - 48, 32,
                UiText.Format("hud.result", state.map.name, state.steps), Body, Ink, TextAlignmentOptions.Left);
            AdvanceDialog(180);
            if (!string.IsNullOrWhiteSpace(state.cause)) ModalText(state.cause, 38);
        }

        public void ModalButton(string label, Action action, bool primary = false)
        {
            Button button = AddButton(dialog, TopCenter, 0, modalY, ModalWidth, 52, label, action, primary);
            if (primary || (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null)) button.Select();
            AdvanceDialog(64);
        }

        // 一行并排的小按钮，点击时回报第几个。
        public void ModalChoices(string[] labels, Action<int> chosen)
        {
            float width = (ModalWidth - (labels.Length - 1) * 10) / labels.Length;
            for (int i = 0; i < labels.Length; i++)
            {
                int index = i;
                float x = -ModalWidth * .5f + width * .5f + i * (width + 10);
                var key = AddButton(dialog, TopCenter, x, modalY, width, 64, labels[i], () => chosen(index), false);
                var text = key.GetComponentInChildren<TextMeshProUGUI>();
                UseSize(text, 18);
                text.enableWordWrapping = false;
                text.overflowMode = TextOverflowModes.Ellipsis;
            }
            AdvanceDialog(82);
        }

        public void ModalSlider(string label, float value, Action<float> changed)
        {
            TextMeshProUGUI caption = Label(dialog, TopLeft, 40, modalY, 210, 36, "", Body, Ink, TextAlignmentOptions.Left);
            void UpdateValue(float next)
            {
                caption.text = label + "   " + Mathf.RoundToInt(next * 100) + "%";
            }
            UpdateValue(value);
            void ChangeValue(float next) { UpdateValue(next); changed(next); }
            Slider prefabSlider = UiPrefabs.InstantiateSlider(dialog);
            if (prefabSlider != null)
            {
                Place(prefabSlider.GetComponent<RectTransform>(), dialog, TopCenter, 100, modalY - 4, ModalWidth - 200, 44);
                if (prefabSlider.fillRect != null) prefabSlider.fillRect.GetComponent<Image>().color = Accent;
                Transform background = prefabSlider.transform.Find("Background");
                if (background != null) background.GetComponent<Image>().color = Hollow;
                ConfigureSlider(prefabSlider, value, ChangeValue);
                AdvanceDialog(56);
                return;
            }
            var holder = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            RectTransform rect = Place(holder.GetComponent<RectTransform>(), dialog, TopCenter, 100, modalY - 4, ModalWidth - 200, 44);
            Image track = Box(rect, TopLeft, 0, 0, 0, 0, Hollow, true);
            Sprite trackSprite = UiSprites.Get("elements", "slider_track");
            if (trackSprite != null) { track.sprite = trackSprite; track.type = Image.Type.Sliced; }
            Bar(track.rectTransform, 0, 1);
            RectTransform fillArea = new GameObject("FillArea", typeof(RectTransform)).GetComponent<RectTransform>();
            fillArea.SetParent(rect, false);
            Bar(fillArea, 0, 1);
            Image fill = Box(fillArea, TopLeft, 0, 0, 0, 0, Accent, true);
            fill.rectTransform.pivot = Vector2.one * .5f;
            fill.rectTransform.sizeDelta = Vector2.zero;
            RectTransform handleArea = new GameObject("HandleArea", typeof(RectTransform)).GetComponent<RectTransform>();
            handleArea.SetParent(rect, false);
            Stretch(handleArea);
            handleArea.offsetMin = new Vector2(11, 0); handleArea.offsetMax = new Vector2(-11, 0);
            Image handle = Box(handleArea, TopLeft, 0, 0, 0, 0, Ink, true);
            Sprite thumb = UiSprites.Get("elements", "slider_thumb");
            if (thumb != null) { handle.sprite = thumb; handle.type = Image.Type.Simple; }
            handle.rectTransform.pivot = Vector2.one * .5f;
            handle.rectTransform.sizeDelta = new Vector2(22, 0);
            Slider slider = holder.GetComponent<Slider>();
            slider.targetGraphic = handle; slider.fillRect = fill.rectTransform; slider.handleRect = handle.rectTransform;
            slider.direction = Slider.Direction.LeftToRight;
            ConfigureSlider(slider, value, ChangeValue);
            AdvanceDialog(56);
        }

        private static void ConfigureSlider(Slider slider, float value, UnityEngine.Events.UnityAction<float> changed)
        {
            // 整行滑轨均可抓取；滑块保持圆形，独立于点击区域的高度。
            slider.gameObject.AddComponent<Image>().color = Color.clear;
            RectTransform rail = (RectTransform)slider.handleRect.parent;
            rail.anchorMin = new Vector2(0, .5f);
            rail.anchorMax = new Vector2(1, .5f);
            rail.sizeDelta = new Vector2(-24, 24);
            rail.anchoredPosition = Vector2.zero;
            slider.handleRect.sizeDelta = new Vector2(24, 0);
            slider.targetGraphic.color = Color.white;
            if (slider.targetGraphic is Image thumb) { thumb.sprite = Shapes.Disc; thumb.type = Image.Type.Simple; }
            slider.navigation = new Navigation { mode = Navigation.Mode.Automatic };
            ColorBlock colors = slider.colors;
            colors.normalColor = Ink;
            colors.selectedColor = colors.pressedColor = Amber;
            colors.highlightedColor = Accent;
            slider.colors = colors;
            slider.minValue = 0;
            slider.maxValue = 1;
            slider.SetValueWithoutNotify(value);
            slider.onValueChanged.AddListener(changed);
        }
    }
}
