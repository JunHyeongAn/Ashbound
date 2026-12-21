using System.Collections.Generic;
using System.Linq;
using Ashbound.Domain;
using NUnit.Framework;

namespace Ashbound.Tests.EditMode
{
    public sealed class RegionGrayboxTests
    {
        [Test]
        public void FoundingLandmarksAlignWithNorthWallAndRiver()
        {
            const float y = VillageDistricts.NorthWallY;
            const float x = VillageDistricts.GateX;
            Assert.That(VillageDistricts.AtGate(0, 3), Is.False);
            Assert.That(VillageDistricts.AtDock(6, -3), Is.False);
            Assert.That(VillageDistricts.AtGate(x, VillageDistricts.GateApproachY), Is.True);
            Assert.That(VillageDistricts.AtDock(VillageDistricts.DockX, VillageDistricts.DockY), Is.True);
            Assert.That(VillageDistricts.PassesNorthWall(x, y, .32f), Is.True);
            Assert.That(VillageDistricts.PassesNorthWall(x, y, .32f, closed: true), Is.False);
            Assert.That(VillageDistricts.PassesNorthWall(x - 2, y, .32f), Is.False);
            Assert.That(VillageDistricts.PassesNorthWall(x + 2, y, .32f), Is.False);
        }

        [Test]
        public void FoundingResidentsChangeWorkSpotsWithoutChangingStoryLocations()
        {
            foreach (string place in new[] { "market", "gate", "dock", "inn" })
            {
                var first = VillageDistricts.WorkOffset(place, 1);
                var second = VillageDistricts.WorkOffset(place, 2);
                Assert.That(first, Is.Not.EqualTo((0f, 0f)));
                Assert.That(first, Is.Not.EqualTo(second));
            }
            Assert.That(VillageDistricts.WorkOffset("home", 3), Is.EqualTo((0f, 0f)));
            var gatePatrol = VillageDistricts.WorkOffset("gate", 2);
            Assert.That(gatePatrol.y, Is.LessThan(0));
        }

        [Test]
        public void ExpandedVillageSaveKeepsCoordinatesAndOldSavesCannotEscapeOriginalMap()
        {
            var session = new Ashbound.Application.GameSession();
            var expanded = Ashbound.Application.SaveData.Capture(session, -18, 10);
            Assert.That(expanded.Restore().CurrentRegionId, Is.EqualTo(session.CurrentRegionId));
            expanded.version = 5;
            expanded.endMarker = "ashbound-v5";
            Assert.Throws<System.IO.InvalidDataException>(() => expanded.Restore());
            var river = Ashbound.Application.SaveData.Capture(session, 20, -7);
            Assert.Throws<System.IO.InvalidDataException>(() => river.Restore());
            var outside = Ashbound.Application.SaveData.Capture(session, float.NaN, 0);
            Assert.Throws<System.IO.InvalidDataException>(() => outside.Restore());
        }

        [Test]
        public void CameraCentersOnPlayerUntilViewportReachesAnEdge()
        {
            Assert.That(VillageDistricts.ViewCenter(4, 24, 12), Is.EqualTo(4));
            Assert.That(VillageDistricts.ViewCenter(-22, 24, 12), Is.EqualTo(-12));
            Assert.That(VillageDistricts.ViewCenter(23, 24, 12), Is.EqualTo(12));
            Assert.That(VillageDistricts.ViewCenter(23, 24, 25), Is.Zero);
        }

        [Test]
        public void AllOpenLandEndpointsHaveUniquePhysicalMarkers()
        {
            var graph = RegionGraph.CreateCh01();
            var placed = new Dictionary<string, string> { { RegionGraybox.DockExit.Id, "dock_village" },
                { RegionGraybox.InnDoor.Id, "dock_village" }, { RegionGraybox.InnExit.Id, RegionGraybox.InnId } };
            foreach (var area in RegionGraybox.Areas)
                foreach (var exit in area.Exits.Where(exit => !exit.Reserved))
                    placed.Add(exit.Id, area.Id);
            var connections = graph.Connections.Where(edge =>
                edge.Condition == RegionCondition.Always || edge.Condition == RegionCondition.Ford).ToArray();
            Assert.That(connections.Length, Is.EqualTo(7));
            foreach (var endpoint in connections.SelectMany(edge => new[] { edge.From, edge.To }))
            {
                Assert.That(placed.TryGetValue(endpoint.EntranceId, out var region), Is.True, endpoint.EntranceId);
                Assert.That(endpoint.RegionId, Is.EqualTo(region));
            }
            Assert.That(placed.Count, Is.EqualTo(14));
            Assert.That(RegionGraybox.Areas.SelectMany(area => area.Exits).Count(exit => exit.Reserved), Is.EqualTo(2));
        }

