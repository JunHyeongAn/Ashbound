using System;
using Ashbound.Domain;
using NUnit.Framework;

namespace Ashbound.Tests.EditMode
{
    /// <summary>일시정지, 수면 경계와 태양의 연속성을 검증한다.</summary>
    [Category("AB-010")]
    public sealed class WorldClockTests
    {
        /// <summary>자정 직전 멈췄다가 남은 시간만 진행한다.</summary>
        [Test]
        public void Advance_FractionAndPause_RollsOverAtMidnight()
        {
            var clock = new WorldClock();
            clock.Advance(959.75);
            clock.Advance(0);
            Assert.That(clock.MinuteOfDay, Is.EqualTo(1439.75));
            clock.Advance(.25);
            Assert.That(clock.Day, Is.EqualTo(2));
            Assert.That(clock.MinuteOfDay, Is.Zero);
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(-1));
        }

        /// <summary>같은 분에는 ID 순, 다음 날에는 새로 등록한 후속 예약까지 실행한다.</summary>
        [Test]
        public void Advance_Sleep_RunsDueEffectsOnceInOrder()
        {
            var clock = new WorldClock();
            string trace = "";
            clock.Schedule(1080, "b", () => trace += "b");
            clock.Schedule(1080, "a", () =>
            {
                trace += "a";
                clock.Schedule(1800, "c", () => trace += "c");
            });
            Assert.That(clock.Schedule(1080, "b", () => trace += "!"), Is.False);
            clock.Advance(1320);
            clock.Advance(1);
            Assert.That(trace, Is.EqualTo("abc"));
            Assert.That(clock.Schedule(1900, "a", () => trace += "!"), Is.False);
        }

        /// <summary>한 예약이 실패해도 뒤의 효과가 유실되지 않는다.</summary>
        [Test]
        public void Advance_FailingEffect_PreservesRemainingQueue()
        {
            var clock = new WorldClock();
            bool ran = false;
            clock.Schedule(481, "a", () => clock.Advance(1));
            clock.Schedule(481, "b", () => ran = true);
            Assert.Throws<InvalidOperationException>(() => clock.Advance(2));
            Assert.That(ran, Is.False);
            clock.Advance(1);
            Assert.That(ran, Is.True);
        }

        /// <summary>야간에는 직사 그림자가 없고 정오를 기준으로 방향이 반전된다.</summary>
        [Test]
        public void SunPath_FullDay_ShadowTurnsAndFades()
        {
            var dawn = new SunPath(360, 6, 18);
            var morning = new SunPath(480, 6, 18);
            var noon = new SunPath(720, 6, 18);
            var evening = new SunPath(960, 6, 18);
            Assert.That(dawn.Direct, Is.Zero);
            Assert.That(dawn.Warmth, Is.EqualTo(1));
            Assert.That(morning.X, Is.GreaterThan(0));
            Assert.That(evening.X, Is.EqualTo(-morning.X).Within(1e-6));
            Assert.That(Math.Abs(noon.X), Is.LessThan(1e-6));
            Assert.That(Math.Abs(noon.Y), Is.LessThan(Math.Abs(morning.Y)));
            Assert.That(new SunPath(1320, 6, 18).Light, Is.Zero);
        }
    }
}
