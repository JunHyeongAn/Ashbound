using System.Collections.Generic;
using System.Linq;
using Ashbound.Domain;
using NUnit.Framework;

namespace Ashbound.Tests.EditMode
{
    public sealed class RegionGrayboxTests
    {
        [Test]
        public void AllOpenLandEndpointsHaveUniquePhysicalMarkers()
        {
            var graph = RegionGraph.CreateCh01();
            var placed = new Dictionary<string, string> { { RegionGraybox.DockExit.Id, "dock_village" } };
            foreach (var area in RegionGraybox.Areas)
                foreach (var exit in area.Exits.Where(exit => !exit.Reserved))
                    placed.Add(exit.Id, area.Id);
            var connections = graph.Connections.Where(edge =>
                edge.Condition == RegionCondition.Always || edge.Condition == RegionCondition.Ford).ToArray();
            Assert.That(connections.Length, Is.EqualTo(6));
            foreach (var endpoint in connections.SelectMany(edge => new[] { edge.From, edge.To }))
            {
                Assert.That(placed.TryGetValue(endpoint.EntranceId, out var region), Is.True, endpoint.EntranceId);
                Assert.That(endpoint.RegionId, Is.EqualTo(region));
            }
            Assert.That(placed.Count, Is.EqualTo(12));
            Assert.That(RegionGraybox.Areas.SelectMany(area => area.Exits).Count(exit => exit.Reserved), Is.EqualTo(2));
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
