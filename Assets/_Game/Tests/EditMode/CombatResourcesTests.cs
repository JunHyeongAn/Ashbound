using System.IO;
using Ashbound.Application;
using Ashbound.Domain;
using NUnit.Framework;

namespace Ashbound.Tests.EditMode
{
    [Category("AB-052")]
    public sealed class CombatResourcesTests
    {
        [Test]
        public void ExhaustedAttackCannotSpendOrExtendRecovery()
        {
            var state = new CombatResources();
            Assert.That(state.TrySpend(100, .5f), Is.True);
            Assert.That(state.TrySpend(1, 3), Is.False);
            Assert.That(state.TrySpend(float.NaN, 3), Is.False);
            Assert.That(state.Stamina, Is.Zero);
            Assert.That(state.RecoveryDelay, Is.EqualTo(.5f));
            state.Advance(.25f, 20);
            Assert.That(state.Stamina, Is.Zero);
            state.Advance(.75f, 20);
            Assert.That(state.Stamina, Is.EqualTo(10));
            state.Advance(15, 20);
            Assert.That(state.Stamina, Is.EqualTo(100));
        }

        [Test]
        public void HitPriorityUsesAtMostOneDefenseCost()
        {
            var state = new CombatResources();
            Assert.That(state.Receive(18, .5f, true, true, true, 8, 20), Is.EqualTo(ImpactOutcome.Evaded));
            Assert.That(state.Stamina, Is.EqualTo(100));
            Assert.That(state.Receive(18, .5f, false, true, true, 8, 20), Is.EqualTo(ImpactOutcome.Parried));
            Assert.That(state.Stamina, Is.EqualTo(92));
            Assert.That(state.Receive(18, .5f, false, false, true, 8, 20), Is.EqualTo(ImpactOutcome.Blocked));
            Assert.That(state.Stamina, Is.EqualTo(72));
            Assert.That(state.Health, Is.EqualTo(100));
            Assert.That(state.TrySpend(67), Is.True);
            Assert.That(state.Receive(18, .5f, false, true, true, 8, 20), Is.EqualTo(ImpactOutcome.Hurt));
            Assert.That(state.Stamina, Is.EqualTo(5));
            Assert.That(state.Health, Is.EqualTo(82));
            Assert.That(state.TrySpend(1), Is.False);
            state.Advance(.75f, 20);
            Assert.That(state.Stamina, Is.EqualTo(10));
            Assert.That(state.CanAct, Is.True);
            Assert.That(state.Receive(1000, 0, false, false, false, 8, 20), Is.EqualTo(ImpactOutcome.Hurt));
            Assert.That(state.Health, Is.Zero);
            Assert.That(state.TrySpend(1), Is.False);
        }

        [Test]
        public void CombatTimersAreIndependentOfWorldClockAndPractice()
        {
            var session = new GameSession();
            session.Combat.Receive(30, .5f, false, false, false, 8, 20, 2);
            Assert.That(session.Combat.TrySpend(1), Is.False);
            session.Clock.Advance(120);
            Assert.That(session.Combat.StaggerRemaining, Is.EqualTo(.5f));
            var training = new PracticeDuel();
            training.Start(3, 4, 1, .2f, 20, 10);
            training.Attack();
            training.Step(1, false, true);
            Assert.That(training.Health, Is.EqualTo(2));
            Assert.That(session.Combat.Health, Is.EqualTo(70));
            Assert.That(session.Combat.Stamina, Is.EqualTo(100));
        }

        [Test]
        public void VersionSixRoundTripAndVersionFiveMigrationKeepRegion()
        {
            var session = new GameSession();
            Assert.That(session.Travel("dock_crossroads_a", default), Is.True);
            Assert.That(session.Combat.TrySpend(25, 2), Is.True);
            session.Combat.Receive(30, .5f, false, false, false, 8, 20);
            var dto = SaveData.Capture(session, 2, -1);
            Assert.That(dto.version, Is.EqualTo(SaveData.CurrentVersion));
            var copy = dto.Restore();
            Assert.That(copy.Combat.Health, Is.EqualTo(70));
            Assert.That(copy.Combat.Stamina, Is.EqualTo(75));
            Assert.That(copy.Combat.RecoveryDelay, Is.EqualTo(2));
            Assert.That(copy.Combat.StaggerRemaining, Is.EqualTo(.5f));
            Assert.That(copy.CurrentRegionId, Is.EqualTo("crossroads"));

            dto.version = 5;
            dto.endMarker = "ashbound-v5";
            dto.combat = null;
            copy = dto.Restore();
            Assert.That(copy.Combat.Health, Is.EqualTo(100));
            Assert.That(copy.Combat.Stamina, Is.EqualTo(100));
            Assert.That(copy.Combat.RecoveryDelay, Is.Zero);
            Assert.That(copy.Combat.StaggerRemaining, Is.Zero);
            Assert.That(copy.CurrentRegionId, Is.EqualTo("crossroads"));
            Assert.That(copy.LastEntranceId, Is.EqualTo("dock_crossroads_b"));
        }

        [Test]
        public void InvalidCombatSaveDoesNotMutateExistingSession()
        {
            var session = new GameSession();
            var dto = SaveData.Capture(session, 0, 0);
            dto.combat = null;
            Assert.Throws<InvalidDataException>(() => dto.Restore());
            dto.combat = new[] { 99.5f, 100, 0, 0 };
            Assert.Throws<InvalidDataException>(() => dto.Restore());
            dto.combat = new[] { 100, float.NaN, 0, 0 };
            Assert.Throws<InvalidDataException>(() => dto.Restore());
            dto.combat = new[] { 100f, 100, 11, 0 };
            Assert.Throws<InvalidDataException>(() => dto.Restore());
            Assert.That(session.Combat.Health, Is.EqualTo(100));
        }
    }
}
