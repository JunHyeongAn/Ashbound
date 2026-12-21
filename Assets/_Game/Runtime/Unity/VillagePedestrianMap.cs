using System.Collections.Generic;
using Ashbound.Domain;
using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>주민용 보행 경계. 플레이 중 다음 목적지까지 벽을 돌아가는 짧은 경로를 만든다.</summary>
    internal sealed class VillagePedestrianMap
    {
        private readonly List<Bounds> _walls = new List<Bounds>();
        private static readonly Vector2Int[] Steps = { Vector2Int.up, Vector2Int.left, Vector2Int.right, Vector2Int.down };

        internal VillagePedestrianMap(Transform town)
        {
            Physics2D.SyncTransforms();
            foreach (var wall in town.GetComponentsInChildren<BoxCollider2D>())
            {
                if (!wall.enabled || wall.isTrigger) continue;
                Bounds bounds = wall.bounds;
                var center = town.InverseTransformPoint(bounds.center);
                var size = new Vector3(bounds.size.x / town.lossyScale.x, bounds.size.y / town.lossyScale.y, 0);
                _walls.Add(new Bounds(center, size));
            }
        }

        internal bool Free(Vector2 point)
        {
            if (!VillageDistricts.CanStand(point.x, point.y, .32f) ||
                !VillageDistricts.PassesNorthWall(point.x, point.y, .32f, true)) return false;
            foreach (var wall in _walls)
            {
                Vector2 d = point - (Vector2)wall.center;
                if (Mathf.Abs(d.x) < wall.extents.x + .25f &&
                    Mathf.Abs(d.y) < wall.extents.y + .25f) return false;
            }
            return true;
        }

        private bool Clear(Vector2 a, Vector2 b)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) * 6));
            for (int i = 1; i <= steps; i++)
                if (!Free(Vector2.Lerp(a, b, i / (float)steps))) return false;
            return true;
        }

        internal void Route(Queue<Vector2> path, Vector2 from, Vector2 goal)
        {
            path.Clear();
            if (!Free(goal)) return;
            if (Clear(from, goal)) { path.Enqueue(goal); return; }
            Vector2Int start = Vector2Int.RoundToInt(from * 2);
            var frontier = new Queue<Vector2Int>();
            frontier.Enqueue(start);
            var previous = new Dictionary<Vector2Int, Vector2Int> { [start] = start };
            while (frontier.Count != 0)
            {
                Vector2Int cell = frontier.Dequeue();
                Vector2 position = (Vector2)cell * .5f;
                if ((position - goal).sqrMagnitude <= .17f && Clear(position, goal))
                {
                    var stack = new Stack<Vector2>();
                    for (var at = cell; at != start; at = previous[at]) stack.Push((Vector2)at * .5f);
                    while (stack.Count > 0) path.Enqueue(stack.Pop());
                    path.Enqueue(goal);
                    return;
                }
                foreach (var step in Steps)
                {
                    var next = cell + step;
                    if (previous.ContainsKey(next) || !Free((Vector2)next * .5f)) continue;
                    previous.Add(next, cell);
                    frontier.Enqueue(next);
                }
            }
        }

        /// <summary>플레이어가 바로 앞에 서면 옆으로 피해 보고, 양쪽이 막히면 기다린다.</summary>
        internal Vector2 Step(Vector2 from, Vector2 to, float distance, Vector2 player, int side)
        {
            if (!(distance > 0) || (to - from).sqrMagnitude < .00001f) return from;
            Vector2 next = Vector2.MoveTowards(from, to, distance);
            float before = (player - from).sqrMagnitude;
            if ((player - next).sqrMagnitude >= .46f * .46f || (player - next).sqrMagnitude > before)
                return Free(next) ? next : from;
            Vector2 direction = (to - from).normalized;
            Vector2 tangent = new Vector2(-direction.y, direction.x) * (side % 2 == 0 ? 1 : -1);
            for (int sign = 1; sign >= -1; sign -= 2)
            {
                Vector2 alternate = from + (tangent * sign + direction * .25f).normalized * distance;
                if ((player - alternate).sqrMagnitude > before && Free(alternate)) return alternate;
            }
            return from;
        }
    }
}
