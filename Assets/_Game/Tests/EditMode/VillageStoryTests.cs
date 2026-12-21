using Ashbound.Application;
using Ashbound.Domain;
using NUnit.Framework;

namespace Ashbound.Tests.EditMode
{
    [Category("AB-016")]
    public sealed class VillageStoryTests
    {
        [Test]
        public void ActualMerchantOwnsTradeAndClosesAtBusinessBoundary()
        {
            var w = new GameSession().World;
            Assert.That(VillageStory.ResidentAction(w, "market"), Is.EqualTo(VillageCommand.None));
            Assert.That(VillageStory.ResidentAction(w, "npc.guard"), Is.EqualTo(VillageCommand.None));
            Assert.That(VillageStory.ResidentAction(w, "npc.baker"), Is.EqualTo(VillageCommand.Buy));
            Assert.That(VillageStory.ExecuteResident(w, "npc.baker", VillageCommand.Buy), Does.Contain("빵을 샀다"));
            Assert.That(w.Bread, Is.EqualTo(1));

            int closes = w.Rules.InnHour * 60;
            w.Clock.Advance(closes - w.Clock.AbsoluteMinute);
            Assert.That(w.Location(w.Baker), Is.EqualTo("inn"));
            Assert.That(VillageStory.ResidentAction(w, "npc.baker"), Is.EqualTo(VillageCommand.None));
            VillageStory.ExecuteResident(w, "npc.baker", VillageCommand.Buy);
            Assert.That(w.Bread, Is.EqualTo(1));
        }

        [Test]
        public void BoatmanAndBakerOwnTheExistingStoryActions()
        {
            var w = new GameSession().World;
            Assert.That(VillageStory.ResidentAction(w, "npc.boatman"), Is.EqualTo(VillageCommand.Ship));
            VillageStory.ExecuteResident(w, "npc.guard", VillageCommand.Ship);
            Assert.That(w.Route, Is.EqualTo(GrainRoute.Open));
            VillageStory.ExecuteResident(w, "npc.boatman", VillageCommand.Ship);
            w.Sleep();
            Assert.That(w.Shipment, Is.True);
            w.Clock.Advance(w.Rules.WorkHour * 60 - w.Clock.AbsoluteMinute % 1440);
            Assert.That(VillageStory.ResidentAction(w, "npc.boatman"), Is.EqualTo(VillageCommand.Escort));

            var share = new GameSession().World;
            Assert.That(share.Choose("warehouse", GrainRoute.Share), Is.True);
            share.Sleep();
            share.Clock.Advance(120);
            Assert.That(VillageStory.ExecuteResident(share, "npc.baker", VillageCommand.Petition), Does.Contain("서명"));
        }

        [Test]
        public void MissedBakerGoesHomeAtNightAndReturnsToDocksAtDawn()
        {
            var w = new GameSession().World;
            w.Sleep();
            Assert.That(w.Location(w.Baker), Is.EqualTo("dock"));
            Assert.That(VillageStory.ResidentAction(w, "npc.baker"), Is.EqualTo(VillageCommand.Persuade));
            w.Clock.Advance(w.Rules.HomeHour * 60 - w.Clock.AbsoluteMinute % 1440);
            Assert.That(w.Location(w.Baker), Is.EqualTo("home"));
            Assert.That(VillageStory.ResidentAction(w, "npc.baker"), Is.EqualTo(VillageCommand.None));
            w.Sleep();
            Assert.That(w.Location(w.Baker), Is.EqualTo("dock"));
            Assert.That(VillageStory.ResidentAction(w, "npc.baker"), Is.EqualTo(VillageCommand.Persuade));
        }

        [TestCase("warehouse", VillageCommand.Share, 4, 2)]
        [TestCase("dock", VillageCommand.Ship, 2, 4)]
        [TestCase("home", VillageCommand.None, 0, 0)]
        public void Choice_ToDawn_ShowsExpectedMarket(string place, VillageCommand command, int stock, int price)
        {
            var w = new GameSession().World;
            if (command != VillageCommand.None) VillageStory.Execute(w, place, command);
            VillageStory.Execute(w, "home", VillageCommand.Rest);
            Assert.That((w.Stock,w.Price), Is.EqualTo((stock,price)));
            Assert.That(VillageStory.ActionAt(w, "warehouse"), Is.EqualTo(VillageCommand.None));
            Assert.That(VillageStory.ActionAt(w, "market") == VillageCommand.Buy, Is.EqualTo(stock > 0));
        }

        [Test]
        public void PreviewCancelAndStaleCommand_NoAccidentalChoice()
        {
            var w = new GameSession().World;
            var f = new DialogueFlow();
            f.Open(true);
            f.Submit(2);
            Assert.That(f.State, Is.EqualTo(DialogueFlow.Stage.Answer));
            f.Cancel();
            Assert.That(w.Route, Is.EqualTo(GrainRoute.Open));
            VillageStory.Execute(w, "market", VillageCommand.Share);
            Assert.That(w.Route, Is.EqualTo(GrainRoute.Open));
            w.Clock.Advance(600);
            VillageStory.Execute(w, "warehouse", VillageCommand.Share);
            Assert.That(w.Route, Is.EqualTo(GrainRoute.Missed));
        }
    }
}
