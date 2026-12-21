using System;
using System.Collections.Generic;

namespace Ashbound.Domain
{
    /// <summary>AB-006. 입구와 충돌 영역은 마을 중심 기준 칸으로 계산한다.</summary>
    public static class VillageRoutes
    {
        /// <summary>표지에서 건물 앞면까지의 거리와 공통 건물 깊이.</summary>
        public const float Front = .625f, Depth = 1.25f;

        /// <summary>나루는 기존 동쪽 경계가 물가를 막으므로 추가 벽이 없다.</summary>
        public static float HalfWidth(int i) => i == 2 || i == 3 ? 0f : 1.5f;

        private readonly struct Box
        {
            private readonly float _x, _y, _w, _h;
            internal Box(float x, float y, float halfWidth, float halfHeight)
            {
                _x = x; _y = y; _w = halfWidth; _h = halfHeight;
            }

            internal bool Hits(float x, float y, float margin) =>
                Math.Abs(x - _x) < _w + margin && Math.Abs(y - _y) < _h + margin;

            internal bool Overlaps(Box other) =>
                Math.Abs(other._x - _x) < _w + other._w && Math.Abs(other._y - _y) < _h + other._h;
        }

        /// <summary>시장·창고·부두·성문·집 순서로 검사한다. 성공 시 빈 문자열을 반환한다.</summary>
        public static string Validate((float x, float y)[] points, (float x, float y)? additionalEntrance = null)
        {
            if (points == null || points.Length != 5) return "필수 지점 5곳이 필요합니다.";
            var walls = new List<Box>
            {
                new Box(3, 0, 1, .5f), new Box(-4, 2.25f, 1, .5f), new Box(-4.5f, 1.25f, .5f, .5f)
            };
            for (int i = 0; i < points.Length; i++)
            {
                var p = points[i];
                if (!VillageDistricts.CanStand(p.x, p.y, .36f)) return "좌표가 마을 밖입니다.";
                if (i == 2 && !VillageDistricts.AtDock(p.x, p.y)) return "부두는 동쪽 나루의 널판 앞에 배치하세요.";
                if (i == 3 && !VillageDistricts.AtGate(p.x, p.y)) return "성문 표지는 북쪽 성벽의 통로 앞에 배치하세요.";
                if (i != 2 && i != 3 && !(Math.Abs(p.x) <= 7.5f && Math.Abs(p.y) <= 3.5f))
                    return "시장·창고·집은 중앙 구역에 배치하세요.";
                for (int j = 0; j < i; j++)
                {
                    float dx = Math.Abs(p.x - points[j].x), dy = Math.Abs(p.y - points[j].y);
                    if (dx < 3.5f && dy < 2.75f) return "건물 사이의 간격을 넓히세요.";
                }
                if (HalfWidth(i) == 0) continue;
                if (Math.Abs(p.x) + HalfWidth(i) > 8) return "건물이 동서 돌담과 겹칩니다.";
                var box = new Box(p.x, p.y + Front + Depth / 2, HalfWidth(i), Depth / 2);
                foreach (var other in walls)
                    if (box.Overlaps(other)) return "건물과 상자 또는 다른 건물이 겹칩니다.";
                walls.Add(box);
            }

            // 발 반경 0.32칸에 여유를 주고 1/4칸 간격으로 왕복 가능한 연결 영역을 찾는다.
            bool Free(float x, float y)
            {
                if (!VillageDistricts.CanStand(x, y, .36f) ||
                    !VillageDistricts.PassesNorthWall(x, y, .36f)) return false;
                foreach (var block in walls)
                    if (block.Hits(x, y, .36f)) return false;
                return true;
            }
            if (!Free(0, 0)) return "플레이어 시작 지점이 막혔습니다.";
            var queue = new Queue<(int x, int y)>();
            const int left = -96, right = 76, low = -60, high = 60;
            var seen = new bool[right - left + 1, high - low + 1];
            void Visit(int x, int y)
            {
                if (x < left || x > right || y < low || y > high || seen[x-left,y-low]) return;
                seen[x-left,y-low] = true;
                if (Free(x*.25f, y*.25f)) queue.Enqueue((x,y));
            }
            if (additionalEntrance.HasValue)
            {
                var entry = additionalEntrance.Value;
                if (!Free(entry.x, entry.y))
                    return "새 출입구가 마을 밖이거나 막혀 있습니다.";
                foreach (var p in points)
                    if (Math.Abs(entry.x - p.x) < .8f && Math.Abs(entry.y - p.y) < .8f)
                        return "새 출입구와 기존 표지 사이를 넓히세요.";
            }
            Visit(0,0);
            int reached = 0;
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                for (int i = 0; i < points.Length; i++)
                    if (Math.Abs(points[i].x - cell.x*.25f) <= .18f &&
                        Math.Abs(points[i].y - cell.y*.25f) <= .18f)
                        reached |= 1 << i;
                if (additionalEntrance.HasValue &&
                    Math.Abs(additionalEntrance.Value.x - cell.x*.25f) <= .18f &&
                    Math.Abs(additionalEntrance.Value.y - cell.y*.25f) <= .18f)
                    reached |= 32;
                Visit(cell.x+1,cell.y); Visit(cell.x-1,cell.y);
                Visit(cell.x,cell.y+1); Visit(cell.x,cell.y-1);
            }
            foreach (var p in points)
                if (!Free(p.x,p.y)) return "표지가 장애물과 겹칩니다.";
            return reached == (additionalEntrance.HasValue ? 63 : 31) ? "" : "중심에서 도달할 수 없는 입구가 있습니다.";
        }
    }
}
