using System;
using SanBuQi.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SanBuQi.Presentation
{
    public sealed partial class GameHud
    {
        private const float TutorialTipWidth = 368f;
        private const float TutorialTipHeight = 168f;
        private const float TutorialKeyHeight = 232f;

        private RectTransform tutorialGuide;
        private RectTransform tutorialScore;
        private RectTransform tutorialTip;
        private Image[] tutorialShades;
        private Image[] tutorialEdges;
        private Image tutorialArrow;
        private Image tutorialFade;
        private Button tutorialHotspot;
        private Button tutorialKey;
        private TextMeshProUGUI tutorialKeyText;
        private TextMeshProUGUI tutorialInstruction;
        private Func<Rect> tutorialTarget;
        private Action tutorialAction;

        public void Tutorial(GameState state, string title, string progress, Action settle)
        {
            BuildGameFrame(state);
            status.gameObject.SetActive(false);

            tutorialScore = Panel(root, TopLeft, Margin, SpXl, SideWidth, 174);
            Label(tutorialScore, TopLeft, SpLg, 16, Column, 32, progress, Body, Accent, TextAlignmentOptions.Left);
            Divider(tutorialScore, SpLg, 54, Column);
            Label(tutorialScore, TopLeft, SpLg, 66, Column, 30, UiText.Get("tutorial.scoreLabel"), Body, Dim, TextAlignmentOptions.Left);
            scoreText = Label(tutorialScore, TopLeft, SpLg, 96, Column, 60, "", Display, Ink, TextAlignmentOptions.Left);

            if (settle != null)
            {
                RectTransform actions = Panel(root, TopRight, -Margin, 250, SideWidth, 96);
                BuildSettleButton(actions, 22, settle);
            }

            tutorialGuide = new GameObject("TutorialGuide", typeof(RectTransform)).GetComponent<RectTransform>();
            tutorialGuide.SetParent(canvasRoot, false);
            Stretch(tutorialGuide);
            tutorialShades = new Image[4];
            tutorialEdges = new Image[4];
            Color shade = new Color(.065f, .07f, .08f, .75f);
            for (int i = 0; i < tutorialShades.Length; i++)
            {
                tutorialShades[i] = Box(tutorialGuide, TopLeft, 0, 0, 0, 0, shade, false);
                tutorialEdges[i] = Box(tutorialGuide, TopLeft, 0, 0, 0, 0, Accent, false);
                tutorialEdges[i].raycastTarget = false;
            }

            Image hotspot = Box(tutorialGuide, TopLeft, 0, 0, 0, 0, Color.clear, false);
            hotspot.canvasRenderer.cullTransparentMesh = false;
            tutorialHotspot = hotspot.gameObject.AddComponent<Button>();
            tutorialHotspot.targetGraphic = hotspot;
            tutorialHotspot.transition = Selectable.Transition.None;
            tutorialHotspot.navigation = new Navigation { mode = Navigation.Mode.None };
            tutorialHotspot.onClick.AddListener(() => tutorialAction?.Invoke());

            tutorialArrow = Icon(tutorialGuide, TopLeft, 0, 0, 30, 30, Shapes.Arrow, Accent);
            tutorialArrow.raycastTarget = false;
            tutorialTip = Panel(tutorialGuide, TopLeft, 0, 0, TutorialTipWidth, TutorialKeyHeight);
            Label(tutorialTip, TopLeft, SpLg, 16, TutorialTipWidth - 2 * SpLg, 40, title, Title, Accent, TextAlignmentOptions.Left);
            tutorialInstruction = Label(tutorialTip, TopLeft, SpLg, 62, TutorialTipWidth - 2 * SpLg, 103, "", Body, Ink, TextAlignmentOptions.TopLeft);
            tutorialKey = AddButton(tutorialTip, TopLeft, SpLg, 168, 156, 44, "", () => tutorialAction?.Invoke(), true);
            tutorialKeyText = tutorialKey.GetComponentInChildren<TextMeshProUGUI>();
            Label(tutorialGuide, new Vector2(1, 0), -32, 20, 160, 30, UiText.Get("game.pause"), Caption, Dim, TextAlignmentOptions.Right);

            noticePlate.transform.SetAsLastSibling();
            flash.transform.SetAsLastSibling();
            tutorialFade = Box(canvasRoot, TopLeft, 0, 0, 0, 0, Night, false);
            Stretch(tutorialFade.rectTransform);
        }

        public Rect TutorialScoreBounds => ScreenBounds(tutorialScore);
        public Rect TutorialSettleBounds => ScreenBounds((RectTransform)settleButton.transform);

        public Rect TutorialQueueBounds(int first, int last)
        {
            Rect left = ScreenBounds(chips[first].rectTransform);
            Rect right = ScreenBounds(chips[last].rectTransform);
            return Rect.MinMaxRect(left.xMin, left.yMin, right.xMax, right.yMax);
        }

        public void SetTutorialGuide(string message, Func<Rect> target, string key = null, Action action = null, bool clickTarget = false)
        {
            tutorialInstruction.text = message;
            tutorialTarget = target;
            tutorialAction = action;
            tutorialKeyText.text = key ?? "";
            tutorialKey.gameObject.SetActive(key != null);
            tutorialKey.interactable = true;
            tutorialHotspot.gameObject.SetActive(clickTarget);
            tutorialHotspot.interactable = true;
        }

        public void LockTutorialGuide()
        {
            tutorialKey.interactable = false;
            tutorialHotspot.interactable = false;
        }

        public void SetTutorialFade(float alpha)
        {
            tutorialFade.color = new Color(Night.r, Night.g, Night.b, alpha);
            tutorialFade.gameObject.SetActive(alpha > 0f);
        }

        public void LayoutTutorialGuide()
        {
            if (tutorialTarget == null) return;
            Rect canvas = tutorialGuide.rect;
            Rect target = tutorialTarget();
            if (canvas.width <= 0f || canvas.height <= 0f || target.width <= 0f || target.height <= 0f) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(tutorialGuide, target.min, null, out Vector2 lower);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(tutorialGuide, target.max, null, out Vector2 upper);
            const float padding = 6f;
            Rect focus = Rect.MinMaxRect(Mathf.Max(canvas.xMin, lower.x - padding), Mathf.Max(canvas.yMin, lower.y - padding),
                Mathf.Min(canvas.xMax, upper.x + padding), Mathf.Min(canvas.yMax, upper.y + padding));

            SetGuideRect(tutorialShades[0].rectTransform, canvas, Rect.MinMaxRect(canvas.xMin, focus.yMax, canvas.xMax, canvas.yMax));
            SetGuideRect(tutorialShades[1].rectTransform, canvas, Rect.MinMaxRect(canvas.xMin, canvas.yMin, canvas.xMax, focus.yMin));
            SetGuideRect(tutorialShades[2].rectTransform, canvas, Rect.MinMaxRect(canvas.xMin, focus.yMin, focus.xMin, focus.yMax));
            SetGuideRect(tutorialShades[3].rectTransform, canvas, Rect.MinMaxRect(focus.xMax, focus.yMin, canvas.xMax, focus.yMax));

            const float line = 2f;
            SetGuideRect(tutorialEdges[0].rectTransform, canvas, new Rect(focus.xMin, focus.yMax - line, focus.width, line));
            SetGuideRect(tutorialEdges[1].rectTransform, canvas, new Rect(focus.xMin, focus.yMin, focus.width, line));
            SetGuideRect(tutorialEdges[2].rectTransform, canvas, new Rect(focus.xMin, focus.yMin, line, focus.height));
            SetGuideRect(tutorialEdges[3].rectTransform, canvas, new Rect(focus.xMax - line, focus.yMin, line, focus.height));
            SetGuideRect((RectTransform)tutorialHotspot.transform, canvas, Rect.MinMaxRect(lower.x, lower.y, upper.x, upper.y));

            const float gap = 46f, margin = 16f, arrowSize = 30f;
            bool onRight = focus.xMax + gap + TutorialTipWidth <= canvas.xMax - margin;
            float x = onRight ? focus.xMax + gap : focus.xMin - gap - TutorialTipWidth;
            float height = tutorialKey.gameObject.activeSelf ? TutorialKeyHeight : TutorialTipHeight;
            float y = Mathf.Clamp(focus.center.y - height * .5f, canvas.yMin + margin, canvas.yMax - margin - height);
            SetGuideRect(tutorialTip, canvas, new Rect(x, y, TutorialTipWidth, height));
            float arrowX = onRight ? focus.xMax + (gap - arrowSize) * .5f : focus.xMin - (gap + arrowSize) * .5f;
            SetGuideRect(tutorialArrow.rectTransform, canvas, new Rect(arrowX, focus.center.y - arrowSize * .5f, arrowSize, arrowSize));
            tutorialArrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Turn(onRight ? Direction.Left : Direction.Right));
        }

        private static void SetGuideRect(RectTransform element, Rect canvas, Rect bounds)
        {
            element.anchorMin = element.anchorMax = Vector2.zero;
            element.pivot = Vector2.one * .5f;
            element.anchoredPosition = bounds.center - canvas.min;
            element.sizeDelta = bounds.size;
        }
    }
}
