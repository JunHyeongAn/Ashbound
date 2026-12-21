using System.Linq;
using Ashbound.Domain;
using NUnit.Framework;

namespace Ashbound.Tests.EditMode
{
    public sealed class TownResidentScheduleTests
    {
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
        public void SchedulesUseOutskirtsAndAvoidSolidBuildingAndRiverBounds()
        {
            foreach (var person in TownResidents.All)
            for (int time = 0; time < 1440; time++)
            {
                var p = person.Sample(time).Position;
                Assert.That(p.X, Is.InRange(-17f, 17f), person.Id);
                Assert.That(System.Math.Abs(p.Y), Is.LessThanOrEqualTo(9f), person.Id);
                Assert.That(System.Math.Abs(p.Y) >= 6.5f || System.Math.Abs(p.X) == 15f,
                    Is.True, person.Id + " uses an outer north/south or east/west lane.");
            }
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
            Assert.That(depart.Position.X, Is.EqualTo(11));
            Assert.That(depart.Position.Y, Is.EqualTo(-9));
            var turn = person.Sample(420);
            Assert.That(turn.Facing, Is.EqualTo(TownFacing.North));
            Assert.That(turn.Position.X, Is.EqualTo(15));
            Assert.That(turn.Position.Y, Is.GreaterThan(-9));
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
