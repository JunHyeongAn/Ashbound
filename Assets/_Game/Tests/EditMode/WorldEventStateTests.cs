using System;
using Ashbound.Application;
using Ashbound.Domain;
using NUnit.Framework;

namespace Ashbound.Tests.EditMode
{
    [Category("AB-061")]
    public sealed class WorldEventStateTests
    {
        private const string Salt = WorldEventLedger.SaltWagon;

        [Test]
        public void MultipleSourcesKeepOneEventAndFirstSource()
        {
            var events = new GameSession().World.Events;
            var first = events.Find(Salt);
            Assert.That(events.Discover(Salt, "wrong_source"), Is.False);
            Assert.That(events.Discover(Salt, WorldEventLedger.Carrier), Is.True);
            Assert.That(events.Discover(Salt, WorldEventLedger.Tracks), Is.False);
            Assert.That(events.Discover(Salt, WorldEventLedger.InnRumor), Is.False);
            Assert.That(events.Find(Salt), Is.SameAs(first));
            Assert.That(first.FirstSource, Is.EqualTo(WorldEventLedger.Carrier));
            Assert.That(first.PlayerStatus, Is.EqualTo(PlayerEventStatus.Discovered));
            Assert.That(first.Phase, Is.EqualTo(WorldEventPhase.Preparing));
        }

        [Test]
        public void AbsentPlayerCanDiscoverOnlyAfterWorldFinishes()
        {
            var events = WorldEventLedger.CreateCh01();
            Assert.That(events.SetTracked(Salt, true), Is.False);
            Assert.That(events.Accept(Salt), Is.False);
            Assert.That(events.Advance(Salt, WorldEventPhase.Resolved), Is.False);
            ResolveWorld(events);
            Assert.That(events.Find(Salt).PlayerStatus, Is.EqualTo(PlayerEventStatus.Undiscovered));
            Assert.That(events.Discover(Salt, WorldEventLedger.Market), Is.True);
            Assert.That(events.Find(Salt).PlayerStatus, Is.EqualTo(PlayerEventStatus.LateDiscovered));
            Assert.That(events.Accept(Salt), Is.False);
            Assert.That(events.Complete(Salt), Is.False);
            Assert.That(events.Advance(Salt, WorldEventPhase.Failed), Is.False);
        }

        [Test]
        public void DecliningNeverChangesWorldOrAutomaticallyAccepts()
        {
            var events = WorldEventLedger.CreateCh01();
            Assert.That(events.Discover(Salt, WorldEventLedger.Letter), Is.True);
            Assert.That(events.Decline(Salt), Is.True);
            Assert.That(events.Discover(Salt, WorldEventLedger.Carrier), Is.False);
            Assert.That(events.Accept(Salt), Is.False);
            ResolveWorld(events);
            Assert.That(events.Find(Salt).PlayerStatus, Is.EqualTo(PlayerEventStatus.Declined));
            Assert.That(events.Complete(Salt), Is.False);
        }

        [Test]
        public void TrackingAndAbandonmentDoNotChangeWorldOrEachOther()
        {
            var events = WorldEventLedger.CreateCh01();
            Assert.That(events.Discover(Salt, WorldEventLedger.Letter), Is.True);
            Assert.That(events.Accept(Salt), Is.True);
            Assert.That(events.Accept(Salt), Is.False);
            Assert.That(events.SetTracked(Salt, true), Is.True);
            Assert.That(events.SetTracked(Salt, false), Is.True);
            Assert.That(events.Find(Salt).PlayerStatus, Is.EqualTo(PlayerEventStatus.Accepted));
            Assert.That(events.SetTracked(Salt, true), Is.True);
            Assert.That(events.Abandon(Salt), Is.True);
            Assert.That(events.Find(Salt).Tracked, Is.True);
            ResolveWorld(events);
            Assert.That(events.Find(Salt).PlayerStatus, Is.EqualTo(PlayerEventStatus.Abandoned));
            Assert.That(events.Complete(Salt), Is.False);
        }

        [Test]
        public void CompletionIsExplicitAndOnlyOnce()
        {
            var events = WorldEventLedger.CreateCh01();
            Assert.That(events.Discover(Salt, WorldEventLedger.Letter), Is.True);
            Assert.That(events.Accept(Salt), Is.True);
            Assert.That(events.Complete(Salt), Is.False);
            ResolveWorld(events);
            Assert.That(events.Find(Salt).PlayerStatus, Is.EqualTo(PlayerEventStatus.Accepted));
            Assert.That(events.Complete(Salt), Is.True);
            Assert.That(events.Complete(Salt), Is.False);
        }

        [Test]
        public void NewSessionsHaveIndependentEventsAndUnchangedGrainDeadline()
        {
            var first = new GameSession();
            var second = new GameSession();
            Assert.That(first.World.Events.Discover(Salt, WorldEventLedger.Ford), Is.True);
            first.Clock.Advance(first.World.Rules.Deadline - first.AbsoluteMinute);
            Assert.That(first.World.Route, Is.EqualTo(GrainRoute.Missed));
            Assert.That(second.World.Route, Is.EqualTo(GrainRoute.Open));
            Assert.That(second.World.Events.Find(Salt).PlayerStatus, Is.EqualTo(PlayerEventStatus.Undiscovered));
        }

        [Test]
        public void DuplicateDefinitionsAndUnknownIdsAreRejected()
        {
            var custom = new WorldEventDefinition("test.custom", "source");
            Assert.Throws<ArgumentException>(() => new WorldEventLedger(custom, custom));
            Assert.Throws<ArgumentException>(() => new WorldEventDefinition("test.custom", "source", "source"));
            var events = new WorldEventLedger(custom);
            Assert.That(events.Advance("unknown", WorldEventPhase.Preparing), Is.False);
            Assert.That(events.Discover("unknown", "source"), Is.False);
            Assert.That(events.Discover(custom.Id, "source"), Is.True);
        }

        private static void ResolveWorld(WorldEventLedger events)
        {
            Assert.That(events.Advance(Salt, WorldEventPhase.Preparing), Is.True);
            Assert.That(events.Advance(Salt, WorldEventPhase.Preparing), Is.False);
            Assert.That(events.Advance(Salt, WorldEventPhase.Active), Is.True);
            Assert.That(events.Advance(Salt, WorldEventPhase.Decision), Is.True);
            Assert.That(events.Advance(Salt, WorldEventPhase.Resolved), Is.True);
        }
    }
}
