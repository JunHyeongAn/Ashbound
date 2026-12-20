using System;
using Ashbound.Application;
using Ashbound.Domain;
using NUnit.Framework;

namespace Ashbound.Tests.EditMode
{
    public sealed class DialogueGraphTests
    {
        private static ReplyNode Line(string id, string next = null) =>
            new ReplyNode { id = id, text = id, next = next };

        [TestCase("missing")]
        [TestCase("a")]
        public void BadLinkIsRejected(string target)
        {
            Assert.Throws<ArgumentException>(() => new DialogueGraph(new[] { Line("a","b"), Line("b",target) }));
        }

        [Test]
        public void DuplicateAndDisconnectedNodesAreRejected()
        {
            Assert.Throws<ArgumentException>(() => new DialogueGraph(new[] { Line("a"), Line("a") }));
            Assert.Throws<ArgumentException>(() => new DialogueGraph(new[] { Line("a"), Line("b") }));
        }

        [Test]
        public void HiddenCyclesAreRejected()
        {
            var node = Line("a");
            node.condition = ReplyCondition.HasBread;
            node.otherwise = "a";
            Assert.Throws<ArgumentException>(() => new DialogueGraph(new[] { node }));
        }

        [TestCase(GrainRoute.Share)]
        [TestCase(GrainRoute.Ship)]
        [TestCase(GrainRoute.Missed)]
        public void MarketChangesOnlyAfterDawn(GrainRoute route)
        {
            var graph = new DialogueGraph(new[] {
                new ReplyNode { id="a", condition=ReplyCondition.Shared, text="배급", next="sign", otherwise="b" },
                Line("sign"),
                new ReplyNode { id="b", condition=ReplyCondition.Shipped, text="운송", otherwise="c" },
                new ReplyNode { id="c", condition=ReplyCondition.Missed, text="방관" }
            });
            var w = new GameSession().World;
            if (route != GrainRoute.Missed)
                Assert.IsTrue(w.Choose(route == GrainRoute.Share ? "warehouse" : "dock", route));
            Assert.IsEmpty(graph.Read(w));
            w.Sleep();
            CollectionAssert.AreEqual(route == GrainRoute.Share ? new[] { "배급", "sign" } :
                new[] { route == GrainRoute.Ship ? "운송" : "방관" }, graph.Read(w));
        }
    }
}
