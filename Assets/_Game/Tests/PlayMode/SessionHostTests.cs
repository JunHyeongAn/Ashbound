using System.Collections;
using Ashbound.Unity;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Ashbound.Tests.PlayMode
{
    /// <summary>프로젝트 씬에 의존하지 않고 실제 컴포넌트 수명 주기를 검사한다.</summary>
    [Category("AB-002")]
    public sealed class SessionHostTests
    {
        /// <summary>활성 오브젝트에 추가할 때 초기화되고 다음 프레임에도 같은 세션을 제공한다.</summary>
        [UnityTest]
        public IEnumerator SessionHost_AfterOneFrame_KeepsOriginalSession()
        {
            var owner = new GameObject("AB-002 SessionHost");
            try
            {
                var host = owner.AddComponent<SessionHost>();
                var original = host.Session;
                Assert.That(original, Is.Not.Null);
                Assert.That(original.AbsoluteMinute, Is.EqualTo(480));

                yield return null;

                Assert.That(host.Session, Is.SameAs(original));
            }
            finally
            {
                // 단언 실패 시에도 다음 테스트에 임시 오브젝트를 남기지 않는다.
                Object.Destroy(owner);
            }
        }
    }
}
