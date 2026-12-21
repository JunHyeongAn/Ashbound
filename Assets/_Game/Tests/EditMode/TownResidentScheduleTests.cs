using System.Linq;
using Ashbound.Domain;
using NUnit.Framework;

namespace Ashbound.Tests.EditMode
{
    public sealed class TownResidentScheduleTests
    {
        [Test]
        public void ClockChoosesAppointmentsWithoutDictatingWalkCoordinates()
        {
            var courier = TownResidents.All[2];
            var visit = courier.Appointment(480);
            Assert.That(visit.Activity, Is.EqualTo(TownActivity.Work));
            Assert.That(courier.Appointment(480.75), Is.SameAs(visit));
            var first = courier.DutyWaypoint(visit, 1);
            var second = courier.DutyWaypoint(visit, 2);
            Assert.That(first.X, Is.Not.EqualTo(visit.Position.X));
            Assert.That(second.Y, Is.Not.EqualTo(first.Y));
            var home = courier.Appointment(1370);
            Assert.That(home.Activity, Is.EqualTo(TownActivity.Home));
            Assert.That(courier.DutyWaypoint(home, 2), Is.EqualTo(home.Position));
        }

        [Test]
        public void EachNewVillagerHasUniqueNameJobAndNoF01Id()
        {
            var people = TownResidents.All.ToArray();
            Assert.That(people, Has.Length.EqualTo(6));
            Assert.That(people.Select(p => p.Id).Distinct().Count(), Is.EqualTo(6));
            Assert.That(people.Select(p => p.Name).Distinct().Count(), Is.EqualTo(6));
            Assert.That(people.Select(p => p.Job).Distinct().Count(), Is.EqualTo(6));
            CollectionAssert.DoesNotContain(people.Select(p => p.Id).ToArray(), "npc.baker");
            CollectionAssert.DoesNotContain(people.Select(p => p.Id).ToArray(), "npc.guard");
            CollectionAssert.DoesNotContain(people.Select(p => p.Id).ToArray(), "npc.boatman");
        }

        [Test]
        public void SchedulesUseLanesAndKeepClearOfCoreBuildings()
        {
            foreach (var person in TownResidents.All)
            for (double time = 0; time < 1440; time += .5)
            {
                var p = person.Sample(time).Position;
                Assert.That(p.X, Is.InRange(-18f, 18f), person.Id);
                Assert.That(System.Math.Abs(p.Y), Is.LessThanOrEqualTo(13f), person.Id);
                bool outskirts = System.Math.Abs(p.Y) >= 5.5f || System.Math.Abs(p.X) >= 15f;
                bool courierLane = person.Id == "npc.yeoul" && System.Math.Abs(p.X) <= .75f && p.Y >= 2f;
                Assert.That(outskirts || courierLane, Is.True,
                    person.Id + " uses the outer paths or the courier's middle lane.");
            }
        }

        [Test]
        public void EachShiftIncludesRepeatedMotionAndStopsWithoutDepartingItsVisit()
        {
            foreach (var person in TownResidents.All)
            for (int i = 1; i < person.Visits.Count - 1; i++)
            {
                var visit = person.Visits[i];
                int next = person.Visits[i + 1].Depart;
                int starts = 0, pauses = 0;
                bool moved = false;
                for (double time = visit.Arrive; time < next; time += .25)
                {
                    var sample = person.Sample(time);
                    Assert.That(sample.Activity, Is.EqualTo(visit.Activity), person.Id);
                    Assert.That(sample.Line, Is.EqualTo(visit.Line), person.Id);
                    if (sample.Moving && !moved) starts++;
                    if (!sample.Moving && moved) pauses++;
                    moved = sample.Moving;
                }

                Assert.That(starts, Is.GreaterThanOrEqualTo(8), person.Id); // 적어도 2회, 4구간씩
                Assert.That(pauses, Is.GreaterThanOrEqualTo(8), person.Id);
                var depart = person.Sample(next);
                Assert.That(depart.Position.X, Is.EqualTo(visit.Position.X), person.Id);
                Assert.That(depart.Position.Y, Is.EqualTo(visit.Position.Y), person.Id);
            }
        }

        [Test]
        public void CourierMovesNearSpawnWithinFirstEightMinutesAndSamplingNeverUsesFrameHistory()
        {
            var courier = TownResidents.All.Single(p => p.Id == "npc.yeoul");
            var start = courier.Sample(WorldTime.StartMinute);
            Assert.That(start.Position.X, Is.InRange(-.75f, .75f));
            Assert.That(start.Position.Y, Is.InRange(2f, 3f));
            Assert.That(Enumerable.Range(WorldTime.StartMinute, 8).Select(t => courier.Sample(t))
                .Any(s => s.Moving && (s.Position.X != start.Position.X || s.Position.Y != start.Position.Y)), Is.True);

            var fixedTime = courier.Sample(483.5);
            courier.Sample(1255);
            var sameTime = courier.Sample(483.5);
            Assert.That(sameTime.Position.X, Is.EqualTo(fixedTime.Position.X));
            Assert.That(sameTime.Position.Y, Is.EqualTo(fixedTime.Position.Y));
            Assert.That(sameTime.Facing, Is.EqualTo(fixedTime.Facing));
            Assert.That(sameTime.Moving, Is.EqualTo(fixedTime.Moving));
        }

        [Test]
        public void WorkEveningAndHomeShowDifferentLinesAndPlaces()
        {
            foreach (var person in TownResidents.All)
            {
                var work = person.Sample(10 * 60);
                var evening = person.Sample(19 * 60);
                var home = person.Sample(23 * 60);
                Assert.That(work.Activity, Is.EqualTo(TownActivity.Work), person.Id);
                Assert.That(evening.Activity, Is.EqualTo(TownActivity.Evening), person.Id);
                Assert.That(home.Activity, Is.EqualTo(TownActivity.Home), person.Id);
                Assert.That(work.Line, Is.Not.EqualTo(evening.Line), person.Id);
                Assert.That(home.Line, Is.Not.EqualTo(evening.Line), person.Id);
                Assert.That(work.Position.X != evening.Position.X || work.Position.Y != evening.Position.Y, Is.True, person.Id);
            }
        }

        [Test]
        public void ScheduledCornerTurnsAndMidnightHaveNoPositionJump()
        {
            var person = TownResidents.All.Single(p => p.Id == "npc.muun");
            var depart = person.Sample(400);
            Assert.That(depart.Activity, Is.EqualTo(TownActivity.Walking));
            Assert.That(depart.Facing, Is.EqualTo(TownFacing.East));
            Assert.That(depart.Position.X, Is.EqualTo(11.35f));
            Assert.That(depart.Position.Y, Is.EqualTo(-12.4f));
            var turn = person.Sample(420);
            Assert.That(turn.Facing, Is.EqualTo(TownFacing.North));
            Assert.That(turn.Position.X, Is.EqualTo(15));
            Assert.That(turn.Position.Y, Is.GreaterThan(-12.4f));
            var arrived = person.Sample(435);
            Assert.That(arrived.Activity, Is.EqualTo(TownActivity.Work));
            Assert.That(arrived.Position.Y, Is.EqualTo(6.5));

            foreach (var resident in TownResidents.All)
            {
                var before = resident.Sample(1439.99);
                var after = resident.Sample(1440);
                Assert.That(after.Position.X, Is.EqualTo(before.Position.X), resident.Id);
                Assert.That(after.Position.Y, Is.EqualTo(before.Position.Y), resident.Id);
                Assert.That(resident.Sample(1440 + 600).Line, Is.EqualTo(resident.Sample(600).Line), resident.Id);
            }
        }
    }
}
