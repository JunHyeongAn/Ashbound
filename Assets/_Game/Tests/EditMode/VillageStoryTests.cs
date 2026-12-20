using Ashbound.Application;
using Ashbound.Domain;
using NUnit.Framework;

namespace Ashbound.Tests.EditMode
{
    [Category("AB-016")]
    public sealed class VillageStoryTests
    {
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
