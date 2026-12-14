using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SanBuQi.Presentation
{
    // 列表行被点到或用键盘选中时，只换右边的棋盘，不开始播放。
    sealed class ReplayRowSignal : MonoBehaviour, IPointerEnterHandler, ISelectHandler
    {
        public Action Focus, Selected;
        public void OnPointerEnter(PointerEventData eventData) => Focus?.Invoke();
        public void OnSelect(BaseEventData eventData)
        {
            Selected?.Invoke();
            Focus?.Invoke();
        }
    }
}
