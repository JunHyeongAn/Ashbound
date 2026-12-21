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
        [Test]
        public void GrainQuest_OfferAcceptDeclineAndSave_DoNotChooseForPlayer()
        {
            var session = new GameSession();
            var w = session.World;
            Assert.That(w.GrainQuest, Is.EqualTo(GrainQuestIntent.Unknown));
            Assert.That(w.ChooseGrainQuest(true), Is.False);
            Assert.That(w.OfferGrainQuest(), Is.True);
            Assert.That(w.GrainQuest, Is.EqualTo(GrainQuestIntent.Offered));
            Assert.That(VillageStory.BakerReply(w, 1), Does.Contain("붙잡지 않을게요"));
            Assert.That(w.GrainQuest, Is.EqualTo(GrainQuestIntent.Declined));
            Assert.That(w.OfferGrainQuest(), Is.False);
            Assert.That(w.Route, Is.EqualTo(GrainRoute.Open));
            Assert.That(VillageStory.BakerReply(w, 0), Does.Contain("동쪽 부두"));
            Assert.That(w.GrainQuest, Is.EqualTo(GrainQuestIntent.Accepted));
            Assert.That(w.Route, Is.EqualTo(GrainRoute.Open));
            Assert.That(w.Bread, Is.Zero);
            var restored = SaveData.Capture(session, 0, 0).Restore().World;
            Assert.That(restored.GrainQuest, Is.EqualTo(GrainQuestIntent.Accepted));
            Assert.That(restored.Route, Is.EqualTo(GrainRoute.Open));
            Assert.That(VillageStory.ExecuteResident(restored, "npc.boatman", VillageCommand.Ship), Does.Contain("의뢰는 끝났다"));
            Assert.That(restored.Route, Is.EqualTo(GrainRoute.Ship));
            Assert.That(restored.ChooseGrainQuest(false), Is.False);
        }

        [Test]
        public void Inn_TravelPayRecoverAndRestore_WithoutDoubleCharging()
        {
            var session = new GameSession();
            Assert.That(session.LodgeAtInn(), Is.False);
            int start = session.AbsoluteMinute;
            Assert.That(session.Travel(RegionGraybox.InnDoor.Id, default, _ => true), Is.True);
            Assert.That(session.CurrentRegionId, Is.EqualTo(RegionGraybox.InnId));
            Assert.That(session.AbsoluteMinute, Is.EqualTo(start));
            Assert.That(session.Combat.Restore(30,50,0,0),Is.True);
            Assert.That(session.LodgeAtInn(),Is.True);
            Assert.That(session.World.Coins,Is.EqualTo(2));
            Assert.That(session.Combat.Health,Is.EqualTo(100));
            int dawn=session.AbsoluteMinute;
            Assert.That(dawn,Is.GreaterThan(start));
            Assert.That(session.LodgeAtInn(),Is.False);
            Assert.That(session.AbsoluteMinute,Is.EqualTo(dawn));
            var restored=SaveData.Capture(session,0,-3.35f).Restore();
            Assert.That(restored.CurrentRegionId,Is.EqualTo(RegionGraybox.InnId));
            Assert.That(restored.World.Coins,Is.EqualTo(2));
            Assert.That(restored.World.LodgingNights,Is.EqualTo(1));
            Assert.That(restored.AbsoluteMinute,Is.EqualTo(dawn));
            Assert.That(restored.Travel(RegionGraybox.InnExit.Id,default,_=>true),Is.True);
            Assert.That(restored.CurrentRegionId,Is.EqualTo(GameSession.StartRegionId));
        }

        [Test]
        public void HomewardJourney_AlwaysHasAnExit_AndLetterOrGrainDoNotGateIt()
        {
            var session = new GameSession();
            var w = session.World;
            Assert.That(HarborStory.HomewardAt(w,true,true),Is.EqualTo(HomewardStep.AskBoatman));
            Assert.That(HarborStory.HomewardAt(w,false,true),Is.EqualTo(HomewardStep.AskGuard));
            Assert.That(HarborStory.HomewardAt(w,false,false),Is.EqualTo(HomewardStep.LeaveVillage));
            w.LearnHarbor(HarborEvidence.Letter);
            Assert.That(HarborStory.HomewardAt(w,true,true),Is.EqualTo(HomewardStep.AskBoatman));
            w.OfferGrainQuest(); w.ChooseGrainQuest(false);
            Assert.That(HarborStory.HomewardAt(w,true,true),Is.EqualTo(HomewardStep.AskBoatman));
            w.LearnHarbor(HarborEvidence.Road);
            var restored=SaveData.Capture(session,0,0).Restore().World;
            Assert.That(HarborStory.HomewardAt(restored,true,true),Is.EqualTo(HomewardStep.LeaveVillage));
        }

        [Test]
        public void Harbor_EvidenceIsIndependentAndOnlyWitnessedDuringArrival()
        {
            var session = new GameSession();
            var w = session.World;
            Assert.That(w.LearnHarbor(HarborEvidence.EmptyBoat),Is.False);
            Assert.That(w.LearnHarbor(HarborEvidence.Letter),Is.True);
            Assert.That(w.LearnHarbor(HarborEvidence.Letter),Is.False);
            Assert.That(w.GrainQuest,Is.EqualTo(GrainQuestIntent.Unknown));
            Assert.That(w.Events.Find(WorldEventLedger.SaltWagon).PlayerStatus,Is.EqualTo(PlayerEventStatus.Undiscovered));
            w.Clock.Advance(HarborStory.ArrivalMinute-w.Clock.AbsoluteMinute);
            Assert.That(HarborStory.PhaseAt(w.Clock.AbsoluteMinute),Is.EqualTo(HarborPhase.Arrival));
            Assert.That(w.LearnHarbor(HarborEvidence.EmptyBoat),Is.True);
            w.Clock.Advance(HarborStory.DepartureMinute-w.Clock.AbsoluteMinute);
            Assert.That(HarborStory.BoatPresent(w.Clock.AbsoluteMinute),Is.False);
            var restored=SaveData.Capture(session,0,0).Restore().World;
            Assert.That(restored.KnowsHarbor(HarborEvidence.Letter|HarborEvidence.EmptyBoat),Is.True);
            Assert.That(restored.KnowsHarbor(HarborEvidence.Memorial),Is.False);
            Assert.That(restored.RestoreHarbor(128),Is.False);
        }

        [TestCase(0f,0f,VillageSurface.Stone)]
        [TestCase(-14.5f,0f,VillageSurface.Dirt)]
        [TestCase(-19f,6f,VillageSurface.Grass)]
        [TestCase(16f,-4f,VillageSurface.Wood)]
        public void GroundSurface_MatchesVillageArtwork(float x,float y,VillageSurface surface)
            => Assert.That(VillageDistricts.SurfaceAt(x,y), Is.EqualTo(surface));

        [Test]
        public void LocalGrain_ManifestPermitPhysicalDelivery_RestoresWithoutIllegalPenalty()
        {
            var session = new GameSession();
            var w = session.World;
            Assert.That(VillageStory.PlayAction(w, "warehouse"), Is.EqualTo(VillageCommand.None));
            Assert.That(VillageStory.PlayAction(w, "npc.boatman"), Is.EqualTo(VillageCommand.None));
            w.OfferGrainQuest();
            w.ChooseGrainQuest(true);
            Assert.That(w.GrantLocalGrainPermit(), Is.False);
            Assert.That(w.ReceiveGrainManifest(), Is.True);
            Assert.That(w.ReceiveGrainManifest(), Is.False);
            Assert.That(w.CollectGrainSack(), Is.False);
            Assert.That(w.GrantLocalGrainPermit(), Is.True);
            Assert.That(w.Route, Is.EqualTo(GrainRoute.Share));
            Assert.That(w.GrainErrand, Is.EqualTo(GrainErrandStage.Permit));
            Assert.That(w.DeliverGrainSack(), Is.False);
            Assert.That(w.CollectGrainSack(), Is.True);
            var restored = SaveData.Capture(session, 0, 0).Restore().World;
            Assert.That(restored.GrainErrand, Is.EqualTo(GrainErrandStage.Carrying));
            Assert.That(restored.DeliverGrainSack(), Is.True);
            Assert.That(restored.DeliverGrainSack(), Is.False);
            restored.Sleep();
            Assert.That(restored.GateBlocked, Is.False);
            Assert.That(restored.Stock, Is.EqualTo(restored.Rules.ShareStock));
        }

        [Test]
        public void GrainQuest_DeclinedOrUnanswered_StillExpiresAtDeadline()
        {
            var w = new GameSession().World;
            w.OfferGrainQuest();
            w.ChooseGrainQuest(false);
            w.Clock.Advance(w.Rules.Deadline - w.Clock.AbsoluteMinute);
            Assert.That(w.Route, Is.EqualTo(GrainRoute.Missed));
            Assert.That(w.GrainQuest, Is.EqualTo(GrainQuestIntent.Declined));
            Assert.That(w.ChooseGrainQuest(true), Is.False);
        }
    }
}
