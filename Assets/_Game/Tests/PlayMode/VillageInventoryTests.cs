using System.Collections;
using Ashbound.Unity;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Ashbound.Tests.PlayMode
{
    public sealed class VillageInventoryTests
    {
        [UnityTest]
        public IEnumerator IKeyOpensBagWithLiveContentsAndEscapeRestoresGameplay()
        {
            const string path = "Assets/_Game/Scenes/Village.unity";
            yield return SceneManager.LoadSceneAsync(SceneUtility.GetBuildIndexByScenePath(path));
            yield return null;
            var inventory = Object.FindFirstObjectByType<VillageInventory>();
            var host = inventory.GetComponent<SessionHost>();
            var motor = inventory.GetComponentInChildren<PlayerMotor>();
            var interaction = InputSystem.actions.FindAction("Player/Interact", true);
            var keyboard = InputSystem.AddDevice<Keyboard>();
            float previousScale = Time.timeScale;
            try
            {
                Assert.IsFalse(inventory.IsOpen);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Tab));
                yield return null;
                Assert.IsFalse(inventory.IsOpen, "이전 Tab 단축키는 남아 있지 않아야 한다.");
                var world = host.Session.World;
                Assert.IsTrue(world.BuyBread());
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.I));
                yield return null;
                Assert.IsTrue(inventory.IsOpen);
                Assert.AreEqual((world.Coins, world.Bread), inventory.Contents);
                Assert.AreEqual(1, inventory.Contents.bread);
                Assert.IsFalse(motor.enabled);
                Assert.IsFalse(interaction.enabled);
                Assert.AreEqual(0f, Time.timeScale);
                int minute = host.Session.AbsoluteMinute;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                yield return new WaitForSecondsRealtime(.15f);
                Assert.AreEqual(minute, host.Session.AbsoluteMinute);

                // E를 누른 채 닫아도 그 키가 실제 대화로 재생되지 않는다.
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape, Key.E));
                yield return null;
                yield return null;
                Assert.IsTrue(inventory.IsOpen);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                yield return null;
                Assert.IsFalse(inventory.IsOpen);
                Assert.IsTrue(motor.enabled);
                Assert.IsTrue(interaction.enabled);
                Assert.AreEqual(previousScale, Time.timeScale);
            }
            finally
            {
                inventory.enabled = false;
                Time.timeScale = previousScale;
                InputSystem.RemoveDevice(keyboard);
            }
        }
    }
}
