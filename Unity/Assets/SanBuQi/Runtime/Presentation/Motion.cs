using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SanBuQi.Presentation
{
    // 按钮和地图出场共用的弹簧。调用处决定是弹一下，还是只做缓动。
    public static class Motion
    {
        public static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * t * (t * (t * 6f - 15f) + 10f);
        }

        public static void Spring(ref float value, ref float velocity, float target, float delta, float stiffness, float damping)
        {
            velocity += (target - value) * stiffness * delta;
            velocity /= 1f + damping * delta;
            value += velocity * delta;
            if (Mathf.Abs(target - value) < .0015f && Mathf.Abs(velocity) < .02f)
            {
                value = target;
                velocity = 0f;
            }
        }

        public static void CenterPivot(RectTransform rect)
        {
            if (rect == null || rect.pivot == Vector2.one * .5f) return;
            Vector2 size = rect.sizeDelta;
            if (size.x == 0f && size.y == 0f) size = rect.rect.size;
            Vector2 pivot = rect.pivot;
            rect.pivot = Vector2.one * .5f;
            rect.anchoredPosition += new Vector2((.5f - pivot.x) * size.x, (.5f - pivot.y) * size.y);
        }
    }

    // 出现时弹到原大。悬停缓动放大，按下压扁，松开再弹回去。
    public sealed class ButtonSpring : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
    {
        private RectTransform rect;
        private Button button;
        private Image focus;
        private Action focusAction;

        public void SetFocusMark(Image mark)
        {
            focus = mark;
            focus.enabled = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
        }

        public void SetFocusAction(Action action) => focusAction = action;

        public void OnSelect(BaseEventData eventData)
        {
            if (focus != null) focus.enabled = true;
            focusAction?.Invoke();
        }
        public void OnDeselect(BaseEventData eventData) { if (focus != null) focus.enabled = false; }
        private float x = .98f;
        private float y = .98f;
        private float vx;
        private float vy;
        private float targetX = 1f;
        private float targetY = 1f;
        private bool spring = true;
        private bool over;
        private bool down;

        private void Awake()
        {
            rect = (RectTransform)transform;
            button = GetComponent<Button>();
            Motion.CenterPivot(rect);
            Apply();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!button.IsInteractable()) return;
            over = true;
            if (down) return;
            spring = false;
            targetX = targetY = 1.012f;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            over = false;
            if (down) return;
            spring = false;
            targetX = targetY = 1f;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!button.IsInteractable()) return;
            down = true;
            spring = true;
            targetX = targetY = .985f;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            down = false;
            spring = true;
            targetX = targetY = over ? 1.012f : 1f;
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, .033f);
            if (spring)
            {
                Motion.Spring(ref x, ref vx, targetX, dt, 340f, 17f);
                Motion.Spring(ref y, ref vy, targetY, dt, 340f, 17f);
            }
            else
            {
                float blend = 1f - Mathf.Exp(-14f * dt);
                x = Mathf.Lerp(x, targetX, blend);
                y = Mathf.Lerp(y, targetY, blend);
                vx = vy = 0f;
            }
            if (rect.localScale.x != x || rect.localScale.y != y) Apply();
        }

        private void Apply() => rect.localScale = new Vector3(x, y, 1f);
    }
}
