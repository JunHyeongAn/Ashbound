using System;
using Ashbound.Application;
using Ashbound.Domain;
using NUnit.Framework;

namespace Ashbound.Tests.EditMode
{
    [Category("AB-009")]
    public sealed class WorldStateTests
    {
        [Test]
        public void World_InitialValues_AreIndependent()
        {
            var world = new GameSession().World;
            Assert.That((world.Coins,world.Stock,world.Price,world.Bread), Is.EqualTo((10,3,3,0)));
            world.BuyBread();
            Assert.That(new GameSession().World.Coins, Is.EqualTo(10));
            Assert.Throws<ArgumentException>(() => new WorldDefinitions("x","x"));
            Assert.Throws<ArgumentException>(() => new WorldState(new WorldRules(), new WorldDefinitions("market")));
            Assert.Throws<ArgumentException>(() => new WorldRules(innHour: 22));
        }

        [Test, Category("AB-011"), Category("AB-012")]
        public void Share_At1759_OnlyGuardWitnessesAndOnlyOneReward()
        {
            var w = new GameSession().World;
            w.Clock.Advance(599);
            Assert.That(w.Choose("dock", GrainRoute.Share), Is.False);
            Assert.That(w.Choose("warehouse", GrainRoute.Share), Is.True);
            Assert.That(w.Choose("dock", GrainRoute.Ship), Is.False);
            Assert.That(w.Choose("warehouse", GrainRoute.Share), Is.False);
            Assert.That(w.Guard.GrainMemory.Value.Minute, Is.EqualTo(1079));
            Assert.That(w.Guard.GrainMemory.Value.Witnessed, Is.True);
            Assert.That(w.Baker.GrainMemory.Value.Witnessed, Is.False);
            Assert.That(w.Boatman.GrainMemory, Is.Null);
            Assert.That(w.Baker.Trust, Is.EqualTo(1));
            w.Clock.Advance(720);
            Assert.That(w.GateBlocked, Is.False);
            w.Clock.Advance(1);
            Assert.That(w.GateBlocked, Is.True);
            Assert.That((w.Stock,w.Price), Is.EqualTo((4,2)));
            w.BuyBread();
            w.Sleep();
            Assert.That(w.Stock, Is.EqualTo(3));
        }

        [Test, Category("AB-011")]
        public void Ship_AtDeadline_RejectedBeforeInput()
        {
            var w = new GameSession().World;
            w.Clock.Advance(600);
            Assert.That(w.Choose("dock", GrainRoute.Ship), Is.False);
            Assert.That(w.Route, Is.EqualTo(GrainRoute.Missed));
            Assert.That(w.Boatman.Trust, Is.Zero);
        }

        [Test, Category("AB-013")]
        public void Location_ShiftBoundaries_ThenBakerLeaves()
        {
            var w = new GameSession().World;
            Assert.That(w.Location(w.Baker), Is.EqualTo("market"));
            w.Clock.Advance(600);
            Assert.That(w.Location(w.Guard), Is.EqualTo("inn"));
            w.Clock.Advance(240);
            Assert.That(w.Location(w.Boatman), Is.EqualTo("home"));
            w.Sleep();
            Assert.That(w.Location(w.Baker), Is.EqualTo("dock"));
            w.Clock.Advance(120);
            Assert.That(w.Location(w.Guard), Is.EqualTo("gate"));
        }

        [Test, Category("AB-019")]
        public void Sleep_Unresolved_PassesDeadlineAndDawn()
        {
            var w = new GameSession().World;
            w.Clock.Advance(.25);
            w.Sleep();
            Assert.That(w.Clock.AbsoluteMinute, Is.EqualTo(1800));
            Assert.That(w.Clock.MinuteOfDay, Is.EqualTo(360));
            Assert.That(w.DecisionMinute, Is.EqualTo(1080));
            Assert.That(w.Applied, Is.True);
            Assert.That(w.BuyBread(), Is.False);
            Assert.That((w.Stock,w.Coins,w.Bread), Is.EqualTo((0,10,0)));
        }

        [Test, Category("AB-017")]
        public void Shipment_BuyWithInsufficientCoins_NoPartialCharge()
        {
            var w = new GameSession(new WorldRules(coins: 4)).World;
            Assert.That(w.Choose("dock", GrainRoute.Ship), Is.True);
            Assert.That(w.Boatman.Trust, Is.EqualTo(1));
            w.Sleep();
            Assert.That(w.Shipment && !w.GateBlocked, Is.True);
            Assert.That(w.BuyBread(), Is.True);
            Assert.That(w.BuyBread(), Is.False);
            Assert.That((w.Stock,w.Price,w.Coins,w.Bread), Is.EqualTo((1,4,0,1)));
        }
    }
}
