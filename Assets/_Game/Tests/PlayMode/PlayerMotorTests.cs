using System.Collections;
using Ashbound.Unity;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Ashbound.Tests.PlayMode
{
    /// <summary>속도 계산과 실제 Player/Move → 물리 충돌 경로를 분리해 검증한다.</summary>
    [Category("AB-004")]
    public sealed class PlayerMotorTests
    {
        /// <summary>정지·아날로그·대각선의 입력 크기와 방향을 검증한다.</summary>
        [Test]
        public void CalculateVelocity_ClampsOnlyAboveOne()
        {
            Assert.That(PlayerMotor.CalculateVelocity(Vector2.zero, 4), Is.EqualTo(Vector2.zero));
            Assert.That(PlayerMotor.CalculateVelocity(Vector2.left * .5f, 4), Is.EqualTo(Vector2.left * 2));
            var diagonal = PlayerMotor.CalculateVelocity(Vector2.one, 4);
            Assert.That(diagonal.magnitude, Is.EqualTo(4).Within(.001f));
            Assert.That(diagonal.x, Is.EqualTo(diagonal.y));
        }

        /// <summary>격리된 위치에서 D를 누르고 벽에 닿은 다음 A로 이탈하고 정지한다.</summary>
        [UnityTest]
        public IEnumerator PlayerMove_PressesAgainstWall_StopsAndCanReverse()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var actor = new GameObject("AB-004 actor");
            var wall = new GameObject("AB-004 wall");
            var action = InputSystem.actions.FindAction("Player/Move", true);
            bool wasEnabled = action.enabled;
            try
            {
                actor.transform.position = new Vector3(100, 100);
                wall.transform.position = new Vector3(102, 100);
                wall.AddComponent<BoxCollider2D>().size = new Vector2(.2f, 4f);
                var body = actor.AddComponent<Rigidbody2D>();
                actor.AddComponent<CircleCollider2D>().radius = .32f;
                actor.AddComponent<PlayerMotor>().Initialize(4);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D));
                yield return null;
                for (int i = 0; i < 35; i++) yield return new WaitForFixedUpdate();
                Assert.That(body.position.x, Is.InRange(101.45f, 101.65f));

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.A));
                yield return null;
                for (int i = 0; i < 6; i++) yield return new WaitForFixedUpdate();
                Assert.That(body.position.x, Is.LessThan(101.4f));

                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                yield return null;
                yield return new WaitForFixedUpdate();
                Assert.That(body.linearVelocity.sqrMagnitude, Is.LessThan(.001f));
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                if (!wasEnabled) action.Disable();
                Object.Destroy(actor);
                Object.Destroy(wall);
            }
        }
    }
}
