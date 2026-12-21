using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text.RegularExpressions;

namespace Ashbound.Domain
{
    /// <summary>AB-046. 표시 이름과 무관한 지역 정의. 기존 숲은 호환 지역으로 유지한다.</summary>
    public sealed class RegionDefinition
    {
        public string Id { get; }
        public bool Legacy { get; }

        public RegionDefinition(string id, bool legacy = false)
        {
            RegionGraph.RequireId(id);
            Id = id;
            Legacy = legacy;
        }
    }

    /// <summary>연결의 통행 조건. Unity 오브젝트나 시계에 의존하지 않는다.</summary>
    public enum RegionCondition { Always, Ford, Discovered, Opened, LegacyGate, Boat }

    /// <summary>한 지역 안의 출입구 ID를 지역 ID와 함께 보관한다.</summary>
    public sealed class RegionEndpoint
    {
        public string RegionId { get; }
        public string EntranceId { get; }

        public RegionEndpoint(string regionId, string entranceId)
        {
            RegionGraph.RequireId(regionId);
            RegionGraph.RequireId(entranceId);
            RegionId = regionId;
            EntranceId = entranceId;
        }
    }

    /// <summary>양방향 연결의 정의. 시간은 실제 걸은 시간 외에 생략한 세계 분이다.</summary>
    public sealed class RegionConnection
    {
        public string Id { get; }
        public RegionEndpoint From { get; }
        public RegionEndpoint To { get; }
        public int Minutes { get; }
        public RegionCondition Condition { get; }

        public RegionConnection(string id, string fromRegion, string fromEntrance, string toRegion,
            string toEntrance, int minutes, RegionCondition condition)
        {
            RegionGraph.RequireId(id);
            if (fromRegion == toRegion || fromEntrance == toEntrance || minutes < 0 || minutes > 180 ||
                !Enum.IsDefined(typeof(RegionCondition), condition))
                throw new ArgumentException("지역 연결의 끝점, 시간 또는 통행 조건이 올바르지 않습니다.");
            Id = id;
            From = new RegionEndpoint(fromRegion, fromEntrance);
            To = new RegionEndpoint(toRegion, toEntrance);
            Minutes = minutes;
            Condition = condition;
        }
    }

    /// <summary>호출 시점의 통행 조건 사본. 기본값에서는 특별 경로를 잠근다.</summary>
    public readonly struct RegionTravelAccess
    {
        public bool FordPassable { get; }
        public bool AqueductDiscovered { get; }
        public bool ShortcutOpened { get; }
        public bool LegacyGateBlocked { get; }
        public bool BoatAvailable { get; }
        public bool WithWagon { get; }

        public RegionTravelAccess(bool fordPassable = false, bool aqueductDiscovered = false,
            bool shortcutOpened = false, bool legacyGateBlocked = false,
            bool boatAvailable = false, bool withWagon = false)
        {
            FordPassable = fordPassable;
            AqueductDiscovered = aqueductDiscovered;
            ShortcutOpened = shortcutOpened;
            LegacyGateBlocked = legacyGateBlocked;
            BoatAvailable = boatAvailable;
            WithWagon = withWagon;
        }
    }

    /// <summary>이동 승인 결과. 세션 변경과 시간 부과는 Application에서 한 번 수행한다.</summary>
    public sealed class RegionArrival
    {
        public string ConnectionId { get; }
        public string RegionId { get; }
        public string EntranceId { get; }
        public int Minutes { get; }

        internal RegionArrival(RegionConnection connection, RegionEndpoint endpoint)
        {
            ConnectionId = connection.Id;
            RegionId = endpoint.RegionId;
            EntranceId = endpoint.EntranceId;
            Minutes = connection.Minutes;
        }
    }

    /// <summary>지역과 출입구의 참조를 검증하고 현재 통행 가능한 도착점을 결정한다.</summary>
    public sealed class RegionGraph
    {
        private readonly Dictionary<string, RegionDefinition> _regions =
            new Dictionary<string, RegionDefinition>(StringComparer.Ordinal);
        private readonly Dictionary<string, RegionConnection> _entrances =
            new Dictionary<string, RegionConnection>(StringComparer.Ordinal);
        private readonly HashSet<string> _connectionIds = new HashSet<string>(StringComparer.Ordinal);
        public IReadOnlyList<RegionDefinition> Regions { get; }
        public IReadOnlyList<RegionConnection> Connections { get; }

        internal static void RequireId(string id)
        {
            if (id == null || !Regex.IsMatch(id, @"\A[a-z][a-z0-9_]*\z"))
                throw new ArgumentException("지역/출입구/연결 ID가 올바르지 않습니다.", nameof(id));
        }

        public RegionGraph(IEnumerable<RegionDefinition> regions, IEnumerable<RegionConnection> connections)
        {
            if (regions == null || connections == null) throw new ArgumentNullException();
            var definitions = new List<RegionDefinition>();
            var edges = new List<RegionConnection>();
            foreach (var region in regions)
            {
                if (region == null || _regions.ContainsKey(region.Id))
                    throw new ArgumentException("지역 ID가 중복되었거나 정의가 없습니다.");
                _regions.Add(region.Id, region);
                definitions.Add(region);
            }
            if (definitions.Count == 0) throw new ArgumentException("지역 정의가 비어 있습니다.");
            foreach (var edge in connections)
            {
                if (edge == null || !_connectionIds.Add(edge.Id))
                    throw new ArgumentException("연결 ID가 중복되었거나 정의가 없습니다.");
                Register(edge.From, edge);
                Register(edge.To, edge);
                edges.Add(edge);
            }
            Regions = new ReadOnlyCollection<RegionDefinition>(definitions);
            Connections = new ReadOnlyCollection<RegionConnection>(edges);
        }

