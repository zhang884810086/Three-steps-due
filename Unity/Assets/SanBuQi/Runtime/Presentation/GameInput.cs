using System;
using SanBuQi.Application;
using SanBuQi.Core;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace SanBuQi.Presentation
{
    public sealed class GameInput : IDisposable
    {
        private static readonly string[] Arrows = { "upArrow", "downArrow", "leftArrow", "rightArrow" };
        private static readonly Key[] ArrowKeys = { Key.UpArrow, Key.DownArrow, Key.LeftArrow, Key.RightArrow };

        private readonly InputAction[] actions = new InputAction[5];
        private readonly InputAction pause;
        private InputActionRebindingExtensions.RebindingOperation rebinding;
        private int ignorePauseFrames;

        public bool IsRebinding => rebinding != null;
        public string BindingName(int index) => actions[index].GetBindingDisplayString(0);

        public static void ConfigurePointerUi(InputSystemUIInputModule module) => SetMenuNavigation(module, false);

        public static void SetMenuNavigation(InputSystemUIInputModule module, bool enabled)
        {
            EventSystem events = module.GetComponent<EventSystem>();
            if (events != null) events.sendNavigationEvents = enabled;
            module.deselectOnBackgroundClick = false;
            // 走棋时释放 Navigate 的组合绑定，否则方向键可能被 UI 先处理。
            if (enabled)
            {
                module.move?.action.Enable();
                module.submit?.action.Enable();
            }
            else
            {
                module.move?.action.Disable();
                module.submit?.action.Disable();
            }
        }

        public GameInput(PlayerSettings settings)
        {
            for (int i = 0; i < actions.Length; i++)
            {
                actions[i] = new InputAction(((GameCommand)i).ToString(), InputActionType.Button);
                actions[i].AddBinding(settings.bindings[i]);
                if (i < 4) actions[i].AddBinding("<Keyboard>/" + Arrows[i]);
                actions[i].Enable();
            }
            pause = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            pause.Enable();
        }

        public bool PausePressed
        {
            get
            {
                if (ignorePauseFrames > 0)
                {
                    ignorePauseFrames--;
                    return false;
                }
                return !IsRebinding && pause.WasPressedThisFrame();
            }
        }

        public GameCommand? ReadCommand()
        {
            if (IsRebinding) return null;
            for (int i = 0; i < actions.Length; i++)
                if (actions[i].WasPressedThisFrame()) return (GameCommand)i;

            // 动作若被 UI 吃掉，方向键仍从设备读一次。方向键始终保留。
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return null;
            for (int i = 0; i < 4; i++)
                if (keyboard[ArrowKeys[i]].wasPressedThisFrame) return (GameCommand)i;
            return null;
        }

        public void Rebind(int index, PlayerSettings settings, Action completed)
            => Rebind(index, settings, _ => completed());

        public void Rebind(int index, PlayerSettings settings, Action<bool> completed)
        {
            if (IsRebinding) return;
            InputAction action = actions[index];
            action.Disable();
            rebinding = action.PerformInteractiveRebinding(0).WithControlsHavingToMatchPath("<Keyboard>")
                .WithCancelingThrough("<Keyboard>/escape").WithControlsExcluding("<Keyboard>/escape")
                .OnCancel(operation => FinishRebind(action, completed, false))
                .OnComplete(operation => {
                    string path = action.bindings[0].effectivePath;
                    bool duplicate = false;
                    for (int i = 0; i < settings.bindings.Length; i++)
                        if (i != index && string.Equals(settings.bindings[i], path, StringComparison.OrdinalIgnoreCase)) duplicate = true;
                    for (int i = 0; i < Arrows.Length; i++)
                        if (i != index && string.Equals(path, "<Keyboard>/" + Arrows[i], StringComparison.OrdinalIgnoreCase))
                            duplicate = true;
                    if (duplicate) action.ApplyBindingOverride(0, settings.bindings[index]);
                    else settings.bindings[index] = path;
                    FinishRebind(action, completed, duplicate);
                });
            rebinding.Start();
        }

        private void FinishRebind(InputAction action, Action<bool> completed, bool duplicate)
        {
            rebinding.Dispose();
            rebinding = null;
            action.Enable();
            ignorePauseFrames = 2;
            completed(duplicate);
        }

        public void Dispose()
        {
            rebinding?.Dispose();
            rebinding = null;
            foreach (InputAction action in actions) action.Dispose();
            pause.Dispose();
        }
    }
}
