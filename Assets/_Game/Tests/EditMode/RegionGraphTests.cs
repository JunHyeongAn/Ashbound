using System;
using System.Linq;
using Ashbound.Domain;
using NUnit.Framework;

namespace Ashbound.Tests.EditMode
{
    public sealed class RegionGraphTests
    {
        [Test]
        public void ContractContainsSevenRegionsAndLegacyForest()
        {
            var graph = RegionGraph.CreateCh01();
            Assert.AreEqual(7, graph.Regions.Count(r => !r.Legacy));
            Assert.AreEqual(1, graph.Regions.Count(r => r.Legacy));
            Assert.IsTrue(graph.ContainsRegion("forest"));
            Assert.IsFalse(graph.ContainsRegion("village"));
            Assert.AreEqual(10, graph.Connections.Count);
        }

        [Test]
        public void FreePathConnectsDockToMarketInBothDirections()
        {
            var graph = RegionGraph.CreateCh01();
            string region = "dock_village";
            int minutes = 0;
            foreach (var entrance in new[] { "dock_crossroads_a", "crossroads_mountain_a", "mountain_inn_a", "inn_market_a" })
            {
                Assert.IsTrue(graph.TryResolve(region, entrance, default, out var arrival));
                region = arrival.RegionId;
                minutes += arrival.Minutes;
            }
            Assert.AreEqual("lower_market", region);
            Assert.AreEqual(85, minutes);
            Assert.IsTrue(graph.TryResolve(region, "inn_market_b", default, out var reverse));
            Assert.AreEqual("pass_inn", reverse.RegionId);
            Assert.AreEqual("inn_market_a", reverse.EntranceId);
        }

        [Test]
        public void UnknownOrWrongSideEntranceDoesNotResolve()
        {
            var graph = RegionGraph.CreateCh01();
            Assert.IsFalse(graph.TryResolve("unknown", "dock_crossroads_a", default, out var arrival));
            Assert.IsNull(arrival);
            Assert.IsFalse(graph.TryResolve("dock_village", "dock_crossroads_b", default, out arrival));
            Assert.IsNull(arrival);
            Assert.IsFalse(graph.TryResolve("dock_village", "missing", default, out arrival));
            Assert.IsFalse(graph.TryResolve("dock_village", null, default, out arrival));
        }

        [Test]
        public void GateBlocksLeavingButNotReturning()
        {
            var graph = RegionGraph.CreateCh01();
            var access = new RegionTravelAccess(legacyGateBlocked: true);
            Assert.IsFalse(graph.TryResolve("dock_village", "village_forest_a", access, out _));
            Assert.IsTrue(graph.TryResolve("forest", "village_forest_b", access, out var arrival));
            Assert.AreEqual("dock_village", arrival.RegionId);
            Assert.IsTrue(graph.TryResolve("dock_village", "dock_crossroads_a", access, out _));
        }

        [Test]
        public void HiddenRoutesRequireDiscoveryAndOpeningAndRejectWagon()
        {
            var graph = RegionGraph.CreateCh01();
            Assert.IsFalse(graph.TryResolve("river_ford", "ford_aqueduct_a", default, out _));
            var discovered = new RegionTravelAccess(aqueductDiscovered: true);
            Assert.IsTrue(graph.TryResolve("river_ford", "ford_aqueduct_a", discovered, out _));
            Assert.IsFalse(graph.TryResolve("old_aqueduct", "aqueduct_shortcut_a", discovered, out _));
            var opened = new RegionTravelAccess(aqueductDiscovered: true, shortcutOpened: true);
            Assert.IsTrue(graph.TryResolve("old_aqueduct", "aqueduct_shortcut_a", opened, out _));
            Assert.IsTrue(graph.TryResolve("lower_market", "aqueduct_shortcut_b", opened, out _));
            var wagon = new RegionTravelAccess(aqueductDiscovered: true, shortcutOpened: true, withWagon: true);
            Assert.IsFalse(graph.TryResolve("river_ford", "ford_aqueduct_a", wagon, out _));
            Assert.IsFalse(graph.TryResolve("lower_market", "aqueduct_shortcut_b", wagon, out _));
        }

        [Test]
        public void FordAndBoatRequireAccess()
        {
            var graph = RegionGraph.CreateCh01();
            Assert.IsFalse(graph.TryResolve("river_ford", "ford_market_a", default, out _));
            Assert.IsTrue(graph.TryResolve("river_ford", "ford_market_a", new RegionTravelAccess(fordPassable: true), out _));
            Assert.IsFalse(graph.TryResolve("dock_village", "dock_market_boat_a", default, out _));
            Assert.IsTrue(graph.TryResolve("dock_village", "dock_market_boat_a", new RegionTravelAccess(boatAvailable: true), out _));
            Assert.IsFalse(graph.TryResolve("dock_village", "dock_market_boat_a", new RegionTravelAccess(boatAvailable: true, withWagon: true), out _));
        }

        [Test]
        public void InvalidDefinitionsAndDuplicateReferencesAreRejected()
        {
            var a = new RegionDefinition("a");
            var b = new RegionDefinition("b");
            var edge = new RegionConnection("ab", "a", "ab_a", "b", "ab_b", 5, RegionCondition.Always);
            Assert.Throws<ArgumentException>(() => new RegionDefinition("Bad ID"));
            Assert.Throws<ArgumentException>(() => new RegionConnection("ab", "a", "x", "a", "y", 5, RegionCondition.Always));
            Assert.Throws<ArgumentException>(() => new RegionConnection("ab", "a", "x", "b", "y", -1, RegionCondition.Always));
            Assert.Throws<ArgumentException>(() => new RegionGraph(new[] { a, a }, new[] { edge }));
            Assert.Throws<ArgumentException>(() => new RegionGraph(new[] { a }, new[] { edge }));
            Assert.Throws<ArgumentException>(() => new RegionGraph(new[] { a, b }, new[] { edge, edge }));
            var duplicateEntrance = new RegionConnection("other", "a", "ab_a", "b", "other_b", 5, RegionCondition.Always);
            Assert.Throws<ArgumentException>(() => new RegionGraph(new[] { a, b }, new[] { edge, duplicateEntrance }));
        }
    }
}
