using System.Collections;
using NUnit.Framework;
using SanBuQi.Application;
using SanBuQi.Core;
using SanBuQi.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace SanBuQi.Tests
{
    public sealed class PresentationTests
    {
        [UnityTest]
        public IEnumerator MenuAndBoardCanRenderWithChineseFont()
        {
            var camera = new GameObject("TestCamera", typeof(Camera)); camera.tag = "MainCamera";
            var hud = new GameObject("TestHud").AddComponent<GameHud>(); hud.Initialize();
            hud.Menu(0, () => { }, null, null, "", null, () => { }, () => { }, () => { });
            yield return null;
            Assert.IsNotNull(TMP_Settings.instance);
            TextMeshProUGUI[] labels = hud.GetComponentsInChildren<TextMeshProUGUI>();
            Assert.IsTrue(System.Array.Exists(labels, label => label.text == "开始游戏"));
            foreach (TextMeshProUGUI label in labels)
            {
                Assert.IsNotNull(label.font); Assert.IsTrue(label.font.HasCharacter('棋', false, true));
            }
            var rows = new string[21]; for (int y = 0; y < 21; y++) rows[y] = new string('.', 21);
            rows[10] = "..........S..........";
            GameState state = GameEngine.CreateGame(new MapDefinition { id = "test", name = "测试", rows = rows }, new Rules(), 1);
            var board = new GameObject("TestBoard").AddComponent<BoardView>(); board.Initialize(state);
            yield return null;
            Assert.AreEqual(board.World(state.position), board.PlayerPosition);
            Object.Destroy(hud.gameObject); Object.Destroy(board.gameObject); Object.Destroy(camera);
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator DialogKeepsFocusInsideAndReturnsToMenuAction()
        {
            var events = new GameObject("UI", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var hud = new GameObject("HUD").AddComponent<GameHud>();
            try
            {
                hud.Initialize();
                hud.Menu(8, () => { }, () => { }, null, "", null, () => { }, () => { }, () => { });
                var system = events.GetComponent<EventSystem>();
                GameObject resume = system.currentSelectedGameObject;
                Assert.AreEqual(UiText.Get("menu.continue"), resume.GetComponentInChildren<TextMeshProUGUI>().text);
                hud.OpenModal(UiText.Get("menu.difficulty"));
                hud.DifficultyOption("标准", "标准地图", () => { }, true);
                Assert.IsFalse(resume.GetComponent<Button>().IsInteractable());
                Assert.AreNotSame(resume, system.currentSelectedGameObject);
                hud.CloseModal();
                Assert.AreSame(resume, system.currentSelectedGameObject);
                Assert.IsTrue(resume.GetComponent<Button>().IsInteractable());
            }
            finally
            {
                Object.Destroy(hud.gameObject);
                Object.Destroy(events);
            }
            yield return null;
        }

        [Test]
        public void KeyboardProducesOneCommandPerPress()
        {
            InputSettings.UpdateMode previousMode = InputSystem.settings.updateMode;
            InputSettings.BackgroundBehavior previousBackground = InputSystem.settings.backgroundBehavior;
#if UNITY_EDITOR
            InputSettings.EditorInputBehaviorInPlayMode previousEditor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            var events = new GameObject("TestPointerUI", typeof(EventSystem), typeof(InputSystemUIInputModule));
            GameInput.ConfigurePointerUi(events.GetComponent<InputSystemUIInputModule>());
            try
            {
                using (var input = new GameInput(new PlayerSettings()))
                {
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W)); InputSystem.Update();
                    Assert.IsTrue(keyboard.wKey.isPressed, "Simulated W event must reach the keyboard device.");
                    Assert.AreEqual(GameCommand.Up, input.ReadCommand());
                    InputSystem.Update(); Assert.IsNull(input.ReadCommand());
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState()); InputSystem.Update();
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.RightArrow)); InputSystem.Update();
                    Assert.AreEqual(GameCommand.Right, input.ReadCommand());
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState()); InputSystem.Update();
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space)); InputSystem.Update();
                    Assert.AreEqual(GameCommand.Settle, input.ReadCommand());
                }
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                Object.DestroyImmediate(events);
                InputSystem.settings.updateMode = previousMode;
                InputSystem.settings.backgroundBehavior = previousBackground;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode = previousEditor;
#endif
            }
        }
    }
}