        private void Register(RegionEndpoint endpoint, RegionConnection connection)
        {
            if (!_regions.ContainsKey(endpoint.RegionId) || _entrances.ContainsKey(endpoint.EntranceId))
                throw new ArgumentException("미등록 지역 또는 중복 출입구입니다.");
            _entrances.Add(endpoint.EntranceId, connection);
        }

        /// <summary>등록된 지역인지 확인한다. 알 수 없는 값은 false다.</summary>
        public bool ContainsRegion(string id) => id != null && _regions.ContainsKey(id);

        /// <summary>입구가 지정 지역에 속하는지 검사한다. 통행 가능 여부와는 독립적이다.</summary>
        public bool ContainsEntrance(string regionId, string entranceId)
        {
            if (!ContainsRegion(regionId) || entranceId == null ||
                !_entrances.TryGetValue(entranceId, out var edge)) return false;
            return (edge.From.RegionId == regionId && edge.From.EntranceId == entranceId) ||
                (edge.To.RegionId == regionId && edge.To.EntranceId == entranceId);
        }

        /// <summary>현재 지역의 출입구에서 이동할 수 있는지 검사한다. 실패 시 도착점은 null이며 상태 변경은 없다.</summary>
        public bool TryResolve(string currentRegion, string entranceId, RegionTravelAccess access, out RegionArrival arrival)
        {
            arrival = null;
            if (!ContainsRegion(currentRegion) || entranceId == null ||
                !_entrances.TryGetValue(entranceId, out var edge)) return false;
            bool from = edge.From.RegionId == currentRegion && edge.From.EntranceId == entranceId;
            bool to = edge.To.RegionId == currentRegion && edge.To.EntranceId == entranceId;
            if ((!from && !to) || !Allowed(edge.Condition, from, access)) return false;
            arrival = new RegionArrival(edge, from ? edge.To : edge.From);
            return true;
        }

        private static bool Allowed(RegionCondition condition, bool from, RegionTravelAccess access)
        {
            switch (condition)
            {
                case RegionCondition.Always: return true;
                case RegionCondition.Ford: return access.FordPassable;
                case RegionCondition.Discovered: return access.AqueductDiscovered && !access.WithWagon;
                case RegionCondition.Opened: return access.ShortcutOpened && !access.WithWagon;
                // legacy_gate 정의는 마을이 From이다. 숲에서 귀환은 항상 가능하다.
                case RegionCondition.LegacyGate: return !from || !access.LegacyGateBlocked;
                case RegionCondition.Boat: return access.BoatAvailable && !access.WithWagon;
                default: return false;
            }
        }

        /// <summary>AB-045 계약의 초기 연결. 이후 편집 도구에서 정의를 전달할 수 있다.</summary>
        public static RegionGraph CreateCh01() => new RegionGraph(
            new[]
            {
                new RegionDefinition("dock_village", false),
                new RegionDefinition("blackriver_inn", false),
                new RegionDefinition("crossroads", false),
                new RegionDefinition("river_ford", false),
                new RegionDefinition("mountain_path", false),
                new RegionDefinition("old_aqueduct", false),
                new RegionDefinition("lower_market", false),
                new RegionDefinition("pass_inn", false),
                new RegionDefinition("forest", true),
            },
            new[]
            {
                new RegionConnection("village_inn", "dock_village", "village_inn_a", "blackriver_inn", "village_inn_b", 0, RegionCondition.Always),
                new RegionConnection("dock_crossroads", "dock_village", "dock_crossroads_a", "crossroads", "dock_crossroads_b", 10, RegionCondition.Always),
                new RegionConnection("crossroads_ford", "crossroads", "crossroads_ford_a", "river_ford", "crossroads_ford_b", 10, RegionCondition.Always),
                new RegionConnection("crossroads_mountain", "crossroads", "crossroads_mountain_a", "mountain_path", "crossroads_mountain_b", 15, RegionCondition.Always),
                new RegionConnection("ford_market", "river_ford", "ford_market_a", "lower_market", "ford_market_b", 15, RegionCondition.Ford),
                new RegionConnection("mountain_inn", "mountain_path", "mountain_inn_a", "pass_inn", "mountain_inn_b", 30, RegionCondition.Always),
                new RegionConnection("inn_market", "pass_inn", "inn_market_a", "lower_market", "inn_market_b", 30, RegionCondition.Always),
                new RegionConnection("ford_aqueduct", "river_ford", "ford_aqueduct_a", "old_aqueduct", "ford_aqueduct_b", 5, RegionCondition.Discovered),
                new RegionConnection("aqueduct_shortcut", "old_aqueduct", "aqueduct_shortcut_a", "lower_market", "aqueduct_shortcut_b", 5, RegionCondition.Opened),
                new RegionConnection("village_forest", "dock_village", "village_forest_a", "forest", "village_forest_b", 15, RegionCondition.LegacyGate),
                new RegionConnection("dock_market_boat", "dock_village", "dock_market_boat_a", "lower_market", "dock_market_boat_b", 20, RegionCondition.Boat),
            });
    }
}
