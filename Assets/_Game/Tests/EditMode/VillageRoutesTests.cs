using Ashbound.Domain;
using NUnit.Framework;

namespace Ashbound.Tests.EditMode
{
    /// <summary>편집기와 런타임이 공유하는 배치 제한을 검사한다.</summary>
    [Category("AB-006")]
    public sealed class VillageRoutesTests
    {
        private static (float x, float y)[] Layout() =>
            new (float, float)[] { (-6,-2), (5,2), (16.5f,-3.1f), (2,12.4f), (-2,-3) };

        /// <summary>기본 지도에서 모든 입구는 출발점과 연결된다.</summary>
        [Test]
        public void Validate_Default_AllReachable() =>
            Assert.That(VillageRoutes.Validate(Layout()), Is.Empty);

        /// <summary>건물 중복, 강변 이탈, 시작점 차단, 상자와 겹침을 각각 거부한다.</summary>
        [TestCase(0, -2, -3)]
        [TestCase(2, 1, -3)]
        [TestCase(3, 0, 3)]
        [TestCase(4, 0, -1)]
        [TestCase(1, 3, -1)]
        public void Validate_Blocked_ReturnsReason(int i, float x, float y)
        {
            var points = Layout();
            points[i] = (x,y);
            Assert.That(VillageRoutes.Validate(points), Is.Not.Empty);
        }
    }
}
