using Ashbound.Domain;
using NUnit.Framework;

namespace Ashbound.Tests.EditMode
{
    /// <summary>물리 판정 결과를 입력으로 거리와 누름 상태를 검증한다.</summary>
    [Category("AB-007")]
    public sealed class InteractionFocusTests
    {
        private static void Scan(InteractionFocus focus, string id)
        {
            focus.BeginScan(1);
            focus.Consider(id, 1, true);
            focus.EndScan();
        }

        /// <summary>범위 경계는 포함하고 더 가까운 벽 뒤 후보와 범위 밖은 제외한다.</summary>
        [Test]
        public void Select_FiltersBlockedAndFar_IncludesBoundary()
        {
            var focus = new InteractionFocus();
            focus.BeginScan(2);
            focus.Consider("blocked", .2f, false);
            focus.Consider("far", 4.01f, true);
            focus.EndScan();
            Assert.That(focus.Current, Is.Null);
            Scan(focus, "gate");
            Assert.That(focus.Current, Is.EqualTo("gate"));
        }

        /// <summary>입력 순서가 뒤집혀도 같은 결과여야 한다.</summary>
        [TestCase("gate", "dock")]
        [TestCase("dock", "gate")]
        public void Select_SameDistance_UsesOrdinalId(string a, string b)
        {
            var focus = new InteractionFocus();
            focus.BeginScan(2);
            focus.Consider("barn", 2, true);
            focus.Consider(a, 1, true);
            focus.Consider(b, 1, true);
            focus.EndScan();
            Assert.That(focus.Current, Is.EqualTo("dock"));
        }

        [Test]
        public void HoldKeepsMovingNpcWhileARelatedSignGetsCloser()
        {
            var focus = new InteractionFocus();
            Scan(focus, "npc.baker");
            focus.Press();
            focus.BeginScan(1);
            focus.Consider("market", .1f, true);
            focus.Consider("npc.baker", .9f, true);
            focus.EndScan();
            Assert.That(focus.Current, Is.EqualTo("npc.baker"));
            Assert.That(focus.Complete(), Is.EqualTo("npc.baker"));

            Scan(focus, "npc.baker");
            focus.Press();
            focus.BeginScan(1);
            focus.Consider("market", .1f, true);
            focus.Consider("npc.baker", .9f, false);
            focus.EndScan();
            Assert.That(focus.Complete(), Is.Null);
        }

        /// <summary>이탈 후 복귀와 취소는 무효이며 재입력하면 한 번 성공한다.</summary>
        [Test]
        public void Hold_TargetChangedOrCanceled_RequiresFreshPress()
        {
            var focus = new InteractionFocus();
            Scan(focus, "home");
            focus.Press();
            Scan(focus, "gate");
            Scan(focus, "home");
            Assert.That(focus.Complete(), Is.Null);
            focus.Press();
            focus.Cancel();
            Assert.That(focus.Complete(), Is.Null);
            focus.Press();
            Assert.That(focus.Complete(), Is.EqualTo("home"));
            Assert.That(focus.Complete(), Is.Null);
        }
    }
}
