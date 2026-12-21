using System;
using System.Collections.Generic;
using Ashbound.Application;
using Ashbound.Domain;
using NUnit.Framework;

namespace Ashbound.Tests.EditMode
{
    [Category("AB-062")]
    public sealed class EventSchedulerTests
    {
        [Test]
        public void SaveReloadBindsOnlyFutureBoundariesAndKeepsPlayerChoice()
        {
            var session = new Ashbound.Application.GameSession();
            var id = WorldEventLedger.SaltWagon;
            Assert.That(session.World.Events.Find(id).Phase, Is.EqualTo(WorldEventPhase.Preparing));
            Assert.That(session.World.Events.Discover(id, WorldEventLedger.Letter), Is.True);
            Assert.That(session.World.Events.Accept(id), Is.True);
            Assert.That(session.World.Events.SetTracked(id, true), Is.True);
            session.Clock.Advance(4 * 60);
            var saved = Ashbound.Application.SaveData.Capture(session, 0, 0);
            var restored = saved.Restore();
            var record = restored.World.Events.Find(id);
            Assert.That(record.Phase, Is.EqualTo(WorldEventPhase.Active));
            Assert.That(record.PlayerStatus, Is.EqualTo(PlayerEventStatus.Accepted));
            Assert.That(record.Tracked, Is.True);
            Assert.That(restored.World.EventSchedule.CaptureApplied(),
                Is.EquivalentTo(new[] { SaltWagonTimeline.Prepare, SaltWagonTimeline.Depart }));
            restored.Clock.Advance(2 * 60);
            Assert.That(record.Phase, Is.EqualTo(WorldEventPhase.Decision));
            Assert.That(restored.World.EventSchedule.HasApplied(SaltWagonTimeline.FordDecision), Is.True);
            restored.World.Sleep();
            Assert.That(restored.World.EventSchedule.HasApplied(SaltWagonTimeline.MarketDeadline), Is.True);
            saved.saltWagon.applied = new[] { SaltWagonTimeline.MarketDeadline };
            Assert.Throws<System.IO.InvalidDataException>(() => saved.Restore());
        }

        [Test]
        public void SleepProcessesAllBoundariesAndArrivalInOrderWithoutPlayer()
        {
            var world = new WorldState(new WorldRules(), WorldDefinitions.Village());
            var events = world.EventSchedule;
            var ledger = world.Events;
            var order = new List<string>();
            void Apply(EventAppointment appointment)
            {
                Assert.That(world.Clock.AbsoluteMinute, Is.EqualTo(appointment.Minute));
                order.Add(appointment.Id);
                var salt = WorldEventLedger.SaltWagon;
                switch (appointment.Id)
                {
                    case SaltWagonTimeline.Prepare: Assert.That(ledger.Advance(salt, WorldEventPhase.Preparing), Is.True); break;
                    case SaltWagonTimeline.Depart: Assert.That(ledger.Advance(salt, WorldEventPhase.Active), Is.True); break;
                    case SaltWagonTimeline.FordDecision: Assert.That(ledger.Advance(salt, WorldEventPhase.Decision), Is.True); break;
                    case SaltWagonTimeline.Arrival: Assert.That(ledger.Advance(salt, WorldEventPhase.Resolved), Is.True); break;
                }
            }
            SaltWagonTimeline.ScheduleFirstDay(events, Apply, true);
            SaltWagonTimeline.ScheduleFirstDay(events, Apply, true); // 재등록해도 예약과 첫 효과는 한 번
            Assert.That(SaltWagonTimeline.ScheduleArrival(events, 18 * 60, Apply), Is.True);
            world.Sleep();
            CollectionAssert.AreEqual(new[]
            {
                SaltWagonTimeline.Prepare, SaltWagonTimeline.Depart, SaltWagonTimeline.FordDecision,
                SaltWagonTimeline.MarketDeadline, SaltWagonTimeline.Arrival
            }, order);
            Assert.That(world.Route, Is.EqualTo(GrainRoute.Missed));
            Assert.That(ledger.Find(WorldEventLedger.SaltWagon).PlayerStatus, Is.EqualTo(PlayerEventStatus.Undiscovered));
            Assert.That(ledger.Find(WorldEventLedger.SaltWagon).Phase, Is.EqualTo(WorldEventPhase.Resolved));
        }

