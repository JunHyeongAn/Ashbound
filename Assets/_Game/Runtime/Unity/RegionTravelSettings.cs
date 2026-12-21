using System;
using System.Collections.Generic;
using Ashbound.Domain;
using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>제작 도구의 설정을 Play 시작 시 검증·복사한다. 진행 중 원본 에셋은 변경하지 않는다.</summary>
    public sealed class RegionTravelSettings : ScriptableObject
    {
        [Serializable]
        private struct EntranceOverride
        {
            [Tooltip("CH01 연결의 기존 출입구 ID")] public string id;
            [Tooltip("지역 중심 원점 기준 칸")] public Vector2 position;
        }

        [Serializable]
        private struct RouteOverride
        {
            [Tooltip("육로 연결의 기존 ID")] public string id;
            [Range(0, 180)] public int minutes;
            public bool needsFordOpen;
        }

        [SerializeField] private bool _fordOpen = true;
        [SerializeField] private EntranceOverride[] _entrances = Array.Empty<EntranceOverride>();
        [SerializeField] private RouteOverride[] _routes = Array.Empty<RouteOverride>();

        public bool FordOpen => _fordOpen;

        /// <summary>슬롯 복원과 새 회차에 함께 사용하며, 잘못된 에셋은 오류를 반환한다.</summary>
        public RegionGraph Build(VillageSettings village, out Dictionary<string, Vector2> positions)
        {
            var graph = RegionGraph.CreateCh01();
            var changes = new List<RegionConnectionEdit>();
            foreach (var route in _routes)
                changes.Add(new RegionConnectionEdit(route.id, route.minutes,
                    route.needsFordOpen ? RegionCondition.Ford : RegionCondition.Always));
            if (changes.Count != 0) graph = RegionConnectionEdit.Apply(graph, changes);

            positions = new Dictionary<string, Vector2>(StringComparer.Ordinal);
            foreach (var item in _entrances)
            {
                if (string.IsNullOrEmpty(item.id) || positions.ContainsKey(item.id) || !Fits(item.id, item.position, village))
                    throw new ArgumentException("출입구가 중복되었거나 없거나 접근할 수 없는 위치입니다: " + item.id);
                positions.Add(item.id, item.position);
            }

            foreach (var area in RegionGraybox.Areas)
            {
                var placed = new List<Vector2>();
                foreach (var exit in area.Exits)
                {
                    if (exit.Reserved) continue;
                    var p = positions.TryGetValue(exit.Id, out var custom) ? custom : new Vector2(exit.X, exit.Y);
                    foreach (var other in placed)
                        if ((p - other).sqrMagnitude < .64f)
                            throw new ArgumentException("표지 사이 간격을 넓히세요: " + exit.Id);
                    placed.Add(p);
                }
            }
            return graph;
        }

        private static bool Fits(string id, Vector2 p, VillageSettings village)
        {
            if (id == RegionGraybox.InnDoor.Id)
                return village && village.ValidationError(p).Length == 0;
            if (id == RegionGraybox.InnExit.Id)
                return Math.Abs(p.x) <= .5f && p.y >= -3.6f && p.y <= -2.9f;
            if (id == RegionGraybox.DockExit.Id)
                return village && village.ValidationError(p).Length == 0;
            foreach (var area in RegionGraybox.Areas)
                foreach (var exit in area.Exits)
                    if (exit.Id == id && !exit.Reserved)
                        return area.CanStand(p.x, p.y, .36f);
            return false;
        }
    }
}
