using System;
using System.Collections.Generic;

namespace Ashbound.Domain
{
    /// <summary>AB-050. 기존 육로의 ID와 끝점은 유지한 채 시간·조건만 덮어쓴다.</summary>
    public readonly struct RegionConnectionEdit
    {
        public readonly string Id;
        public readonly int Minutes;
        public readonly RegionCondition Condition;

        public RegionConnectionEdit(string id, int minutes, RegionCondition condition)
        {
            Id = id;
            Minutes = minutes;
            Condition = condition;
        }

        /// <summary>잘못된 참조, 중복, 지원하지 않는 조건을 거절하고 검증된 그래프를 생성한다.</summary>
        public static RegionGraph Apply(RegionGraph basis, IEnumerable<RegionConnectionEdit> edits)
        {
            var pending = new Dictionary<string, RegionConnectionEdit>(StringComparer.Ordinal);
            foreach (var edit in edits)
            {
                RegionGraph.RequireId(edit.Id);
                if ((edit.Condition != RegionCondition.Always && edit.Condition != RegionCondition.Ford) ||
                    pending.ContainsKey(edit.Id))
                    throw new ArgumentException("지원하지 않는 통행 조건 또는 중복 연결: " + edit.Id);
                pending.Add(edit.Id, edit);
            }
            var connections = new List<RegionConnection>();
            foreach (var edge in basis.Connections)
            {
                if (!pending.TryGetValue(edge.Id, out var edit)) { connections.Add(edge); continue; }
                // 호환 성문, 미공개 폐수로, 후속 배편 조건을 여기서 덮어쓰지 않는다.
                if (edge.Condition != RegionCondition.Always && edge.Condition != RegionCondition.Ford)
                    throw new ArgumentException("아직 편집할 수 없는 연결: " + edge.Id);
                connections.Add(new RegionConnection(edge.Id, edge.From.RegionId, edge.From.EntranceId,
                    edge.To.RegionId, edge.To.EntranceId, edit.Minutes, edit.Condition));
                pending.Remove(edge.Id);
            }
            if (pending.Count != 0) throw new ArgumentException("등록되지 않은 연결 ID가 있습니다.");
            return new RegionGraph(basis.Regions, connections);
        }
    }
}