        [Test]
        public void TieUsesPriorityThenOrdinalIdAndNeverRunsBeforeTarget()
        {
            var clock = new WorldClock();
            var events = new EventScheduler(clock);
            int until = clock.AbsoluteMinute + 10;
            var order = new List<string>();
            Action<EventAppointment> capture = a => order.Add(a.Id);
            Assert.That(events.Schedule(new EventAppointment("aaa.notify", until, EventPriority.Notify), capture), Is.True);
            Assert.That(events.Schedule(new EventAppointment("aaa.arrival", until, EventPriority.Arrival), capture), Is.True);
            Assert.That(events.Schedule(new EventAppointment("aaa.deadline.b", until, EventPriority.Deadline), capture), Is.True);
            Assert.That(events.Schedule(new EventAppointment("aaa.deadline.a", until, EventPriority.Deadline), capture), Is.True);
            clock.Advance(9.75);
            Assert.That(order, Is.Empty);
            clock.Advance(.25);
            CollectionAssert.AreEqual(new[] { "aaa.deadline.a", "aaa.deadline.b", "aaa.arrival", "aaa.notify" }, order);
            clock.Advance(60);
            Assert.That(order.Count, Is.EqualTo(4));
        }

        [Test]
        public void ClockReentryIsRejectedAndThrownEffectIsNotApplied()
        {
            var clock = new WorldClock();
            var events = new EventScheduler(clock);
            var appointment = new EventAppointment("deadline", clock.AbsoluteMinute + 5, EventPriority.Deadline);
            Assert.That(events.Schedule(appointment, _ => clock.Advance(1)), Is.True);
            Assert.Throws<InvalidOperationException>(() => clock.Advance(5));
            Assert.That(events.HasApplied(appointment.Id), Is.False);
            Assert.That(events.CaptureApplied(), Is.Empty);
            Assert.That(events.Schedule(new EventAppointment(appointment.Id, clock.AbsoluteMinute + 1,
                EventPriority.Arrival), _ => Assert.Fail("실패한 예약을 다시 실행할 수 없습니다.")), Is.False);
        }

        [Test]
        public void RestoredAppliedIdsPreventReplayAndInvalidPayloadLeavesLedgerEmpty()
        {
            var clock = new WorldClock();
            var events = new EventScheduler(clock);
            Assert.That(events.RestoreApplied(new[] { "b", "b" }), Is.False);
            Assert.That(events.CaptureApplied(), Is.Empty);
            Assert.That(events.RestoreApplied(new[] { "b", "a" }), Is.True);
            Assert.That(events.RestoreApplied(Array.Empty<string>()), Is.False);
            Assert.That(events.ApplyAtStart(new EventAppointment("not.in.snapshot", clock.AbsoluteMinute,
                EventPriority.Deadline), _ => Assert.Fail("불러온 회차에서 첫날 초기화를 재실행하면 안 됩니다.")), Is.False);
            CollectionAssert.AreEqual(new[] { "a", "b" }, events.CaptureApplied());
            Assert.That(events.Schedule(new EventAppointment("b", clock.AbsoluteMinute + 1,
                EventPriority.Arrival), _ => Assert.Fail("복원한 효과는 다시 발행하지 않습니다.")), Is.False);
            Assert.That(events.Schedule(new EventAppointment("new", clock.AbsoluteMinute + 1,
                EventPriority.Notify), _ => { }), Is.True);
            clock.Advance(1);
            CollectionAssert.AreEqual(new[] { "a", "b", "new" }, events.CaptureApplied());
        }

        [Test]
        public void RebuildNeverBackdatesArrivalOrReplaysStart()
        {
            var clock = new WorldClock();
            clock.Advance(5 * 60); // 첫날 13시. 이미 끝난 준비와 출발을 다시 호출하면 안 된다.
            var events = new EventScheduler(clock);
            Assert.That(events.RestoreApplied(new[] { SaltWagonTimeline.Prepare, SaltWagonTimeline.Depart }), Is.True);
            var effects = new List<string>();
            SaltWagonTimeline.ScheduleFirstDay(events, a => effects.Add(a.Id), false);
            Assert.That(SaltWagonTimeline.ScheduleArrival(events, 12 * 60, a => effects.Add(a.Id)), Is.False);
            clock.Advance(5 * 60);
            CollectionAssert.AreEqual(new[] { SaltWagonTimeline.FordDecision, SaltWagonTimeline.MarketDeadline }, effects);
        }
    }
}