        [Test]
        public void ConnectionOverrideKeepsIdsAndAppliesOnlyApprovedSettings()
        {
            var basis = RegionGraph.CreateCh01();
            var route = new RegionConnectionEdit("dock_crossroads", 27, RegionCondition.Ford);
            var graph = RegionConnectionEdit.Apply(basis, new[] { route });
            Assert.That(graph.TryResolve("dock_village", "dock_crossroads_a", default, out _), Is.False);
            Assert.That(graph.TryResolve("dock_village", "dock_crossroads_a",
                new RegionTravelAccess(fordPassable: true), out var arrival), Is.True);
            Assert.That(arrival.EntranceId, Is.EqualTo("dock_crossroads_b"));
            Assert.That(arrival.Minutes, Is.EqualTo(27));
            Assert.That(basis.TryResolve("dock_village", "dock_crossroads_a", default, out var original), Is.True);
            Assert.That(original.Minutes, Is.EqualTo(10));
            var session = new Ashbound.Application.GameSession(regions: graph);
            var save = Ashbound.Application.SaveData.Capture(session, 0, 0);
            Assert.That(save.Restore(graph).Regions, Is.SameAs(graph));
        }

        [Test]
        public void RejectsBadConnectionsAndBlockedVillageMarkers()
        {
            var basis = RegionGraph.CreateCh01();
            var valid = new RegionConnectionEdit("dock_crossroads", 20, RegionCondition.Always);
            Assert.Throws<System.ArgumentException>(() => RegionConnectionEdit.Apply(basis, new[] { valid, valid }));
            foreach (var invalid in new[] {
                new RegionConnectionEdit("missing", 1, RegionCondition.Always),
                new RegionConnectionEdit("dock_crossroads", -1, RegionCondition.Always),
                new RegionConnectionEdit("village_forest", 1, RegionCondition.Always),
                new RegionConnectionEdit("dock_crossroads", 1, RegionCondition.Opened),
            })
                Assert.Throws<System.ArgumentException>(() => RegionConnectionEdit.Apply(basis, new[] { invalid }));
            var village = new (float, float)[] { (-6, -2), (5, 2), (16.5f, -3.1f), (2, 12.4f), (-2, -3) };
            Assert.That(VillageRoutes.Validate(village, (0, -3.5f)), Is.Empty);
            Assert.That(VillageRoutes.Validate(village, (3, 0)), Is.Not.Empty);
            Assert.That(VillageRoutes.Validate(village, (-2, -3)), Is.Not.Empty);
        }

        [Test]
        public void AllRoomExitsConnectWithPlayerClearance()
        {
            foreach (var area in RegionGraybox.Areas)
            {
                var exits = area.Exits.Where(exit => !exit.Reserved).ToArray();
                const int grid = 8;
                const float clearance = .32f;
                var origin = ((int)(exits[0].X * grid), (int)(exits[0].Y * grid));
                var seen = new HashSet<(int, int)> { origin };
                var queue = new Queue<(int x, int y)>();
                queue.Enqueue(origin);
                var steps = new[] { (1, 0), (-1, 0), (0, 1), (0, -1) };
                while (queue.Count > 0)
                {
                    var point = queue.Dequeue();
                    foreach (var step in steps)
                    {
                        var next = (point.x + step.Item1, point.y + step.Item2);
                        if (area.CanStand(next.Item1 / (float)grid, next.Item2 / (float)grid, clearance) && seen.Add(next))
                            queue.Enqueue(next);
                    }
                }
                foreach (var exit in exits)
                {
                    Assert.That(area.CanStand(exit.X, exit.Y, clearance), Is.True, exit.Id);
                    Assert.That(seen.Contains(((int)(exit.X * grid), (int)(exit.Y * grid))), Is.True, exit.Id);
                }
            }
        }
    }
}
